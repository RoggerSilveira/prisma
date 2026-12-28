using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows;
using Microsoft.Win32;

// "Configurar este PC": o que antes eram scripts soltos. O que mexe no sistema roda numa segunda cópia do programa,
// com a permissão que o Windows pede na hora. Essa cópia não confia em nada que um programa comum possa ter escrito.
// Ensaio: --este-pc <ação> <sid> ensaio <pasta com cópias do sunshine.conf e apps.json> mexe só em cópias, sem administrador.
static class EstePc {
    static readonly string Exe = System.Reflection.Assembly.GetExecutingAssembly().Location, Dir = Path.GetDirectoryName(Exe);
    static readonly string Sun = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Sunshine");
    static readonly string Proposta = Path.Combine(Dir, "rede", "lista-sunshine.json");
    const string Chave = @"Software\Microsoft\Windows\CurrentVersion\Run";
    static readonly string[][] Opcoes = { new[] { "native_pen_touch", "disabled" }, new[] { "origin_web_ui_allowed", "pc" }, new[] { "upnp", "disabled" }, new[] { "lan_encryption_mode", "1" }, new[] { "wan_encryption_mode", "2" } };
    static readonly string[] Gravaveis = { "dados", "capas", "capas-hd", "sons", "rede", "jogos" };
    static readonly string[] Arquivos = { "config.json", "config-anterior.json", "dados.json" };
    static string SemAdmin { get { return WindowsIdentity.GetCurrent().User.Value; } }

    // ---------------------------------------------------------------- como está
    public static bool TemSunshine { get { return File.Exists(Path.Combine(Sun, "config", "apps.json")); } }
    public static bool Trancado {
        get {
            try {
                var conf = File.ReadAllLines(Path.Combine(Sun, "config", "sunshine.conf")).Select(l => Regex.Replace(l, @"\s", "")).ToList();
                return FirewallFechado() && Opcoes.All(o => conf.Contains(o[0] + "=" + o[1])) && Itens(Ler(Path.Combine(Sun, "config", "apps.json"))).All(a => a.ContainsKey("prisma"));
            } catch { return false; }
        }
    }
    // As regras de entrada do Sunshine no firewall. Uma atualização dele pode abri-las de novo.
    static List<object> Regras() {
        var l = new List<object>(); dynamic fw = Activator.CreateInstance(Type.GetTypeFromProgID("HNetCfg.FwPolicy2"));
        foreach (dynamic r in fw.Rules) if (string.Equals((string)r.ApplicationName, Path.Combine(Sun, "sunshine.exe"), StringComparison.OrdinalIgnoreCase) && (int)r.Direction == 1 && (int)r.Action == 1) l.Add((object)r);
        return l;
    }
    static bool FirewallFechado() { var l = Regras(); return l.Count > 0 && l.All(x => { dynamic r = x; return !(bool)r.Enabled || (string)r.RemoteAddresses != "*"; }); }
    public static bool Protegida {
        get { try { return Directory.Exists(Path.Combine(Dir, "dados")) && Directory.GetAccessControl(Dir, AccessControlSections.Owner).GetOwner(typeof(SecurityIdentifier)).Value == "S-1-5-32-544"; } catch { return false; } }
    }
    public static bool ListaSozinha { get { using (var k = Registry.CurrentUser.OpenSubKey(Chave)) return k != null && k.GetValue("PRISMA") != null; } }
    public static void LigarLista(bool liga) { using (var k = Registry.CurrentUser.CreateSubKey(Chave)) { if (liga) k.SetValue("PRISMA", "\"" + Exe + "\" --vigiar"); else k.DeleteValue("PRISMA", false); } }

    // ---------------------------------------------------------------- pedir a permissão (sem administrador)
    public static string Pedir(string acao) {
        try {
            if (acao == "trancar") { // a lista é montada aqui, sem administrador; a outra cópia só aceita itens que abrem o PRISMA!
                if (File.Exists(Proposta)) File.Delete(Proposta); // nunca reaproveita a lista de uma tentativa antiga
                Filho("--rede"); Filho("--sunshine \"" + Path.Combine(Sun, "config", "apps.json") + "\" \"" + Proposta + "\"");
                if (!File.Exists(Proposta)) return "Não consegui montar a lista de jogos. Nada mudou.";
            }
            var p = Process.Start(new ProcessStartInfo(Exe, "--este-pc " + acao + " " + SemAdmin) { UseShellExecute = true, Verb = "runas" });
            p.WaitForExit(); return p.ExitCode == 0 ? null : "Não deu certo. A janela do Windows diz o motivo.";
        } catch (System.ComponentModel.Win32Exception) { return "Sem a permissão do Windows, nada mudou."; }
        catch (Exception e) { return "Não consegui: " + e.Message; }
    }
    static void Filho(string args) { using (var p = Process.Start(new ProcessStartInfo(Exe, args) { UseShellExecute = false })) if (!p.WaitForExit(180000)) p.Kill(); }

    // ---------------------------------------------------------------- fazer (com administrador)
    public static int Rodar(string[] a) {
        bool ensaio = false; string erro;
#if TESTE
        ensaio = a.Length > 4 && a[3] == "ensaio"; // mexe só em cópias, para testar sem administrador
#endif
        try {
            if (a.Length < 3 || !Regex.IsMatch(a[2], @"^S-1-[0-9-]+$")) erro = "Pedido incompleto.";
            else if (!ensaio && !new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator)) erro = "Falta a permissão de administrador.";
            else if (a[1] == "trancar" || a[1] == "destrancar") erro = Sunshine(a[1] == "trancar", ensaio ? a[4] : Path.Combine(Sun, "config"), ensaio);
            else if (a[1] == "proteger") erro = Proteger(a[2], ensaio);
            else if (a[1] == "desproteger") erro = Desproteger(a[2], ensaio);
            else erro = "Não conheço esse pedido.";
        } catch (Exception e) { erro = "Deu erro: " + e.Message; }
        if (erro != null) { if (ensaio) Console.WriteLine(erro); else MessageBox.Show(erro, "PRISMA!"); }
        return erro == null ? 0 : 1;
    }

    static Dictionary<string, object> Ler(string arq) { return new JavaScriptSerializer { MaxJsonLength = 1 << 24 }.Deserialize<Dictionary<string, object>>(File.ReadAllText(arq, Encoding.UTF8)); }
    static IEnumerable<Dictionary<string, object>> Itens(Dictionary<string, object> d) { return ((IEnumerable)d["apps"]).Cast<Dictionary<string, object>>(); }

    // Refaz cada item do zero: campo que rodaria um comando como administrador (prep-cmd e parecidos) não passa.
    static string Conferida(Dictionary<string, object> atual, out string json) {
        json = null; string eu = "^\"" + Regex.Escape(Exe) + "\" (--abrir( --item [a-z0-9-]{1,100})?|--nada)$"; var l = new List<object>();
        foreach (var x in Itens(Ler(Proposta))) {
            if (!x.ContainsKey("prisma")) continue; // o que não é do PRISMA! fica de fora
            string nome = x["name"] as string, cmd = x["cmd"] as string, img = x.ContainsKey("image-path") ? x["image-path"] as string : null;
            if (nome == null || nome.Length > 80 || nome.Any(char.IsControl) || cmd == null || !Regex.IsMatch(cmd, eu, RegexOptions.IgnoreCase)) return "A lista tem um item que não é jogo. Nada mudou.";
            var n = new Dictionary<string, object> { { "name", nome }, { "cmd", cmd }, { "auto-detach", false }, { "wait-all", true }, { "prisma", true } };
            if (img != null && Path.GetFullPath(img).StartsWith(Path.Combine(Dir, "rede") + "\\", StringComparison.OrdinalIgnoreCase)) n["image-path"] = img;
            l.Add(n);
        }
        if (l.Count < 2) return "A lista de jogos veio vazia. Nada mudou.";
        var d = new Dictionary<string, object> { { "apps", l } }; foreach (string k in new[] { "env", "version" }) if (atual.ContainsKey(k)) d[k] = atual[k];
        json = new JavaScriptSerializer().Serialize(d); return null;
    }

    static string Sunshine(bool trancar, string pasta, bool ensaio) {
        string conf = Path.Combine(pasta, "sunshine.conf"), lista = Path.Combine(pasta, "apps.json"), gConf = conf + ".antes-da-tranca", gLista = lista + ".antes-da-tranca", nova = null;
        if (!File.Exists(lista)) return "Não achei o Sunshine neste PC.";
        if (!ensaio && Rede.Transmitindo()) return "Há uma transmissão aberta. Encerre e tente de novo.";
        if (trancar) { string e = Conferida(Ler(lista), out nova); if (e != null) return e; }
        else if (!File.Exists(gConf)) return "Não há cópia de antes da tranca. Nada mudou.";
        var regras = new List<object>();
        if (!ensaio) {
            regras = Regras();
            if (regras.Count == 0) return "Não achei a regra do Sunshine no firewall. Nada mudou.";
        }
        var utf = new UTF8Encoding(false);
        if (trancar) {
            if (!File.Exists(gConf)) { if (File.Exists(conf)) File.Copy(conf, gConf); else File.WriteAllText(gConf, "", utf); }
            if (!File.Exists(gLista)) File.Copy(lista, gLista);
            var l = (File.Exists(conf) ? File.ReadAllLines(conf) : new string[0]).Where(x => x.Trim() != "" && !Opcoes.Any(o => o[0] == x.Split('=')[0].Trim())).ToList();
            l.AddRange(Opcoes.Select(o => o[0] + " = " + o[1]));
            File.WriteAllText(conf, string.Join("\n", l) + "\n", utf); File.WriteAllText(lista, nova, utf);
        } else {
            File.Copy(gConf, conf, true); File.Delete(gConf);
            if (File.Exists(gLista)) { File.Copy(gLista, lista, true); File.Delete(gLista); }
        }
        foreach (dynamic r in regras) { // TCP = 6, UDP = 17
            int proto = (int)r.Protocol; if (proto != 6 && proto != 17) continue;
            r.LocalPorts = !trancar ? "*" : proto == 6 ? "47984,47989,48010" : "47998-48010";
            r.RemoteAddresses = trancar ? "LocalSubnet,100.64.0.0/10" : "*";
        }
        if (!ensaio) { Sistema("net.exe", "stop SunshineService /y"); if (Sistema("net.exe", "start SunshineService") != 0) return "O Sunshine não voltou sozinho. Reinicie o PC."; }
        return null;
    }

    static int Sistema(string programa, string args) {
        using (var p = Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, programa), args) { UseShellExecute = false, CreateNoWindow = true })) { p.WaitForExit(); return p.ExitCode; }
    }
    static bool Atalho(string p) { return (File.GetAttributes(p) & FileAttributes.ReparsePoint) != 0; }
    static bool TemAtalho(string pasta) { return Directory.GetFileSystemEntries(pasta).Any(p => Atalho(p) || Directory.Exists(p) && TemAtalho(p)); }
    // Só a pasta de cima chamada "prisma" é protegida junto; travar Downloads ou Documentos de alguém seria um desastre.
    static string DeCima() { var c = Directory.GetParent(Dir); return c != null && c.Parent != null && string.Equals(c.Name, "prisma", StringComparison.OrdinalIgnoreCase) ? c.FullName : null; }
    static string Pode() {
        if (Directory.GetParent(Dir) == null) return "O PRISMA! não pode ficar solto na raiz do disco.";
        var estranhos = Directory.GetFileSystemEntries(Dir).Select(Path.GetFileName).Where(n => !string.Equals(n, Path.GetFileName(Exe), StringComparison.OrdinalIgnoreCase)
            && !Gravaveis.Concat(Arquivos).Concat(new[] { "seguranca.json", "config.json.novo", "permissoes.antes" }).Contains(n, StringComparer.OrdinalIgnoreCase)).Take(5).ToList();
        if (estranhos.Count > 0) return "Esta pasta tem outras coisas (" + string.Join(", ", estranhos) + "). Ponha o PRISMA! numa pasta só dele antes de proteger.";
        if (Atalho(Dir) || TemAtalho(Dir)) return "Há um atalho de pasta dentro da pasta do PRISMA!. Tire antes de proteger.";
        return null;
    }
    static string Proteger(string sid, bool ensaio) {
        string e = Pode(); if (e != null) return e;
        foreach (string g in Gravaveis) Directory.CreateDirectory(Path.Combine(Dir, g));
        foreach (string f in Arquivos) { string de = Path.Combine(Dir, f), para = Path.Combine(Dir, "dados", f); if (File.Exists(de) && !File.Exists(para)) File.Move(de, para); }
        int falhas = 0; Action<string> ic = x => { if (Sistema("icacls.exe", x + " /Q") != 0) falhas++; };
        Func<string, string> q = p => "\"" + p.TrimEnd('\\') + "\"";
        string donos = " /inheritance:r /grant:r *S-1-5-32-544:(OI)(CI)F *S-1-5-18:(OI)(CI)F ";
        if (!ensaio) ic(q(Dir) + " /setowner *S-1-5-32-544 /T /C /L");
        ic(q(Dir) + donos + "*" + sid + ":(OI)(CI)RX");
        ic("\"" + Path.Combine(Dir, "*") + "\" /reset /T /C /L");
        foreach (string g in Gravaveis) ic(q(Path.Combine(Dir, g)) + " /grant *" + sid + ":(OI)(CI)M");
        string cima = DeCima(); if (cima != null) {
            if (!ensaio) ic(q(cima) + " /setowner *S-1-5-32-544");
            ic(q(cima) + donos + "*" + sid + ":(RX,WD,AD)"); ic(q(cima) + " /grant *" + sid + ":(OI)(CI)(IO)M");
        }
        return falhas == 0 ? null : "Parte das permissões não foi aplicada. Use Desfazer e tente de novo.";
    }
    static string Desproteger(string sid, bool ensaio) {
        if (TemAtalho(Dir)) return "Há um atalho de pasta dentro da pasta do PRISMA!. Tire antes.";
        int falhas = 0; Action<string> ic = x => { if (Sistema("icacls.exe", x + " /Q") != 0) falhas++; };
        string cima = DeCima(), d = "\"" + Dir.TrimEnd('\\') + "\"";
        if (cima != null) { if (!ensaio) ic("\"" + cima + "\" /setowner *" + sid); ic("\"" + cima + "\" /reset"); }
        if (!ensaio) ic(d + " /setowner *" + sid + " /T /C /L");
        ic(d + " /reset /T /C /L");
        return falhas == 0 ? null : "Parte das permissões não voltou.";
    }
}
