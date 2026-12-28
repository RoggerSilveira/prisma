using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

// Os processos e as janelas de um jogo, reconhecidos pela pasta dele.
static class Vivos {
    public delegate bool Cada(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(Cada c, IntPtr l);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    [StructLayout(LayoutKind.Sequential)] struct PLACE { public int Tam, Flags, Modo, MinX, MinY, MaxX, MaxY, L, T, R, B; }
    [DllImport("user32.dll")] static extern bool GetWindowPlacement(IntPtr h, ref PLACE p);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint a, bool i, int pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int f, StringBuilder s, ref int n);
    static readonly int minhaSessao = Process.GetCurrentProcess().SessionId;

    public static string Caminho(int pid) {
        IntPtr h = OpenProcess(0x1000, false, pid); if (h == IntPtr.Zero) return "";
        try { var s = new StringBuilder(1024); int n = s.Capacity; return QueryFullProcessImageName(h, 0, s, ref n) ? s.ToString() : ""; } finally { CloseHandle(h); }
    }
    public static int Dono(IntPtr h) { int p; GetWindowThreadProcessId(h, out p); return p; }
    public static bool Do(string pasta, int pid) { return pasta != null && Caminho(pid).StartsWith(pasta, StringComparison.OrdinalIgnoreCase); }
    public static HashSet<int> Processos(string pasta) {
        var r = new HashSet<int>(); if (pasta == null) return r;
        foreach (Process p in Process.GetProcesses()) using (p) if (p.SessionId == minhaSessao && Do(pasta, p.Id)) r.Add(p.Id); return r;
    }
    public static List<IntPtr> Janelas(HashSet<int> p) { var l = new List<IntPtr>(); EnumWindows((h, x) => { if (IsWindowVisible(h) && p.Contains(Dono(h))) l.Add(h); return true; }, IntPtr.Zero); return l; }
    public static IntPtr Maior(HashSet<int> p) { // pelo tamanho que ela tem aberta, porque pode estar minimizada
        IntPtr m = IntPtr.Zero; long a = 0; foreach (IntPtr h in Janelas(p)) { var r = new PLACE { Tam = Marshal.SizeOf(typeof(PLACE)) }; if (!GetWindowPlacement(h, ref r)) continue; long t = (long)(r.R - r.L) * (r.B - r.T); if (t > a) { a = t; m = h; } } return m;
    }
    public static void Pedir(string pasta) { foreach (IntPtr h in Janelas(Processos(pasta))) PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero); }
    public static void Matar(string pasta) { foreach (int i in Processos(pasta)) try { using (Process p = Process.GetProcessById(i)) if (Do(pasta, i)) p.Kill(); } catch (Exception e) { Console.WriteLine("Nao fechou " + i + ": " + e.Message); } }
    // Pede com educação e dá 8 s para o jogo salvar; depois encerra à força.
    public static void Fechar(string pasta, double limite = 8) {
        Pedir(pasta); var r = Stopwatch.StartNew(); double sem = -1; bool teve = false;
        while (true) {
            var p = Processos(pasta); if (p.Count == 0) return; double s = r.Elapsed.TotalSeconds; if (Janelas(p).Count > 0) { teve = true; sem = -1; } else if (sem < 0) sem = s;
            if (s > limite || teve && sem >= 0 && s - sem > 2.5) { Matar(pasta); return; } Thread.Sleep(150);
        }
    }
}

// Enquanto um jogo aberto pelo Switch está em uso, este processo fica vivo. Quando ele sai, o Sunshine encerra a transmissão
// e o Switch volta ao menu do PRISMA!. A tela já nasce tapada, e a Guarda só mostra o próprio jogo.
// O Switch pede para fechar com Ctrl+Alt+Shift+F24; o Sunshine pede com WM_CLOSE ao encerrar a sessão.
class Sessao : Form {
    [DllImport("user32.dll", SetLastError = true)] static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);
    public const string FECHANDO = "PRISMA_Fechando";

    // A pasta que é só deste jogo; nulo quando não dá para ter certeza.
    public static string PastaDe(Jogo j, List<string> pastas) {
        if (j.Pasta != null) return Config.Ampla(j.Pasta) ? null : j.Pasta; if (j.Exe == null) return null;
        Match m = Regex.Match(j.Args ?? "", @"--launch-product=(\w+)");
        if (m.Success) { // Riot: o atalho abre o Riot Client, mas o jogo mora na pasta ao lado
            string alvo = m.Groups[1].Value == "bacon" ? "lor" : m.Groups[1].Value.Replace("_", "").ToLowerInvariant(), raiz = Path.GetDirectoryName(Path.GetDirectoryName(j.Exe));
            return raiz == null ? null : Directory.GetDirectories(raiz).FirstOrDefault(d => Path.GetFileName(d).Replace(" ", "").ToLowerInvariant() == alvo);
        }
        string p = Path.GetDirectoryName(j.Exe); if (Config.Ampla(p)) return null; return pastas.Any(x => string.Equals(x.TrimEnd('\\'), p, StringComparison.OrdinalIgnoreCase)) ? null : p;
    }

    readonly List<string> pastas; readonly Action<Jogo> abrir; readonly Func<Jogo, string> arte; readonly Guarda g; readonly Stopwatch rel = Stopwatch.StartNew(); readonly System.Windows.Forms.Timer t = new System.Windows.Forms.Timer { Interval = 250 };
    HashSet<int> velhos = new HashSet<int>(); readonly HashSet<int> jaTiveram = new HashSet<int>(); Jogo jogo; string pasta; bool visto, comJanela, saindo; double inicio = -1, janelaDesde = -1, semJanela = -1, falta = -1;
    public string Nome { get { return jogo == null ? "" : Rede.Id(jogo.Nome); } } public bool Falhou, Achou; public string Motivo = "";

    // modo visitante: confere antes de abrir e conta o tempo enquanto alguém está assistindo
    Visitante.Regras vis = new Visitante.Regras(); double usado, marcado = -1; bool contando; readonly System.Windows.Forms.Timer tv = new System.Windows.Forms.Timer { Interval = 1000 };

    Sessao(Func<Jogo> achar, List<string> pastas, Func<Jogo, string> arte, Action<Jogo> abrir) {
        this.pastas = pastas; this.abrir = abrir; this.arte = arte; Text = "PRISMA! sessao"; ShowInTaskbar = false; FormBorderStyle = FormBorderStyle.None; IntPtr z = Handle; if (!RegisterHotKey(z, 1, 7, 0x87)) Console.WriteLine("Atalho de fechar ocupado");
        g = new Guarda("PRISMA!", "Procurando o jogo…", pid => Vivos.Do(pasta, pid), () => Vivos.Maior(Vivos.Processos(pasta)), m => { Motivo = m; Falhou = m != "local" && !comJanela; Sair(); });
        t.Tick += delegate { Olhar(); };
        var th = new Thread(delegate() {
            Jogo j = null; try { j = achar(); } catch (Exception e) { Motivo = "busca: " + e.Message; }
            using (var m = new Mutex(false, FECHANDO)) { try { if (m.WaitOne(12000)) m.ReleaseMutex(); } catch (AbandonedMutexException) { m.ReleaseMutex(); } } // o jogo anterior ainda pode estar salvando
            try { BeginInvoke(new Action(delegate { Comecar(j); })); } catch (InvalidOperationException) { }
        }) { IsBackground = true }; th.SetApartmentState(ApartmentState.STA); th.Start();
    }
    protected override void SetVisibleCore(bool v) { base.SetVisibleCore(false); }
    protected override void Dispose(bool d) { if (d) { t.Dispose(); tc.Dispose(); tv.Dispose(); if (contando) Visitante.Gravar(usado); g.Dispose(); } base.Dispose(d); }

    void Comecar(Jogo j) {
        if (saindo) return; if (j == null) { if (Motivo == "") Motivo = "numero desconhecido"; Sair(); return; } Achou = true; jogo = j;
        vis = Visitante.De(Config.Ler()); usado = Visitante.Usado();
        string veto = Config.Estragado ? "Os ajustes do PRISMA! estão com erro. Abra-os no PC." : Visitante.Veto(vis, Rede.Id(j.Nome), usado);
        if (veto != null) { Recusar(j, veto); return; }
        string p = PastaDe(j, pastas); if (p == null) { Falhou = true; Motivo = "sem pasta propria"; Sair(); return; } // sem saber o que é do jogo, não dá para proteger a tela
        pasta = p.TrimEnd('\\') + "\\"; g.Vestir(j.Nome, arte(j), "Abrindo o jogo…"); AguardarControle();
    }

    void Recusar(Jogo j, string porque) {
        Motivo = porque; g.Vestir(j.Nome, arte(j), porque); var espera = new System.Windows.Forms.Timer { Interval = 5000 };
        espera.Tick += delegate { espera.Dispose(); Sair(); }; espera.Start();
    }
    void Contar() {
        if (!vis.Ligado || vis.Minutos <= 0) return; contando = true;
        tv.Tick += delegate {
            if (saindo) { tv.Stop(); return; } double ag = rel.Elapsed.TotalSeconds, passou = marcado < 0 ? 0 : ag - marcado; marcado = ag; if (!Guarda.Transmitindo() || !comJanela) return;
            double antes = usado; if (passou > 0 && !avisei) { avisei = true; Faixa.Mostrar("Modo visitante: restam " + Math.Max(1, (int)Math.Ceiling((vis.Minutos * 60 - usado) / 60)) + " min"); }
            usado += passou; string a = Visitante.Aviso(vis, antes, usado); if (a != null) Faixa.Mostrar(a);
            if ((int)usado / 5 != (int)antes / 5) Visitante.Gravar(usado);
            if (Visitante.Acabou(vis, usado)) { Visitante.Gravar(usado); Fechar("tempo de visitante"); }
        }; tv.Start();
    }
    bool avisei;

    // O Windows leva uns 5 s para criar o controle depois do primeiro sinal do aparelho, e o que se aperta nesse meio-tempo se perde.
    // Por isso ele nasce aqui, com a tela tapada. Sem controle em 20 s, ou com Enter no teclado do aparelho, o jogo abre assim mesmo.
    readonly System.Windows.Forms.Timer tc = new System.Windows.Forms.Timer { Interval = 100 };
    static bool TemControle() { try { Nativo.Pad p; for (uint i = 0; i < 4; i++) if (Nativo.XInputGetState(i, out p) == 0) return true; return false; } catch (DllNotFoundException) { return true; } }
    void AguardarControle() {
        if (Guarda.Ensaio || TemControle()) { Abrir(); return; }
        g.Frase = "Toque em um botão do controle para começar"; double desde = -1;
        tc.Tick += delegate {
            if (saindo) { tc.Stop(); return; } double ag = rel.Elapsed.TotalSeconds; if (desde < 0) { if (g.Ligou) desde = ag; else if (ag > 60) desde = 0; else return; }
            if (TemControle() || g.Pulou || ag - desde > 20) { tc.Stop(); g.Frase = "Abrindo o jogo…"; Abrir(); }
        }; tc.Start();
    }
    void Abrir() {
        foreach (Process x in Process.GetProcesses()) using (x) velhos.Add(x.Id);
        try { Final.Chamar(Rede.Pasta, pasta); abrir(jogo); } catch (Exception e) { Falhou = true; Motivo = "abrir: " + e.Message; Sair(); return; }
        inicio = rel.Elapsed.TotalSeconds; t.Start(); Contar();
    }

    static bool Recente(IEnumerable<int> p) { foreach (int i in p) try { using (Process x = Process.GetProcessById(i)) if ((DateTime.Now - x.StartTime).TotalSeconds < 45) return true; } catch { } return false; }
    static readonly string[] LOJAS = { "steam", "EpicGamesLauncher", "RiotClientServices", "Riot Client", "EADesktop", "Battle.net", "UbisoftConnect", "upc", "GalaxyClient" };
    bool LojaAbrindo() { foreach (string n in LOJAS) foreach (Process p in Process.GetProcessesByName(n)) using (p) if (!velhos.Contains(p.Id)) return true; return false; }

    void Olhar() {
        if (saindo) return; double ag = rel.Elapsed.TotalSeconds, s = ag - inicio; var p = Vivos.Processos(pasta);
        // Nada apareceu em 20 s: volta ao menu com um aviso. Se a loja ainda está abrindo, espera até 60 s; se o jogo carrega sem janela, até 3 min.
        if (!comJanela && s > 20 && (p.All(velhos.Contains) && (s > 60 || !LojaAbrindo()) || s > 180) && Vivos.Janelas(p).Count == 0) { Falhou = true; Motivo = "nao abriu"; Sair(); return; }
        if (p.Count > 0) {
            falta = -1; visto = true; var w = Vivos.Janelas(p);
            if (w.Count > 0) { if (!comJanela) { comJanela = true; janelaDesde = ag; } semJanela = -1; foreach (IntPtr h in w) jaTiveram.Add(Vivos.Dono(h)); }
            else if (comJanela) { // alguns jogos fecham a janela e deixam um processo preso; se ele acabou de nascer, é só o inicializador passando a vez
                if (semJanela < 0) semJanela = ag; if (ag - semJanela > (ag - janelaDesde > 60 ? 3 : 6) && !Recente(p.Where(x => !jaTiveram.Contains(x) && !velhos.Contains(x)))) { Motivo = "janela fechou"; Sair(); return; }
            }
        } else if (visto) {
            if (falta < 0) falta = ag; bool longo = comJanela && ag - janelaDesde > 30; if (longo) g.Frase = "Voltando ao menu…"; // antes disso pode ser inicializador passando a vez ao jogo
            if (ag - falta > (longo ? 1 : 5)) { Falhou = !comJanela; Motivo = "jogo fechou"; Sair(); return; }
        }
        t.Interval = g.Dentro ? 1000 : 250; // com o jogo na frente, pesa menos
    }
    // Volta ao menu na hora: o segundo processo tapa a tela e termina de fechar o jogo com calma.
    void Fechar(string motivo = "pedido") {
        if (saindo) return; Motivo = motivo; g.Cobrir("Fechando o jogo…"); t.Stop(); saindo = true;
        if (pasta != null && !Final.Passar(true)) Vivos.Fechar(pasta, 3.5); // o Sunshine só espera 5 s
        Application.ExitThread();
    }
    void Sair() { if (saindo) return; saindo = true; t.Stop(); g.Cobrir("Voltando ao menu…"); Final.Passar(false); Application.ExitThread(); }

    protected override void WndProc(ref Message m) { if (m.Msg == 0x312 || m.Msg == 0x10) { Fechar(); return; } base.WndProc(ref m); }

    // Tapa a tela, procura o jogo, abre pelo Explorer (para ele não morrer com este processo) e espera fechar.
    public static Sessao Rodar(Func<Jogo> achar, List<string> pastas, Func<Jogo, string> arte, Action<Jogo> abrir) {
        try { SetThreadDpiAwarenessContext(new IntPtr(-4)); } catch (EntryPointNotFoundException) { } // medidas certas com monitores de escalas diferentes
        using (var s = new Sessao(achar, pastas, arte, abrir)) { if (!s.saindo) Application.Run(s); return s; }
    }
}
