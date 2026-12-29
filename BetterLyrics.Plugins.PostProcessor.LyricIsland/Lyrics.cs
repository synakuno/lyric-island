using System.Globalization;
using System.Text;
using System.Xml.Linq;

namespace LyricIsland;

public readonly record struct Syllable(double Start, double End, string Text);

/// <summary>Un cantante (o grupo) del .ttml.</summary>
public sealed class Voice
{
    public string Id = "", Name = "";
    public bool Group;
    /// <summary>-1 izquierda, 0 centro, 1 derecha.</summary>
    public int Side;
    /// <summary>Orden entre los cantantes; -1 si es un grupo que canta con varios de ellos.</summary>
    public int Index;
}

public sealed class Line
{
    public string Agent = "";
    public Voice? Voice;
    /// <summary>Primera línea tras un cambio de voz.</summary>
    public bool VoiceStarts;
    /// <summary>Suena a la vez que otra línea y se muestra debajo de ella.</summary>
    public bool Secondary;
    /// <summary>Línea a la que acompaña este coro, si viene marcado como fondo (x-bg) dentro de ella.</summary>
    public Line? Parent;
    /// <summary>La misma línea con su coro a continuación, para cuando la segunda voz está desactivada.</summary>
    public Line? Inline;
    public double Start, End;
    public string Text = "", Romaji = "", Translation = "";
    public List<Syllable> Syllables = [];
    /// <summary>El romaji repartido entre las sílabas; vacío si no se pudo.</summary>
    public List<RomajiPiece> Pieces = [];
}

public static class Ttml
{
    private static readonly XNamespace Xml = XNamespace.Xml;

    public static bool Looks(string? raw) => raw != null && raw.Contains("<tt", StringComparison.Ordinal) &&
                                             raw.Contains("<p", StringComparison.Ordinal);

    public static List<Line> Parse(string raw) => Parse(raw, out _);

    public static List<Line> Parse(string raw, out List<Voice> voices)
    {
        // PreserveWhitespace: los espacios entre <span> separan palabras.
        var doc = XDocument.Parse(raw.TrimStart('\uFEFF', ' ', '\r', '\n', '\t'), LoadOptions.PreserveWhitespace);
        var head = ReadHead(doc);
        voices = doc.Descendants().Where(e => e.Name.LocalName == "agent").Select(e => new Voice
        {
            Id = e.Attribute(Xml + "id")?.Value ?? "",
            Name = Collapse(e.Elements().FirstOrDefault(n => n.Name.LocalName == "name")?.Value ?? "").Trim(),
            Group = e.Attribute("type")?.Value == "group"
        }).ToList();
        var lines = new List<Line>();
        foreach (var p in doc.Descendants().Where(e => e.Name.LocalName == "p"))
        {
            var line = new Line();
            var behind = new Line { Parent = line };
            var behindRoman = new List<(string Lang, string Text)>();
            var behindTranslation = new List<(string Lang, string Text)>();
            var roman = new List<(string Lang, string Text)>();
            var translation = new List<(string Lang, string Text)>();
            Read(p, line, roman, translation, behind, behindRoman, behindTranslation);
            Trim(line);
            Trim(behind);
            // Si la línea es solo un coro, no acompaña a nadie: es una línea normal.
            if (line.Text == "" && behind.Text != "") (line, behind, roman, translation) = (behind, new Line(), behindRoman, behindTranslation);
            line.Parent = null;
            line.Agent = behind.Agent = p.Attributes().FirstOrDefault(a => a.Name.LocalName == "agent")?.Value.Split(' ')[0] ?? "";
            if (string.IsNullOrWhiteSpace(line.Text)) continue;

            line.Start = Time(p, "begin") ?? line.Syllables.Min(s => s.Start);
            line.End = Time(p, "end") ?? line.Syllables.Max(s => s.End);
            // Texto sin tiempos propios (sincronizado por línea): se reparte por toda la línea.
            Spread(line);

            var key = p.Attributes().FirstOrDefault(a => a.Name.LocalName == "key")?.Value;
            if (key != null)
            {
                foreach (var h in head.Where(h => h.Key == key))
                {
                    (h.Roman ? roman : translation).Add((h.Lang, h.Text));
                    (h.Roman ? behindRoman : behindTranslation).Add((h.Lang, h.Behind));
                }
            }
            Describe(line, roman, translation);
            lines.Add(line);
            if (behind.Text == "") continue;

            var timed = behind.Syllables.Where(s => !double.IsNaN(s.Start)).ToList();
            behind.Start = timed.Count > 0 ? timed.Min(s => s.Start) : line.Start;
            behind.End = timed.Count > 0 ? timed.Max(s => s.End) : line.End;
            Spread(behind);
            Describe(behind, behindRoman, behindTranslation);
            lines.Add(behind);
            line.Inline = new Line
            {
                Agent = line.Agent, Start = line.Start, End = line.End, Romaji = line.Romaji, Translation = line.Translation,
                Text = line.Text + " " + behind.Text,
                Syllables = [.. line.Syllables[..^1], line.Syllables[^1] with { Text = line.Syllables[^1].Text + " " }, .. behind.Syllables]
            };
        }
        return lines.OrderBy(l => l.Start).ToList();

        static void Describe(Line l, List<(string, string)> roman, List<(string, string)> translation)
        {
            l.Romaji = Choose(roman, x => x.Contains("Latn", StringComparison.OrdinalIgnoreCase));
            l.Translation = Choose(translation, x => x.StartsWith("es", StringComparison.OrdinalIgnoreCase));
        }

        static void Trim(Line l)
        {
            if (l.Syllables.Count > 0) l.Syllables[^1] = l.Syllables[^1] with { Text = l.Syllables[^1].Text.TrimEnd() };
            l.Text = string.Concat(l.Syllables.Select(s => s.Text));
        }

        static void Spread(Line l)
        {
            for (var i = 0; i < l.Syllables.Count; i++)
            {
                var s = l.Syllables[i];
                if (!double.IsNaN(s.Start)) continue;
                var from = i == 0 ? l.Start : l.Syllables[i - 1].End;
                var next = l.Syllables.Skip(i + 1).FirstOrDefault(x => !double.IsNaN(x.Start));
                l.Syllables[i] = s with { Start = from, End = next.Text == null ? l.End : next.Start };
            }
        }
    }

    private static string Choose(List<(string Lang, string Text)> items, Func<string, bool> preferred)
    {
        items.RemoveAll(i => string.IsNullOrWhiteSpace(i.Text));
        if (items.Count == 0) return "";
        foreach (var i in items) if (preferred(i.Lang)) return i.Text;
        foreach (var i in items) if (i.Lang == "") return i.Text;
        return items[0].Text;
    }

    private static void Read(XElement parent, Line line, List<(string, string)> roman, List<(string, string)> translation,
        Line? behind = null, List<(string, string)>? behindRoman = null, List<(string, string)>? behindTranslation = null)
    {
        foreach (var node in parent.Nodes())
        {
            if (node is XText text)
            {
                if (string.IsNullOrWhiteSpace(text.Value))
                {
                    if (!text.Value.Contains('\n') && line.Syllables.Count > 0) AppendSpace(line);
                }
                else line.Syllables.Add(new(double.NaN, double.NaN, Collapse(text.Value)));
                continue;
            }
            if (node is not XElement e) continue;
            var role = e.Attributes().FirstOrDefault(a => a.Name.LocalName == "role")?.Value;
            var lang = e.Attribute(Xml + "lang")?.Value ?? "";
            if (role == "x-roman") roman.Add((lang, Collapse(e.Value).Trim()));
            else if (role == "x-translation") translation.Add((lang, Collapse(e.Value).Trim()));
            else if (role == "x-bg")
            {
                // Los coros van en su propia línea, que acompaña a esta.
                if (line.Syllables.Count > 0) AppendSpace(line);
                if (behind is { Syllables.Count: > 0 }) AppendSpace(behind);
                Read(e, behind ?? line, behindRoman ?? [], behindTranslation ?? []);
            }
            else if (e.Attributes().Any(a => a.Name.LocalName == "ruby" && a.Value == "container"))
            {
                var kanji = e.Descendants().LastOrDefault(x => x.Attributes().Any(a => a.Name.LocalName == "ruby" && a.Value == "base"));
                var kana = e.Descendants().Where(x => Time(x, "begin") != null).ToList();
                if (kanji != null)
                    line.Syllables.Add(new(kana.Count > 0 ? Time(kana[0], "begin")!.Value : double.NaN,
                        kana.Count > 0 ? Time(kana[^1], "end") ?? double.NaN : double.NaN, kanji.Value));
            }
            else if (Time(e, "begin") is { } begin && !e.Elements().Any())
                line.Syllables.Add(new(begin, Time(e, "end") ?? begin, Collapse(e.Value)));
            else Read(e, line, roman, translation, behind, behindRoman, behindTranslation);
        }
    }

    private static void AppendSpace(Line line)
    {
        var s = line.Syllables[^1];
        if (!s.Text.EndsWith(' ')) line.Syllables[^1] = s with { Text = s.Text + " " };
    }

    private static string Collapse(string s)
    {
        var b = new StringBuilder(s.Length);
        foreach (var c in s)
            if (c is ' ' or '\n' or '\r' or '\t') { if (b.Length == 0 || b[^1] != ' ') b.Append(' '); }
            else b.Append(c);
        return b.ToString();
    }

    private static List<(string Key, string Lang, bool Roman, string Text, string Behind)> ReadHead(XDocument doc)
    {
        var result = new List<(string, string, bool, string, string)>();
        foreach (var group in doc.Descendants().Where(e => e.Name.LocalName is "translation" or "transliteration"))
            foreach (var t in group.Elements().Where(e => e.Name.LocalName == "text"))
                if (t.Attribute("for")?.Value is { } key)
                    result.Add((key, group.Attribute(Xml + "lang")?.Value ?? "", group.Name.LocalName == "transliteration", Text(t, false), Text(t, true)));
        return result;

        static bool IsBehind(XElement e) => e.Attributes().Any(a => a.Name.LocalName == "role" && a.Value == "x-bg");
        static string Text(XElement e, bool behind) => Collapse(string.Concat(e.DescendantNodes().OfType<XText>()
            .Where(n => n.Ancestors().TakeWhile(a => a != e).Any(IsBehind) == behind).Select(n => n.Value))).Trim();
    }

    private static double? Time(XElement e, string name) => e.Attribute(name)?.Value is { } v ? ParseTime(v) : null;

    /// <summary>Milisegundos. Admite 12.5s, 12.5, 1:02.3 y 00:01:02.345.</summary>
    public static double? ParseTime(string value)
    {
        value = value.Trim();
        if (value.EndsWith("ms")) return Num(value[..^2]);
        if (value.EndsWith('s')) value = value[..^1];
        double total = 0;
        foreach (var part in value.Split(':'))
        {
            if (Num(part) is not { } n) return null;
            total = total * 60 + n;
        }
        return total * 1000;

        static double? Num(string s) => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : null;
    }
}

public sealed class Song
{
    public string Title = "", Artist = "";
    public List<Line> Lines = [];
    public List<Voice> Voices = [];
    public bool Japanese;

    // Solo cuentan las voces que cantan algo. Con una sola no hay nada que separar.
    private void AssignVoices()
    {
        var used = Lines.Select(l => l.Agent).Where(a => a != "").Distinct().ToList();
        if (used.Count < 2) return;
        foreach (var id in used.Where(id => Voices.All(v => v.Id != id))) Voices.Add(new Voice { Id = id, Group = id == "v1000" });
        var singing = Voices.Where(v => used.Contains(v.Id)).ToList();
        var people = singing.Count(v => !v.Group);
        var order = 0;
        foreach (var v in singing)
        {
            // Con dos o más cantantes, el grupo son todos a la vez: al centro. Con uno solo, es su coro: enfrente.
            if (v.Group && people > 1) (v.Side, v.Index) = (0, -1);
            else (v.Side, v.Index) = (order % 2 == 0 ? -1 : 1, order++);
            if (v.Name.Split(',', '、', '/', '&').Length > 2 || v.Group && v.Name.Contains(',')) v.Name = Lang.T("everyone");
        }
        // La voz de fondo lleva su propia cuenta: si no, el nombre saldría en cada línea del dúo.
        Voice? last = null, lastBehind = null;
        foreach (var l in Lines)
        {
            l.Voice = singing.FirstOrDefault(v => v.Id == l.Agent);
            ref var previous = ref l.Secondary ? ref lastBehind : ref last;
            l.VoiceStarts = l.Voice != null && l.Voice != previous && l.Parent?.Voice != l.Voice;
            previous = l.Voice;
            if (l.Inline != null) (l.Inline.Voice, l.Inline.VoiceStarts) = (l.Voice, l.VoiceStarts);
        }
    }

    private const double MinOverlap = 150;

    private static bool Overlap(Line a, Line b) => Math.Min(a.End, b.End) - Math.Max(a.Start, b.Start) >= MinOverlap;

    private static bool InParentheses(string text)
    {
        text = text.Trim();
        return text.Length > 2 && text[0] is '(' or '（' && text[^1] is ')' or '）' && text.IndexOfAny([')', '）']) == text.Length - 1;
    }

    private void FindSecondary()
    {
        var main = Lines.Where(l => l.Parent == null && !InParentheses(l.Text)).ToList();
        foreach (var l in Lines) l.Secondary = l.Parent != null || InParentheses(l.Text) && main.Any(m => Overlap(l, m));

        // Dúos: si dos cantantes se pisan de verdad, manda el que entra antes; si entran a la vez, el primero del .ttml.
        var chosen = new List<Line>();
        int Order(Line l) => Voices.FindIndex(v => v.Id == l.Agent) is var i and >= 0 ? Voices[i].Group ? -1 : i : 99;
        foreach (var l in main.OrderBy(l => Math.Round(l.Start / 150)).ThenBy(Order))
        {
            l.Secondary = l.Agent != "" && chosen.Any(m => m.Agent != l.Agent && Duet(l, m));
            if (!l.Secondary) chosen.Add(l);
        }

        // Pisar solo el final del verso anterior es lo normal al turnarse, no un dúo.
        static bool Duet(Line a, Line b)
        {
            var shared = Math.Min(a.End, b.End) - Math.Max(a.Start, b.Start);
            return shared >= 500 && shared >= 0.5 * Math.Min(a.End - a.Start, b.End - b.Start);
        }
    }

    public void Finish()
    {
        FindSecondary();
        AssignVoices();
        Japanese = (Title + string.Concat(Lines.Select(l => l.Text))).Any(c => c is >= '\u3040' and <= '\u30ff');
        foreach (var l in Lines)
        {
            if (Same(l.Romaji, l.Text)) l.Romaji = "";
            if (Same(l.Translation, l.Text)) l.Translation = "";
            l.Pieces = Romaji.Split(l);
            // El coro va a continuación, así que las posiciones de la línea siguen valiendo.
            if (l.Inline != null) (l.Inline.Romaji, l.Inline.Pieces) = (l.Romaji, l.Pieces);
        }
    }

    private static bool Same(string a, string b)
    {
        static string N(string s) => string.Concat(s.Where(char.IsLetterOrDigit)).ToLowerInvariant();
        return a.Length > 0 && N(a) == N(b);
    }

    /// <summary>Texto en chino: sobre todo ideogramas y nada de kana ni de hangul, que lo harían japonés o coreano.</summary>
    public static bool IsChinese(string text)
    {
        int han = 0, letters = 0;
        foreach (var c in text)
        {
            if (c is >= '\u3041' and <= '\u30ff' or >= '\uac00' and <= '\ud7a3') return false;
            var ideogram = c is >= '\u3400' and <= '\u9fff' or >= '\uf900' and <= '\ufaff';
            if (ideogram) han++;
            if (ideogram || char.IsLetter(c)) letters++;
        }
        return han > 0 && han * 2 >= letters;
    }

    /// <summary>Primera línea que aún no ha empezado.</summary>
    public Line? Next(double t) => Lines.FirstOrDefault(l => l.Parent == null && !l.Secondary && l.Start > t);

    /// <summary>Línea principal y, si otra voz canta de fondo a la vez, la secundaria.</summary>
    public (Line? Main, Line? Behind) Pair(double t)
    {
        if (!Lines.Any(l => l.Secondary)) return (At(t), null);
        var main = At(t, Lines.Where(l => !l.Secondary));
        // Se queda un momento después de acabar, para que dé tiempo a leerla.
        var behind = Lines.LastOrDefault(l => l.Secondary && l.Start <= t && t < l.End + 350);
        if (behind == null) return (main, null);
        if (main != null && (Overlap(main, behind) || behind.Parent == main)) return (main, behind);
        // La de fondo entra antes que la principal: si falta poco, ya se le guarda el sitio.
        var coming = Lines.FirstOrDefault(l => !l.Secondary && l.Start > t && Overlap(l, behind));
        if (coming != null && coming.Start - t < 1500) return (coming, behind);
        return main != null && t < main.End ? (main, behind) : t < behind.End ? (behind, null) : (main, null);
    }

    /// <summary>Línea que toca en <paramref name="t"/>, o null en intros, finales y tramos instrumentales largos.</summary>
    public Line? At(double t) => At(t, Lines.Where(l => l.Parent == null)) is { } l ? l.Inline ?? l : null;

    private static Line? At(double t, IEnumerable<Line> lines)
    {
        Line? active = null, last = null, next = null;
        foreach (var l in lines)
        {
            if (l.Start > t) { next = l; break; }
            last = l;
            if (t < l.End) active = l;
        }
        if (active != null) return active;
        if (last == null) return null;
        // La última línea se mantiene hasta la siguiente si la pausa es corta.
        var lastEnd = lines.TakeWhile(l => l.Start <= t).Max(l => l.End);
        return t - lastEnd < 1500 || (next != null && next.Start - lastEnd < 6000) ? last : null;
    }
}
