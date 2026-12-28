using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

// Modo visitante: quem pega o aparelho só abre os jogos marcados, e por um tempo. Vale para o que chega pela transmissão;
// quem está sentado no PC usa o PRISMA! normalmente. O tempo usado é a soma de todos os jogos, até alguém recomeçar.
static class Visitante {
    public class Regras { public bool Ligado; public List<string> Jogos = new List<string>(); public int Minutos; }

    public static Regras De(Dictionary<string, object> cfg) {
        var r = new Regras(); object o, v; if (!cfg.TryGetValue("visitante", out o)) return r; var d = o as Dictionary<string, object>; if (d == null) return r;
        r.Ligado = d.TryGetValue("ligado", out v) && v is bool && (bool)v; r.Jogos = Config.Lista(d, "jogos"); if (d.TryGetValue("minutos", out v) && v is int) r.Minutos = Math.Max(0, (int)v); return r;
    }
    public static void Por(Dictionary<string, object> cfg, Regras r) { cfg["visitante"] = new Dictionary<string, object> { { "ligado", r.Ligado }, { "jogos", r.Jogos.ToArray() }, { "minutos", r.Minutos } }; }

    // Por que o jogo não pode abrir; nulo quando pode.
    public static string Veto(Regras r, string id, double usado) {
        if (!r.Ligado) return null; if (!r.Jogos.Contains(id)) return "Este jogo não está liberado para visitantes"; return Acabou(r, usado) ? "O tempo de visitante acabou" : null;
    }
    public static bool Acabou(Regras r, double usado) { return r.Ligado && r.Minutos > 0 && usado >= r.Minutos * 60; }
    // O que avisar quando o tempo usado passa de "antes" para "depois".
    public static string Aviso(Regras r, double antes, double depois) {
        if (!r.Ligado || r.Minutos <= 0) return null; double a = r.Minutos * 60 - antes, d = r.Minutos * 60 - depois; if (d <= 0) return null;
        if (a > 10 && d <= 10) return "O jogo fecha em 10 segundos"; if (a > 60 && d <= 60) return "Falta 1 minuto. Salve agora."; return a > 300 && d <= 300 ? "Faltam 5 minutos. Salve o jogo." : null;
    }

    static string Arq { get { return Path.Combine(Rede.Pasta, "visitante.txt"); } }
    public static double Usado() { try { return Math.Max(0, double.Parse(File.ReadAllText(Arq), CultureInfo.InvariantCulture)); } catch { return 0; } }
    public static void Gravar(double segundos) { try { Directory.CreateDirectory(Rede.Pasta); File.WriteAllText(Arq, segundos.ToString("0", CultureInfo.InvariantCulture)); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
}

// Aviso por cima do jogo: não rouba o foco e o clique atravessa, então quem joga não perde o controle.
class Faixa : Form {
    readonly System.Windows.Forms.Timer t = new System.Windows.Forms.Timer { Interval = 8000 };
    Faixa(string texto) {
        Rectangle tela = Screen.PrimaryScreen.Bounds; float k = tela.Height / 1080f;
        Text = "PRISMA! aviso"; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None; BackColor = Color.FromArgb(20, 25, 34); Opacity = .94;
        Bounds = new Rectangle(tela.Left + (tela.Width - (int)(720 * k)) / 2, tela.Top + (int)(40 * k), (int)(720 * k), (int)(76 * k));
        Controls.Add(new Label { Text = texto, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 28 * k, GraphicsUnit.Pixel) });
        t.Tick += delegate { Close(); };
    }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x8 | 0x20 | 0x80 | 0x80000 | 0x08000000; return p; } }
    protected override void Dispose(bool d) { if (d) t.Dispose(); base.Dispose(d); }
    public static void Mostrar(string texto) { var f = new Faixa(texto); f.FormClosed += delegate { f.Dispose(); }; f.Show(); f.t.Start(); }
}
