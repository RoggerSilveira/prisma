using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

// Peça low-poly cromada: cada face pega a cor do reflexo pela direção para onde aponta.
class Peca {
    public Point3D[] Base; public MeshGeometry3D Malha = new MeshGeometry3D(); public Point3D Pos; public Vector3D Eixo; public double Vel, Fase, Flutua, Esc = 1; public bool Liquida;
    public void Quadro(double t) {
        var mt = Matrix3D.Identity; mt.Scale(new Vector3D(Esc, Esc, Esc)); mt.Rotate(new Quaternion(Eixo, (t * Vel + Fase * 57) % 360));
        int n = Base.Length; var p = new Point3D[n];
        for (int i = 0; i < n; i++) {
            Point3D b = Base[i];
            if (Liquida) { double r = 1 + .16 * Math.Sin(2.6 * b.X + t * .7) + .13 * Math.Sin(3.1 * b.Y - t * .55 + 1) + .1 * Math.Sin(3.7 * b.Z + t * .9 + b.X * 2); b = new Point3D(b.X * r, b.Y * r, b.Z * r); }
            p[i] = mt.Transform(b);
        }
        var uv = new PointCollection(n); double dy = Math.Sin(t * .5 + Fase) * Flutua;
        for (int i = 0; i < n; i += 3) {
            Vector3D v = Vector3D.CrossProduct(p[i + 1] - p[i], p[i + 2] - p[i]); v.Normalize();
            for (int k = 0; k < 3; k++) { Point3D q = p[i + k]; uv.Add(new Point(Lim(.5 + v.X * .42 + q.X * .035), Lim(.5 - v.Y * .42 - q.Y * .035))); }
        }
        for (int i = 0; i < n; i++) { p[i].X += Pos.X; p[i].Y += Pos.Y + dy; p[i].Z += Pos.Z; }
        Malha.Positions = new Point3DCollection(p); Malha.TextureCoordinates = uv;
    }
    static double Lim(double v) { return Math.Max(.01, Math.Min(.99, v)); }
}

class Placa { public ImageBrush Frente, Reflexo; public MatrixTransform3D T = new MatrixTransform3D(), R = new MatrixTransform3D(); public Model3DGroup G = new Model3DGroup(); }

class Cena {
    public readonly Viewport3D V = new Viewport3D { IsHitTestVisible = false, ClipToBounds = true };
    readonly Model3DGroup fundo = new Model3DGroup(), frente = new Model3DGroup();
    readonly PerspectiveCamera cam = new PerspectiveCamera(new Point3D(0, .1, 7.3), new Vector3D(0, 0, -1), new Vector3D(0, 1, 0), 62);
    readonly List<Peca> pecas = new List<Peca>(); readonly List<Placa> placas = new List<Placa>(); BitmapSource reflexo = Reflexo(null); readonly List<ImageBrush> cromos = new List<ImageBrush>(), bordas = new List<ImageBrush>(); readonly Random rnd = new Random(21);
    double tempo, pos, entrada; public int Alvo; public double Recuo, Empurrao;
    const double Chao = -.86;

    public Cena(bool porCima) {
        if (porCima) {
            Add(Solido(2), .42, new Point3D(1.9, -3.75, -2), 2.5, 4, true);
            double[,] q = { { -1.2, -1.15, -1.5, .3 }, { 4.6, -.9, -1.5, .42 }, { 5.6, .9, -2.5, .34 } }; for (int i = 0; i < 3; i++) Add(Cubo(), .3, new Point3D(q[i, 0], q[i, 1], q[i, 2]), q[i, 3], 9, false);
            double[,] k = { { .35, -1.0, -.4, .2 }, { 3.55, -.75, 0, .27 }, { 4.35, .55, -.6, .2 }, { 2.35, -1.15, .1, .15 }, { 4.1, 1.75, -1, .16 } }; for (int i = 0; i < 5; i++) Add(Cristal(5 + i % 2), .9, new Point3D(k[i, 0], k[i, 1], k[i, 2]), k[i, 3], 16, false);
            double[,] b = { { 1.3, -.82, .2, .1 }, { 2.95, -.5, .1, .07 }, { 3.95, -.12, .2, .12 }, { -.5, -1.02, .1, .07 }, { 3.7, 1.2, -.2, .06 } }; for (int i = 0; i < 5; i++) Add(Solido(1), 1, new Point3D(b[i, 0], b[i, 1], b[i, 2]), b[i, 3], 14, true);
        } else Completa();
        V.Children.Add(new ModelVisual3D { Content = fundo }); V.Children.Add(new ModelVisual3D { Content = frente }); V.Camera = cam;
    }
    void Completa() {
        // do fundo para a frente, porque as peças distantes são translúcidas
        Add(Solido(2), .5, new Point3D(0, .5, -6.2), 3.0, 4, true);
        double[,] cubos = { { -6.2, 1.9, -6 }, { 5.6, 2.8, -6 }, { -3.7, 3.1, -5.4 }, { 7.0, -.4, -5.6 }, { -7.2, -1.0, -5 }, { 3.2, 3.2, -4.8 }, { -5, .5, -4.2 }, { 5.0, .9, -4 } };
        for (int i = 0; i < 8; i++) Add(Cubo(), .16 + i * .018, new Point3D(cubos[i, 0], cubos[i, 1], cubos[i, 2]), .5 + rnd.NextDouble() * .5, 9, false);
        double[,] cr = { { -4.4, 2.2, -3 }, { 4.3, 2.35, -3 }, { -5.3, -.7, -2.6 }, { 5.4, -.6, -2.6 }, { -2.3, 2.3, -2.4 }, { 2.4, 2.35, -2.2 } };
        for (int i = 0; i < 6; i++) Add(Cristal(5 + i % 2), .75, new Point3D(cr[i, 0], cr[i, 1], cr[i, 2]), .34 + (i % 3) * .12, 16, false);
        double[,] go = { { -3.0, 1.45, -.6, .2 }, { 3.15, 1.5, -.6, .26 }, { -1.75, 1.72, -.3, .1 }, { 1.7, 1.78, -.3, .13 }, { 3.7, 1.02, -.3, .09 }, { -3.75, .95, -.4, .12 } };
        for (int i = 0; i < 6; i++) Add(Solido(1), 1, new Point3D(go[i, 0], go[i, 1], go[i, 2]), go[i, 3], 14, true);
    }

    ImageBrush Cromo(double op) { return new ImageBrush(reflexo) { ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(0, 0, 1, 1), Opacity = op }; }
    static Material Emite(Brush b, bool opaco) { var m = new MaterialGroup(); if (opaco) m.Children.Add(new DiffuseMaterial(Brushes.Black)); m.Children.Add(new EmissiveMaterial(b)); return m; }
    void Add(Point3D[] b, double op, Point3D p, double esc, double vel, bool liq) {
        var q = new Peca { Base = b, Pos = p, Esc = esc, Vel = vel * (rnd.Next(2) == 0 ? 1 : -1), Fase = rnd.NextDouble() * 6, Flutua = liq && esc > 1 ? .05 : .1, Liquida = liq, Eixo = new Vector3D(rnd.NextDouble() - .5, 1, rnd.NextDouble() - .5) };
        ImageBrush cr = Cromo(op); cromos.Add(cr); pecas.Add(q); fundo.Children.Add(new GeometryModel3D(q.Malha, Emite(cr, op > .7)));
    }

    // Pinta os cristais com uma cor; sem cor, volta ao azul original.
    public void Tingir(Color? cor) { reflexo = Reflexo(cor); foreach (ImageBrush b in cromos) b.ImageSource = reflexo; foreach (ImageBrush b in bordas) b.ImageSource = reflexo; }
    static int Tinta(int rgb, Color t) {
        double l = (.3 * (rgb >> 16 & 255) + .59 * (rgb >> 8 & 255) + .11 * (rgb & 255)) / 255; int o = 0;
        foreach (byte v in new[] { t.R, t.G, t.B }) o = o << 8 | (int)(l < .55 ? v * l / .55 : v + (255 - v) * (l - .55) / .45); return o;
    }
    static BitmapSource Reflexo(Color? tom) {
        int n = 128; var px = new byte[n * n * 4];
        double[] pos = { 0, .2, .4, .49, .58, .74, .86, 1 }; int[] cor = { 0xFFFFFF, 0xC4E6FF, 0x4A80D6, 0x081030, 0x0E1C5C, 0x5FA8FF, 0xEAF7FF, 0x9C8CFF }; if (tom.HasValue) for (int i = 0; i < cor.Length; i++) cor[i] = Tinta(cor[i], tom.Value);
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) {
            double u = (double)x / n, v = Math.Max(0, Math.Min(.999, (double)y / n + .07 * Math.Sin(u * 9))); int k = 0; while (v >= pos[k + 1]) k++;
            double f = (v - pos[k]) / (pos[k + 1] - pos[k]); int o = (y * n + x) * 4;
            for (int c = 0; c < 3; c++) { double a = (cor[k] >> (8 * c)) & 255, b = (cor[k + 1] >> (8 * c)) & 255, r = a + (b - a) * f; if (c == 2) r *= .8 + .3 * u; px[o + c] = (byte)Math.Min(255, r); }
            px[o + 3] = 255;
        }
        var s = BitmapSource.Create(n, n, 96, 96, PixelFormats.Bgra32, null, px, n * 4); s.Freeze(); return s;
    }

    static Point3D[] Solido(int div) {
        double f = (1 + Math.Sqrt(5)) / 2; var v = new[] { P(-1, f, 0), P(1, f, 0), P(-1, -f, 0), P(1, -f, 0), P(0, -1, f), P(0, 1, f), P(0, -1, -f), P(0, 1, -f), P(f, 0, -1), P(f, 0, 1), P(-f, 0, -1), P(-f, 0, 1) };
        int[] t = { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
        var l = new List<Point3D>(); foreach (int i in t) l.Add(U(v[i]));
        for (; div > 0; div--) { var n = new List<Point3D>(); for (int i = 0; i < l.Count; i += 3) { Point3D a = l[i], b = l[i + 1], c = l[i + 2], ab = Meio(a, b), bc = Meio(b, c), ca = Meio(c, a); n.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca }); } l = n; }
        return l.ToArray();
    }
    static Point3D P(double x, double y, double z) { return new Point3D(x, y, z); }
    static Point3D U(Point3D p) { double r = Math.Sqrt(p.X * p.X + p.Y * p.Y + p.Z * p.Z); return P(p.X / r, p.Y / r, p.Z / r); }
    static Point3D Meio(Point3D a, Point3D b) { return U(P(a.X + b.X, a.Y + b.Y, a.Z + b.Z)); }
    static Point3D[] Cristal(int n) {
        var l = new List<Point3D>(); Func<int, double, double, Point3D> f = (i, r, y) => P(r * Math.Cos(2 * Math.PI * i / n), y, -r * Math.Sin(2 * Math.PI * i / n));
        for (int i = 0; i < n; i++) { Point3D a = f(i, .62, .7), b = f(i + 1, .62, .7), c = f(i, .5, -.8), d = f(i + 1, .5, -.8); l.AddRange(new[] { P(0, 1.5, 0), a, b, a, c, d, a, d, b, P(0, -1.6, 0), d, c }); }
        return l.ToArray();
    }
    static Point3D[] Cubo() { return Caixa(1, 1, 1, .8); }
    // caixa com a face da frente menor, formando um chanfro
    static Point3D[] Caixa(double w, double h, double d, double bisel) {
        var l = new List<Point3D>(); double a = w / 2, b = h / 2, c = d / 2, e = a - (1 - bisel) * Math.Min(a, b), f = b - (1 - bisel) * Math.Min(a, b);
        Action<Point3D, Point3D, Point3D, Point3D> q = (p1, p2, p3, p4) => l.AddRange(new[] { p1, p2, p3, p1, p3, p4 });
        foreach (int s in new[] { 1, -1 }) { double z = c * s; q(P(-e * s, -f, z), P(e * s, -f, z), P(e * s, f, z), P(-e * s, f, z)); double m = z * .5; q(P(-a * s, -b, m), P(a * s, -b, m), P(e * s, -f, z), P(-e * s, -f, z)); q(P(e * s, f, z), P(a * s, b, m), P(-a * s, b, m), P(-e * s, f, z)); q(P(a * s, -b, m), P(a * s, b, m), P(e * s, f, z), P(e * s, -f, z)); q(P(-e * s, -f, z), P(-e * s, f, z), P(-a * s, b, m), P(-a * s, -b, m)); }
        double k = c * .5; q(P(a, -b, k), P(a, -b, -k), P(a, b, -k), P(a, b, k)); q(P(-a, -b, -k), P(-a, -b, k), P(-a, b, k), P(-a, b, -k)); q(P(-a, b, k), P(a, b, k), P(a, b, -k), P(-a, b, -k)); q(P(-a, -b, -k), P(a, -b, -k), P(a, -b, k), P(-a, -b, k));
        return l.ToArray();
    }

    public void Itens(IEnumerable<ImageSource> imgs, int sel) {
        placas.Clear(); bordas.Clear(); Alvo = sel; pos = sel; entrada = 0;
        var moldura = new Peca { Base = Caixa(1.5, 2.2, .16, .93), Eixo = new Vector3D(0, 1, 0) }; moldura.Quadro(0);
        var face = new MeshGeometry3D(); foreach (var p in new[] { P(-.7, 1.05, .085), P(-.7, -1.05, .085), P(.7, -1.05, .085), P(.7, 1.05, .085) }) face.Positions.Add(p);
        foreach (var p in new[] { new Point(0, 0), new Point(0, 1), new Point(1, 1), new Point(1, 0) }) face.TextureCoordinates.Add(p); foreach (int i in new[] { 0, 1, 2, 0, 2, 3 }) face.TriangleIndices.Add(i);
        foreach (var im in imgs) {
            var p = new Placa { Frente = new ImageBrush(im) { Stretch = Stretch.Fill }, Reflexo = new ImageBrush(im) { Stretch = Stretch.Fill } };
            RenderOptions.SetBitmapScalingMode(p.Frente, BitmapScalingMode.HighQuality);
            var r = new GeometryModel3D(face, Emite(p.Reflexo, false)) { BackMaterial = Emite(p.Reflexo, false), Transform = p.R }; var bo = Cromo(1); bordas.Add(bo); var c = new GeometryModel3D(moldura.Malha, Emite(bo, true)) { Transform = p.T }; var f = new GeometryModel3D(face, Emite(p.Frente, true)) { Transform = p.T };
            p.G.Children.Add(r); p.G.Children.Add(c); p.G.Children.Add(f); placas.Add(p);
        }
    }

    public void Quadro(double dt) {
        tempo += dt; Empurrao *= Math.Exp(-dt * 5); pos += (Alvo - pos) * Math.Min(1, dt * 9); entrada += (1 - entrada) * Math.Min(1, dt * 5);
        foreach (var p in pecas) p.Quadro(tempo);
        cam.Position = new Point3D(Math.Sin(tempo * .22) * .12 + Empurrao, .1 + Math.Sin(tempo * .3) * .04, 7.3 + Recuo);
        var ordem = new List<KeyValuePair<double, Placa>>();
        for (int i = 0; i < placas.Count; i++) {
            double o = i - pos, a = Math.Abs(o), l = Math.Min(1, a); if (a > 6) continue; int s = Math.Sign(o);
            double x = s * (l * 1.6 + Math.Max(0, a - 1) * .74), z = .7 - l * 1.25 - Math.Max(0, a - 1) * .22, ang = -s * l * 48 + (1 - l) * Math.Sin(tempo * .8) * 5;
            var m = Matrix3D.Identity; m.Rotate(new Quaternion(new Vector3D(0, 1, 0), ang)); m.Translate(new Vector3D(x, Chao + 1.13 + (1 - l) * (.03 + Math.Sin(tempo * 1.1) * .02) - (1 - entrada) * .5, z)); placas[i].T.Matrix = m;
            m.Append(new Matrix3D(1, 0, 0, 0, 0, -1, 0, 0, 0, 0, 1, 0, 0, 2 * Chao, 0, 1)); placas[i].R.Matrix = m;
            double br = (1 - l * .5 - Math.Min(.4, Math.Max(0, a - 1) * .1)) * entrada; placas[i].Frente.Opacity = br; placas[i].Reflexo.Opacity = br * .22;
            ordem.Add(new KeyValuePair<double, Placa>(-a, placas[i]));
        }
        ordem.Sort((p, q) => p.Key.CompareTo(q.Key)); bool igual = ordem.Count == frente.Children.Count; for (int i = 0; igual && i < ordem.Count; i++) igual = frente.Children[i] == ordem[i].Value.G;
        if (!igual) { frente.Children.Clear(); foreach (var p in ordem) frente.Children.Add(p.Value.G); }
    }
}
