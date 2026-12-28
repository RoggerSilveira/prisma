using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Path = System.IO.Path;

class Jogo { public string Nome, Abrir, Exe, Args, Pasta, Capa, Fundo, Logo; public bool Steam, Avulso; public ImageSource Imagem, Icone, FundoIm; public bool TemArgs; public Color? Cor; }

static class Nativo {
    [StructLayout(LayoutKind.Sequential)] public struct Pad { public uint Pacote; public ushort Botoes; public byte LT, RT; public short LX, LY, RX, RY; }
    [DllImport("xinput1_4.dll")] public static extern uint XInputGetState(uint i, out Pad p);
    [DllImport("user32.dll")] public static extern void mouse_event(uint f, int x, int y, int d, UIntPtr e);
    [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte s, uint f, UIntPtr e);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr h);
    [StructLayout(LayoutKind.Sequential)] public struct Tam { public int W, H; }
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IFabrica { [PreserveSig] int GetImage(Tam t, int f, out IntPtr h); }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    public static extern void SHCreateItemFromParsingName(string p, IntPtr b, ref Guid g, [MarshalAs(UnmanagedType.Interface)] out IFabrica o);
    public static void Tecla(byte vk) { keybd_event(vk, 0, 0, UIntPtr.Zero); keybd_event(vk, 0, 2, UIntPtr.Zero); }
    public static ImageSource Icone(string arq) {
        IntPtr h = IntPtr.Zero;
        try {
            Guid g = typeof(IFabrica).GUID; IFabrica f; SHCreateItemFromParsingName(arq, IntPtr.Zero, ref g, out f);
            Tam t; t.W = 256; t.H = 256;
            if (f.GetImage(t, 4, out h) != 0) return null;
            BitmapSource b = Imaging.CreateBitmapSourceFromHBitmap(h, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            b.Freeze(); return b;
        } catch { return null; } finally { if (h != IntPtr.Zero) DeleteObject(h); }
    }
}

static class Biblioteca {
    static bool Dentro(string alvo, string pasta) { return alvo.StartsWith(pasta.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase); }

    public static List<Jogo> Buscar(List<string> pastas, List<string> ignorar, string dirCapas) {
        var r = new Dictionary<string, Jogo>(StringComparer.OrdinalIgnoreCase);
        try { Steam(r); } catch (Exception e) { Console.WriteLine("Steam: " + e.Message); }
        try { Atalhos(r, pastas); } catch (Exception e) { Console.WriteLine("Atalhos: " + e.Message); }
        try { Avulsos(r); } catch (Exception e) { Console.WriteLine("Avulsos: " + e.Message); }
        foreach (string i in ignorar) r.Remove(i);
        foreach (Jogo j in r.Values) {
            string limpo = string.Join("", j.Nome.Split(Path.GetInvalidFileNameChars()));
            foreach (string ext in new[] { ".jpg", ".png" }) { string c = Path.Combine(dirCapas, limpo + ext); if (File.Exists(c)) j.Capa = c; c = Path.Combine(dirCapas, limpo + "-fundo" + ext); if (File.Exists(c)) j.Fundo = c; c = Path.Combine(dirCapas, limpo + "-logo" + ext); if (File.Exists(c)) j.Logo = c; }
        }
        return r.Values.ToList();
    }

    public static readonly Environment.SpecialFolder[] Locais = { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.CommonDesktopDirectory, Environment.SpecialFolder.Programs, Environment.SpecialFolder.CommonPrograms };

    static void Steam(Dictionary<string, Jogo> r) {
        string s = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
        if (s == null) return;
        s = s.Replace('/', '\\');
        var libs = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { s };
        string vdf = Path.Combine(s, @"steamapps\libraryfolders.vdf");
        if (File.Exists(vdf)) foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\"")) libs.Add(m.Groups[1].Value.Replace(@"\\", @"\"));
        foreach (string l in libs) {
            string d = Path.Combine(l, "steamapps"); if (!Directory.Exists(d)) continue;
            foreach (string f in Directory.GetFiles(d, "appmanifest_*.acf")) {
                string t = File.ReadAllText(f);
                string id = Regex.Match(t, "\"appid\"\\s+\"(\\d+)\"").Groups[1].Value, n = Regex.Match(t, "\"name\"\\s+\"([^\"]+)\"").Groups[1].Value;
                if (id == "" || n == "" || id == "228980") continue;
                string pj = Regex.Match(t, "\"installdir\"\\s+\"([^\"]+)\"").Groups[1].Value;
                r[n] = new Jogo { Nome = n, Abrir = "steam://rungameid/" + id, Steam = true, Pasta = pj == "" ? null : Path.Combine(d, "common", pj), Capa = ArteSteam(s, id, "library_600x900.jpg", "library_capsule.jpg"), Fundo = ArteSteam(s, id, "library_hero.jpg"), Logo = ArteSteam(s, id, "logo.png") };
            }
        }
    }

    // Jogos escolhidos um a um nos Ajustes: cada um é um atalho na pasta "jogos" do programa.
    static void Avulsos(Dictionary<string, Jogo> r) {
        if (!Directory.Exists(Config.Avulsos)) return; dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        foreach (string a in Directory.GetFiles(Config.Avulsos, "*.lnk")) {
            string nome = Path.GetFileNameWithoutExtension(a); if (r.ContainsKey(nome)) continue; dynamic k = sh.CreateShortcut(a); string alvo = (string)k.TargetPath, args = (string)k.Arguments;
            if (File.Exists(alvo)) r[nome] = new Jogo { Nome = nome, Abrir = a, Exe = alvo, Args = args, TemArgs = !string.IsNullOrEmpty(args), Avulso = true };
        }
    }

    static string ArteSteam(string s, string id, params string[] nomes) {
        string d = Path.Combine(s, @"appcache\librarycache\" + id); if (!Directory.Exists(d)) return null;
        foreach (string n in nomes) { string f = Directory.GetFiles(d, n, SearchOption.AllDirectories).FirstOrDefault(); if (f != null) return f; } return null;
    }

    static void Atalhos(Dictionary<string, Jogo> r, List<string> pastas) {
        dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        foreach (var loc in Locais) {
            string dir = Environment.GetFolderPath(loc); if (!Directory.Exists(dir)) continue;
            string[] arqs; try { arqs = Directory.GetFiles(dir, "*.lnk", SearchOption.AllDirectories); } catch { continue; }
            foreach (string a in arqs) {
                string alvo, args;
                try { dynamic k = sh.CreateShortcut(a); alvo = (string)k.TargetPath; args = (string)k.Arguments; } catch { continue; }
                if (!alvo.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || !File.Exists(alvo)) continue;
                if (Path.GetFileName(alvo).StartsWith("unins", StringComparison.OrdinalIgnoreCase)) continue;
                if (!pastas.Any(p => Dentro(alvo, p))) continue;
                string nome = Regex.Replace(Path.GetFileNameWithoutExtension(a), @"( - Atalho| - Shortcut)( \(\d+\))?$", "");
                Match m = Regex.Match(alvo, @"\\Jogos\\PC\\([^\\]+)\\", RegexOptions.IgnoreCase);
                if (m.Success && m.Groups[1].Value != "Riot Games") nome = m.Groups[1].Value;
                bool ta = !string.IsNullOrEmpty(args);
                Jogo velho; if (r.TryGetValue(nome, out velho) && (velho.TemArgs || velho.Exe == null || !ta)) continue;
                r[nome] = new Jogo { Nome = nome, Abrir = a, Exe = alvo, Args = args, TemArgs = ta };
            }
        }
    }
}

// Artes públicas da loja da Steam, escolhidas só quando o nome bate.
static class ArtesSteam {
    const string Base = "https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/";
    static string Limpo(string n) { n = Regex.Replace(n.ToLowerInvariant(), @"[™®©'’]", ""); n = Regex.Replace(n, @"\b(remake|the final cut|directors cut|definitive edition|deluxe edition|complete edition|game of the year edition|goty)\b", ""); return Regex.Replace(n, @"[^\p{L}\p{Nd}]+", ""); }
    static byte[] Pegar(string url) {
        System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12; var q = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(url); q.Timeout = 12000; q.ReadWriteTimeout = 12000;
        using (var r = q.GetResponse()) using (var s = r.GetResponseStream()) using (var m = new MemoryStream()) { var b = new byte[65536]; int n; while ((n = s.Read(b, 0, b.Length)) > 0) { m.Write(b, 0, n); if (m.Length > 15000000) throw new Exception("arquivo grande demais"); } return m.ToArray(); }
    }
    static bool Imagem(byte[] b, bool png) { return b.Length > 1000 && (png ? b[0] == 0x89 && b[1] == 0x50 : b[0] == 0xFF && b[1] == 0xD8); }
    static void Guardar(string id, IEnumerable<string> nomes, string destino, bool png) {
        if (File.Exists(destino)) return;
        foreach (string n in nomes.Where(x => !string.IsNullOrEmpty(x) && Regex.IsMatch(x, @"^[\w./-]+$") && !x.Contains("..")).Distinct()) try { byte[] b = Pegar(Base + id + "/" + n); if (!Imagem(b, png)) continue; File.WriteAllBytes(destino, b); return; } catch (System.Net.WebException e) { if (e.Response == null) throw; }
    }
    public static bool Baixar(Jogo j, string pasta) {
        var js = new JavaScriptSerializer(); string id = j.Steam ? Regex.Match(j.Abrir, @"\d+$").Value : null;
        if (id == null) {
            dynamic r = js.DeserializeObject(Encoding.UTF8.GetString(Pegar("https://store.steampowered.com/api/storesearch/?l=english&cc=US&term=" + Uri.EscapeDataString(Regex.Replace(j.Nome, @"\s+remake$", "", RegexOptions.IgnoreCase)))));
            string alvo = Limpo(j.Nome); foreach (dynamic i in r["items"]) if (Limpo((string)i["name"]) == alvo) { id = Convert.ToString(i["id"]); break; }
            if (id == null) return false;
        }
        string pedido = "{\"ids\":[{\"appid\":" + id + "}],\"context\":{\"language\":\"english\",\"country_code\":\"US\"},\"data_request\":{\"include_assets\":true}}";
        dynamic d = js.DeserializeObject(Encoding.UTF8.GetString(Pegar("https://api.steampowered.com/IStoreBrowseService/GetItems/v1/?input_json=" + Uri.EscapeDataString(pedido))));
        var a = (Dictionary<string, object>)d["response"]["store_items"][0]["assets"]; Func<string, string> v = k => a.ContainsKey(k) ? a[k] as string : null;
        Directory.CreateDirectory(pasta); string b = Path.Combine(pasta, string.Join("", j.Nome.Split(Path.GetInvalidFileNameChars())));
        Guardar(id, new[] { v("library_capsule_2x"), v("library_capsule") }, b + ".jpg", false); Guardar(id, new[] { v("library_hero_2x"), v("library_hero") }, b + "-fundo.jpg", false);
        var ps = new[] { "library_hero", "library_capsule", "header", "main_capsule" }.Select(k => v(k)).Where(x => x != null && x.Contains("/")).Select(x => x.Split('/')[0] + "/").ToList(); ps.Insert(0, "");
        Guardar(id, ps.SelectMany(x => new[] { x + "logo_2x.png", x + "logo.png" }), b + "-logo.png", true); return File.Exists(b + ".jpg");
    }
}

partial class Janela : Window {
    enum Modo { Menu, Jogo }
    const ushort CIMA = 1, BAIXO = 2, ESQ = 4, DIR = 8, START = 0x10, BACK = 0x20, LB = 0x100, RB = 0x200, A = 0x1000, B = 0x2000, X = 0x4000, Y = 0x8000;
    readonly string dir = AppDomain.CurrentDomain.BaseDirectory;
    readonly JavaScriptSerializer js = new JavaScriptSerializer();
    readonly HashSet<string> favs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, long> recentes = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
    readonly List<Jogo> jogos; Jogo sel; readonly Border tinta = new Border { IsHitTestVisible = false, Visibility = Visibility.Hidden };
    readonly Cena cena = new Cena(false), cristais = new Cena(true); readonly Image heroi = new Image { Stretch = Stretch.UniformToFill, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    readonly Grid corpo = new Grid { Margin = new Thickness(0, 78, 0, 46) };
    readonly TextBlock relogio = Texto("", 24, "#DCDEDF"), status = Texto("", 19, "#8F98A0");
    readonly Button[] abas = new Button[2]; readonly Style bt = Estilo("#D0253240", "#D02B3B4C"), btJogar = Estilo("#3F9E2C", "#6CC644"), btAba = Estilo("#00000000", "#00000000"), btCapa = Estilo("#00000000", "#00000000");
    const string FONTE = "Segoe UI Variable Display, Segoe UI";
    StackPanel dicas; ContentControl logo, etiqueta; TextBlock info, txtFav; Button jogar; Panel lista; string filtro = "Todos"; TextBox busca; WrapPanel grade;
    public static bool Mudo; readonly bool som, comAbertura; readonly System.Media.SoundPlayer bipe = Bipe(1319, 1760, .03), confirma = Bipe(784, 1568, .12);
    Modo modo = Modo.Menu; int aba; Process atual; DateTime ultimo = DateTime.UtcNow;
    ushort antes; uint indicePad = 99; DateTime proxBusca = DateTime.MinValue, comboDesde = DateTime.MaxValue, proxRepete;

    public Janela() {
        var cfg = Config.Ler(); lido = Config.Mudou; string titulo = cfg.ContainsKey("titulo") ? (string)cfg["titulo"] : "PRISMA!";
        som = !Mudo && !(cfg.ContainsKey("som") && cfg["som"] is bool && !(bool)cfg["som"]);
        comAbertura = !Mudo && !(cfg.ContainsKey("abertura") && cfg["abertura"] is bool && !(bool)cfg["abertura"]);
        animar = !(cfg.ContainsKey("animacoes") && cfg["animacoes"] is bool && !(bool)cfg["animacoes"]);
        jogos = Biblioteca.Buscar(Config.Lista(cfg, "pastas"), Config.Lista(cfg, "ignorar"), Path.Combine(dir, "capas"));
        foreach (Jogo j in jogos) Vestir(j);
        var d = Ler(Path.Combine(Config.Dados, "dados.json")); foreach (string f in Lista(d, "favoritos")) favs.Add(f);
        if (d.ContainsKey("recentes")) foreach (var kv in (Dictionary<string, object>)d["recentes"]) recentes[kv.Key] = Convert.ToInt64(kv.Value);
        foreach (var kv in Rede.Jogados()) { long z; if (!recentes.TryGetValue(kv.Key, out z) || z < kv.Value) recentes[kv.Key] = kv.Value; }
        baixar = !(cfg.ContainsKey("baixarArtes") && cfg["baixarArtes"] is bool && !(bool)cfg["baixarArtes"]); pastas = Config.Lista(cfg, "pastas"); ignorar = Config.Lista(cfg, "ignorar");
        if (d.ContainsKey("tentativas")) foreach (var kv in (Dictionary<string, object>)d["tentativas"]) tentativas[kv.Key] = Convert.ToInt64(kv.Value);
        semMusica = d.ContainsKey("semMusica") && d["semMusica"] is bool && (bool)d["semMusica"]; LigarMusica(cfg);
        sel = Ordem().FirstOrDefault();

        Title = titulo; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; Background = Brushes.Black; UseLayoutRounding = true;
        FontFamily = new FontFamily(FONTE); Foreground = P("#DCDEDF");
        var fundo = new Grid { Background = Grad(90, "#01020A", 0, "#050B28", .5, "#0B2560", .74, "#020514", 1) };
        cena.V.Margin = new Thickness(210, -84, -130, 84); fundo.Children.Add(tinta); fundo.Children.Add(cena.V);
        // A arte ocupa a parte de cima e se dissolve na névoa; os cristais passam pela frente dela.
        var area = new Grid(); area.RowDefinitions.Add(new RowDefinition { Height = new GridLength(76, GridUnitType.Star) }); area.RowDefinitions.Add(new RowDefinition { Height = new GridLength(24, GridUnitType.Star) });
        area.Children.Add(new Border { ClipToBounds = true, Child = heroi, OpacityMask = Grad(90, "#FFFFFFFF", 0, "#FFFFFFFF", .58, "#00FFFFFF", 1) }); fundo.Children.Add(area);
        fundo.Children.Add(new Border { IsHitTestVisible = false, Background = Grad(0, "#E8121820", 0, "#90121820", .26, "#00121820", .52, "#00121820", 1) });
        fundo.Children.Add(new Border { IsHitTestVisible = false, Background = Grad(90, "#00050609", .55, "#B0050609", 1) }); fundo.Children.Add(cristais.V);

        var tela = new Grid { Width = 1920, Height = 1080 }; telaBase = tela; corpo.RenderTransform = desliza; tela.Children.Add(corpo);
        // barra de título e abas
        var barra = new DockPanel { LastChildFill = false }; if (Gema != null) Icon = Gema; var gema = new Image { Source = Gema, Height = 40, Margin = new Thickness(28, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center }; RenderOptions.SetBitmapScalingMode(gema, BitmapScalingMode.HighQuality); barra.Children.Add(gema); barra.Children.Add(Titulo(titulo, 28, new Thickness(8, 19, 36, 0)));
        string[] nomes = { "INÍCIO", "BIBLIOTECA" };
        for (int i = 0; i < abas.Length; i++) { int n = i; abas[i] = Botao(btAba, Texto(nomes[i], 20, "#DCDEDF"), new Thickness(22, 0, 22, 0)); abas[i].Height = 72; abas[i].Margin = new Thickness(0, 0, 6, 0); abas[i].Focusable = false; abas[i].Click += delegate { Mostrar(n); }; barra.Children.Add(abas[i]); }
        relogio.Margin = new Thickness(0, 0, 34, 0); DockPanel.SetDock(relogio, Dock.Right); var fig = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"); Action<string, string, Action> canto = (ic, n, f) => { var b = Botao(btAba, new TextBlock { Text = ic, FontFamily = fig, FontSize = 22, Foreground = P("#C4CBD3") }, new Thickness(18, 0, 18, 0)); b.Height = 72; b.Focusable = false; b.ToolTip = n; System.Windows.Automation.AutomationProperties.SetName(b, n); b.Click += delegate { f(); }; DockPanel.SetDock(b, Dock.Right); barra.Children.Add(b); };
        canto("\uE8BB", "Fechar o PRISMA!", Close); canto("\uE713", "Ajustes", AbrirAjustes); barra.Children.Add(relogio);
        tela.Children.Add(new Border { Height = 72, VerticalAlignment = VerticalAlignment.Top, Background = P("#E8171A21"), Child = barra }); tela.Children.Add(traco);
        var pe = new DockPanel { LastChildFill = false, Margin = new Thickness(30, 0, 30, 0) }; pe.Children.Add(status);
        dicas = new StackPanel { Orientation = Orientation.Horizontal }; DockPanel.SetDock(dicas, Dock.Right); Dica(dicas, "A", "#59BF40", "Abrir"); Dica(dicas, "X", "#1A9FFF", "Favorito"); Dica(dicas, "Y", "#FFC83D", "Música"); Dica(dicas, "LB RB", "#8F98A0", "Trocar aba"); Dica(dicas, "START", "#8F98A0", "Ajustes"); Dica(dicas, "BACK+START", "#8F98A0", "Segure para voltar ao menu"); pe.Children.Add(dicas);
        tela.Children.Add(new Border { Height = 44, VerticalAlignment = VerticalAlignment.Bottom, Background = P("#F0171A21"), Child = pe });
        fundo.Children.Add(new Viewbox { Child = tela }); Content = fundo;

        PreviewKeyDown += Teclado; Closed += delegate { Salvar(); }; Loaded += delegate { if (ShowActivated) Activate(); Mostrar(0); if (comAbertura) Abrir_(); if (!Mudo) Procurar(); }; Activated += delegate { if (IsLoaded && !Mudo) { if (lido != Config.Mudou) Recarregar(); Procurar(); } };
        var t = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(16) }; t.Tick += delegate { Ciclo(); }; t.Start();
    }

    // ---------- peças visuais ----------
    static Color Cor(string h) { return (Color)ColorConverter.ConvertFromString(h); }
    static Brush P(string h) { var b = new SolidColorBrush(Cor(h)); b.Freeze(); return b; }
    static Brush Grad(double ang, params object[] c) { var g = new GradientStopCollection(); for (int i = 0; i < c.Length; i += 2) g.Add(new GradientStop(Cor((string)c[i]), Convert.ToDouble(c[i + 1]))); return new LinearGradientBrush(g, ang); }
    static TextBlock Texto(string t, double tam, string cor) { return new TextBlock { Text = t, FontSize = tam, Foreground = P(cor), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis }; }
    static Border Relevo(UIElement f, string cor, bool alto) { return new Border { Background = P(cor), CornerRadius = new CornerRadius(alto ? 8 : 4), Child = f }; }
    public static Style Estilo(string baixo, string cima) {
        return (Style)XamlReader.Parse(@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>
<Setter Property='FocusVisualStyle' Value='{x:Null}'/><Setter Property='Cursor' Value='Hand'/><Setter Property='HorizontalContentAlignment' Value='Center'/><Setter Property='RenderTransformOrigin' Value='.5,.5'/>
<Setter Property='Background'><Setter.Value><LinearGradientBrush StartPoint='0,0' EndPoint='1,1'><GradientStop Color='" + cima + @"' Offset='0'/><GradientStop Color='" + baixo + @"' Offset='1'/></LinearGradientBrush></Setter.Value></Setter>
<Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'><Grid>
<Border CornerRadius='5' Background='{TemplateBinding Background}'/><Border x:Name='v' CornerRadius='5' Background='#18FFFFFF' Visibility='Hidden'/>
<ContentPresenter Margin='{TemplateBinding Padding}' HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='Center'/>
<Border x:Name='f' CornerRadius='5' BorderBrush='White' BorderThickness='2.5' Visibility='Hidden'/></Grid>
<ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='v' Property='Visibility' Value='Visible'/></Trigger>
<Trigger Property='IsFocused' Value='True'><Setter TargetName='f' Property='Visibility' Value='Visible'/><Setter TargetName='v' Property='Visibility' Value='Visible'/><Setter Property='RenderTransform'><Setter.Value><ScaleTransform ScaleX='1.02' ScaleY='1.02'/></Setter.Value></Setter></Trigger></ControlTemplate.Triggers>
</ControlTemplate></Setter.Value></Setter></Style>");
    }
    static Button Botao(Style s, object c, Thickness p) { return new Button { Style = s, Content = c, Padding = p }; }
    static Border Etiqueta(string t) { return new Border { CornerRadius = new CornerRadius(3), Background = P("#CC2A475E"), Padding = new Thickness(9, 2, 9, 4), HorizontalAlignment = HorizontalAlignment.Left, Child = Texto(t, 16, "#8FD0F8") }; }
    static void Dica(StackPanel s, string b, string c, string t) {
        s.Children.Add(new Border { Background = P(c), CornerRadius = new CornerRadius(13), Height = 26, MinWidth = 26, Padding = new Thickness(7, 0, 7, 0), Margin = new Thickness(24, 0, 8, 0), Child = new TextBlock { Text = b, FontSize = 15, FontWeight = FontWeights.Bold, Foreground = P("#171A21"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } }); s.Children.Add(Texto(t, 18, "#B8BCBF"));
    }
    static FrameworkElement Titulo(string t, double tam, Thickness m) {
        return new TextBlock { Text = t, FontSize = tam, FontWeight = FontWeights.Bold, Foreground = Brushes.White, TextWrapping = TextWrapping.Wrap, MaxWidth = 740, HorizontalAlignment = HorizontalAlignment.Left, LineHeight = tam * 1.1, LineStackingStrategy = LineStackingStrategy.BlockLineHeight, Margin = m, IsHitTestVisible = false, Effect = tam < 50 ? null : new System.Windows.Media.Effects.DropShadowEffect { Color = Colors.Black, BlurRadius = 24, ShadowDepth = 2, Opacity = .6 } };
    }
    // Capa provisória: facetas azuis com o ícone do jogo.
    static ImageSource Arte(ImageSource icone, string texto) { return Arte(icone, texto, null); }
    static ImageSource Arte(ImageSource icone, string texto, Color? tom) {
        var v = new DrawingVisual(); using (var d = v.RenderOpen()) {
            var r = new Random(texto.Length * 7 + texto[0]); int nx = 3, ny = 5; var p = new Point[nx + 1, ny + 1];
            for (int i = 0; i <= nx; i++) for (int j = 0; j <= ny; j++) p[i, j] = new Point(i * 400.0 / nx + (i % nx == 0 ? 0 : r.Next(-45, 45)), j * 120 + (j % ny == 0 ? 0 : r.Next(-40, 40)));
            for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++) for (int k = 0; k < 2; k++) {
                var c = Color.FromRgb((byte)(10 + r.Next(26) + (ny - j) * 5), (byte)(30 + r.Next(34) + (ny - j) * 13), (byte)(92 + r.Next(50) + (ny - j) * 17)); if (tom.HasValue) { double f = .1 + r.NextDouble() * .16 + (ny - j) * .055; c = Color.FromRgb((byte)(tom.Value.R * f), (byte)(tom.Value.G * f), (byte)(tom.Value.B * f)); } var b = new SolidColorBrush(c); var s = new StreamGeometry();
                using (var q = s.Open()) { q.BeginFigure(p[i, j], true, true); q.LineTo(p[i + 1, j + 1], true, false); q.LineTo(k == 0 ? p[i + 1, j] : p[i, j + 1], true, false); } d.DrawGeometry(b, new Pen(b, 1), s);
            }
            if (icone != null) { d.PushClip(new RectangleGeometry(new Rect(85, 140, 230, 230), 26, 26)); d.DrawImage(icone, new Rect(85, 140, 230, 230)); d.Pop(); }
            var t = new FormattedText(texto, System.Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(new FontFamily(FONTE), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal), 34, Brushes.White) { MaxTextWidth = 360, TextAlignment = TextAlignment.Center }; d.DrawText(t, new Point(20, 430));
        }
        var im = new RenderTargetBitmap(400, 600, 96, 96, PixelFormats.Pbgra32); im.Render(v); im.Freeze(); return im;
    }
    public static ImageSource Carregar(string c, int larg) {
        if (c == null) return null;
        try { var bi = new BitmapImage(); bi.BeginInit(); bi.CacheOption = BitmapCacheOption.OnLoad; bi.DecodePixelWidth = larg; bi.UriSource = new Uri(c); bi.EndInit(); bi.Freeze(); return bi; } catch { return null; }
    }
    static System.Media.SoundPlayer Bipe(double f1, double f2, double dur) {
        int hz = 22050, n = (int)(hz * dur * 2); return Onda(hz, n, t => { int i = (int)Math.Round(t * hz); double f = i < n / 2 ? f1 : f2; return Math.Sin(2 * Math.PI * f * t) * 1800 * Math.Min(1, Math.Min(i, n - i) / 200.0) * (1 - .6 * i / n); });
    }
    static System.Media.SoundPlayer Onda(int hz, int n, Func<double, double> f) {
        var ms = new MemoryStream(); var w = new BinaryWriter(ms);
        w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n * 2); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(hz); w.Write(hz * 2); w.Write((short)2); w.Write((short)16); w.Write(Encoding.ASCII.GetBytes("data")); w.Write(n * 2);
        for (int i = 0; i < n; i++) w.Write((short)Math.Max(-32000, Math.Min(32000, f((double)i / hz)))); ms.Position = 0; var p = new System.Media.SoundPlayer(ms); p.Load(); return p;
    }
    void Tocar(System.Media.SoundPlayer p) { if (som && modo == Modo.Menu && IsLoaded) try { p.Play(); } catch { } }

    Dictionary<string, object> Ler(string n) {
        try { return js.Deserialize<Dictionary<string, object>>(File.ReadAllText(Path.Combine(dir, n), Encoding.UTF8)) ?? new Dictionary<string, object>(); }
        catch { return new Dictionary<string, object>(); }
    }
    static List<string> Lista(Dictionary<string, object> d, string k) { return d.ContainsKey(k) && d[k] is IEnumerable ? ((IEnumerable)d[k]).Cast<object>().Select(o => o.ToString()).ToList() : new List<string>(); }
    void Salvar() {
        if (Mudo) return; // o teste não mexe nos dados de verdade
        try { File.WriteAllText(Path.Combine(Config.Dados, "dados.json"), js.Serialize(new Dictionary<string, object> { { "favoritos", favs.ToArray() }, { "recentes", recentes }, { "tentativas", tentativas }, { "semMusica", semMusica } }), Encoding.UTF8); }
        catch (Exception e) { status.Text = "Não consegui salvar: " + e.Message; }
    }

    static void Vestir(Jogo j) { j.FundoIm = null; j.Imagem = Carregar(j.Capa, 500); if (j.Imagem == null) { j.Icone = j.Exe == null ? null : Nativo.Icone(j.Exe); j.Imagem = Arte(j.Icone, j.Nome); } }

    // Procura jogos instalados ou removidos e busca as artes que faltam, sem travar a tela.
    DateTime lido;
    // Os Ajustes mudaram enquanto o menu estava aberto.
    void Recarregar() {
        lido = Config.Mudou; var cfg = Config.Ler(); pastas = Config.Lista(cfg, "pastas"); ignorar = Config.Lista(cfg, "ignorar");
        ultimaBusca = DateTime.MinValue; if (modo == Modo.Menu) Mostrar(aba);
    }
    void Procurar() {
        if (procurando || (DateTime.UtcNow - ultimaBusca).TotalSeconds < 20) return; procurando = true;
        string dc = Path.Combine(dir, "capas"); var quando = new Dictionary<string, long>(tentativas);
        var th = new Thread(delegate() {
            List<Jogo> achados = null; var feitas = new List<string>();
            try {
                achados = Biblioteca.Buscar(pastas, ignorar, dc); Dispatcher.Invoke(new Action(delegate { Aplicar(achados); }));
                long z; if (baixar) foreach (Jogo j in achados.Where(x => x.Capa == null || x.Fundo == null)) {
                    if (quando.TryGetValue(j.Nome, out z) && (DateTime.UtcNow - new DateTime(z, DateTimeKind.Utc)).TotalDays < 7) continue;
                    try { ArtesSteam.Baixar(j, dc); feitas.Add(j.Nome); } catch (Exception e) { Console.WriteLine("Arte de " + j.Nome + ": " + e.Message); }
                }
                if (feitas.Count > 0) achados = Biblioteca.Buscar(pastas, ignorar, dc);
            } catch (Exception e) { Console.WriteLine("Busca: " + e.Message); }
            try { Dispatcher.BeginInvoke(new Action(delegate { procurando = false; ultimaBusca = DateTime.UtcNow; foreach (string n in feitas) tentativas[n] = DateTime.UtcNow.Ticks; if (feitas.Count > 0) { Salvar(); if (achados != null) Aplicar(achados); } })); } catch { }
        }) { IsBackground = true }; th.SetApartmentState(ApartmentState.STA); th.Start();
    }
    void Aplicar(List<Jogo> novos) {
        Func<Jogo, string> chave = j => j.Nome + "|" + j.Abrir + "|" + j.Capa + "|" + j.Fundo + "|" + j.Logo;
        if (new HashSet<string>(jogos.Select(chave)).SetEquals(novos.Select(chave))) return;
        var velhos = jogos.ToDictionary(chave); string nome = sel == null ? null : sel.Nome; jogos.Clear();
        foreach (Jogo j in novos) { Jogo v; if (velhos.TryGetValue(chave(j), out v)) jogos.Add(v); else { Vestir(j); jogos.Add(j); } }
        sel = jogos.FirstOrDefault(j => j.Nome == nome) ?? Ordem().FirstOrDefault(); if (IsLoaded && modo == Modo.Menu && !(Keyboard.FocusedElement is TextBox)) Mostrar(aba);
    }

    // Descobre a cor mais marcante de uma imagem: agrupa os pixels por tom e dá peso aos vivos.
    public static Color CorDaArte(ImageSource im) {
        var neutra = Color.FromRgb(150, 172, 196); var b = im as BitmapSource; if (b == null) return neutra;
        double f = 64.0 / Math.Max(b.PixelWidth, b.PixelHeight); var q = new FormatConvertedBitmap(new TransformedBitmap(b, new ScaleTransform(f, f)), PixelFormats.Bgra32, null, 0);
        int w = q.PixelWidth, h = q.PixelHeight; var px = new byte[w * h * 4]; q.CopyPixels(px, w * 4, 0); var peso = new double[24]; double total = 0;
        for (int i = 0; i < px.Length; i += 4) { double t, sat, v; Hsv(px[i + 2], px[i + 1], px[i], out t, out sat, out v); if (px[i + 3] < 128) continue; total++; if (sat < .2 || v < .15) continue; peso[(int)(t / 15) % 24] += sat * sat * v; }
        int m = 0; double melhor = 0, x = 0, y = 0; for (int i = 0; i < 24; i++) { double soma = peso[i] + (peso[(i + 1) % 24] + peso[(i + 23) % 24]) * .6; if (soma > melhor) { melhor = soma; m = i; } }
        if (total == 0 || melhor / total < .012) return neutra; // arte quase sem cor
        for (int d = -1; d <= 1; d++) { double a = (m + d) * 15 + 7.5, p = peso[(m + d + 24) % 24]; x += Math.Cos(a * Math.PI / 180) * p; y += Math.Sin(a * Math.PI / 180) * p; }
        return DeHsv((Math.Atan2(y, x) * 180 / Math.PI + 360) % 360, Math.Min(.92, .72 + melhor / total), .97);
    }
    static void Hsv(double r, double g, double b, out double t, out double s, out double v) {
        double mx = Math.Max(r, Math.Max(g, b)), d = mx - Math.Min(r, Math.Min(g, b)); v = mx / 255; s = mx == 0 ? 0 : d / mx; t = d == 0 ? 0 : mx == r ? 60 * ((g - b) / d) : mx == g ? 60 * ((b - r) / d + 2) : 60 * ((r - g) / d + 4); if (t < 0) t += 360;
    }
    static Color DeHsv(double t, double s, double v) { Func<double, byte> f = n => { double z = (n + t / 60) % 6; return (byte)(255 * (v - v * s * Math.Max(0, Math.Min(Math.Min(z, 4 - z), 1)))); }; return Color.FromRgb(f(5), f(3), f(1)); }
    // A mesma cor vai para os cristais e para a névoa.
    Color? pintada; double[] corAgora;
    void Pintar(Color cor) {
        if (pintada == cor) return; pintada = cor; if (corAgora != null && IsLoaded && animar) return;
        corAgora = new double[] { cor.R, cor.G, cor.B }; AplicarCor(cor);
    }
    void AplicarCor(Color cor) {
        cena.Tingir(cor); cristais.Tingir(cor); traco.Background = new SolidColorBrush(cor); tinta.Visibility = Visibility.Visible;
        tinta.Background = Grad(90, "#020204", 0, Escuro(cor, .12), .5, Escuro(cor, .36), .76, "#030306", 1);
    }
    void QuadroCor(double dt) {
        if (corAgora == null || !pintada.HasValue) return; Color a = pintada.Value; double[] v = { a.R, a.G, a.B }; double falta = 0; for (int i = 0; i < 3; i++) falta = Math.Max(falta, Math.Abs(v[i] - corAgora[i])); if (falta == 0) return;
        double k = Math.Min(1, dt * 8); for (int i = 0; i < 3; i++) corAgora[i] = falta < 3 ? v[i] : corAgora[i] + (v[i] - corAgora[i]) * k; AplicarCor(Color.FromRgb((byte)corAgora[0], (byte)corAgora[1], (byte)corAgora[2]));
    }

    // ---------- troca de aba ----------
    readonly Border traco = new Border { Height = 4, CornerRadius = new CornerRadius(2), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false };
    readonly TranslateTransform desliza = new TranslateTransform(); List<UIElement> cartoes = new List<UIElement>(); bool animar = true; double tAba = 9, tracoX, tracoL; int dirAba = 1; Grid telaBase;
    static double Suave(double t) { t = Math.Max(0, Math.Min(1, t)); return 1 - Math.Pow(1 - t, 3); }
    void QuadroAba(double dt) {
        if (abas[aba].ActualWidth > 0) {
            double x = abas[aba].TranslatePoint(new Point(0, 0), telaBase).X, l = abas[aba].ActualWidth, k = tracoL == 0 || !animar ? 1 : Math.Min(1, dt * 13); tracoX += (x - tracoX) * k; tracoL += (l - tracoL) * k; traco.Margin = new Thickness(tracoX, 68, 0, 0); traco.Width = tracoL;
        }
        if (tAba >= 2) return; if (!congelada) tAba += dt; double a = Suave(tAba / .38); desliza.X = dirAba * 150 * (1 - a); corpo.Opacity = Suave(tAba / .25);
        for (int i = 0; i < cartoes.Count; i++) cartoes[i].Opacity = Suave((tAba - .06 - i * .028) / .24);
        if (tAba > .4 + cartoes.Count * .028) { tAba = 9; desliza.X = 0; corpo.Opacity = 1; foreach (UIElement u in cartoes) u.Opacity = 1; }
    }

    // ---------- entrada no jogo ----------
    Grid saida; Cena cenaSaida; double tSaida; Action aoSair; Image arteSaida; FrameworkElement logoSaida; Border linhaSaida, preto; static System.Media.SoundPlayer somSaida;
    void Lancar(string nome, ImageSource arte, ImageSource marca, Color cor, Action depois) {
        if (!animar) { depois(); return; }
        saida = new Grid { Background = Grad(90, "#020204", 0, Escuro(cor, .14), .5, Escuro(cor, .42), .76, "#030306", 1) }; aoSair = depois; tSaida = 0;
        arteSaida = new Image { Source = arte, Stretch = Stretch.UniformToFill, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, RenderTransformOrigin = new Point(.5, .5) }; saida.Children.Add(new Border { ClipToBounds = true, Child = arteSaida });
        saida.Children.Add(new Border { Background = P("#8C000000") }); cenaSaida = new Cena(arte != null); cenaSaida.Tingir(cor); saida.Children.Add(cenaSaida.V);
        var t = new Grid { Width = 1920, Height = 1080 }; var meio = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        logoSaida = marca != null ? new Image { Source = marca, MaxWidth = 760, MaxHeight = 380 } : Titulo(nome, 110, new Thickness(0)); var tx = logoSaida as TextBlock; if (tx != null) { tx.MaxWidth = 1500; tx.TextAlignment = TextAlignment.Center; } logoSaida.HorizontalAlignment = HorizontalAlignment.Center; logoSaida.RenderTransformOrigin = new Point(.5, .5);
        linhaSaida = new Border { Height = 5, CornerRadius = new CornerRadius(3), Background = new SolidColorBrush(cor), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 54, 0, 0) }; meio.Children.Add(logoSaida); meio.Children.Add(linhaSaida); t.Children.Add(meio); saida.Children.Add(new Viewbox { Child = t });
        preto = new Border { Background = Brushes.Black }; saida.Children.Add(preto); ((Grid)Content).Children.Add(saida); QuadroSaida(0);
        if (som) try { if (somSaida == null) somSaida = SomEntrada(); somSaida.Play(); } catch { }
    }
    void QuadroSaida(double dt) {
        if (!congelada) tSaida += dt; double t = tSaida, a = Suave(t / .35), m = Math.Max(0, Math.Min(1, t / 1.45)); saida.Opacity = a;
        double z = 1.02 + .16 * m * m; arteSaida.RenderTransform = new ScaleTransform(z, z); z = .86 + .14 * Suave(t / .6) + .1 * m * m; logoSaida.RenderTransform = new ScaleTransform(z, z);
        cenaSaida.Recuo = -5.8 * m * m; cenaSaida.Quadro(dt); linhaSaida.Width = 520 * Suave((t - .15) / .9); preto.Opacity = Math.Max(0, Math.Min(1, (t - 1.1) / .35));
        if (t >= 1.5) { Action f = aoSair; FecharSaida(); if (f != null) f(); }
    }
    void FecharSaida() { if (saida == null) return; ((Grid)Content).Children.Remove(saida); saida = null; cenaSaida = null; aoSair = null; }
    static System.Media.SoundPlayer SomEntrada() {
        double[] f = { 440, 554.37, 659.25, 880, 1318.5 }; int hz = 44100;
        return Onda(hz, (int)(hz * 1.5), t => { double v = Math.Sin(2 * Math.PI * (70 + 60 * t) * t) * Math.Min(1, t / .8) * Math.Min(1, (1.5 - t) / .4) * 1.6; for (int i = 0; i < 5; i++) { double u = t - i * .085; if (u > 0) v += Math.Sin(2 * Math.PI * f[i] * u) * Math.Exp(-u * 4) * Math.Min(1, u * 200) * Math.Min(1, (1.5 - t) / .2); } return v * 1500; });
    }

    // Fundo de cristais com a placa 3D, usado em Apps e em Controlar o PC.
    void Placa(ImageSource im, Color cor) { heroi.Source = null; cristais.V.Visibility = Visibility.Hidden; cena.V.Visibility = Visibility.Visible; Pintar(cor); cena.Itens(new[] { im }, 0); }

    // ---------- música ----------
    Ambiente ambiente; bool semMusica; volatile bool spotify; DateTime proxSpotify = DateTime.MinValue;
    void LigarMusica(Dictionary<string, object> cfg) {
        if (Mudo || cfg.ContainsKey("musica") && cfg["musica"] is bool && !(bool)cfg["musica"]) return; double v = .35; try { if (cfg.ContainsKey("volumeMusica")) v = Convert.ToDouble(cfg["volumeMusica"]); } catch { }
        var a = new Ambiente(v); string pasta = Path.Combine(dir, "sons");
        ThreadPool.QueueUserWorkItem(delegate { try { string f = Ambiente.Arquivo(pasta); Dispatcher.BeginInvoke(new Action(delegate { a.Abrir(f); ambiente = a; })); } catch (Exception e) { Console.WriteLine("Música: " + e.Message); } });
    }
    void QuadroMusica() {
        if (ambiente == null) return; bool aqui = modo == Modo.Menu && IsActive && WindowState != WindowState.Minimized;
        if (aqui && DateTime.UtcNow > proxSpotify) { proxSpotify = DateTime.UtcNow.AddSeconds(3); ThreadPool.QueueUserWorkItem(delegate { spotify = Ambiente.SpotifyTocando(); }); }
        ambiente.Quadro(aqui && !semMusica && !spotify && saida == null && (intro == null || tIntro > 1.6));
    }
    void AlternarMusica() { semMusica = !semMusica; Salvar(); status.Text = ambiente == null ? "Música desligada no config.json" : semMusica ? "Música desligada" : spotify ? "Música ligada, mas esperando o Spotify parar" : "Música ligada"; }

    // ---------- abertura ----------
    Grid intro; Cena cenaIntro; Image gemaIntro; Grid nomeIntro; readonly TextBlock[] letras = new TextBlock[4]; static System.Media.SoundPlayer somIntro; Border brilho; double tIntro; bool congelada = false; // só a versão de teste congela as animações
    void Abrir_() {
        cenaIntro = new Cena(false); intro = new Grid { Background = Grad(90, "#01020A", 0, "#050B28", .5, "#0B2560", .76, "#020514", 1) }; intro.Children.Add(cenaIntro.V);
        nomeIntro = new Grid { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, RenderTransformOrigin = new Point(.5, .5) }; string nome = string.Join("\u2009\u200A", Title.ToUpper().Select(x => x.ToString()));
        string[] cores = { "#FF3B5C", "#35F0A0", "#3D8BFF", "#FFFFFF" };
        for (int i = 0; i < 4; i++) { letras[i] = new TextBlock { Text = nome, FontSize = 168, FontWeight = i == 3 ? FontWeights.SemiBold : FontWeights.SemiBold, Foreground = P(cores[i]), RenderTransform = new TranslateTransform() }; nomeIntro.Children.Add(letras[i]); }
        letras[3].Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Cor("#1A9FFF"), BlurRadius = 50, ShadowDepth = 0, Opacity = .7 };
        var t = new Grid { Width = 1920, Height = 1080 }; gemaIntro = new Image { Source = Gema, Height = 230, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 0, 390), Opacity = 0 }; t.Children.Add(gemaIntro); t.Children.Add(nomeIntro); intro.Children.Add(new Viewbox { Child = t }); brilho = new Border { Background = Brushes.White, IsHitTestVisible = false }; intro.Children.Add(brilho);
        intro.MouseDown += (o, e) => { FecharIntro(); e.Handled = true; }; ((Grid)Content).Children.Add(intro); tIntro = 0; QuadroIntro(0);
        if (som) try { if (somIntro == null) somIntro = SomAbertura(); somIntro.Play(); } catch { }
    }
    void QuadroIntro(double dt) {
        if (!congelada) tIntro += dt; double t = tIntro, q = 1 - Math.Pow(1 - Math.Min(1, t / 2.0), 3); cenaIntro.Recuo = -5.2 * (1 - q); cenaIntro.Quadro(dt);
        double a = Math.Max(0, Math.Min(1, (t - .55) / .6)); nomeIntro.Opacity = a; double z = 1.16 - .16 * (1 - Math.Pow(1 - a, 3)); nomeIntro.RenderTransform = new ScaleTransform(z, z);
        double sep = Math.Pow(1 - Math.Max(0, Math.Min(1, (t - .55) / 1.05)), 2); for (int i = 0; i < 3; i++) { var m = (TranslateTransform)letras[i].RenderTransform; m.X = (i - 1) * 110 * sep; m.Y = (i == 1 ? -26 : 14) * sep; letras[i].Opacity = .75; } gemaIntro.Opacity = letras[3].Opacity = Math.Max(0, Math.Min(1, (t - 1.05) / .45));
        brilho.Opacity = t < .55 ? 0 : Math.Max(0, .28 * (1 - (t - .55) / .5)); intro.Opacity = Math.Max(0, Math.Min(1, (2.75 - t) / .45)); if (t >= 2.75) FecharIntro();
    }
    void FecharIntro() { if (intro == null) return; ((Grid)Content).Children.Remove(intro); intro = null; cenaIntro = null; }
    // Acorde original: um grave que cresce e quatro notas de sino.
    static System.Media.SoundPlayer SomAbertura() {
        int hz = 44100, n = (int)(hz * 2.9); double[] f = { 110, 164.81, 220 }, sino = { 554.37, 659.25, 880, 1108.73 };
        return Onda(hz, n, t => {
            double v = 0, env = Math.Min(1, t / .6) * Math.Min(1, (2.9 - t) / 1.4); foreach (double x in f) v += (Math.Sin(2 * Math.PI * x * t) + .5 * Math.Sin(2 * Math.PI * x * 1.004 * t)) * env * .9;
            for (int i = 0; i < 4; i++) { double u = t - .5 - i * .13; if (u > 0) v += (Math.Sin(2 * Math.PI * sino[i] * u) + .3 * Math.Sin(4 * Math.PI * sino[i] * u)) * Math.Exp(-u * 2.6) * Math.Min(1, u * 200) * Math.Min(1, (2.9 - t) / .4); }
            return v * 1300;
        });
    }

    // ---------- telas ----------
    IEnumerable<Jogo> Ordem() { long z; return jogos.OrderByDescending(g => favs.Contains(g.Nome)).ThenByDescending(g => recentes.TryGetValue(g.Nome, out z) ? z : 0).ThenByDescending(g => g.Fundo != null).ThenBy(g => g.Nome, StringComparer.CurrentCultureIgnoreCase); }
    string Selo(Jogo j) { return favs.Contains(j.Nome) ? "Favorito" : recentes.ContainsKey(j.Nome) ? "Recente" : j.Steam ? "Steam" : "No PC"; }
    string Quando(Jogo j) { long z; return recentes.TryGetValue(j.Nome, out z) ? "Jogado em " + new DateTime(z, DateTimeKind.Utc).ToLocalTime().ToString("dd/MM 'às' HH:mm") : "Ainda não jogado por aqui"; }

    public void Mostrar(int n) {
        bool trocou = IsLoaded && n != aba; if (trocou) { Tocar(confirma); if (animar) { dirAba = n > aba ? 1 : -1; tAba = 0; cena.Empurrao = cristais.Empurrao = -dirAba * 1.5; } } aba = n;
        for (int i = 0; i < abas.Length; i++) { abas[i].Background = Brushes.Transparent; var at = (TextBlock)abas[i].Content; at.Foreground = P(i == n ? "#FFFFFF" : "#8F98A0"); at.FontWeight = FontWeights.SemiBold; }
        corpo.Children.Clear(); busca = null; status.Text = jogos.Count == 0 ? "Nenhum jogo ainda. Abra os Ajustes, no canto de cima" : jogos.Count + " jogos encontrados";
        corpo.Children.Add(n == 0 ? Inicio() : TelaBiblioteca());
        if (sel != null) Selecionar(sel, true);
        cartoes = (n == 1 ? grade : lista).Children.OfType<Button>().Cast<UIElement>().ToList(); if (tAba < 2) QuadroAba(0);
        UIElement alvo = n == 0 ? lista.Children.OfType<Button>().FirstOrDefault(b => b.Tag == sel) : grade.Children.OfType<Button>().FirstOrDefault(b => b.Tag == sel);
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(delegate { if (alvo != null) alvo.Focus(); }));
    }

    UIElement Inicio() {
        var g = new Grid();
        var esq = new StackPanel { Width = 760, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(70, 0, 0, 306) };
        etiqueta = new ContentControl { Focusable = false, Margin = new Thickness(0, 0, 0, 24) }; logo = new ContentControl { Focusable = false, HorizontalContentAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 28) };
        info = Texto("", 24, "#DCDEDF"); info.HorizontalAlignment = HorizontalAlignment.Left; info.Margin = new Thickness(0, 0, 0, 26);
        var cj = new StackPanel { Orientation = Orientation.Horizontal }; cj.Children.Add(new System.Windows.Shapes.Polygon { Points = new PointCollection { new Point(0, 0), new Point(20, 12), new Point(0, 24) }, Fill = Brushes.White, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) }); cj.Children.Add(new TextBlock { Text = "JOGAR", FontSize = 28, FontWeight = FontWeights.Bold, Foreground = Brushes.White });
        jogar = Botao(btJogar, cj, new Thickness(40, 14, 44, 16)); jogar.Click += delegate { if (sel != null) AbrirJogo(sel); };
        txtFav = Texto("", 22, "#DCDEDF"); var fav = Botao(bt, txtFav, new Thickness(28, 17, 28, 18)); fav.Margin = new Thickness(16, 0, 0, 0); fav.Click += delegate { Favoritar(); };
        var bs = new StackPanel { Orientation = Orientation.Horizontal }; bs.Children.Add(jogar); bs.Children.Add(fav);
        if (sel == null) { // PC novo, ou tudo escondido
            logo.Content = Titulo("Nenhum jogo ainda", 64, new Thickness(0)); info.Text = "Diga ao PRISMA! onde ficam os seus jogos"; fav.Visibility = Visibility.Collapsed;
            jogar.Content = new TextBlock { Text = "ABRIR AJUSTES", FontSize = 28, FontWeight = FontWeights.Bold, Foreground = Brushes.White }; jogar.Click += delegate { AbrirAjustes(); };
        }
        esq.Children.Add(etiqueta); esq.Children.Add(logo); esq.Children.Add(info); esq.Children.Add(bs); g.Children.Add(esq);
        lista = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(56, 0, 56, 0) }; foreach (Jogo j in Ordem()) lista.Children.Add(Cartao(j));
        var rol = new ScrollViewer { Content = lista, HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, PanningMode = PanningMode.HorizontalOnly, Focusable = false };
        rol.PreviewMouseWheel += (o, e) => { rol.ScrollToHorizontalOffset(rol.HorizontalOffset - e.Delta); e.Handled = true; };
        var faixa = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 14) }; var tit = Barra("MEUS JOGOS"); tit.Margin = new Thickness(70, 0, 0, 8); faixa.Children.Add(tit); faixa.Children.Add(rol); g.Children.Add(faixa); return g;
    }
    public static readonly ImageSource Gema = LerGema();
    static ImageSource LerGema() { try { using (var f = typeof(Janela).Assembly.GetManifestResourceStream("prisma.png")) { var b = BitmapFrame.Create(f, BitmapCreateOptions.None, BitmapCacheOption.OnLoad); b.Freeze(); return b; } } catch { return null; } }
    static ScrollViewer Rolar(UIElement c) { return new ScrollViewer { Content = c, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, PanningMode = PanningMode.VerticalOnly, Focusable = false }; }
    static FrameworkElement Barra(string t) { var x = Texto(t, 18, "#8F98A0"); x.FontWeight = FontWeights.SemiBold; x.Margin = new Thickness(20, 16, 20, 6); return x; }
    static Border Moldura(ImageSource im, double w, double h) { return new Border { Width = w, Height = h, CornerRadius = new CornerRadius(4), Background = new ImageBrush(im) { Stretch = Stretch.UniformToFill } }; }

    Button Cartao(Jogo j) {
        var c = new Grid(); c.Children.Add(Moldura(j.Imagem, 140, 210));
        if (favs.Contains(j.Nome)) c.Children.Add(new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(14), Background = P("#E61A9FFF"), Margin = new Thickness(6), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Child = new TextBlock { Text = "★", FontSize = 15, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } });
        var b = Botao(btCapa, c, new Thickness(6)); b.Tag = j; b.Margin = new Thickness(5, 4, 5, 4); LigarJogo(b, j); return b;
    }
    void LigarJogo(Button b, Jogo j) {
        System.Windows.Automation.AutomationProperties.SetName(b, j.Nome);
        b.GotFocus += delegate { if (sel != j) Tocar(bipe); Selecionar(j, false); }; b.MouseRightButtonUp += delegate { sel = j; Favoritar(); };
        // Na tela inicial o primeiro clique escolhe; com o jogo já escolhido, abre.
        bool ja = false; b.PreviewMouseLeftButtonDown += delegate { ja = b.IsFocused; }; b.PreviewKeyDown += delegate { ja = true; };
        b.Click += delegate { if (aba == 1 || ja || confirmado) AbrirJogo(j); };
    }
    bool confirmado, procurando; readonly bool baixar; List<string> pastas, ignorar; readonly Dictionary<string, long> tentativas = new Dictionary<string, long>(); DateTime ultimaBusca = DateTime.MinValue;


    void Selecionar(Jogo j, bool forcar) {
        bool mudou = sel != j; sel = j; if (aba == 1 && nomeBib != null) { nomeBib.Text = j.Nome; infoBib.Text = (j.Steam ? "Steam" : "Instalado no PC") + "   ·   " + Quando(j); } if (!mudou && !forcar) return;
        if (aba == 1) { if (!j.Cor.HasValue) j.Cor = CorDaArte(Carregar(j.Fundo, 200) ?? j.Icone ?? j.Imagem); heroi.Source = null; cristais.V.Visibility = Visibility.Hidden; cena.V.Visibility = Visibility.Visible; cena.Itens(new ImageSource[0], 0); Pintar(j.Cor.Value); return; }
        if (j.FundoIm == null && j.Fundo != null) j.FundoIm = Carregar(j.Fundo, 2880);
        heroi.Source = j.FundoIm; heroi.BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(.15, 1, TimeSpan.FromMilliseconds(320)));
        cena.V.Visibility = j.FundoIm == null ? Visibility.Visible : Visibility.Hidden; cristais.V.Visibility = j.FundoIm != null && aba != 1 ? Visibility.Visible : Visibility.Hidden; if (j.FundoIm == null) cena.Itens(new[] { j.Imagem }, 0);
        if (!j.Cor.HasValue) j.Cor = CorDaArte(j.FundoIm ?? j.Icone ?? j.Imagem); Pintar(j.Cor.Value);
        if (aba != 0) return;
        ImageSource li = Carregar(j.Logo, 640); etiqueta.Content = Etiqueta(Selo(j).ToUpper()); info.Text = (j.Steam ? "Steam" : "Instalado no PC") + "   ·   " + Quando(j); txtFav.Text = favs.Contains(j.Nome) ? "★  NOS FAVORITOS" : "☆  FAVORITAR";
        logo.Content = li != null ? (object)new Image { Source = li, MaxWidth = 560, MaxHeight = 290, HorizontalAlignment = HorizontalAlignment.Left } : Titulo(j.Nome, 82, new Thickness(0));
    }

    TextBlock nomeBib, infoBib;
    UIElement TelaBiblioteca() {
        var g = new Grid { Margin = new Thickness(0, -6, 0, -2) }; var cx = new DockPanel();
        var botoesFiltro = new List<Button>(); var lado = new StackPanel { Width = 300, Margin = new Thickness(24, 26, 24, 0) }; var vidro = new Border { Background = P("#A00B0E14"), BorderBrush = P("#22FFFFFF"), BorderThickness = new Thickness(0, 0, 1, 0), Child = lado }; DockPanel.SetDock(vidro, Dock.Left);
        lado.Children.Add(Texto("Buscar", 18, "#8F98A0")); busca = new TextBox { FontSize = 22, Background = Brushes.Transparent, Foreground = P("#DCDEDF"), CaretBrush = Brushes.White, BorderThickness = new Thickness(0), Padding = new Thickness(6, 5, 6, 6) };
        busca.TextChanged += delegate { Filtrar(); }; var cb = Relevo(busca, "#30FFFFFF", false); cb.Margin = new Thickness(0, 6, 0, 26); lado.Children.Add(cb);
        foreach (string f in new[] { "Todos", "Favoritos", "Recentes", "Steam", "No PC" }) {
            string q = f; var l = new DockPanel { Width = 240, LastChildFill = false }; l.Children.Add(Texto(f, 22, "#DCDEDF")); var n = Texto(jogos.Count(j => Passa(j, q)).ToString(), 20, "#8F98A0"); DockPanel.SetDock(n, Dock.Right); l.Children.Add(n);
            var b = Botao(btCapa, l, new Thickness(16, 11, 16, 12)); if (q == filtro) b.Background = P("#38FFFFFF"); botoesFiltro.Add(b); b.Tag = q; b.Margin = new Thickness(0, 0, 0, 4); b.Click += delegate { filtro = q; foreach (Button o in botoesFiltro) o.Background = (string)o.Tag == q ? P("#38FFFFFF") : Brushes.Transparent; Filtrar(); Tocar(confirma); }; lado.Children.Add(b);
        }
        cx.Children.Add(vidro); nomeBib = Texto("", 40, "#FFFFFF"); nomeBib.FontWeight = FontWeights.Bold; infoBib = Texto("", 20, "#C6CCD2"); var topo = new StackPanel { Margin = new Thickness(40, 22, 40, 0) }; topo.Children.Add(nomeBib); topo.Children.Add(infoBib); DockPanel.SetDock(topo, Dock.Top); cx.Children.Add(topo); grade = new WrapPanel { Margin = new Thickness(16, 4, 10, 10) }; Filtrar(); var dentro = Relevo(Rolar(grade), "#00000000", false); dentro.Margin = new Thickness(8, 8, 16, 0); cx.Children.Add(dentro);
        g.Children.Add(new Border { Background = P("#66070910"), Child = cx }); return g;
    }
    bool Passa(Jogo j, string f) { return f == "Todos" || f == "Favoritos" && favs.Contains(j.Nome) || f == "Recentes" && recentes.ContainsKey(j.Nome) || f == "Steam" && j.Steam || f == "No PC" && !j.Steam; }
    void Filtrar() {
        grade.Children.Clear(); string q = busca == null ? "" : busca.Text.Trim();
        foreach (Jogo j in Ordem().Where(x => Passa(x, filtro) && x.Nome.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0)) {
            var c = new StackPanel { Width = 214 }; var m = Moldura(j.Imagem, 214, 321); c.Children.Add(m); var n = Texto((favs.Contains(j.Nome) ? "★ " : "") + j.Nome, 18, "#DCDEDF"); n.Margin = new Thickness(2, 9, 2, 2); n.HorizontalAlignment = HorizontalAlignment.Center; c.Children.Add(n);
            var b = Botao(btCapa, c, new Thickness(7)); b.Tag = j; b.Margin = new Thickness(6); LigarJogo(b, j); grade.Children.Add(b);
        }
        if (grade.Children.Count == 0) { var v = Texto(filtro == "Favoritos" ? "Nenhum favorito ainda. Use X ou F para marcar um jogo." : "Nenhum jogo aqui.", 22, "#8F98A0"); v.Margin = new Thickness(20); grade.Children.Add(v); }
    }

    static string Escuro(Color c, double f) { return Color.FromRgb((byte)(c.R * f), (byte)(c.G * f), (byte)(c.B * f)).ToString(); }
    void Favoritar() { if (sel == null) return; if (!favs.Remove(sel.Nome)) favs.Add(sel.Nome); Salvar(); Tocar(confirma); Mostrar(aba); }

    void AbrirJogo(Jogo j) {
        if (modo != Modo.Menu || saida != null) return;
        try {
            Process p = Process.Start(new ProcessStartInfo(j.Abrir) { UseShellExecute = true });
            recentes[j.Nome] = DateTime.UtcNow.Ticks; Salvar();
            atual = null; Lancar(j.Nome, j.FundoIm ?? Carregar(j.Fundo, 1920), Carregar(j.Logo, 800), j.Cor ?? Cor("#1A9FFF"), delegate { Ir(Modo.Jogo); });
            if (p != null && j.Exe != null) {
                atual = p; DateTime ini = DateTime.UtcNow;
                try {
                    p.EnableRaisingEvents = true;
                    // Saída rápida costuma ser só um inicializador passando a vez ao jogo.
                    p.Exited += delegate { Dispatcher.BeginInvoke(new Action(delegate { if (atual != p) return; atual = null; if (modo == Modo.Jogo && (DateTime.UtcNow - ini).TotalSeconds > 30) Ir(Modo.Menu); })); };
                } catch { }
            }
        } catch (Exception e) { status.Text = "Não abriu " + j.Nome + ": " + e.Message; }
    }

    void Ir(Modo m) {
        modo = m;
        if (m == Modo.Menu) {
            WindowState = WindowState.Maximized; Show(); Activate(); Topmost = true; Topmost = false;
            Nativo.SetForegroundWindow(new WindowInteropHelper(this).Handle); if (animar) { tAba = 0; dirAba = 1; } Mostrar(aba);
        } else WindowState = WindowState.Minimized;
    }
    protected override void OnStateChanged(EventArgs e) { base.OnStateChanged(e); if (WindowState != WindowState.Minimized) modo = Modo.Menu; }

    void AbrirAjustes() { if (!Mudo) Process.Start(typeof(Rede).Assembly.Location, "--config"); }

    void Teclado(object o, KeyEventArgs e) {
        if (saida != null) { e.Handled = true; return; }
        if (intro != null) { FecharIntro(); e.Handled = true; return; }
        if (Keyboard.FocusedElement is TextBox) { if (e.Key != Key.Escape && e.Key != Key.Enter && e.Key != Key.Down) return; if (grade.Children[0] is Button) grade.Children[0].Focus(); e.Handled = true; return; }
        if (e.Key == Key.Q) Mostrar(Math.Max(0, aba - 1)); else if (e.Key == Key.E) Mostrar(Math.Min(abas.Length - 1, aba + 1)); else if (e.Key == Key.F && !e.IsRepeat) Favoritar(); else if (e.Key == Key.M && !e.IsRepeat) AlternarMusica(); else return; e.Handled = true;
    }
    void Mover(FocusNavigationDirection d) { var u = Keyboard.FocusedElement as UIElement; if (u is Button || u is TextBox) u.MoveFocus(new TraversalRequest(d)); else Mostrar(aba); }

    void Ciclo() {
        relogio.Text = DateTime.Now.ToString("HH:mm"); QuadroMusica();
        Nativo.Pad p = new Nativo.Pad(); DateTime ag = DateTime.UtcNow;
        // Só anima com o menu visível, para não disputar a placa com o jogo.
        double dt = (ag - ultimo).TotalSeconds; if (dt > .015) { ultimo = ag; if (modo == Modo.Menu && WindowState != WindowState.Minimized) { dt = Math.Min(dt, .1); QuadroCor(dt); QuadroAba(dt); if (intro != null) QuadroIntro(dt); if (saida != null) QuadroSaida(dt); if (intro != null && tIntro < 2.2 || saida != null && tSaida > .35) { } else { if (cena.V.IsVisible) cena.Quadro(Math.Min(dt, .1)); if (cristais.V.IsVisible) cristais.Quadro(Math.Min(dt, .1)); } } }
        try {
            if (indicePad > 3 || Nativo.XInputGetState(indicePad, out p) != 0) {
                indicePad = 99; if (ag < proxBusca) return; proxBusca = ag.AddSeconds(2);
                for (uint i = 0; i < 4; i++) if (Nativo.XInputGetState(i, out p) == 0) { indicePad = i; break; }
                if (indicePad > 3) { antes = 0; return; }
                antes = p.Botoes;
            }
        } catch (DllNotFoundException) { proxBusca = DateTime.MaxValue; return; }
        ushort bt = p.Botoes, novo = (ushort)(bt & ~antes);
        if ((bt & (BACK | START)) == (BACK | START)) {
            if (comboDesde == DateTime.MaxValue) comboDesde = ag;
            else if (modo != Modo.Menu && (ag - comboDesde).TotalSeconds > 0.8) { Ir(Modo.Menu); antes = bt; return; }
        } else comboDesde = DateTime.MaxValue;
        if (modo == Modo.Menu && IsActive) Navegar(p, novo, ag);
        antes = bt;
    }
    void Navegar(Nativo.Pad p, ushort novo, DateTime ag) {
        if (saida != null) return; if (intro != null) { if (novo != 0) FecharIntro(); return; }
        if ((novo & LB) != 0 && aba > 0) Mostrar(aba - 1); if ((novo & RB) != 0 && aba < abas.Length - 1) Mostrar(aba + 1); if ((novo & X) != 0) Favoritar(); if ((novo & Y) != 0) AlternarMusica(); if ((novo & START) != 0 && (p.Botoes & BACK) == 0) AbrirAjustes();
        if ((novo & A) != 0) { var b = Keyboard.FocusedElement as Button; if (b != null) { confirmado = true; b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); confirmado = false; return; } }
        int dx = p.LX > 16000 || (p.Botoes & DIR) != 0 ? 1 : p.LX < -16000 || (p.Botoes & ESQ) != 0 ? -1 : 0, dy = p.LY > 16000 || (p.Botoes & CIMA) != 0 ? -1 : p.LY < -16000 || (p.Botoes & BAIXO) != 0 ? 1 : 0;
        if (dx == 0 && dy == 0) { proxRepete = DateTime.MinValue; return; } if (ag < proxRepete) return;
        proxRepete = ag.AddMilliseconds(proxRepete == DateTime.MinValue ? 380 : 140); Mover(dy < 0 ? FocusNavigationDirection.Up : dy > 0 ? FocusNavigationDirection.Down : dx < 0 ? FocusNavigationDirection.Left : FocusNavigationDirection.Right);
    }
#if TESTE
    public bool Exemplo(int i) { if (i >= jogos.Count) return false; sel = jogos.OrderBy(x => x.Nome).ElementAt(i); Mostrar(0); return true; }
#endif
    public int Jogos { get { return jogos.Count; } }
#if TESTE
    public void ExemploAbertura(double t) { if (intro == null) Abrir_(); congelada = true; tIntro = t; }
    public void ExemploAba(int de, int para, double t) { congelada = false; tAba = 9; Mostrar(de); Mostrar(para); congelada = true; tAba = t; }
    public void ExemploSaida(int i, double t) { FecharSaida(); congelada = true; Exemplo(i); Lancar(sel.Nome, sel.FundoIm, Carregar(sel.Logo, 800), sel.Cor.Value, null); tSaida = t; }
    // Mede se as animações terminam no lugar certo.
    public string Conferir() { return "aba=" + aba + " desliza=" + desliza.X.ToString("0") + " opacidade=" + corpo.Opacity + " cartoes=" + cartoes.Min(x => x.Opacity) + " linha=" + (Math.Abs(tracoX - abas[aba].TranslatePoint(new Point(0, 0), telaBase).X) < 1.5) + " saida=" + (saida == null); }
    public void Soltar() { congelada = false; }
#endif
    public void Listar() { foreach (Jogo j in jogos.OrderBy(g => g.Nome)) Console.WriteLine(j.Nome + " | " + j.Abrir + " | cor=" + CorDaArte(Carregar(j.Fundo, 200) ?? j.Icone ?? j.Imagem)); }
    // Prepara a lista, as artes e as cores para o app do Switch.
    // Busca as artes que faltam antes de exportar, com a mesma espera de 7 dias da tela.
    public void BuscarArtes() {
        if (!baixar) return; string dc = Path.Combine(dir, "capas"), reg = Path.Combine(Rede.Pasta, "tentativas.txt"); var ja = new Dictionary<string, long>(tentativas); try { foreach (string l in File.ReadAllLines(reg)) { int i = l.IndexOf('|'); ja[l.Substring(i + 1)] = long.Parse(l.Substring(0, i)); } } catch { }
        bool algo = false; foreach (Jogo j in jogos.Where(x => x.Capa == null || x.Fundo == null).ToList()) { long z; if (ja.TryGetValue(j.Nome, out z) && (DateTime.UtcNow - new DateTime(z, DateTimeKind.Utc)).TotalDays < 7) continue; try { ArtesSteam.Baixar(j, dc); ja[j.Nome] = DateTime.UtcNow.Ticks; algo = true; } catch (Exception e) { Console.WriteLine("Arte de " + j.Nome + ": " + e.Message); } }
        if (!algo) return; Directory.CreateDirectory(Rede.Pasta); File.WriteAllLines(reg, ja.Select(x => x.Value + "|" + x.Key)); Aplicar(Biblioteca.Buscar(pastas, ignorar, dc));
    }
    static string Marca(string a) { return string.IsNullOrEmpty(a) || !File.Exists(a) ? "-" : a + new FileInfo(a).Length + File.GetLastWriteTimeUtc(a).Ticks; }
    public int Exportar(string pasta, bool musica = true) {
        Directory.CreateDirectory(pasta); var saida = new List<object>();
        foreach (Jogo j in Ordem()) {
            string id = Rede.Id(j.Nome); if (id == "") continue;
            ImageSource f = Maior(j, Carregar(j.Fundo, 3840)), l = Carregar(j.Logo, 1280); double foco = Foco(j, f as BitmapSource); Color c = CorDaArte(Carregar(j.Fundo, 200) ?? j.Icone ?? j.Imagem);
            string chave = "1|" + Marca(j.Capa) + "|" + Marca(j.Fundo) + "|" + Marca(j.Logo) + "|" + (f == null ? 0 : ((BitmapSource)f).PixelWidth) + "|" + foco + "|" + Marca(j.Capa == null ? j.Exe : null), ca = Path.Combine(pasta, id + ".chave");
            if (!File.Exists(ca) || File.ReadAllText(ca) != chave) {
            foreach (string velho in new[] { "-fundo.jpg", "-faixa.jpg", "-logo.png" }) File.Delete(Path.Combine(pasta, id + velho));
            Gravar(new JpegBitmapEncoder { QualityLevel = 93 }, (BitmapSource)j.Imagem, 300, 450, false, Path.Combine(pasta, id + "-capa.jpg")); if (f != null) Gravar(new JpegBitmapEncoder { QualityLevel = 91 }, (BitmapSource)f, 1920, 1080, true, Path.Combine(pasta, id + "-fundo.jpg"), foco); if (f != null) Gravar(new JpegBitmapEncoder { QualityLevel = 90 }, (BitmapSource)f, 1920, 620, true, Path.Combine(pasta, id + "-faixa.jpg")); if (l != null) Gravar(new PngBitmapEncoder(), (BitmapSource)l, 660, 300, false, Path.Combine(pasta, id + "-logo.png"));
            File.WriteAllText(ca, chave); }
            saida.Add(new Dictionary<string, object> { { "id", id }, { "nome", j.Nome }, { "info", (j.Steam ? "Steam" : "Instalado no PC") + "   ·   " + Quando(j) }, { "favorito", favs.Contains(j.Nome) }, { "steam", j.Steam }, { "recente", recentes.ContainsKey(j.Nome) }, { "cor", new[] { (int)c.R, c.G, c.B } }, { "foco", Math.Round(foco, 2) }, { "fundo", f != null }, { "logo", l != null } });
        }
        if (musica) File.Copy(Ambiente.Arquivo(Path.Combine(dir, "sons")).EndsWith(".wav") ? Ambiente.Arquivo(Path.Combine(dir, "sons")) : Path.Combine(dir, "sons", "ambiente.wav"), Path.Combine(pasta, "musica.wav"), true);
        File.WriteAllText(Path.Combine(pasta, "catalogo.json"), js.Serialize(new Dictionary<string, object> { { "versao", 1 }, { "endereco", Endereco() }, { "jogos", saida } }), new UTF8Encoding(false)); return saida.Count;
    }
    // A Steam guarda no PC a arte em 1920x620; a loja costuma ter a versão com o dobro.
    ImageSource Maior(Jogo j, ImageSource atual) {
        if (!j.Steam || Altura(j.Fundo) >= 1000) return atual; string hd = Path.Combine(dir, "capas-hd"), arq = Path.Combine(hd, string.Join("", j.Nome.Split(Path.GetInvalidFileNameChars())) + "-fundo.jpg");
        try { if (!File.Exists(arq)) ArtesSteam.Baixar(j, hd); } catch (Exception e) { Console.WriteLine("Arte maior de " + j.Nome + ": " + e.Message); }
        return File.Exists(arq) ? Carregar(arq, 3840) : atual;
    }
    // Onde cortar a arte na horizontal (0 = esquerda, 1 = direita). Vale o "foco" do config.json; sem ele, procura
    // o trecho com mais detalhe e tenta deixá-lo à direita, longe do nome e dos botões.
    double Foco(Jogo j, BitmapSource b) {
        var cfg = Config.Ler(); var m = cfg.ContainsKey("foco") ? cfg["foco"] as Dictionary<string, object> : null; if (m != null && m.ContainsKey(j.Nome)) try { return Math.Max(0, Math.Min(1, Convert.ToDouble(m[j.Nome]))); } catch { }
        if (b == null) return .5; const int w = 192, h = 62; var v = new DrawingVisual(); RenderOptions.SetBitmapScalingMode(v, BitmapScalingMode.HighQuality); using (var d = v.RenderOpen()) d.DrawImage(b, new Rect(0, 0, w, h));
        var r = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); r.Render(v); var p = new byte[w * h * 4]; r.CopyPixels(p, w * 4, 0); var col = new double[w];
        for (int y = 1; y < h; y++) for (int x = 1; x < w; x++) for (int c = 0; c < 3; c++) { int i = (y * w + x) * 4 + c; col[x] += Math.Abs(p[i] - p[i - 4]) + Math.Abs(p[i] - p[i - w * 4]); }
        int jan = (int)(w * (16 / 9.0) / ((double)b.PixelWidth / b.PixelHeight)); if (jan >= w) return .5; double melhor = -1, foco = .5;
        for (int k = 0; k <= 20; k++) { int ini = (w - jan) * k / 20; double s = 0; for (int x = 0; x < jan; x++) { double q = (double)x / jan; s += col[ini + x] * (q < .3 ? .4 : q < .45 ? .7 : q < .9 ? 1 : .6); } s *= 1 - .08 * Math.Abs(k - 10) / 10; if (s > melhor) { melhor = s; foco = k / 20.0; } } return foco;
    }
    // Endereço deste PC na rede de casa, para o Switch achar sozinho.
    static string Endereco() {
        return System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up).Select(n => n.GetIPProperties()).Where(p => p.GatewayAddresses.Any(g => g.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && !g.Address.Equals(System.Net.IPAddress.Any)))
            .SelectMany(p => p.UnicastAddresses).Where(a => a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork).Select(a => a.Address.ToString()).FirstOrDefault() ?? "";
    }
    // Monta a lista do Sunshine. Todo item daqui passa pelo PRISMA!, que encerra a transmissão quando o jogo fecha.
    // No Sunshine, item sem programa mostra o Windows, e programa que termina bem em menos de 5 s com auto-detach também; por isso auto-detach é falso em todos.
    public int ListaSunshine(string atual, string destino) {
        var d = js.Deserialize<Dictionary<string, object>>(File.ReadAllText(atual, Encoding.UTF8)); Func<Dictionary<string, object>, string> cmd = a => a.ContainsKey("cmd") ? Convert.ToString(a["cmd"]).Trim() : "";
        var l = ((System.Collections.IEnumerable)d["apps"]).Cast<Dictionary<string, object>>().Where(a => !a.ContainsKey("prisma") && cmd(a) != "" && !cmd(a).StartsWith("steam://open/", StringComparison.OrdinalIgnoreCase)).ToList(); int n = 0; string eu = "\"" + System.Reflection.Assembly.GetExecutingAssembly().Location + "\" ";
        Action<string, string, string> por = (nome, args, imagem) => { var x = new Dictionary<string, object> { { "name", nome }, { "cmd", eu + args }, { "auto-detach", false }, { "wait-all", true }, { "prisma", true } }; if (imagem != null) x["image-path"] = imagem; l.Add(x); };
        foreach (Jogo j in Ordem()) { string id = Rede.Id(j.Nome); if (id == "" || l.Any(a => (string)a["name"] == j.Nome)) continue; n++; por(j.Nome, "--abrir --item " + id, null); }
        por("PRISMA!", "--abrir", Path.Combine(Rede.Pasta, "indice.png")); por("PRISMA! dados", "--nada", Path.Combine(Rede.Pasta, "dados.png"));
        d["apps"] = l; Directory.CreateDirectory(Path.GetDirectoryName(destino)); File.WriteAllText(destino, js.Serialize(d), new UTF8Encoding(false)); return n;
    }
    static int Altura(string arq) { if (string.IsNullOrEmpty(arq) || !File.Exists(arq)) return 0; using (var f = File.OpenRead(arq)) return BitmapDecoder.Create(f, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None).Frames[0].PixelHeight; }
    // Reduz com o filtro bom; preencher = corta no centro para ocupar o quadro inteiro.
    static void Gravar(BitmapEncoder e, BitmapSource b, int w, int h, bool preencher, string arq, double foco = .5) {
        double kx = (double)w / b.PixelWidth, ky = (double)h / b.PixelHeight, k = preencher ? Math.Max(kx, ky) : Math.Min(1, Math.Min(kx, ky)); double lw = b.PixelWidth * k, lh = b.PixelHeight * k; if (!preencher) { w = (int)Math.Round(lw); h = (int)Math.Round(lh); }
        var v = new DrawingVisual(); RenderOptions.SetBitmapScalingMode(v, BitmapScalingMode.HighQuality); using (var d = v.RenderOpen()) d.DrawImage(b, new Rect((w - lw) * foco, (h - lh) / 2, lw, lh));
        var r = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); r.Render(v); e.Frames.Add(BitmapFrame.Create(r)); using (var f = File.Create(arq)) e.Save(f);
    }

#if TESTE
    // Desenha apenas o conteúdo do menu, nunca o restante da tela.
    public void Foto(string arq) {
        var r = new RenderTargetBitmap(1920, 1080, 96, 96, PixelFormats.Pbgra32); r.Render((Visual)Content);
        var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using (var f = File.Create(arq)) e.Save(f);
    }
#endif
}

static class Programa {
    [STAThread] static void Main(string[] a) {
#if TESTE
        if (a.Length > 2 && a[0] == "--arte") { Console.WriteLine(a[2] + ": " + ArtesSteam.Baixar(new Jogo { Nome = a[2] }, a[1]) + " cor=" + Janela.CorDaArte(Janela.Carregar(Path.GetFullPath(Path.Combine(a[1], a[2] + "-fundo.jpg")), 200))); return; }
        if (a.Length > 1 && a[0] == "--exportar") { Janela.Mudo = true; new Application(); Console.WriteLine(new Janela().Exportar(Path.GetFullPath(a[1])) + " jogos exportados"); return; }
#endif
        if (a.Length > 0 && a[0] == "--rede") { Janela.Mudo = true; new Application(); var x = new Janela(); x.BuscarArtes(); Rede.Montar(p => x.Exportar(p, false)); return; }
        bool mostrar = false;
#if TESTE
        mostrar = a.Contains("--mostrar"); // diz o que abriria, sem abrir
#endif
        if (a.Length > 0 && (a[0] == "--abrir" || a[0] == "--vigiar")) { var cfg = Config.Ler(); if (a[0] == "--vigiar") Rede.AoLigar(); else Environment.ExitCode = Rede.Abrir(Config.Lista(cfg, "pastas"), Config.Lista(cfg, "ignorar"), mostrar, a.Length > 2 && a[1] == "--item" ? a[2] : null); return; }
        if (a.Length > 0 && a[0] == "--este-pc") { Environment.ExitCode = EstePc.Rodar(a); return; }
        if (a.Length > 0 && a[0] == "--nada") { Environment.ExitCode = 1; return; } // item que só leva dados: se alguém o abrir, a transmissão acaba na hora
        if (a.Length > 2 && a[0] == "--final") { int q; if (int.TryParse(a[1], out q)) Final.Esperar(q, a[2]); return; }
        if (a.Length > 0 && a[0] == "--config") { new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }; Ajustes.Mostrar(false); return; }
#if TESTE
        if (a.Length > 1 && a[0] == "--fotos-config") { new Application(); Ajustes.Fotos(Path.GetFullPath(a[1])); return; }
#endif
        if (a.Length > 2 && a[0] == "--sunshine") { Janela.Mudo = true; new Application(); Console.WriteLine(new Janela().ListaSunshine(a[1], Path.GetFullPath(a[2])) + " jogos na lista do Sunshine"); return; }
#if TESTE
        if (a.Length > 1 && a[0] == "--som") { // compõe e toca com volume zero, só para conferir
            var ap = new Application(); var am = new Ambiente(0); Ambiente.Compor(Path.GetFullPath(a[1])); am.Abrir(Path.GetFullPath(a[1])); int q = 0; var rl = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
            rl.Tick += delegate { am.Quadro(true); if (++q == 60) { Console.WriteLine("posicao=" + am.Posicao.ToString("0.0") + "s erro=" + (am.Erro ?? "nenhum")); ap.Shutdown(); } }; rl.Start(); ap.Run(); return;
        }
        if (a.Length > 1 && a[0] == "--teste") { Teste(a[1], a.Length > 2 ? a[2] : ""); return; }
#endif
        // Abrir de novo substitui a instância anterior, para o Sunshine sempre acompanhar um processo vivo.
        bool novo; var sinal = new EventWaitHandle(false, EventResetMode.AutoReset, "MeusJogos_Fechar"); var trava = new Mutex(true, "MeusJogos_Unico", out novo);
        if (!novo) { sinal.Set(); try { if (!trava.WaitOne(6000)) return; } catch (AbandonedMutexException) { } sinal.Reset(); }
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }; if (!Config.Existe) Ajustes.Mostrar(true); // primeira vez neste PC
        app.ShutdownMode = ShutdownMode.OnLastWindowClose; var j = new Janela { WindowState = WindowState.Maximized };
        var th = new Thread(delegate() { sinal.WaitOne(); j.Dispatcher.BeginInvoke(new Action(j.Close)); }) { IsBackground = true }; th.Start();
        app.Run(j); Rede.Atualizar(); trava.ReleaseMutex();
    }
#if TESTE
    static void Teste(string pasta, string parte) {
        Janela.Mudo = true; var app = new Application(); var j = new Janela { Left = -9000, Top = 0, Width = 1920, Height = 1080, ShowActivated = false, ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.Manual };
        var passos = new List<KeyValuePair<string, Action>>(); if (parte == "" || parte == "jogos") { j.Listar(); passos.Add(new KeyValuePair<string, Action>("biblioteca", delegate { j.Mostrar(1); })); for (int i = 0; i < j.Jogos; i++) { int q = i; passos.Add(new KeyValuePair<string, Action>("jogo" + (q + 1).ToString("00"), delegate { j.Exemplo(q); })); } }
        Action<string, Action> mais = (nome, f) => passos.Add(new KeyValuePair<string, Action>(nome, f));
        if (parte == "" || parte == "abas") { mais("inicio", delegate { j.Mostrar(0); }); mais("bib1", delegate { j.Exemplo(1); j.Mostrar(1); }); mais("bib2", delegate { j.Exemplo(3); j.Mostrar(1); }); }
        if (parte == "" || parte == "abertura") foreach (double q in new[] { .35, .8, 1.9, 2.55 }) { double z = q; mais("abertura" + (int)(z * 100), delegate { j.ExemploAbertura(z); }); }
        if (parte == "" || parte == "anima") {
            mais("aba1", delegate { j.ExemploAba(0, 1, .1); }); mais("aba2", delegate { j.ExemploAba(1, 0, .2); }); mais("saida1", delegate { j.ExemploSaida(3, .3); }); mais("saida2", delegate { j.ExemploSaida(3, .95); }); mais("saida4", delegate { j.ExemploSaida(j.Jogos - 1, 1.25); });
            mais("fim", delegate { j.Soltar(); }); mais("fim2", delegate { Console.WriteLine(j.Conferir()); j.Mostrar(0); j.Mostrar(1); }); mais("fim3", delegate { Console.WriteLine(j.Conferir()); });
        }
        int n = -1; var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
        t.Tick += delegate { if (n >= 0) j.Foto(Path.Combine(pasta, passos[n].Key + ".png")); if (++n < passos.Count) passos[n].Value(); else { t.Stop(); j.Close(); } };
        t.Start(); app.Run(j);
    }
#endif
}
