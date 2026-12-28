using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

// Tudo que cada pessoa ajusta fica no config.json, ao lado do programa. Sem ele, valem pastas conhecidas que existirem neste PC.
static class Config {
    static readonly string Dir = AppDomain.CurrentDomain.BaseDirectory;
    // Com a pasta do programa protegida, o que muda no dia a dia fica na subpasta "dados"; sem ela, ao lado do programa.
    public static readonly string Dados = Directory.Exists(Path.Combine(Dir, "dados")) ? Path.Combine(Dir, "dados") : Dir;
    static readonly string Arq = Path.Combine(Dados, "config.json");
    public static readonly string Avulsos = Path.Combine(Dir, "jogos"); // atalhos dos jogos escolhidos um a um
    static readonly string[] Programas = { "Steam", "Riot Client", "Epic Games Launcher", "EA app", "EA", "Ubisoft Connect", "GOG GALAXY", "Battle.net" };

    public static bool Existe { get { return File.Exists(Arq); } }
    public static DateTime Mudou { get { return Existe ? File.GetLastWriteTimeUtc(Arq) : DateTime.MinValue; } }
    public static bool Estragado { get { return Existe && Abrir() == null; } }
    static Dictionary<string, object> Abrir() { try { return new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(File.ReadAllText(Arq, Encoding.UTF8)); } catch { return null; } }
    public static Dictionary<string, object> Ler() {
        if (Existe) return Abrir() ?? new Dictionary<string, object>();
        return new Dictionary<string, object> { { "titulo", "PRISMA!" }, { "pastas", Sugeridas().ToArray() }, { "ignorar", Programas } };
    }
    public static List<string> Lista(Dictionary<string, object> d, string k) { object o; return d.TryGetValue(k, out o) && o is IEnumerable && !(o is string) ? ((IEnumerable)o).Cast<object>().Where(x => x != null).Select(x => x.ToString()).ToList() : new List<string>(); }


    public static void Gravar(Dictionary<string, object> d) {
        string novo = Arq + ".novo"; File.WriteAllText(novo, Arrumar(new JavaScriptSerializer().Serialize(d)), new UTF8Encoding(false));
        if (Existe) File.Replace(novo, Arq, Path.Combine(Dados, "config-anterior.json")); else File.Move(novo, Arq);
    }
    static string Arrumar(string j) { // quebra em linhas, para dar para ler
        var s = new StringBuilder(); int n = 0; bool texto = false;
        for (int i = 0; i < j.Length; i++) {
            char c = j[i]; if (c == '"' ) { int b = 0; for (int k = i - 1; k >= 0 && j[k] == '\\'; k--) b++; if (b % 2 == 0) texto = !texto; }
            if (texto || c == '"') { s.Append(c); continue; }
            if (c == '{' || c == '[') { if (j[i + 1] == (c == '{' ? '}' : ']')) { s.Append(c).Append(j[++i]); continue; } s.Append(c).AppendLine().Append(' ', ++n * 2); }
            else if (c == '}' || c == ']') s.AppendLine().Append(' ', --n * 2).Append(c);
            else if (c == ',') s.Append(c).AppendLine().Append(' ', n * 2); else if (c == ':') s.Append(": "); else s.Append(c);
        } return s.ToString();
    }

    public static List<string> Sugeridas() {
        var r = new List<string>(); Action<string> por = p => { try { if (Directory.Exists(p) && !r.Contains(p, StringComparer.OrdinalIgnoreCase)) r.Add(p); } catch { } };
        foreach (DriveInfo u in DriveInfo.GetDrives()) { bool ok; try { ok = u.DriveType == DriveType.Fixed && u.IsReady; } catch { continue; } if (ok) foreach (string n in new[] { "Jogos", "Games", "Epic Games", "GOG Games", "EA Games", "XboxGames", "Riot Games" }) por(Path.Combine(u.Name, n)); }
        foreach (var l in new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 }) foreach (string n in new[] { "Epic Games", "EA Games", @"GOG Galaxy\Games", @"Ubisoft\Ubisoft Game Launcher\games" }) por(Path.Combine(Environment.GetFolderPath(l), n));
        return r;
    }
    static string Fim(string p) { return p.TrimEnd('\\') + "\\"; }
    public static bool Dentro(string p, string de) { return Fim(p).StartsWith(Fim(de), StringComparison.OrdinalIgnoreCase); }
    // Pasta que guarda bem mais que jogos. Fechar um jogo encerra o que roda na pasta dele, então estas nunca contam como "pasta do jogo".
    public static bool Ampla(string p) {
        if (string.IsNullOrEmpty(p) || Fim(p).Length <= 3 || Dentro(p, Environment.GetFolderPath(Environment.SpecialFolder.Windows))) return true;
        string casa = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var l = new List<string> { casa, Path.Combine(casa, "Downloads"), Path.GetDirectoryName(casa), Path.Combine(casa, "AppData"), Environment.GetEnvironmentVariable("ProgramW6432") };
        foreach (var s in new[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.CommonDesktopDirectory, Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.CommonApplicationData, Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolder.ApplicationData, Environment.SpecialFolder.Programs, Environment.SpecialFolder.CommonPrograms }) l.Add(Environment.GetFolderPath(s));
        return l.Any(x => !string.IsNullOrEmpty(x) && Dentro(x, p)) || Dentro(Dir, p);
    }
}
