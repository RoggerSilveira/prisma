using System; using System.Drawing; using System.IO; using System.Windows.Forms;
static class T {
  static int ruim, n; static void V(string q, bool a, bool b) { n++; if (a != b) { ruim++; Console.WriteLine("ERRADO " + q); } }
  [STAThread] static void Main(string[] a) {
    Func<int,bool,bool,bool,bool> p = Regra.Proibida;
    foreach (int k in new[]{0x5B,0x5C,0x5D,0x5F,0x2C,0xA6,0xAC,0xB4,0xB7}) V("tecla "+k, p(k,false,false,false), true);
    V("alt tab", p(9,false,true,false), true); V("alt shift tab", p(9,false,true,true), true); V("shift tab", p(9,false,false,true), true); V("tab", p(9,false,false,false), false); V("ctrl tab", p(9,true,false,false), false);
    V("ctrl esc", p(0x1B,true,false,false), true); V("ctrl shift esc", p(0x1B,true,false,true), true); V("alt esc", p(0x1B,false,true,false), true); V("esc", p(0x1B,false,false,false), false); V("alt espaco", p(0x20,false,true,false), true); V("espaco", p(0x20,false,false,false), false);
    foreach (int k in new[]{0x57,0x41,0x0D,0x70,0x25,0x10,0x11,0x12,0xAD,0xAF}) V("jogo "+k, p(k,false,false,false), false);
    var t = new Rectangle(0,0,1920,1080); V("cheia", Regra.Cobre(t,t), true); V("maior", Regra.Cobre(new Rectangle(-8,-8,1936,1096),t), true); V("janela", Regra.Cobre(new Rectangle(100,100,800,600),t), false); V("outro monitor", Regra.Cobre(new Rectangle(1920,336,1280,800),t), false);
    Console.WriteLine(n + " regras, " + ruim + " erradas");
    if (a.Length > 1) foreach (string f in new[]{"Abrindo o jogo…","Fechando o jogo…"}) using (var c = new Cortina(new Rectangle(-9000,0,1920,1080), "PRISMA!", false)) { if (f[0]=='A') c.Vestir("Hollow Knight: Silksong", a[1]); c.Frase = f; IntPtr h = c.Handle; using (var b = new Bitmap(1920,1080)) { using (var g = Graphics.FromImage(b)) { var m = typeof(Control).GetMethod("OnPaint", System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic); g.Clear(c.BackColor); m.Invoke(c, new object[]{ new PaintEventArgs(g, new Rectangle(0,0,1920,1080)) }); } b.Save(Path.Combine(a[0], "cortina-" + f[0] + ".png")); } }
  }
}
