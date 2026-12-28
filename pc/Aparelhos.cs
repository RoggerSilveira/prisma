using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

// Quem o Sunshine deixa entrar. Aqui só se lê o nome e o estado; autorizar e remover é no painel do próprio Sunshine, com a senha dele.
static class Aparelhos {
    public class Um { public string Nome; public bool Liberado; }
    public class Tudo { public List<Um> Lista; public bool Instalado, Ligado, Transmitindo; }
    public const string Autorizar = "https://localhost:47990/pin", Remover = "https://localhost:47990/troubleshooting";

    static string Pasta() {
        string s = Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\SunshineService", "ImagePath", null) as string; Match m = Regex.Match(s ?? "", "^\"?(.+?)\\\\tools\\\\[^\\\\]+\\.exe", RegexOptions.IgnoreCase);
        foreach (string p in new[] { m.Success ? Environment.ExpandEnvironmentVariables(m.Groups[1].Value) : null, Path.Combine(Environment.GetEnvironmentVariable("ProgramW6432") ?? @"C:\Program Files", "Sunshine") }) if (p != null && Directory.Exists(p)) return p; return null;
    }
    // O arquivo também guarda chaves e a senha embaralhada do painel: nada além do nome e do estado sai daqui.
    public static List<Um> Ler(string arq) {
        try {
            if (!File.Exists(arq)) return new List<Um>(); var d = new JavaScriptSerializer { MaxJsonLength = 20000000 }.Deserialize<Dictionary<string, object>>(File.ReadAllText(arq, Encoding.UTF8)); object r, l, v; var lista = new List<Um>();
            if (!d.TryGetValue("root", out r) || !(r is Dictionary<string, object>) || !((Dictionary<string, object>)r).TryGetValue("named_devices", out l) || !(l is IEnumerable) || l is string) return lista;
            foreach (var x in ((IEnumerable)l).OfType<Dictionary<string, object>>()) { string n = x.TryGetValue("name", out v) ? Regex.Replace(Convert.ToString(v), @"[\p{C}]", "").Trim() : ""; if (n.Length > 60) n = n.Substring(0, 60) + "…"; lista.Add(new Um { Nome = n == "" ? "Aparelho sem nome" : n, Liberado = !x.TryGetValue("enabled", out v) || !string.Equals(Convert.ToString(v), "false", StringComparison.OrdinalIgnoreCase) }); }
            return lista;
        } catch (Exception e) { Console.WriteLine("Aparelhos: " + e.GetType().Name); return null; }
    }
    public static Tudo Ver() {
        var t = new Tudo(); string p = Pasta(); t.Instalado = p != null; if (p == null) { t.Lista = new List<Um>(); return t; } t.Lista = Ler(Path.Combine(p, @"config\sunshine_state.json"));
        try { var r = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:47989/serverinfo?uniqueid=0123456789ABCDEF"); r.Timeout = 3000; r.Proxy = null; using (var a = new StreamReader(r.GetResponse().GetResponseStream())) { string s = a.ReadToEnd(); t.Ligado = s.Contains("<currentgame>"); t.Transmitindo = t.Ligado && !s.Contains("<currentgame>0</currentgame>"); } } catch (Exception) { }
        return t;
    }
    public static void Abrir(string end) { using (Process.Start(new ProcessStartInfo(end) { UseShellExecute = true })) { } }
}
