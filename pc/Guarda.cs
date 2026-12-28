using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

// Decisões puras, sem tocar no Windows, para poderem ser testadas.
static class Regra {
    // Teclas que levam para fora do jogo. Só valem para comandos que vêm da transmissão; o teclado do PC segue normal.
    public static bool Proibida(int vk, bool ctrl, bool alt, bool shift) {
        if (vk == 0x5B || vk == 0x5C || vk == 0x5D || vk == 0x5F || vk == 0x2C) return true; // Windows, menu, dormir, captura de tela
        if (vk >= 0xA6 && vk <= 0xAC || vk >= 0xB4 && vk <= 0xB7) return true;                // teclas de navegador, e-mail e "abrir programa"
        if (vk == 0x09 && (alt || shift)) return true;                                          // Alt+Tab e a tela da Steam
        if (vk == 0x1B && (alt || ctrl)) return true;                                           // Alt+Esc, Iniciar, Gerenciador de Tarefas
        return vk == 0x20 && alt;                                                               // menu da janela
    }
    public static bool Cobre(Rectangle janela, Rectangle tela) { return janela.Left <= tela.Left && janela.Top <= tela.Top && janela.Right >= tela.Right && janela.Bottom >= tela.Bottom - 1; }
}

// Tela do PRISMA! que tapa o Windows. Fica atrás do jogo enquanto ele está na frente e por cima de tudo quando não está.
class Cortina : Form {
    string nome; Image arte; readonly Image gema; readonly bool simples; string frase = ""; float passo; readonly System.Windows.Forms.Timer t = new System.Windows.Forms.Timer { Interval = 33 };
    public Cortina(Rectangle onde, string nome, bool simples) {
        this.nome = nome; this.simples = simples; Text = "PRISMA!"; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None; Bounds = onde; BackColor = Color.FromArgb(5, 6, 10); DoubleBuffered = true;
        if (!simples) {
            using (var f = typeof(Cortina).Assembly.GetManifestResourceStream("prisma.png")) if (f != null) gema = new Bitmap(f);
            t.Tick += delegate { passo = (passo + .012f) % 1; Invalidate(Barra()); };
        }
    }
    public void Vestir(string n, string arq) { nome = n; try { if (arq != null && File.Exists(arq)) using (var m = new MemoryStream(File.ReadAllBytes(arq))) using (var i = Image.FromStream(m)) arte = Fundo(i, ClientSize); } catch (ArgumentException) { } Invalidate(); }
    protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x80; return p; } } // fora do Alt+Tab
    protected override void OnVisibleChanged(EventArgs e) { base.OnVisibleChanged(e); if (!simples) t.Enabled = Visible; }
    protected override void OnFormClosing(FormClosingEventArgs e) { if (e.CloseReason == CloseReason.UserClosing) e.Cancel = true; base.OnFormClosing(e); } // Alt+F4 não abre a cortina
    static Bitmap Fundo(Image i, Size s) {
        var b = new Bitmap(s.Width, s.Height); double k = Math.Max((double)s.Width / i.Width, (double)s.Height / i.Height); int w = (int)(i.Width * k), h = (int)(i.Height * k);
        using (var g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(i, (s.Width - w) / 2, (s.Height - h) / 2, w, h); using (var p = new LinearGradientBrush(new Rectangle(0, 0, s.Width, s.Height), Color.FromArgb(150, 5, 6, 10), Color.FromArgb(238, 5, 6, 10), 90f)) g.FillRectangle(p, 0, 0, s.Width, s.Height); }
        return b;
    }
    float K { get { return ClientSize.Height / 1080f; } }
    Rectangle Barra() { int w = (int)(420 * K); return new Rectangle((ClientSize.Width - w) / 2, (int)(660 * K), w, Math.Max(3, (int)(6 * K))); }
    public string Frase { get { return frase; } set { if (frase == value) return; frase = value; Invalidate(); } }
    protected override void OnPaint(PaintEventArgs e) {
        if (simples) return; var g = e.Graphics; Rectangle r = Barra();
        if (arte != null) g.DrawImage(arte, e.ClipRectangle, e.ClipRectangle, GraphicsUnit.Pixel);
        using (var b = new SolidBrush(Color.FromArgb(60, 255, 255, 255))) g.FillRectangle(b, r);
        int l = r.Width / 3, x = r.Left + (int)((r.Width + l) * passo) - l; var claro = Rectangle.Intersect(r, new Rectangle(x, r.Top, l, r.Height)); if (claro.Width > 0) g.FillRectangle(Brushes.White, claro);
        if (r.Contains(e.ClipRectangle)) return;
        g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
        int a = (int)(110 * K); if (gema != null) g.DrawImage(gema, (ClientSize.Width - a * gema.Width / gema.Height) / 2, (int)(360 * K), a * gema.Width / gema.Height, a);
        using (var meio = new StringFormat { Alignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
        using (var f1 = new Font("Segoe UI Semibold", 52 * K, GraphicsUnit.Pixel)) using (var f2 = new Font("Segoe UI", 26 * K, GraphicsUnit.Pixel)) using (var f3 = new Font("Segoe UI", 18 * K, GraphicsUnit.Pixel))
        using (var cinza = new SolidBrush(Color.FromArgb(200, 208, 216))) using (var fraco = new SolidBrush(Color.FromArgb(130, 138, 146))) {
            g.DrawString(nome, f1, Brushes.White, new RectangleF(ClientSize.Width * .1f, 495 * K, ClientSize.Width * .8f, 80 * K), meio);
            g.DrawString(frase, f2, cinza, new RectangleF(0, 590 * K, ClientSize.Width, 46 * K), meio);
            g.DrawString("No teclado do PC, Esc encerra a transmissão", f3, fraco, new RectangleF(0, 1010 * K, ClientSize.Width, 34 * K), meio);
        }
    }
}

// Vigia quem está na frente e filtra o que chega pela transmissão. Na dúvida, tapa a tela e barra os comandos.
class Guarda : IDisposable {
    delegate IntPtr Gancho(int n, IntPtr w, IntPtr l);
    delegate bool Cada(IntPtr h, IntPtr l);
    delegate void Evento(IntPtr g, uint e, IntPtr h, int o, int c, uint t, uint ms);
    [StructLayout(LayoutKind.Sequential)] struct TECLA { public int Vk, Scan, Flags, Hora; public IntPtr Extra; }
    [StructLayout(LayoutKind.Sequential)] struct PONTO { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct MOUSE { public PONTO P; public int Dado, Flags, Hora; public IntPtr Extra; }
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int id, Gancho f, IntPtr m, uint t);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int n, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint a, uint b, IntPtr m, Evento f, uint p, uint t, uint fl);
    [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string n);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(PONTO p);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr depois, int x, int y, int w, int a, uint f);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h, int c);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr h, Cada c, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr OpenInputDesktop(uint f, bool i, uint a);
    [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool GetUserObjectInformation(IntPtr h, int i, StringBuilder s, int n, out int falta);

    readonly Func<int, bool> doJogo; readonly Func<IntPtr> janelaDoJogo; readonly Action<string> fim;
    readonly Cortina frente; readonly List<Cortina> lados = new List<Cortina>(); readonly System.Windows.Forms.Timer t = new System.Windows.Forms.Timer { Interval = 100 }; readonly Stopwatch rel = Stopwatch.StartNew();
    volatile bool barrar = true, livre, ganchos, parar; // livre: ninguém assistindo, quem está no PC usa o Windows em paz
    int pidFrente = -1; Thread fio; uint idFio; Gancho fT, fM; Evento fE; IntPtr ev; IntPtr comTopo; double foraDesde = -1, tentou, semFrente = -1; bool jaEntrou, jaLigou; string abrindo;
    public bool Pronta { get { return ganchos; } }
    public bool Dentro { get { return !barrar && !livre; } }
    public void Vestir(string nome, string arte, string frase) { frente.Vestir(nome, arte); abrindo = frase; frente.Frase = frase; }
    void encerrar(string m) { if (parar) return; parar = true; frente.BeginInvoke(new Action(delegate { fim(m); })); }

    public Guarda(string nome, string frase, Func<int, bool> doJogo, Func<IntPtr> janelaDoJogo, Action<string> encerrar) {
        this.doJogo = doJogo; this.janelaDoJogo = janelaDoJogo; fim = encerrar; abrindo = frase;
        frente = new Cortina(Screen.PrimaryScreen.Bounds, nome, false) { Frase = frase };
        foreach (Screen s in Screen.AllScreens) if (!s.Primary) lados.Add(new Cortina(s.Bounds, "", true));
        IntPtr z = frente.Handle; Tapar(frase);
        using (var pronto = new ManualResetEvent(false)) { fio = new Thread(delegate() { Ouvir(pronto); }) { IsBackground = true, Priority = ThreadPriority.Highest }; fio.Start(); pronto.WaitOne(3000); }
        fE = delegate { Olhar(); }; ev = SetWinEventHook(3, 3, IntPtr.Zero, fE, 0, 0, 0); t.Tick += delegate { Olhar(); }; t.Start(); Olhar();
    }
    public string Frase { set { abrindo = value; frente.Frase = value; } }
    public bool Ligou { get { return jaLigou; } }
    public volatile bool Pulou; // Enter vindo do aparelho

    // ---- comandos que chegam pela transmissão (marcados pelo Windows como injetados) ----
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] static extern bool PostThreadMessage(uint t, uint m, IntPtr w, IntPtr l);
    void Ouvir(ManualResetEvent pronto) {
        idFio = GetCurrentThreadId(); fT = Tecla; fM = Mouse; IntPtr m = GetModuleHandle(null), a = SetWindowsHookEx(13, fT, m, 0), b = SetWindowsHookEx(14, fM, m, 0); ganchos = a != IntPtr.Zero && b != IntPtr.Zero; pronto.Set();
        Application.Run(); ganchos = false; if (a != IntPtr.Zero) UnhookWindowsHookEx(a); if (b != IntPtr.Zero) UnhookWindowsHookEx(b);
    }
    static bool Baixa(int k) { return (GetAsyncKeyState(k) & 0x8000) != 0; }
    IntPtr Tecla(int n, IntPtr w, IntPtr l) {
        if (n < 0) return CallNextHookEx(IntPtr.Zero, n, w, l);
        var k = (TECLA)Marshal.PtrToStructure(l, typeof(TECLA)); bool desce = (k.Flags & 0x80) == 0;
        if ((k.Flags & 0x10) == 0) { if (desce && k.Vk == 0x1B && barrar && !livre) Pedir(delegate { encerrar("local"); }); return CallNextHookEx(IntPtr.Zero, n, w, l); }
        if (livre || !desce || k.Vk == 0x87 || k.Vk == 0xE8) return CallNextHookEx(IntPtr.Zero, n, w, l); // soltar sempre passa, para nada ficar preso; F24 é o pedido de fechar
        bool ctrl = Baixa(0x11) || k.Vk == 0xA2 || k.Vk == 0xA3 || k.Vk == 0x11, alt = Baixa(0x12) || k.Vk == 0xA4 || k.Vk == 0xA5 || k.Vk == 0x12, shift = Baixa(0x10) || k.Vk == 0xA0 || k.Vk == 0xA1 || k.Vk == 0x10;
        if (barrar && k.Vk == 0x0D) Pulou = true;
        if (ctrl && alt && shift) Pedir(TaparLados); // é assim que o Sunshine troca de monitor: tapa os outros antes
        return barrar || Regra.Proibida(k.Vk, ctrl, alt, shift) ? new IntPtr(1) : CallNextHookEx(IntPtr.Zero, n, w, l);
    }
    IntPtr Mouse(int n, IntPtr w, IntPtr l) {
        int m = w.ToInt32(); if (n < 0 || m == 0x200 || m == 0x202 || m == 0x205 || m == 0x208 || m == 0x20C) return CallNextHookEx(IntPtr.Zero, n, w, l);
        var p = (MOUSE)Marshal.PtrToStructure(l, typeof(MOUSE)); if (livre || (p.Flags & 1) == 0) return CallNextHookEx(IntPtr.Zero, n, w, l);
        if (barrar) return new IntPtr(1); int dono; // mover e soltar já passaram acima
         GetWindowThreadProcessId(WindowFromPoint(p.P), out dono);
        return dono == Thread.VolatileRead(ref pidFrente) || doJogo(dono) ? CallNextHookEx(IntPtr.Zero, n, w, l) : new IntPtr(1); // aviso por cima do jogo não recebe clique
    }
    void Pedir(Action a) { try { frente.BeginInvoke(a); } catch (InvalidOperationException) { } }

    // ---- quem está na frente ----
    static bool AreaNormal() { // falso na tela de permissão do Windows, no bloqueio e no Ctrl+Alt+Del
        IntPtr d = OpenInputDesktop(0, false, 1); if (d == IntPtr.Zero) return false;
        try { var s = new StringBuilder(64); int f; return GetUserObjectInformation(d, 2, s, 128, out f) && s.ToString() == "Default"; } finally { CloseDesktop(d); }
    }
    static bool EscolheArquivo(IntPtr h) { // janela de abrir/salvar também mostra as pastas do PC
        bool achou = false; EnumChildWindows(h, (x, l) => { var s = new StringBuilder(64); GetClassName(x, s, 64); if (s.ToString() == "SHELLDLL_DefView") achou = true; return !achou; }, IntPtr.Zero); return achou;
    }
#if TESTE
    public static readonly bool Ensaio = Environment.GetEnvironmentVariable("PRISMA_ENSAIO") == "1"; // nos testes, age como se houvesse alguém assistindo
#else
    public static readonly bool Ensaio = false;
#endif
    static bool Assistindo() { if (Ensaio) return true; try { return IPGlobalProperties.GetIPGlobalProperties().GetActiveUdpListeners().Any(u => u.Port == 47998 || u.Port == 47999); } catch (NetworkInformationException) { return true; } }
    public static bool Transmitindo() { return Assistindo(); }

    // Uma janela com poder de administrador não deixa a Guarda ver o que é digitado nela.
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint a, bool i, int pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("advapi32.dll")] static extern bool OpenProcessToken(IntPtr p, uint a, out IntPtr t);
    [DllImport("advapi32.dll")] static extern bool GetTokenInformation(IntPtr t, int c, out int v, int n, out int r);
    static bool Elevado(int pid) {
        IntPtr p = OpenProcess(0x1000, false, pid), k; if (p == IntPtr.Zero) return true;
        try { if (!OpenProcessToken(p, 8, out k)) return true; try { int v, n; return !GetTokenInformation(k, 20, out v, 4, out n) || v != 0; } finally { CloseHandle(k); } } finally { CloseHandle(p); }
    }
    static readonly bool euElevado = Elevado(Process.GetCurrentProcess().Id);

    double visto = -1; bool assiste;
    void Olhar() {
        if (parar) return; double ag = rel.Elapsed.TotalSeconds;
        if (visto < 0 || ag - visto > .2) { visto = ag; assiste = Assistindo(); if (assiste) jaLigou = true; }
        if (!assiste && (jaLigou || ag > 40)) { // a conexão caiu ou foi pausada: devolve o PC, e tapa de novo se o aparelho voltar
            if (livre) return; livre = true; Thread.VolatileWrite(ref pidFrente, -1); foraDesde = semFrente = -1; SoltarTopo(); frente.Hide(); foreach (Cortina c in lados) c.Hide(); return;
        }
        if (livre) { livre = false; Tapar(abrindo); }
        IntPtr h = GetForegroundWindow(); int pid = 0; if (h != IntPtr.Zero) GetWindowThreadProcessId(h, out pid);
        bool normal = AreaNormal();
        if (normal && ganchos && pid != 0 && doJogo(pid) && !EscolheArquivo(h)) { semFrente = foraDesde = -1; jaEntrou = true; Revelar(h, pid); return; }
        barrar = true; Thread.VolatileWrite(ref pidFrente, -1);
        if (!normal || !ganchos) { Tapar(abrindo); encerrar(normal ? "sem filtro de comandos" : "o Windows pediu permissao ou foi bloqueado"); return; }
        if (foraDesde < 0) foraDesde = ag; Tapar(jaEntrou ? "Só um instante…" : abrindo);
        if (!euElevado && GetForegroundWindow() != frente.Handle && pid != 0 && Elevado(pid)) { if (semFrente < 0) semFrente = ag; else if (ag - semFrente > 1) { encerrar("janela de administrador na frente"); return; } } else semFrente = -1;
        if (ag - foraDesde > .5 && ag - tentou > .8) { tentou = ag; IntPtr j = janelaDoJogo(); if (j != IntPtr.Zero) { if (IsIconic(j)) ShowWindowAsync(j, 9); Frente(j); if (jaEntrou && ag - foraDesde > 15) encerrar("o jogo saiu da frente"); } }
    }
    // O Windows costuma negar o pedido de ir para a frente; ligado à fila de quem está lá, ele aceita.
    [DllImport("user32.dll")] static extern bool AttachThreadInput(uint a, uint b, bool liga);
    [DllImport("user32.dll")] static extern bool BringWindowToTop(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsHungAppWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool LockSetForegroundWindow(uint c);
    [DllImport("user32.dll")] static extern void keybd_event(byte k, byte s, uint f, UIntPtr e);
    static bool Tentar(IntPtr h) { return SetForegroundWindow(h) && GetForegroundWindow() == h; }
    static void Frente(IntPtr h) {
        if (Tentar(h)) return; IntPtr q = GetForegroundWindow(); int p; uint eu = GetCurrentThreadId(); var ligadas = new List<uint>();
        try {
            foreach (IntPtr x in new[] { q, h }) { if (x == IntPtr.Zero || IsHungAppWindow(x)) continue; uint o = GetWindowThreadProcessId(x, out p); if (o != 0 && o != eu && !ligadas.Contains(o) && AttachThreadInput(eu, o, true)) ligadas.Add(o); }
            BringWindowToTop(h); if (Tentar(h)) return;
            keybd_event(0xE8, 0, 0, MEU); keybd_event(0xE8, 0, 2, MEU); // tecla sem função: conta como uso recente e solta a trava do Windows
            LockSetForegroundWindow(2); Tentar(h);
        } finally { foreach (uint o in ligadas) AttachThreadInput(eu, o, false); }
    }
    static readonly UIntPtr MEU = new UIntPtr(0x50524953);
    // Há janela de outro programa por cima do jogo na tela transmitida?
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint c);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int n);
    bool Coberto(IntPtr h, Rectangle tela) {
        int n = 0; for (IntPtr x = GetWindow(h, 3); x != IntPtr.Zero && n < 400; x = GetWindow(x, 3), n++) {
            RECT r; int v, pid; if (!IsWindowVisible(x) || (GetWindowLong(x, -20) & 0x20) != 0 || DwmGetWindowAttribute(x, 14, out v, 4) == 0 && v != 0 || !GetWindowRect(x, out r)) continue;
            var z = Rectangle.Intersect(Rectangle.FromLTRB(r.L, r.T, r.R, r.B), tela); if (z.Width < 2 || z.Height < 2) continue; GetWindowThreadProcessId(x, out pid); if (x == frente.Handle || !doJogo(pid)) return true;
        } return false;
    }
    const uint QUIETO = 0x13; // não move, não muda de tamanho, não ativa
    void Revelar(IntPtr h, int pid) {
        Rectangle tela = Screen.PrimaryScreen.Bounds; RECT r; if (!GetWindowRect(h, out r)) return; var j = Rectangle.FromLTRB(r.L, r.T, r.R, r.B); bool cheia = Regra.Cobre(j, tela);
        if (!frente.Visible) frente.Show();
        if (!cheia && !tela.Contains(new Point(j.Left + j.Width / 2, j.Top + j.Height / 2)) && j.Width > 0) SetWindowPos(h, IntPtr.Zero, tela.Left + Math.Max(0, (tela.Width - j.Width) / 2), tela.Top + Math.Max(0, (tela.Height - j.Height) / 2), 0, 0, 0x4015); // abriu em outro monitor
        // O jogo fica acima de tudo, com a cortina logo atrás: em janela, ela tapa o que sobra em volta, até a barra de tarefas. Só mexe quando precisa, para não piscar.
        if (comTopo != h || Coberto(h, tela)) { if (comTopo != h) SoltarTopo(); comTopo = h; SetWindowPos(h, new IntPtr(-1), 0, 0, 0, 0, QUIETO | 0x4000); SetWindowPos(frente.Handle, h, 0, 0, 0, 0, QUIETO); }
        Thread.VolatileWrite(ref pidFrente, pid); barrar = false;
    }
    void SoltarTopo() { if (comTopo != IntPtr.Zero && IsWindow(comTopo)) SetWindowPos(comTopo, new IntPtr(-2), 0, 0, 0, 0, QUIETO | 0x4000); comTopo = IntPtr.Zero; }
    void Tapar(string f) {
        barrar = true; SoltarTopo(); if (parar || frente.Frase != "Voltando ao menu…") frente.Frase = f; if (!frente.Visible) frente.Show(); if (GetForegroundWindow() == frente.Handle) return;
        SetWindowPos(frente.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x43); Frente(frente.Handle);
    }
    public void Cobrir(string f) { t.Stop(); parar = true; Thread.VolatileWrite(ref pidFrente, -1); if (!livre) Tapar(f); }
    void TaparLados() { if (livre || parar) return; foreach (Cortina c in lados) { if (!c.Visible) c.Show(); SetWindowPos(c.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x53); } }
    public void Dispose() { parar = true; t.Stop(); if (ev != IntPtr.Zero) UnhookWinEvent(ev); SoltarTopo(); if (idFio != 0) PostThreadMessage(idFio, 0x12, IntPtr.Zero, IntPtr.Zero); foreach (Cortina c in lados) c.Dispose(); frente.Dispose(); }
}

// Segundo processo, fora do controle do Sunshine: quando o primeiro sai ou cai, tapa a tela até a transmissão acabar de verdade.
static class Final {
    static string Nome(string q, int pid) { return "PRISMA_Final_" + q + "_" + pid; }
    static EventWaitHandle Aviso(string q, int pid) { return new EventWaitHandle(false, EventResetMode.ManualReset, Nome(q, pid)); }
    const string TROCA = "PRISMA_Final_Troca";
    static EventWaitHandle pronto, cobrir, fechar, coberto;
    // Chamado pelo principal: abre o segundo pelo Explorer, para ele não morrer junto.
    public static void Chamar(string aqui, string pastaDoJogo) {
        int eu = Process.GetCurrentProcess().Id; pronto = Aviso("Pronto", eu); cobrir = Aviso("Cobrir", eu); fechar = Aviso("Fechar", eu); coberto = Aviso("Coberto", eu);
        using (var tr = new EventWaitHandle(false, EventResetMode.ManualReset, TROCA)) { tr.Set(); Thread.Sleep(30); tr.Reset(); }
        string at = Path.Combine(aqui, "final.lnk"); dynamic k = ((dynamic)Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"))).CreateShortcut(at); k.TargetPath = typeof(Final).Assembly.Location; k.Arguments = "--final " + eu + " \"" + pastaDoJogo.TrimEnd('\\') + "\""; k.Save();
        Process.Start(new ProcessStartInfo("explorer.exe", "\"" + at + "\"") { UseShellExecute = false }).Dispose();
    }
    // Passa a vez. Falso quando o segundo processo não está lá para receber.
    public static bool Passar(bool fecharJogo) { if (pronto == null || !pronto.WaitOne(0)) return false; if (fecharJogo) fechar.Set(); cobrir.Set(); return coberto.WaitOne(1500); }

    public static void Esperar(int pid, string pasta) {
        if (Config.Ampla(pasta)) return; pasta = pasta.TrimEnd('\\') + "\\";
        Process p; try { p = Process.GetProcessById(pid); } catch (ArgumentException) { return; }
        try { if (!string.Equals(p.MainModule.FileName, typeof(Final).Assembly.Location, StringComparison.OrdinalIgnoreCase)) return; } catch (System.ComponentModel.Win32Exception) { return; }
        using (p) using (var pr = Aviso("Pronto", pid)) using (var co = Aviso("Cobrir", pid)) using (var fe = Aviso("Fechar", pid)) using (var ok = Aviso("Coberto", pid)) using (var troca = new EventWaitHandle(false, EventResetMode.ManualReset, TROCA)) {
            Application.EnableVisualStyles(); IntPtr h = p.Handle; pr.Set();
            using (var fim = new ManualResetEvent(false)) {
                fim.SafeWaitHandle = new Microsoft.Win32.SafeHandles.SafeWaitHandle(h, false); int q = WaitHandle.WaitAny(new WaitHandle[] { co, fim, troca }); fim.SafeWaitHandle = null; if (q == 2) return;
            }
            Thread fecha = null;
            if (fe.WaitOne(0)) { // a trava segura a abertura do próximo jogo até este terminar
                var tomou = new ManualResetEvent(false); fecha = new Thread(delegate() { using (var m = new Mutex(false, Sessao.FECHANDO)) { bool meu = false; try { meu = m.WaitOne(0); } catch (AbandonedMutexException) { meu = true; } tomou.Set(); try { Vivos.Fechar(pasta); } finally { if (meu) m.ReleaseMutex(); } } }); fecha.Start(); tomou.WaitOne(1000);
            }
            if (!Guarda.Transmitindo()) { ok.Set(); return; } // a thread de fechar segue até o fim
            using (var g = new Guarda("PRISMA!", fecha == null ? "Voltando ao menu…" : "Fechando o jogo…", x => false, () => IntPtr.Zero, x => { if (x == "local") Application.ExitThread(); })) {
                ok.Set(); var rel = Stopwatch.StartNew(); var t = new System.Windows.Forms.Timer { Interval = 100 };
                t.Tick += delegate { if (troca.WaitOne(0) || !Guarda.Transmitindo() || rel.Elapsed.TotalSeconds > 60) Application.ExitThread(); }; t.Start(); Application.Run(); t.Dispose();
            }
        }
    }
}
