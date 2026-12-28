using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

// Leva os jogos deste PC para o app do Switch pela conexão do Sunshine, que só atende aparelhos autorizados.
// Cada "capa" é um PNG de verdade com os dados colados no fim: [png][dados][tamanho, 8 bytes][PRISMA01].
static class Rede {
    static readonly string Dir = AppDomain.CurrentDomain.BaseDirectory;
    public static readonly string Pasta = Path.Combine(Dir, "rede");
    static string Arq(string n) { return Path.Combine(Pasta, n); }

    public static string Id(string nome) { return Regex.Replace(nome.ToLowerInvariant().Normalize(NormalizationForm.FormD), "[^a-z0-9]+", "-").Trim('-'); }
    // O número que o app manda ao abrir o jogo (FNV-1a de 31 bits; o app faz a mesma conta).
    public static int Numero(string id) { uint h = 2166136261; foreach (char c in id) h = unchecked((h ^ (byte)c) * 16777619); h &= 0x7fffffff; return h == 0 ? 1 : (int)h; }

    static void Trocar(string arq, byte[] b) {
        string t = arq + ".novo"; File.WriteAllBytes(t, b);
        for (int i = 0; ; i++) try { if (File.Exists(arq)) File.Replace(t, arq, null); else File.Move(t, arq); return; } catch (IOException) { if (i > 20) throw; Thread.Sleep(150); }
    }
    static void Colar(string nome, byte[] dados) {
        byte[] png; using (var f = typeof(Rede).Assembly.GetManifestResourceStream("prisma.png")) using (var m = new MemoryStream()) { f.CopyTo(m); png = m.ToArray(); }
        Trocar(Arq(nome), png.Concat(dados).Concat(BitConverter.GetBytes((long)dados.Length)).Concat(Encoding.ASCII.GetBytes("PRISMA01")).ToArray());
    }

    static Mutex Trava() { var m = new Mutex(false, "PRISMA_Rede"); try { m.WaitOne(60000); } catch (AbandonedMutexException) { } return m; }

    // Refaz as artes que mudaram, o pacote e, por último, a lista.
    public static void Montar(Func<string, int> exportar) {
        Directory.CreateDirectory(Pasta); var m = Trava();
        try {
            string artes = Arq("artes"); int n = exportar(artes);
            var js = new JavaScriptSerializer(); var cat = js.Deserialize<Dictionary<string, object>>(File.ReadAllText(Path.Combine(artes, "catalogo.json"), Encoding.UTF8));
            var ids = ((System.Collections.IEnumerable)cat["jogos"]).Cast<Dictionary<string, object>>().Select(j => (string)j["id"]).ToList();
            var vis = Visitante.De(Config.Ler());
            if (vis.Ligado) { // o app só recebe o que o visitante pode abrir
                ids = ids.Where(vis.Jogos.Contains).ToList(); cat["jogos"] = ((System.Collections.IEnumerable)cat["jogos"]).Cast<Dictionary<string, object>>().Where(j => ids.Contains((string)j["id"])).ToList();
            }
            var arqs = new List<string>(); foreach (string id in ids) foreach (string s in new[] { "-capa.jpg", "-fundo.jpg", "-faixa.jpg", "-logo.png" }) if (File.Exists(Path.Combine(artes, id + s))) arqs.Add(id + s);
            var p = new MemoryStream(); var w = new BinaryWriter(p);
            foreach (string a in arqs) { byte[] nome = Encoding.ASCII.GetBytes(a), b = File.ReadAllBytes(Path.Combine(artes, a)); w.Write(nome.Length); w.Write(nome); w.Write(b.Length); w.Write(b); }
            w.Flush(); byte[] dados = p.ToArray(); string marca; using (var h = SHA256.Create()) marca = BitConverter.ToString(h.ComputeHash(dados)).Replace("-", "").Substring(0, 24).ToLowerInvariant();
            string atual = File.Exists(Arq("pacote.txt")) ? File.ReadAllText(Arq("pacote.txt")) : "";
            if (atual != marca || !File.Exists(Arq("dados.png"))) { Colar("dados.png", Encoding.ASCII.GetBytes(marca).Concat(dados).ToArray()); File.WriteAllText(Arq("pacote.txt"), marca); }
            cat["pacote"] = marca; cat["aberto"] = Aberto(); cat["aviso"] = Aviso(); Indice(js.Serialize(cat));
            Console.WriteLine(n + " jogos, pacote " + marca + " de " + dados.Length / 1024 + " KB" + (atual == marca ? " (igual ao anterior)" : ""));
        } finally { m.ReleaseMutex(); }
    }
    static void Indice(string json) { byte[] b = Encoding.UTF8.GetBytes(json); if (File.Exists(Arq("catalogo.json")) && File.Exists(Arq("indice.png")) && File.ReadAllBytes(Arq("catalogo.json")).SequenceEqual(b)) return; Trocar(Arq("catalogo.json"), b); Colar("indice.png", b); }
    static string Aviso() { try { return File.ReadAllText(Arq("aviso.txt")); } catch { return ""; } } // "momento|id" do que não abriu
    static string Aberto() { try { return File.ReadAllText(Arq("aberto.txt")); } catch { return ""; } }
    public static Dictionary<string, long> Jogados() { var r = new Dictionary<string, long>(); try { foreach (string l in File.ReadAllLines(Arq("jogados.txt"))) { int i = l.IndexOf('|'); r[l.Substring(i + 1)] = long.Parse(l.Substring(0, i)); } } catch { } return r; }

    // Chamado pelo Sunshine. Só abre jogo que a busca deste PC encontrou; o número não vira comando.
    public static int Abrir(List<string> pastas, List<string> ignorar, bool soMostrar, string item = null) {
        int n; if (item != null) n = Numero(item); else if (!int.TryParse(Environment.GetEnvironmentVariable("SUNSHINE_CLIENT_GCMAP"), out n)) n = 0;
        Func<Jogo> achar = () => Biblioteca.Buscar(pastas, ignorar, Path.Combine(Dir, "capas")).FirstOrDefault(x => Numero(Id(x.Nome)) == n);
        if (soMostrar) { Jogo x = achar(); Console.WriteLine(n + " -> " + (x == null ? "nenhum jogo" : x.Nome + " | " + x.Abrir + " | pasta " + (Sessao.PastaDe(x, pastas) ?? "desconhecida"))); return x == null ? 1 : 0; }
        Directory.CreateDirectory(Pasta); Jogo j = null;
        Sessao s = Sessao.Rodar(achar, pastas, x => { string a = Path.Combine(Arq("artes"), Id(x.Nome) + "-fundo.jpg"); return File.Exists(a) ? a : x.Fundo; }, x => {
            j = x; Process.Start(new ProcessStartInfo("explorer.exe", "\"" + x.Abrir + "\"") { UseShellExecute = false }).Dispose(); Anotar(Id(x.Nome), x.Nome); Atualizar(); });
        File.WriteAllText(Arq("abrir.log"), DateTime.Now + " " + (j == null ? n.ToString() : j.Nome) + ": " + s.Motivo + (s.Falhou ? " (falhou)" : ""));
        if (!s.Achou) return 1; Anotar("", null, s.Falhou ? s.Nome : ""); return 0;
    }

    // Guarda o que ficou aberto; jogo também entra nos recentes.
    static void Anotar(string id, string jogo, string falhou = "") {
        var m = Trava();
        try {
            if (jogo != null) { var q = Jogados(); q[jogo] = DateTime.UtcNow.Ticks; File.WriteAllLines(Arq("jogados.txt"), q.Select(x => x.Value + "|" + x.Key)); }
            File.WriteAllText(Arq("aberto.txt"), id); File.WriteAllText(Arq("aviso.txt"), falhou == "" ? "" : DateTime.UtcNow.Ticks + "|" + falhou);
            if (File.Exists(Arq("catalogo.json"))) { var js = new JavaScriptSerializer(); var cat = js.Deserialize<Dictionary<string, object>>(File.ReadAllText(Arq("catalogo.json"), Encoding.UTF8)); cat["aberto"] = id; cat["aviso"] = Aviso(); Indice(js.Serialize(cat)); }
        } finally { m.ReleaseMutex(); }
    }

    // Só se mexe nos ajustes sentado no PC, sem nada sendo transmitido.
    public static bool Transmitindo() {
        try { var r = (System.Net.HttpWebRequest)System.Net.WebRequest.Create("http://localhost:47989/serverinfo?uniqueid=0123456789ABCDEF"); r.Timeout = 4000; r.Proxy = null; using (var a = new StreamReader(r.GetResponse().GetResponseStream())) return !Regex.IsMatch(a.ReadToEnd(), "<currentgame>0</currentgame>"); } catch (System.Net.WebException) { return false; }
    }

    // Refaz a lista em outro processo, sem pressa, e não espera por ele.
    public static void Atualizar() { try { using (var p = Process.Start(new ProcessStartInfo(typeof(Rede).Assembly.Location, "--rede") { UseShellExecute = false, CreateNoWindow = true })) p.PriorityClass = ProcessPriorityClass.BelowNormal; } catch { } }

    // Roda uma vez quando o Windows entra: espera o PC assentar, refaz a lista e fecha.
    public static void AoLigar() { Thread.Sleep(30000); Atualizar(); }
}
