using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

internal static class L10n
{
    internal static readonly string[] Choices = { "auto", "zh-TW", "zh-CN", "en-US", "ja-JP", "ko-KR" };
    private static readonly string PreferencePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HomegrownTools", "language.json");
    internal static string Preference { get; private set; }
    internal static string Language { get; private set; }
    private static Dictionary<string, string> messages;

    static L10n()
    {
        string choice = "auto";
        try
        {
            if (File.Exists(PreferencePath))
            {
                string json = File.ReadAllText(PreferencePath);
                Match match = Regex.Match(json, "^\\s*\\{\\s*\"language\"\\s*:\\s*\"([a-zA-Z-]+)\"\\s*\\}\\s*$");
                if (Array.IndexOf(Choices, match.Groups[1].Value) >= 0)
                    choice = match.Groups[1].Value;
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        Use(choice);
    }

    internal static string Resolve(CultureInfo culture)
    {
        switch (culture.TwoLetterISOLanguageName)
        {
            case "zh":
                return Regex.IsMatch(culture.Name, @"-(Hans|CN|SG|CHS)(-|$)", RegexOptions.IgnoreCase)
                    ? "zh-CN" : "zh-TW";
            case "ja": return "ja-JP";
            case "ko": return "ko-KR";
            default: return "en-US";
        }
    }

    internal static void Save(string choice)
    {
        if (Array.IndexOf(Choices, choice) < 0) throw new ArgumentException("language");
        Directory.CreateDirectory(Path.GetDirectoryName(PreferencePath));
        string temporary = PreferencePath + "." + Guid.NewGuid().ToString("N");
        try
        {
            File.WriteAllText(temporary, "{\"language\":\"" + choice + "\"}", new UTF8Encoding(false));
            if (File.Exists(PreferencePath)) File.Replace(temporary, PreferencePath, null);
            else File.Move(temporary, PreferencePath);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
        Use(choice);
    }

    private static void Use(string choice)
    {
        Preference = choice;
        Language = choice == "auto" ? Resolve(CultureInfo.CurrentUICulture) : choice;
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        if (Language != "zh-TW")
        {
            Load(values, "Messages.tsv");
            Load(values, "Help.tsv");
        }
        messages = values;
    }

    private static void Load(Dictionary<string, string> values, string resource)
    {
        using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource))
        {
            if (stream == null) return;
            using (var reader = new StreamReader(stream))
            {
                string[] header = reader.ReadLine().Split('\t');
                int index = Array.IndexOf(header, Language);
                int english = Array.IndexOf(header, "en-US");
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    string[] fields = line.Split('\t');
                    string value = fields[index].Length == 0 ? fields[english] : fields[index];
                    values[fields[0]] = value;
                }
            }
        }
    }

    internal static string T(string text)
    {
        if (Language == "zh-TW" || String.IsNullOrEmpty(text)) return text;
        string translated;
        if (messages.TryGetValue(text, out translated)) return translated;
        // Keep file dialog filters, indentation and line endings intact.
        return Regex.Replace(text, @"[^\r\n\t|]+", part =>
        {
            string key = part.Value.Trim();
            string value;
            return key.Length > 0 && messages.TryGetValue(key, out value) ? part.Value.Replace(key, value) : part.Value;
        });
    }
}
