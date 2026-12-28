using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Path = System.IO.Path;

// Ajustes do PRISMA! no PC: jogos e aparelhos. Nada muda no disco até apertar Salvar.
class Ajustes : Window {
    class Avulso { public string Nome, Alvo, Args; }
    class Dono : System.Windows.Forms.IWin32Window { public IntPtr Handle { get; set; } }
    static readonly string Dir = AppDomain.CurrentDomain.BaseDirectory, Capas = Path.Combine(Dir, "capas");
    static readonly string[] Cores = { "#2F8FFF", "#22C58B", "#F79E2F", "#8B5CF6" };

    readonly Dictionary<string, object> cfg; readonly bool primeira;
    public readonly List<string> Pastas; public readonly HashSet<string> Ocultos;
    readonly List<Avulso> novos = new List<Avulso>(); readonly HashSet<string> apagar = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    public List<Jogo> Achados; readonly Dictionary<string, ImageSource> fotos = new Dictionary<string, ImageSource>();
    int pagina, versao; bool mudou, fechar;
    Visitante.Regras visita; bool visitaEstava, zerarTempo;

    readonly Grid raiz = new Grid(), camada = new Grid { Visibility = Visibility.Collapsed }; readonly StackPanel corpo = new StackPanel(); readonly ScrollViewer rolo; readonly TextBlock titulo, sub, estado; readonly Button[] menu = new Button[4]; readonly Button salvar, sair; readonly Border luz = new Border();
    bool animar; bool entrando = true; readonly TranslateTransform passa = new TranslateTransform(), marcaY = new TranslateTransform(); readonly GradientStop tom = new GradientStop(Colors.Black, 1), mA = new GradientStop(Colors.Black, 0), mB = new GradientStop(Colors.Black, 1); readonly SolidColorBrush[] faces = { new SolidColorBrush(), new SolidColorBrush(), new SolidColorBrush(), new SolidColorBrush() }; readonly DropShadowEffect brilho = new DropShadowEffect { ShadowDepth = 0, BlurRadius = 26, Opacity = 0 }; Aparelhos.Tudo aparelhos;
    static readonly Style Claro = Janela.Estilo("#FF24303D", "#FF2E3D4D"), Vazio = Janela.Estilo("#00000000", "#00000000"), Forte = Janela.Estilo("#FFFFFFFF", "#FFFFFFFF");

    static Color C(string h) { return (Color)ColorConverter.ConvertFromString(h); }
    static Brush P(string h) { var b = new SolidColorBrush(C(h)); b.Freeze(); return b; }
    static TextBlock T(string s, double tam, string c, bool forte = false) { return new TextBlock { Text = s, FontSize = tam, Foreground = P(c), FontWeight = forte ? FontWeights.SemiBold : FontWeights.Normal, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center }; }
    static TextBlock G(string s, double tam, string c) { return new TextBlock { Text = s, FontSize = tam, Foreground = P(c), FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), VerticalAlignment = VerticalAlignment.Center }; }
    static Button B(Style s, string icone, string nome, Action f, string cor = "#E6EAEE") {
        var l = new StackPanel { Orientation = Orientation.Horizontal }; if (icone != null) { var g = G(icone, 16, cor); g.Margin = new Thickness(0, 0, nome == "" ? 0 : 10, 0); l.Children.Add(g); } if (nome != "") l.Children.Add(T(nome, 16, cor, true));
        var b = new Button { Style = s, Content = l, Padding = new Thickness(16, 0, 18, 0), Height = 42, Margin = new Thickness(0, 0, 10, 10) }; AutomationProperties.SetName(b, nome); b.Click += delegate { f(); }; return b;
    }

    public Ajustes(bool primeira) {
        this.primeira = primeira; cfg = Config.Ler(); Pastas = Config.Lista(cfg, "pastas"); Ocultos = new HashSet<string>(Config.Lista(cfg, "ignorar"), StringComparer.OrdinalIgnoreCase); visita = Visitante.De(cfg); visitaEstava = visita.Ligado; animar = !Fotografando && SystemParameters.ClientAreaAnimation && !(cfg.ContainsKey("animacoes") && cfg["animacoes"] is bool && !(bool)cfg["animacoes"]);
        Title = "PRISMA! ajustes"; Icon = Janela.Gema; Width = 1120; Height = 740; MinWidth = 900; MinHeight = 600; WindowStartupLocation = WindowStartupLocation.Manual; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.CanMinimize; Background = P("#0A0C12"); FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI"); UseLayoutRounding = true;
        var area = SystemParameters.WorkArea; Width = Math.Min(Width, area.Width); Height = Math.Min(Height, area.Height); MinWidth = Math.Min(MinWidth, Width); MinHeight = Math.Min(MinHeight, Height); Left = area.Left + (area.Width - Width) / 2; Top = area.Top + (area.Height - Height) / 2; // sempre no monitor principal, inteira

        raiz.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(250) }); raiz.ColumnDefinitions.Add(new ColumnDefinition());
        luz.Background = new LinearGradientBrush(new GradientStopCollection { new GradientStop(C("#0A0C12"), 0), new GradientStop(C("#0A0C12"), .35), tom }, 75); Grid.SetColumnSpan(luz, 2); raiz.Children.Add(luz); var solto = Soltos(); Grid.SetColumnSpan(solto, 2); raiz.Children.Add(solto); raiz.Children.Add(Cristais());
        var lado = new StackPanel { Margin = new Thickness(18, 26, 14, 0) }; var marca = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(10, 0, 0, 30) };
        marca.Children.Add(new Image { Source = Janela.Gema, Height = 36 }); var pr = T("PRISMA!", 24, "#FFFFFF", true); pr.FontWeight = FontWeights.Bold; pr.Margin = new Thickness(12, 0, 0, 0); marca.Children.Add(pr); lado.Children.Add(marca);
        string[] nomes = { "Jogos", "Aparelhos", "Este PC", "Visitante" }, figs = { "\uE7FC", "\uE772", "\uE7F4", "\uE77B" }; var pilha = new StackPanel(); var itens = new Grid(); itens.Children.Add(new Border { Height = 50, CornerRadius = new CornerRadius(5), VerticalAlignment = VerticalAlignment.Top, RenderTransform = marcaY, Background = new LinearGradientBrush(new GradientStopCollection { mA, mB }, 0) }); itens.Children.Add(pilha);
        for (int i = 0; i < 4; i++) { int n = i; menu[i] = B(Vazio, figs[i], nomes[i], delegate { Ir(n); }); menu[i].HorizontalContentAlignment = HorizontalAlignment.Left; menu[i].Height = 50; menu[i].Margin = new Thickness(0, 0, 0, 6); pilha.Children.Add(menu[i]); }
        lado.Children.Add(itens); raiz.Children.Add(lado);

        var dir = new Grid { Margin = new Thickness(26, 24, 0, 0) }; dir.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); dir.RowDefinitions.Add(new RowDefinition()); dir.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        titulo = T("", 34, "#FFFFFF", true); sub = T("", 16, "#B7C0C9"); sub.Margin = new Thickness(0, 4, 40, 18); var topo = new StackPanel { Background = Brushes.Transparent }; topo.Children.Add(titulo); topo.Children.Add(sub); dir.Children.Add(topo);
        rolo = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = corpo, Focusable = false, ClipToBounds = true, Padding = new Thickness(0, 0, 22, 0) }; rolo.Resources.Add(typeof(System.Windows.Controls.Primitives.ScrollBar), Barra()); Grid.SetRow(rolo, 1); dir.Children.Add(rolo);
        var pe = new DockPanel { Margin = new Thickness(0, 14, 24, 10), LastChildFill = true }; salvar = B(Forte, null, primeira ? "Salvar e começar" : "Salvar", delegate { Salvar(); }, "#0E1119"); sair = B(Claro, null, primeira ? "Agora não" : "Fechar", Sair); salvar.Margin = new Thickness(10, 0, 0, 10); sair.Margin = new Thickness(0, 0, 0, 10); DockPanel.SetDock(salvar, Dock.Right); DockPanel.SetDock(sair, Dock.Right);
        estado = T("", 15, "#B7C0C9"); estado.Margin = new Thickness(0, 0, 20, 10); AutomationProperties.SetName(estado, "estado"); pe.Children.Add(salvar); pe.Children.Add(sair); pe.Children.Add(estado); Grid.SetRow(pe, 2); dir.Children.Add(pe);
        Grid.SetColumn(dir, 1); raiz.Children.Add(dir);
        Grid.SetColumnSpan(camada, 2); raiz.Children.Add(camada);
        Content = new Border { Background = P("#0A0C12"), Child = raiz }; salvar.Effect = brilho; corpo.RenderTransform = passa;
        SourceInitialized += delegate { int redondo = 2; try { DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, 33, ref redondo, 4); } catch { } }; // cantos redondos do Windows 11

        MouseLeftButtonDown += (o, e) => { if (e.GetPosition(this).Y < 90) try { DragMove(); } catch { } };
        PreviewKeyDown += (o, e) => { if (e.Key == Key.Escape) { e.Handled = true; if (camada.Visibility == Visibility.Visible) FecharCamada(); else Sair(); } };
        Closing += (o, e) => { if (!fechar && mudou) { e.Cancel = true; Dispatcher.BeginInvoke(new Action(Sair)); } };
        Loaded += delegate { Activate(); Buscar(); VerAparelhos(); if (animar) { Mover(raiz, OpacityProperty, 0, 1, 380, 0); var z = new ScaleTransform(); raiz.RenderTransformOrigin = new Point(.5, .5); raiz.RenderTransform = z; Mover(z, ScaleTransform.ScaleXProperty, .965, 1, 520, 0); Mover(z, ScaleTransform.ScaleYProperty, .965, 1, 520, 0); } if (Config.Estragado) Dizer("O config.json está com erro. Salvar aqui cria um novo e guarda o velho como config-anterior.json", true); }; Ir(0);
    }

    [System.Runtime.InteropServices.DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int t);
    static readonly IEasingFunction Solta = new CubicEase { EasingMode = EasingMode.EaseOut }, Quica = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = .5 }, Onda = new SineEase { EasingMode = EasingMode.EaseInOut };
    // Sem animação, vai direto ao valor final.
    void Mover(DependencyObject o, DependencyProperty p, double de, double para, int ms, int espera, IEasingFunction f = null) {
        if (!animar) { o.SetValue(p, para); return; } o.SetValue(p, de);
        ((IAnimatable)o).BeginAnimation(p, new DoubleAnimation(de, para, TimeSpan.FromMilliseconds(ms)) { BeginTime = TimeSpan.FromMilliseconds(espera), EasingFunction = f ?? Solta });
    }
    void Ate(DependencyObject o, DependencyProperty p, double para, int ms, IEasingFunction f = null) { if (!animar) o.SetValue(p, para); else ((IAnimatable)o).BeginAnimation(p, new DoubleAnimation(para, TimeSpan.FromMilliseconds(ms)) { EasingFunction = f ?? Solta }); }
    void Tingir(DependencyObject o, DependencyProperty p, Color c) { if (!animar || !IsLoaded) o.SetValue(p, c); else ((IAnimatable)o).BeginAnimation(p, new ColorAnimation(c, TimeSpan.FromMilliseconds(520)) { EasingFunction = Solta }); }
    void Vaivem(IAnimatable o, DependencyProperty p, double de, double para, double seg, double adianta) {
        if (!animar) return; var a = new DoubleAnimation(de, para, TimeSpan.FromSeconds(seg)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = Onda, BeginTime = TimeSpan.FromSeconds(-adianta) }; Timeline.SetDesiredFrameRate(a, 30); o.BeginAnimation(p, a);
    }

    // Um cristal de quatro faces que balança devagar; as cores seguem a página.
    Canvas Cristal(double x, double y, double l, double a, double giro, double seg, double balanco, double sobe) {
        var gira = new RotateTransform(giro, x, y); var anda = new TranslateTransform(); var q = new Canvas { RenderTransform = new TransformGroup { Children = { gira, anda } } };
        Point[][] f = { new[] { new Point(x - l, y - a * .55), new Point(x, y - a), new Point(x, y - a * .45) }, new[] { new Point(x, y - a), new Point(x + l, y - a * .55), new Point(x, y - a * .45) }, new[] { new Point(x - l, y - a * .55), new Point(x, y - a * .45), new Point(x, y), new Point(x - l * .7, y - a * .1) }, new[] { new Point(x, y - a * .45), new Point(x + l, y - a * .55), new Point(x + l * .7, y - a * .1), new Point(x, y) } };
        for (int i = 0; i < 4; i++) q.Children.Add(new Polygon { Points = new PointCollection(f[i]), Fill = faces[i] });
        Vaivem(gira, RotateTransform.AngleProperty, giro - balanco, giro + balanco, seg, seg * .37 + l / 9); if (sobe > 0) Vaivem(anda, TranslateTransform.YProperty, -sobe, sobe, seg * .8, l / 5); return q;
    }
    UIElement Cristais() { // canto de baixo do menu
        var c = new Canvas { IsHitTestVisible = false, VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Left, Width = 250, Height = 260, ClipToBounds = true };
        c.Children.Add(Cristal(60, 280, 34, 190, -10, 6.5, 1.6, 0)); c.Children.Add(Cristal(128, 290, 26, 130, 8, 5.2, 2, 0)); c.Children.Add(Cristal(186, 285, 20, 92, 20, 4.6, 2.6, 0)); c.Children.Add(Cristal(20, 285, 20, 100, -24, 5.8, 2.2, 0)); return c;
    }
    UIElement Soltos() { // flutuam atrás do conteúdo
        var c = new Canvas { IsHitTestVisible = false, Opacity = .42 }; double[][] v = { new[] { 1050.0, 250, 15, 58, 30, 7 }, new[] { 900.0, 640, 12, 46, -35, 6 }, new[] { 660.0, 700, 17, 64, 18, 8 }, new[] { 1075.0, 560, 11, 40, -15, 5.5 }, new[] { 430.0, 655, 10, 38, 40, 6.6 }, new[] { 1000.0, 90, 12, 44, -40, 7.4 } };
        foreach (double[] d in v) c.Children.Add(Cristal(d[0], d[1], d[2], d[3], d[4], d[5], 9, 11)); return c;
    }
    static Style Barra() {
        return (Style)XamlReader.Parse(@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ScrollBar'><Setter Property='Width' Value='10'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'><Grid Background='Transparent'><Track x:Name='PART_Track' IsDirectionReversed='True'><Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border CornerRadius='4' Background='#44FFFFFF' Margin='2,0'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track></Grid></ControlTemplate></Setter.Value></Setter></Style>");
    }
    void Dizer(string s, bool alerta = false) { estado.Text = s; estado.Foreground = P(alerta ? "#FFC46B" : "#B7C0C9"); if (IsLoaded && s != "") Mover(estado, OpacityProperty, 0, 1, 260, 0); }
    void Mexeu() { if (!mudou) { brilho.Color = C(Cores[pagina]); if (animar) brilho.BeginAnimation(DropShadowEffect.OpacityProperty, new DoubleAnimation(.25, 1, TimeSpan.FromSeconds(.9)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = Onda }); else brilho.Opacity = .8; } mudou = true; Dizer("Há mudanças para salvar"); }

    // ---------------------------------------------------------------- páginas
    public void Ir(int n) {
        int antes = pagina; pagina = n; Color a = C(Cores[n]); Tingir(tom, GradientStop.ColorProperty, Color.FromRgb((byte)(a.R * .3), (byte)(a.G * .3), (byte)(a.B * .34))); Tingir(mA, GradientStop.ColorProperty, Color.FromArgb(170, a.R, a.G, a.B)); Tingir(mB, GradientStop.ColorProperty, Color.FromArgb(50, a.R, a.G, a.B)); Tingir(brilho, DropShadowEffect.ColorProperty, a);
        double[] luzes = { .66, .48, .36, .28 }; for (int i = 0; i < 4; i++) { double k = luzes[i]; Tingir(faces[i], SolidColorBrush.ColorProperty, Color.FromArgb((byte)(150 - i * 14), (byte)(a.R * k + 90 * k), (byte)(a.G * k + 90 * k), (byte)(a.B * k + 90 * k))); }
        Ate(marcaY, TranslateTransform.YProperty, n * 56, 380, Quica); rolo.ScrollToTop(); entrando = true; Desenhar();
        if (IsLoaded && antes != n) { Mover(passa, TranslateTransform.YProperty, n > antes ? 34 : -34, 0, 380, 0); foreach (UIElement e in new UIElement[] { corpo, titulo, sub }) Mover(e, OpacityProperty, 0, 1, 300, 0); }
    }
    void Desenhar() { corpo.Children.Clear(); if (pagina == 0) Jogos(); else if (pagina == 1) DosAparelhos(); else if (pagina == 2) DestePc(); else DaVisita(); if (pagina != 0 || Achados != null) entrando = false; }
    void Secao(string s) { var t = T(s, 14, "#8F98A0", true); t.Margin = new Thickness(0, 6, 0, 10); corpo.Children.Add(t); }

    void Jogos() {
        titulo.Text = primeira ? "Bem-vindo ao PRISMA!" : "Jogos"; sub.Text = primeira ? "Confira as pastas onde ficam os seus jogos. Os da Steam entram sozinhos." : "Os da Steam entram sozinhos. Para os outros, diga em que pastas eles ficam.";
        Secao("PASTAS DE JOGOS"); if (Pastas.Count == 0) { var v = T("Nenhuma pasta ainda.", 16, "#B7C0C9"); v.Margin = new Thickness(0, 0, 0, 12); corpo.Children.Add(v); }
        foreach (string p in Pastas) { string q = p; bool tem = Directory.Exists(p); var l = new DockPanel(); var x = B(Vazio, "\uE711", "", delegate { Pastas.Remove(q); Mexeu(); Buscar(); Desenhar(); }); AutomationProperties.SetName(x, "Tirar pasta " + p); x.Margin = new Thickness(0); x.Padding = new Thickness(12, 0, 12, 0); DockPanel.SetDock(x, Dock.Right); l.Children.Add(x);
            var f = G("\uE8B7", 18, Cores[0]); f.Margin = new Thickness(14, 0, 12, 0); l.Children.Add(f); l.Children.Add(T(p + (tem ? "" : "   (não encontrada agora)"), 16, tem ? "#FFFFFF" : "#FFC46B")); corpo.Children.Add(new Border { CornerRadius = new CornerRadius(8), Background = P("#16FFFFFF"), Margin = new Thickness(0, 0, 0, 8), Child = l }); }
        var bs = new WrapPanel { Margin = new Thickness(0, 6, 0, 8) }; bs.Children.Add(B(Claro, "\uE710", "Adicionar pasta", EscolherPasta)); bs.Children.Add(B(Claro, "\uE721", "Procurar sozinho", delegate { ProcurarPastas(); })); bs.Children.Add(B(Claro, "\uE7FC", "Adicionar um jogo", EscolherJogo)); corpo.Children.Add(bs);

        if (Achados == null) { Secao("JOGOS ENCONTRADOS"); corpo.Children.Add(T("Procurando…", 16, "#B7C0C9")); return; }
        var todos = Todos(); int some = todos.Count(j => Ocultos.Contains(j.Nome)); Secao(todos.Count == 0 ? "JOGOS ENCONTRADOS" : (todos.Count - some) + " NO MENU" + (some > 0 ? "   ·   " + some + (some == 1 ? " ESCONDIDO" : " ESCONDIDOS") : "") + "   ·   CLIQUE PARA ESCONDER OU MOSTRAR");
        if (todos.Count == 0) { corpo.Children.Add(T("Nenhum jogo por aqui. A busca nas pastas usa os atalhos da área de trabalho e do menu Iniciar. Se um jogo não tem atalho, use Adicionar um jogo.", 16, "#B7C0C9")); return; }
        fila = 0; var g = new WrapPanel(); foreach (Jogo j in todos) { Jogo q = j; g.Children.Add(Cartao(j.Nome, Foto(j), true, Ocultos.Contains(j.Nome), delegate { if (!Ocultos.Remove(q.Nome)) Ocultos.Add(q.Nome); Mexeu(); }, j.Avulso ? (Action)delegate { TirarJogo(q.Nome); } : null)); } corpo.Children.Add(g);
    }
    List<Jogo> Todos() {
        var l = Achados.Where(j => !(j.Avulso && apagar.Contains(j.Nome)) && !novos.Any(n => Igual(n.Nome, j.Nome))).ToList(); foreach (Avulso n in novos) l.Add(new Jogo { Nome = n.Nome, Exe = n.Alvo, Avulso = true });
        return l.OrderBy(j => Ocultos.Contains(j.Nome)).ThenBy(j => j.Nome, StringComparer.CurrentCultureIgnoreCase).ToList();
    }
    static bool Igual(string a, string b) { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }
    ImageSource Foto(Jogo j) { ImageSource f; string k = j.Nome + "|" + j.Capa + "|" + j.Exe; if (!fotos.TryGetValue(k, out f)) fotos[k] = f = Janela.Carregar(j.Capa, 260) ?? (j.Exe == null ? null : Nativo.Icone(j.Exe)); return f; }

    int fila;
    // Chega de baixo, um depois do outro; só quando a página abre.
    void Chegar(UIElement e) { if (!entrando || !animar) return; int n = Math.Min(fila++, 14); var d = new TranslateTransform(); e.RenderTransform = d; Mover(e, OpacityProperty, 0, 1, 320, 60 + n * 32); Mover(d, TranslateTransform.YProperty, 26, 0, 460, 60 + n * 32); }
    Button Cartao(string nome, ImageSource im, bool alto, bool oculto, Action alternar, Action tirar, Func<bool> apagado = null, string sim = "No menu", string nao = "Escondido") {
        double w = 112, h = alto ? 168 : 112; bool capa = im is BitmapSource && alto && ((BitmapSource)im).PixelHeight > ((BitmapSource)im).PixelWidth * 1.2;
        var q = new Grid { Width = w, Height = h }; var fundo = new Border { CornerRadius = new CornerRadius(8), Background = new LinearGradientBrush(C("#2A3442"), C("#161B24"), 60) };
        if (capa) fundo.Background = new ImageBrush(im) { Stretch = Stretch.UniformToFill }; q.Children.Add(fundo);
        if (!capa && im != null) { var i = new Image { Source = im, Width = 72, Height = 72 }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); q.Children.Add(i); } else if (im == null) { var t = T(nome.Substring(0, 1).ToUpper(), 48, "#FFFFFF", true); t.HorizontalAlignment = HorizontalAlignment.Center; q.Children.Add(t); }
        var veu = new Border { CornerRadius = new CornerRadius(8), Background = P("#C00A0C12") }; var olho = G("\uED1A", 28, "#FFFFFF"); olho.HorizontalAlignment = HorizontalAlignment.Center; veu.Child = olho; q.Children.Add(veu);
        var n = T(nome, 14, "#FFFFFF"); n.TextAlignment = TextAlignment.Center; n.TextWrapping = TextWrapping.NoWrap; n.TextTrimming = TextTrimming.CharacterEllipsis; n.Width = w; n.Margin = new Thickness(0, 8, 0, 0); var zoom = new ScaleTransform(1, 1); var aura = new DropShadowEffect { ShadowDepth = 0, BlurRadius = 24, Opacity = 0, Color = C(Cores[pagina]) }; var s = new StackPanel(); q.RenderTransformOrigin = new Point(.5, .5); q.RenderTransform = zoom; q.Effect = aura; s.Children.Add(q); s.Children.Add(n);
        var b = new Button { Style = Vazio, Content = s, Padding = new Thickness(5), Margin = new Thickness(0, 0, 10, 10), ToolTip = nome }; AutomationProperties.SetName(b, nome);
        veu.Opacity = oculto ? 1 : 0; n.Opacity = oculto ? .5 : 1; veu.IsHitTestVisible = false; Chegar(b);
        Action<double, double> tamanho = (t, luzir) => { Ate(zoom, ScaleTransform.ScaleXProperty, t, 200); Ate(zoom, ScaleTransform.ScaleYProperty, t, 200); Ate(aura, DropShadowEffect.OpacityProperty, luzir, 200); }; b.MouseEnter += delegate { tamanho(1.06, .9); }; b.MouseLeave += delegate { tamanho(1, 0); };
        Action ver = delegate { Ate(veu, OpacityProperty, oculto ? 1 : 0, 220); Ate(n, OpacityProperty, oculto ? .5 : 1, 220); AutomationProperties.SetHelpText(b, oculto ? nao : sim); }; ver();
        b.Click += delegate { alternar(); oculto = apagado != null ? apagado() : Ocultos.Contains(nome); ver(); Mover(zoom, ScaleTransform.ScaleXProperty, .9, b.IsMouseOver ? 1.06 : 1, 380, 0, Quica); Mover(zoom, ScaleTransform.ScaleYProperty, .9, b.IsMouseOver ? 1.06 : 1, 380, 0, Quica); };
        if (tirar != null) { var x = new Button { Style = Janela.Estilo("#E6202733", "#E6202733"), Content = G("\uE74D", 14, "#FFFFFF"), Width = 30, Height = 30, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(6), ToolTip = "Tirar da lista" }; AutomationProperties.SetName(x, "Tirar " + nome); x.Click += (o, e) => { e.Handled = true; tirar(); }; q.Children.Add(x); }
        return b;
    }



    void VerAparelhos() {
        ThreadPool.QueueUserWorkItem(delegate { var t = Aparelhos.Ver(); try { Dispatcher.BeginInvoke(new Action(delegate { bool novo = aparelhos == null; aparelhos = t; if (pagina == 1) { entrando = novo; Desenhar(); } })); } catch { } });
    }
    Border Linha(string icone, string cor, string nome, string texto) {
        var l = new StackPanel { Orientation = Orientation.Horizontal }; var ic = G(icone, 26, cor); ic.Margin = new Thickness(0, 0, 18, 0); l.Children.Add(ic); var s = new StackPanel(); s.Children.Add(T(nome, 19, "#FFFFFF", true)); s.Children.Add(T(texto, 15, "#B7C0C9")); l.Children.Add(s);
        var b = new Border { CornerRadius = new CornerRadius(10), Background = P("#16FFFFFF"), Padding = new Thickness(20, 14, 20, 16), Margin = new Thickness(0, 0, 0, 10), Child = l }; AutomationProperties.SetName(b, nome); Chegar(b); return b;
    }
    void Painel(string end) { try { Aparelhos.Abrir(end); Dizer("Abri o painel do Sunshine no navegador. Quando terminar, clique em Atualizar"); } catch (Exception e) { Dizer("Não consegui abrir o painel: " + e.Message, true); } }
    void DosAparelhos() {
        titulo.Text = "Aparelhos"; sub.Text = "Quem pode abrir jogos neste PC. Se não reconhecer algum, remova."; fila = 0; var a = aparelhos; if (a == null) { corpo.Children.Add(T("Procurando…", 16, "#B7C0C9")); return; }
        if (!a.Instalado) { corpo.Children.Add(Linha("\uE7BA", "#FFC46B", "Sunshine não encontrado", "Ele é o programa que faz a transmissão. Instale para usar o PRISMA! no Switch.")); return; }
        corpo.Children.Add(Linha(a.Ligado ? "\uE73E" : "\uE7BA", a.Ligado ? "#22C58B" : "#FFC46B", a.Transmitindo ? "Transmitindo agora" : a.Ligado ? "Transmissão pronta" : "Transmissão desligada", a.Transmitindo ? "Algum aparelho está usando este PC." : a.Ligado ? "O Sunshine está funcionando e esperando um aparelho." : "O Sunshine não respondeu. Reinicie o PC ou abra o Sunshine pelo menu Iniciar."));
        if (a.Lista == null) corpo.Children.Add(Linha("\uE7BA", "#FFC46B", "Não consegui ler os aparelhos", "Veja a lista no painel do Sunshine, em Remover aparelho.")); else {
            Secao(a.Lista.Count == 0 ? "NENHUM APARELHO AUTORIZADO" : a.Lista.Count == 1 ? "1 APARELHO AUTORIZADO" : a.Lista.Count + " APARELHOS AUTORIZADOS"); foreach (var x in a.Lista) corpo.Children.Add(Linha("\uE772", x.Liberado ? Cores[1] : "#8F98A0", x.Nome, x.Liberado ? "Pode se conectar" : "Bloqueado no Sunshine")); }
        var bs = new WrapPanel { Margin = new Thickness(0, 8, 0, 6) }; bs.Children.Add(B(Claro, "\uE710", "Autorizar aparelho", delegate { Painel(Aparelhos.Autorizar); })); bs.Children.Add(B(Claro, "\uE74D", "Remover aparelho", delegate { Painel(Aparelhos.Remover); })); bs.Children.Add(B(Claro, "\uE72C", "Atualizar", delegate { aparelhos = null; Dizer(""); Desenhar(); VerAparelhos(); })); corpo.Children.Add(bs);
        corpo.Children.Add(T("Os dois primeiros abrem o painel do Sunshine, que pede o usuário e a senha dele. O navegador pode avisar que a conexão não é particular: neste endereço isso é esperado, porque o painel roda no seu próprio PC.", 15, "#9AA3AD"));
    }

    // ---------------------------------------------------------------- este PC
    bool ocupado;
    void Fazer(Func<string> f, string pronto) {
        if (ocupado) return; ocupado = true; Dizer("Aplicando… o Windows pode pedir permissão");
        var th = new Thread(delegate() { string e; try { e = f(); } catch (Exception x) { e = x.Message; }
            try { Dispatcher.BeginInvoke(new Action(delegate { ocupado = false; Dizer(e ?? pronto, e != null); if (pagina == 2) Desenhar(); })); } catch { } }) { IsBackground = true }; th.SetApartmentState(ApartmentState.STA); th.Start();
    }
    void Confirmar(string titulo, string texto, Action f) { Perguntar(titulo, texto, new string[0], new string[0], "Desfazer", v => { f(); return null; }); }
    void Bloco(bool feito, string nome, string texto, params Button[] botoes) {
        corpo.Children.Add(Linha(feito ? "\uE73E" : "\uE7BA", feito ? "#22C58B" : "#FFC46B", nome, texto));
        var w = new WrapPanel { Margin = new Thickness(0, 0, 0, 14) }; foreach (var b in botoes) w.Children.Add(b); corpo.Children.Add(w);
    }
    void DestePc() {
        titulo.Text = "Este PC"; sub.Text = "Prepare este PC para jogar de longe. O Windows pede permissão na hora de aplicar."; fila = 0;
        if (!EstePc.TemSunshine) corpo.Children.Add(Linha("\uE7BA", "#FFC46B", "Sunshine não encontrado", "Instale o Sunshine para os jogos chegarem ao Switch ou ao celular."));
        else {
            bool t = EstePc.Trancado;
            Bloco(t, t ? "Transmissão trancada e só com jogos" : "Transmissão ainda aberta", "Só a rede de casa (e o Tailscale) chegam ao PC, o painel só abre aqui e a lista tem apenas jogos.",
                B(Claro, "\uE72E", t ? "Atualizar a lista" : "Trancar", delegate { Fazer(() => EstePc.Pedir("trancar"), "Pronto: transmissão trancada"); }),
                B(Claro, "\uE7A7", "Desfazer", delegate { Confirmar("Destrancar a transmissão?", "O Sunshine volta a ficar como era antes da tranca, o que é menos seguro.", () => Fazer(() => EstePc.Pedir("destrancar"), "A transmissão voltou como era")); }));
        }
        bool p = EstePc.Protegida;
        Bloco(p, p ? "Programa protegido" : "Programa sem proteção", "Só um administrador troca o PRISMA!. Atualizar o programa passa a pedir permissão.",
            B(Claro, "\uE72E", p ? "Proteger de novo" : "Proteger", delegate { Fazer(() => EstePc.Pedir("proteger"), "Pronto: programa protegido"); }),
            B(Claro, "\uE7A7", "Desfazer", delegate { Confirmar("Tirar a proteção?", "Qualquer programa deste usuário volta a poder trocar o PRISMA!.", () => Fazer(() => EstePc.Pedir("desproteger"), "Proteção retirada")); }));
        bool l = EstePc.ListaSozinha;
        Bloco(l, l ? "Jogo novo aparece sozinho" : "Lista só muda quando você pede", "Ao entrar no Windows, o PRISMA! procura jogos novos e fecha em seguida.",
            B(Claro, l ? "\uE711" : "\uE73E", l ? "Desligar" : "Ligar", delegate { try { EstePc.LigarLista(!l); Dizer(l ? "Lista automática desligada" : "Lista automática ligada"); } catch (Exception e) { Dizer("Não consegui: " + e.Message, true); } Desenhar(); }));
    }

    // ---------------------------------------------------------------- visitante
    void DaVisita() {
        titulo.Text = "Visitante"; sub.Text = "Para emprestar o aparelho: só os jogos marcados abrem, pelo tempo que você escolher. Aqui no PC nada muda.";
        bool trancado = EstePc.Trancado || Fotografando, on = visita.Ligado;
        if (!trancado) Bloco(false, "Tranque a transmissão antes", "Sem a tranca, o aparelho ainda alcança a área de trabalho, e o modo visitante não protege nada.", B(Claro, "\uE72E", "Ir para Este PC", delegate { Ir(2); }));
        if (trancado || on) Bloco(on, on ? "Modo visitante ligado" : "Modo visitante desligado", on ? "Vale para o que for aberto pelo Switch ou celular, depois de salvar." : "Todos os jogos abrem, sem limite de tempo.",
            B(Claro, on ? "\uE711" : "\uE73E", on ? "Desligar" : "Ligar", delegate { visita.Ligado = !visita.Ligado; Mexeu(); Desenhar(); }));
        Secao("TEMPO"); var w = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
        int[] tempos = { 0, 30, 60, 120 }; string[] rotulos = { "Sem limite", "30 min", "1 hora", "2 horas" };
        for (int i = 0; i < tempos.Length; i++) { int m = tempos[i]; bool este = visita.Minutos == m; w.Children.Add(B(este ? Forte : Claro, null, rotulos[i], delegate { if (visita.Minutos != m) { visita.Minutos = m; Mexeu(); Desenhar(); } }, este ? "#0E1119" : "#E6EAEE")); }
        corpo.Children.Add(w); double usado = zerarTempo ? 0 : Visitante.Usado();
        if (visita.Minutos > 0) { var u = new WrapPanel { Margin = new Thickness(0, 0, 0, 14) }; var tx = T("Já usado: " + (int)(usado / 60) + " min", 16, "#B7C0C9"); tx.Margin = new Thickness(0, 10, 16, 0); u.Children.Add(tx); u.Children.Add(B(Claro, "\uE72C", "Recomeçar o tempo", delegate { zerarTempo = true; Mexeu(); Desenhar(); })); corpo.Children.Add(u); }
        if (Achados == null) { Secao("JOGOS LIBERADOS"); corpo.Children.Add(T("Procurando…", 16, "#B7C0C9")); return; }
        var jogos = Todos().Where(j => !Ocultos.Contains(j.Nome)).ToList(); int liberados = jogos.Count(j => visita.Jogos.Contains(Rede.Id(j.Nome)));
        Secao(liberados + (liberados == 1 ? " JOGO LIBERADO" : " JOGOS LIBERADOS") + "   ·   CLIQUE PARA LIBERAR");
        fila = 0; var g = new WrapPanel(); foreach (Jogo j in jogos) { string id = Rede.Id(j.Nome); Func<bool> fora = () => !visita.Jogos.Contains(id); g.Children.Add(Cartao(j.Nome, Foto(j), true, fora(), delegate { if (!visita.Jogos.Remove(id)) visita.Jogos.Add(id); Mexeu(); Desenhar(); }, null, fora, "Liberado", "Bloqueado")); } corpo.Children.Add(g);
    }

    // ---------------------------------------------------------------- jogos
    void Buscar() {
        int v = ++versao; var ps = Pastas.ToList(); var th = new Thread(delegate() { List<Jogo> r; try { r = Biblioteca.Buscar(ps, new List<string>(), Capas); } catch (Exception e) { Console.WriteLine("Busca: " + e.Message); r = new List<Jogo>(); }
            try { Dispatcher.BeginInvoke(new Action(delegate { if (v != versao) return; Achados = r; if (pagina == 0 || pagina == 3) Desenhar(); })); } catch { } }) { IsBackground = true }; th.SetApartmentState(ApartmentState.STA); th.Start();
    }
    void EscolherPasta() {
        using (var d = new System.Windows.Forms.FolderBrowserDialog { Description = "Escolha a pasta onde ficam os jogos", ShowNewFolderButton = false }) if (d.ShowDialog(new Dono { Handle = new WindowInteropHelper(this).Handle }) == System.Windows.Forms.DialogResult.OK) { string e = PorPasta(d.SelectedPath); if (e != null) Dizer(e, true); }
    }
    public string PorPasta(string p) {
        if (Pastas.Any(x => Igual(x.TrimEnd('\\'), p.TrimEnd('\\')))) return "Essa pasta já está na lista"; string pai = Pastas.FirstOrDefault(x => Config.Dentro(p, x)); if (pai != null) return "Já está dentro de " + pai;
        if (Config.Ampla(p)) return "Essa pasta guarda coisas demais. Escolha uma só de jogos"; Pastas.RemoveAll(x => Config.Dentro(x, p)); Pastas.Add(p); Mexeu(); Buscar(); Desenhar(); return null;
    }
    public int ProcurarPastas() { int n = 0; foreach (string p in Config.Sugeridas()) if (PorPasta(p) == null) n++; Dizer(n == 0 ? "Não achei nenhuma pasta conhecida que já não esteja na lista" : n == 1 ? "Achei 1 pasta. Confira e salve" : "Achei " + n + " pastas. Confira e salve"); return n; }

    static string NomeDoArquivo(string arq) {
        if (arq.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) return Regex.Replace(Path.GetFileNameWithoutExtension(arq), @"( - Atalho| - Shortcut)( \(\d+\))?$", "");
        try { string p = (FileVersionInfo.GetVersionInfo(arq).ProductName ?? "").Trim(); if (p.Length > 1 && !Regex.IsMatch(p, "unreal|unity|^game$|bootstrap", RegexOptions.IgnoreCase)) return p; } catch { } return Path.GetFileNameWithoutExtension(arq);
    }
    static Avulso Seguir(string arq) { // de um atalho, tira o programa e os argumentos
        if (!arq.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) return new Avulso { Alvo = arq, Args = "" }; dynamic k = ((dynamic)Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"))).CreateShortcut(arq); return new Avulso { Alvo = (string)k.TargetPath, Args = (string)k.Arguments };
    }
    string Arquivo(string t) { var d = new Microsoft.Win32.OpenFileDialog { Title = t, Filter = "Programas e atalhos|*.exe;*.lnk", DereferenceLinks = false }; return d.ShowDialog(this) == true ? d.FileName : null; }
    void EscolherJogo() { string a = Arquivo("Escolha o programa ou o atalho do jogo"); if (a != null) Perguntar("Adicionar um jogo", a, new[] { "Nome no menu" }, new[] { NomeDoArquivo(a) }, "Adicionar", v => PorJogo(v[0], a)); }
    public string PorJogo(string nome, string arq) {
        nome = Regex.Replace(string.Join("", nome.Split(Path.GetInvalidFileNameChars())), @"\s+", " ").Trim().TrimEnd('.'); if (nome.Length > 60) return "Use um nome mais curto"; if (Rede.Id(nome) == "") return "Dê um nome com letras ou números";
        Avulso n; try { n = Seguir(arq); } catch { return "Não consegui ler esse atalho"; } if (!n.Alvo.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || !File.Exists(n.Alvo)) return "Esse atalho não leva a um programa";
        if (Config.Dentro(Path.GetDirectoryName(n.Alvo), Environment.GetFolderPath(Environment.SpecialFolder.Windows))) return "Esse programa é do Windows, não um jogo";
        if (Achados != null && Todos().Any(j => Rede.Id(j.Nome) == Rede.Id(nome))) return "Já existe um jogo com esse nome"; n.Nome = nome; novos.Add(n); Ocultos.Remove(nome); Mexeu(); Desenhar(); return null;
    }
    public void TirarJogo(string nome) { if (novos.RemoveAll(n => Igual(n.Nome, nome)) == 0 || Achados != null && Achados.Any(j => j.Avulso && Igual(j.Nome, nome))) apagar.Add(nome); Mexeu(); Desenhar(); }


    // ---------------------------------------------------------------- pergunta por cima da janela
    void FecharCamada() { camada.Visibility = Visibility.Collapsed; camada.Children.Clear(); }
    void Perguntar(string tit, string texto, string[] campos, string[] valores, string ok, Func<string[], string> f, string nao = "Cancelar", Action seNao = null) {
        camada.Children.Clear(); camada.Children.Add(new Border { Background = P("#B8050608") }); var s = new StackPanel(); var a = T(tit, 24, "#FFFFFF", true); s.Children.Add(a); var x = T(texto, 15, "#B7C0C9"); x.Margin = new Thickness(0, 6, 0, 16); s.Children.Add(x);
        var cx = new List<TextBox>(); for (int i = 0; i < campos.Length; i++) { s.Children.Add(T(campos[i], 14, "#B7C0C9")); var t = new TextBox { Text = valores[i], FontSize = 18, Foreground = Brushes.White, CaretBrush = Brushes.White, Background = P("#22FFFFFF"), BorderBrush = P("#44FFFFFF"), BorderThickness = new Thickness(1), Padding = new Thickness(12, 9, 12, 9), Margin = new Thickness(0, 6, 0, 14), MaxLength = 300 }; AutomationProperties.SetName(t, campos[i]); cx.Add(t); s.Children.Add(t); }
        var erro = T("", 15, "#FFC46B"); erro.Margin = new Thickness(0, 0, 0, 10); erro.Visibility = Visibility.Collapsed; s.Children.Add(erro); Action ir = delegate { string e = f(cx.Select(c => c.Text).ToArray()); if (e == null) FecharCamada(); else { erro.Text = e; erro.Visibility = Visibility.Visible; } };
        var bs = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, -10) }; bs.Children.Add(B(Forte, null, ok, ir, "#0E1119")); bs.Children.Add(B(Claro, null, nao, delegate { FecharCamada(); if (seNao != null) seNao(); })); s.Children.Add(bs); foreach (TextBox t in cx) t.KeyDown += (o, e) => { if (e.Key == Key.Enter) { e.Handled = true; ir(); } };
        Color z = C(Cores[pagina]); camada.Children.Add(new Border { Width = 500, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, CornerRadius = new CornerRadius(14), Padding = new Thickness(28, 24, 28, 24), BorderThickness = new Thickness(1.5), BorderBrush = P(Cores[pagina]), Background = new LinearGradientBrush(C("#141922"), Color.FromRgb((byte)(z.R * .2), (byte)(z.G * .2), (byte)(z.B * .24)), 90), Child = s, Effect = new DropShadowEffect { Color = z, BlurRadius = 50, ShadowDepth = 0, Opacity = .45 } });
        camada.Visibility = Visibility.Visible; Mover(camada, OpacityProperty, 0, 1, 200, 0); var cx1 = (Border)camada.Children[1]; var ze = new ScaleTransform(1, 1); cx1.RenderTransformOrigin = new Point(.5, .5); cx1.RenderTransform = ze; Mover(ze, ScaleTransform.ScaleXProperty, .88, 1, 360, 0, Quica); Mover(ze, ScaleTransform.ScaleYProperty, .88, 1, 360, 0, Quica); if (cx.Count > 0) Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(delegate { cx[0].Focus(); cx[0].SelectAll(); }));
    }

    // ---------------------------------------------------------------- salvar e sair
    public bool Salvar() {
        try {
            if (!cfg.ContainsKey("titulo")) cfg["titulo"] = "PRISMA!"; cfg["pastas"] = Pastas.ToArray(); cfg["ignorar"] = Ocultos.ToArray(); Visitante.Por(cfg, visita);
            foreach (string n in apagar) File.Delete(Path.Combine(Config.Avulsos, n + ".lnk"));
            if (novos.Count > 0) { Directory.CreateDirectory(Config.Avulsos); dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); foreach (Avulso n in novos) { dynamic k = sh.CreateShortcut(Path.Combine(Config.Avulsos, n.Nome + ".lnk")); k.TargetPath = n.Alvo; k.Arguments = n.Args ?? ""; k.WorkingDirectory = Path.GetDirectoryName(n.Alvo); k.Save(); } }
            Config.Gravar(cfg);
            if (zerarTempo || visita.Ligado && !visitaEstava) Visitante.Gravar(0); visitaEstava = visita.Ligado; zerarTempo = false;
        } catch (Exception e) { Dizer("Não consegui salvar: " + e.Message, true); return false; }
        apagar.Clear(); novos.Clear(); mudou = false; brilho.BeginAnimation(DropShadowEffect.OpacityProperty, null); brilho.Opacity = 0; Rede.Atualizar(); if (primeira) { fechar = true; Close(); return true; } Buscar(); Dizer("Salvo. O Switch recebe a lista em instantes"); return true;
    }
    void Sair() {
        if (!mudou) { fechar = true; Close(); return; }
        Perguntar("Sair sem salvar?", "As mudanças que você fez serão perdidas.", new string[0], new string[0], "Salvar", v => { Salvar(); return null; }, "Sair sem salvar", delegate { fechar = true; Close(); });
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern IntPtr FindWindow(string c, string t);
    public static void Mostrar(bool primeira) {
        bool novo; using (var m = new Mutex(true, "PRISMA_Ajustes", out novo)) {
            if (!novo) { IntPtr h = FindWindow(null, "PRISMA! ajustes"); if (h != IntPtr.Zero) Nativo.SetForegroundWindow(h); return; }
            if (Rede.Transmitindo()) { MessageBox.Show("Há uma transmissão aberta. Encerre no Switch ou no celular e tente de novo.", "PRISMA!"); return; } // só se ajusta sentado no PC
            new Ajustes(primeira).ShowDialog();
        }
    }

    // Só desenha fora da tela, para conferir o visual; não grava nada.
    static bool Fotografando = false;
#if TESTE
    public static void Fotos(string pasta) {
        Fotografando = true;
        Action<string, bool, Action<Ajustes>> f = (nome, prim, antes) => {
            var j = new Ajustes(prim); j.Achados = Biblioteca.Buscar(j.Pastas, new List<string>(), Capas); j.aparelhos = Aparelhos.Ver(); antes(j); var c = (UIElement)j.Content; j.Content = null; var q = new Border { Child = c, Width = 1120, Height = 740 }; System.Windows.Documents.TextElement.SetFontFamily(q, j.FontFamily); q.Measure(new Size(1120, 740)); q.Arrange(new Rect(0, 0, 1120, 740)); q.UpdateLayout();
            var r = new RenderTargetBitmap(1120, 740, 96, 96, PixelFormats.Pbgra32); r.Render(q); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using (var a = File.Create(Path.Combine(pasta, nome + ".png"))) e.Save(a); };
        f("aj1", false, j => j.Ir(0)); f("aj2", false, j => j.Ir(1)); f("aj3", false, j => j.Ir(2)); f("aj5", true, j => { j.Ir(0); j.Mexeu(); }); f("aj4", false, j => { j.visita = new Visitante.Regras { Ligado = true, Minutos = 60, Jogos = j.Achados.Take(3).Select(x => Rede.Id(x.Nome)).ToList() }; j.Ir(3); }); f("aj6", false, j => { j.Ir(0); j.mudou = true; j.Sair(); });
    }
#endif
}
