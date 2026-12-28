using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Media;

// Música de fundo do menu: dois tocadores que se revezam, para a volta ao começo não ter corte.
class Ambiente {
    readonly MediaPlayer[] t = { new MediaPlayer(), new MediaPlayer() }; readonly double volume; readonly Stopwatch rel = Stopwatch.StartNew();
    double antes, nivel; int vez; bool aberto, tocando; public string Erro;
    const double Troca = 4;
    public Ambiente(double v) { volume = Math.Max(0, Math.Min(1, v)); foreach (MediaPlayer p in t) { p.Volume = 0; p.MediaFailed += (o, e) => { Erro = e.ErrorException.Message; aberto = false; }; } }
    public void Abrir(string arq) { foreach (MediaPlayer p in t) p.Open(new Uri(arq)); aberto = true; }
    public double Posicao { get { return t[vez].Position.TotalSeconds; } }

    public void Quadro(bool ligado) {
        double ag = rel.Elapsed.TotalSeconds, dt = ag - antes; if (!aberto || dt < .04) return; antes = ag; dt = Math.Min(dt, .2);
        nivel = ligado ? Math.Min(1, nivel + dt / 2.5) : Math.Max(0, nivel - dt / .5);
        if (nivel <= 0) { if (tocando) { foreach (MediaPlayer p in t) p.Pause(); tocando = false; } return; }
        if (!tocando) { t[vez].Play(); tocando = true; }
        MediaPlayer a = t[vez], b = t[1 - vez]; if (!a.NaturalDuration.HasTimeSpan) return; double dur = a.NaturalDuration.TimeSpan.TotalSeconds;
        if (dur > Troca * 3 && a.Position.TotalSeconds >= dur - Troca || a.Position.TotalSeconds >= dur) { b.Position = TimeSpan.Zero; b.Play(); vez = 1 - vez; }
        foreach (MediaPlayer p in t) { double x = p.Position.TotalSeconds; p.Volume = volume * nivel * Math.Min(1, x / Troca) * Math.Max(0, Math.Min(1, (dur - x) / Troca)); }
    }

    // Quatro acordes lentos com notas de cristal por cima. Tudo gerado aqui, nada copiado.
    public static void Compor(string destino) {
        const int hz = 32000, seg = 52; int n = hz * seg; var e = new float[n]; var d = new float[n]; var r = new Random(7); double pi2 = 2 * Math.PI;
        double[][] ac = { new[] { 110, 164.81, 246.94, 277.18, 415.3 }, new[] { 92.5, 138.59, 220, 329.63, 415.3 }, new[] { 73.42, 146.83, 220, 277.18, 329.63 }, new[] { 82.41, 123.47, 185, 220, 277.18 } };
        for (int c = 0; c < 4; c++) for (int k = 0; k < 5; k++) {
            double f = ac[c][k], pan = .5 + (k - 2) * .16, g = k == 0 ? .9 : .5, fase = r.NextDouble() * 6; int ini = c * 13 * hz, m = 17 * hz;
            for (int i = 0; i < m; i++) {
                double t = (double)i / hz, env = Math.Min(1, t / 4) * Math.Min(1, (17 - t) / 4); env = env * env * (3 - 2 * env); double onda = 1 + .18 * Math.Sin(t * .9 + fase);
                double v = (Math.Sin(pi2 * f * t) + .7 * Math.Sin(pi2 * f * 1.003 * t + fase) + .22 * Math.Sin(pi2 * f * 2 * t)) * env * g * onda; int q = (ini + i) % n; e[q] += (float)(v * (1 - pan)); d[q] += (float)(v * pan);
            }
        }
        var se = new float[n]; var sd = new float[n];
        for (double s = 1.5; s < seg; s += 1.1 + r.NextDouble() * 1.9) {
            double[] a = ac[(int)(s / 13) % 4]; double f = a[1 + r.Next(4)] * (r.Next(3) == 0 ? 4 : 2), pan = .15 + r.NextDouble() * .7, g = .25 + r.NextDouble() * .3; int ini = (int)(s * hz);
            for (int i = 0; i < hz * 3; i++) { double t = (double)i / hz, v = (Math.Sin(pi2 * f * t) + .25 * Math.Sin(pi2 * f * 2.76 * t) * Math.Exp(-t * 5)) * Math.Exp(-t * 1.9) * Math.Min(1, t * 120) * Math.Min(1, (3 - t) * 4) * g; int q = (ini + i) % n; se[q] += (float)(v * (1 - pan)); sd[q] += (float)(v * pan); }
        }
        int eco = (int)(hz * .46); for (int volta = 0; volta < 2; volta++) for (int i = 0; i < n; i++) { int p = (i - eco + n) % n; if (volta == 0 && i < eco) continue; if (volta == 1 && i >= eco) break; float x = se[p]; se[i] += sd[p] * .42f; sd[i] += x * .42f; }
        double pico = 0; for (int i = 0; i < n; i++) { e[i] += se[i]; d[i] += sd[i]; pico = Math.Max(pico, Math.Max(Math.Abs(e[i]), Math.Abs(d[i]))); }
        Directory.CreateDirectory(Path.GetDirectoryName(destino)); string tmp = destino + ".tmp";
        using (var w = new BinaryWriter(File.Create(tmp))) {
            w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n * 4); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(hz); w.Write(hz * 4); w.Write((short)4); w.Write((short)16); w.Write(Encoding.ASCII.GetBytes("data")); w.Write(n * 4);
            for (int i = 0; i < n; i++) { w.Write((short)(e[i] / pico * 20000)); w.Write((short)(d[i] / pico * 20000)); }
        }
        if (File.Exists(destino)) File.Delete(destino); File.Move(tmp, destino);
    }
    // Uma música da pessoa (sons\musica.mp3 ou .wav) tem preferência sobre a gerada.
    public static string Arquivo(string pasta) {
        string dela = new[] { "musica.mp3", "musica.wav" }.Select(x => Path.Combine(pasta, x)).FirstOrDefault(File.Exists); if (dela != null) return dela;
        string a = Path.Combine(pasta, "ambiente.wav"); if (!File.Exists(a)) Compor(a); return a;
    }
    // Quando o Spotify toca, o título da janela dele vira "artista - música".
    public static bool SpotifyTocando() { try { return Process.GetProcessesByName("Spotify").Any(p => { using (p) return p.MainWindowTitle.Contains(" - "); }); } catch { return false; } }
}
