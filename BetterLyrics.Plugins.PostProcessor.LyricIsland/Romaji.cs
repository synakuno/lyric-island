using System.Globalization;
using System.Text;

namespace LyricIsland;

/// <summary>Una palabra de romaji y los caracteres del original que lee, desde <see cref="From"/> hasta <see cref="To"/>.</summary>
/// <param name="Joined">Sigue en el trozo siguiente, sin espacio entre los dos.</param>
public sealed record RomajiPiece(string Text, double Start, double End, int From, int To, bool Joined = false);

/// <summary>
/// Reparte el romaji de una línea entre sus sílabas para ponerlo encima e iluminarlo a la vez.
/// Es la misma lógica que usa AirLyrics+: si el .ttml no dice qué parte es de cada sílaba, se deduce por cómo suena.
/// </summary>
public static class Romaji
{
    private const string Opening = "([{「『（“«";
    private const string SmallKana = "ぁぃぅぇぉゃゅょゎ";
    /// <summary>Kana que se leen junto con el anterior: los pequeños, la っ y la raya de vocal larga.</summary>
    private const string Leaning = SmallKana + "っー";

    /// <summary>Vacío si no se puede repartir.</summary>
    public static List<RomajiPiece> Split(Line line)
    {
        var parts = Parts(line);
        var heads = Enumerable.Range(0, parts.Count).Where(i => parts[i].Trim() != "").ToList();
        var starts = new int[line.Syllables.Count + 1];
        for (var i = 0; i < line.Syllables.Count; i++) starts[i + 1] = starts[i] + line.Syllables[i].Text.Length;
        var result = new List<RomajiPiece>();
        for (var order = 0; order < heads.Count; order++)
        {
            // Varias sílabas pueden compartir un trozo de romaji.
            int head = heads[order], next = order + 1 < heads.Count ? heads[order + 1] : line.Syllables.Count, from = starts[head];
            var sung = line.Syllables[head..next];
            double start = sung[0].Start, end = Math.Max(start, sung.Max(s => s.End));
            var clusters = Clusters(string.Concat(sung.Select(s => s.Text)));
            var aligner = new Aligner(parts[head]);
            var readings = aligner.ByWord(clusters) ?? aligner.BySound(clusters);
            if (readings == null) { Add(parts[head], start, end, from, starts[next]); continue; }
            // Se corta en cada espacio que tenga un carácter al que acompañar.
            int place = from, pieceFrom = from;
            var pieceStart = start;
            var text = new StringBuilder();
            for (var i = 0; i < clusters.Count; i++)
            {
                if (text.Length > 0 && char.IsWhiteSpace(text[^1]) && readings[i].Trim() != "")
                {
                    var at = TimeAt(place);
                    Add(text.ToString(), pieceStart, at, pieceFrom, place);
                    (pieceFrom, pieceStart) = (place, at);
                    text.Clear();
                }
                text.Append(readings[i]);
                place += clusters[i].Length;
            }
            if (text.ToString().Trim() != "") Add(text.ToString(), pieceStart, end, pieceFrom, starts[next]);
        }
        if (result.Count > 0) result[^1] = result[^1] with { Joined = false };
        return result;

        void Add(string text, double start, double end, int from, int to) =>
            result.Add(new(text.Trim(), start, end, from, to, !char.IsWhiteSpace(text[^1])));

        // Cuándo se canta un carácter, si los de una misma sílaba duran lo mismo.
        double TimeAt(int place)
        {
            var i = line.Syllables.Count - 1;
            while (i > 0 && (starts[i] > place || line.Syllables[i].Text == "")) i--;
            var s = line.Syllables[i];
            return s.Start + (s.End - s.Start) * (place - starts[i]) / Math.Max(1, s.Text.Length);
        }
    }

    /// <summary>El romaji cortado en una parte por sílaba.</summary>
    private static List<string> Parts(Line line)
    {
        var romaji = line.Romaji.Trim();
        if (romaji == "" || line.Syllables.Count == 0) return [];
        // Un kana pequeño cambia al anterior: se leen juntos aunque tengan tiempos distintos.
        var heads = Enumerable.Range(0, line.Syllables.Count).Where(i => i == 0 || !Leans(line.Syllables[i - 1].Text, line.Syllables[i].Text)).ToList();
        var texts = heads.Select((head, order) => string.Concat(line.Syllables[head..(order + 1 < heads.Count ? heads[order + 1] : line.Syllables.Count)].Select(s => s.Text))).ToList();
        var aligner = new Aligner(romaji);
        var readings = aligner.ByWord(texts) ?? aligner.BySound(texts) ?? aligner.ByLength(texts);
        var result = Enumerable.Repeat("", line.Syllables.Count).ToList();
        for (var i = 0; i < heads.Count; i++) result[heads[i]] = readings[i];
        return result;
    }

    private static bool Leans(string last, string text) => last != "" && text != "" && IsKana(last[^1]) && Leaning.Contains(Hiragana(text[0]));

    /// <summary>Los trozos más cortos de un texto que se leen por su cuenta.</summary>
    private static List<string> Clusters(string text)
    {
        var result = new List<string>();
        var start = 0;
        for (var i = 1; i <= text.Length; i++)
        {
            var goesOn = false;
            if (i < text.Length)
            {
                char next = text[i], last = text[i - 1];
                goesOn = !char.IsLetterOrDigit(next) && !Opening.Contains(next) || IsKana(last) && Leaning.Contains(Hiragana(next)) ||
                         IsPlain(next) && (IsPlain(last) || "'’-".Contains(last)) || !text[start..i].Any(char.IsLetterOrDigit);
            }
            if (goesOn) continue;
            result.Add(text[start..i]);
            start = i;
        }
        return result;
    }

    /// <summary>Corta el romaji para que cada parte tenga tantas letras como diga <paramref name="counts"/>. Los signos van con la letra anterior.</summary>
    private static List<string> Cut(string romaji, IReadOnlyList<int> counts)
    {
        var letters = Enumerable.Range(0, romaji.Length).Where(i => char.IsLetterOrDigit(romaji[i])).ToList();
        var starts = new List<int>();
        var used = 0;
        foreach (var count in counts)
        {
            if (used == 0) starts.Add(0);
            else if (used >= letters.Count) starts.Add(romaji.Length);
            else
            {
                // Un signo de apertura va con lo que abre.
                var at = letters[used];
                while (at > 0 && Opening.Contains(romaji[at - 1])) at--;
                starts.Add(at);
            }
            used += count;
        }
        return starts.Select((s, i) => romaji[s..Math.Max(s, i + 1 < starts.Count ? starts[i + 1] : romaji.Length)]).ToList();
    }

    private static bool IsKana(char c) => c is >= 'ぁ' and <= 'ゖ' or >= 'ァ' and <= 'ヺ' or 'ー';
    private static bool IsHangul(char c) => c is >= '\uac00' and <= '\ud7a3';
    private static bool IsHan(char c) => c is >= '\u3400' and <= '\u9fff' or >= '\uf900' and <= '\ufaff' or >= '\u3005' and <= '\u3007';
    private static bool IsPlain(char c) => char.IsLetterOrDigit(c) && !IsKana(c) && !IsHan(c) && !IsHangul(c);
    private static char Hiragana(char c) => c is >= 'ァ' and <= 'ヶ' ? (char)(c - 0x60) : c;
    private static char Plain(char c) => char.ToLowerInvariant(c.ToString().Normalize(NormalizationForm.FormKD)[0]);

    /// <summary>Averigua qué letras del romaji son de cada trozo del original.</summary>
    private sealed class Aligner
    {
        private const int Longest = 240;
        private const float WorstSound = 0.45f, Never = 1e30f;
        private readonly string _romaji, _letters;
        private readonly bool[] _opens; // letras que abren palabra

        public Aligner(string romaji)
        {
            _romaji = romaji;
            var places = Enumerable.Range(0, romaji.Length).Where(i => char.IsLetterOrDigit(romaji[i])).ToList();
            _letters = string.Concat(places.Select(i => Plain(romaji[i])));
            _opens = places.Select((p, i) => i > 0 && romaji[places[i - 1]..p].Any(char.IsWhiteSpace)).ToArray();
        }

        private List<int> Words() => _romaji.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(w => w.Count(char.IsLetterOrDigit)).Where(n => n > 0).ToList();

        /// <summary>El chino se romaniza con una palabra por carácter.</summary>
        public List<string>? ByWord(List<string> texts)
        {
            if (texts.Any(t => t.Any(IsKana))) return null;
            var words = Words();
            var tokens = Tokens(texts);
            if (tokens.Count == 0 || tokens.Any(t => t is Hangul) || tokens.Count != words.Count) return null;
            var counts = new int[texts.Count];
            for (var i = 0; i < tokens.Count; i++) counts[tokens[i].Segment] += words[i];
            return Cut(_romaji, counts);
        }

        /// <summary>Cada carácter se queda con las letras que mejor le suenan, mirando la línea entera.</summary>
        public List<string>? BySound(List<string> texts)
        {
            var tokens = Tokens(texts);
            var size = _letters.Length;
            if (tokens.Count == 0 || size > Longest || tokens.Count > Longest) return null;
            var costs = new float[tokens.Count + 1, size + 1];
            var taken = new int[tokens.Count + 1, size + 1];
            for (var i = 0; i <= tokens.Count; i++) for (var j = 0; j <= size; j++) costs[i, j] = Never;
            costs[0, 0] = 0;
            for (var i = 0; i < tokens.Count; i++)
                for (var from = 0; from <= size; from++)
                {
                    var before = costs[i, from];
                    if (before >= Never) continue;
                    var crosses = false;
                    for (var to = from; to <= Math.Min(size, from + tokens[i].Longest); to++)
                    {
                        if (to - 1 > from && _opens[to - 1]) crosses = true;
                        var cost = before + tokens[i].Cost(_letters, _opens, from, to) + (crosses ? 0.2f : 0);
                        if (cost >= costs[i + 1, to]) continue;
                        costs[i + 1, to] = cost;
                        taken[i + 1, to] = to - from;
                    }
                }
            if (costs[tokens.Count, size] > tokens.Count * WorstSound) return null;
            var counts = new int[texts.Count];
            var at = size;
            for (var i = tokens.Count; i > 0; i--)
            {
                counts[tokens[i - 1].Segment] += taken[i, at];
                at -= taken[i, at];
            }
            return Cut(_romaji, counts);
        }

        /// <summary>A falta de algo mejor, las palabras enteras van más o menos donde se cantan.</summary>
        public List<string> ByLength(List<string> texts)
        {
            var lengths = texts.Select(t => t.Count(char.IsLetterOrDigit)).ToList();
            var total = lengths.Sum();
            var counts = new int[texts.Count];
            var done = 0;
            foreach (var word in Words())
            {
                var place = (float)done / Math.Max(1, _letters.Length) * total;
                int sung = 0, segment = 0;
                for (; segment < lengths.Count - 1; segment++) if ((sung += lengths[segment]) > place) break;
                counts[segment] += word;
                done += word;
            }
            return Cut(_romaji, counts);
        }

        private static List<Token> Tokens(List<string> texts)
        {
            var result = new List<Token>();
            for (var segment = 0; segment < texts.Count; segment++)
            {
                var text = texts[segment];
                for (var at = 0; at < text.Length; at++)
                {
                    var c = text[at];
                    if (IsKana(c))
                    {
                        char? small = at + 1 < text.Length && SmallKana.Contains(Hiragana(text[at + 1])) ? Hiragana(text[at + 1]) : null;
                        result.Add(new Kana(segment, Hiragana(c), small));
                        if (small != null) at++;
                    }
                    else if (IsHangul(c)) result.Add(new Hangul(segment, c));
                    else if (IsHan(c)) result.Add(new Kanji(segment));
                    else if (char.IsLetterOrDigit(c))
                    {
                        var end = at + 1;
                        while (end < text.Length && IsPlain(text[end])) end++;
                        result.Add(new Foreign(segment, string.Concat(text[at..end].Select(Plain).Where(char.IsLetterOrDigit))));
                        at = end - 1;
                    }
                }
            }
            return result;
        }
    }

    /// <summary>Algo que se canta, y lo que cuesta leerlo como un tramo del romaji.</summary>
    private abstract class Token(int segment, int longest)
    {
        public int Segment => segment;
        public int Longest => longest;
        public abstract float Cost(string letters, bool[] opens, int from, int to);
        protected static bool Vowel(char c) => "aeiou".Contains(c);
    }

    private sealed class Kana(int segment, char base_, char? small) : Token(segment, 4)
    {
        private readonly string[] _readings = Readings(base_, small);

        public override float Cost(string letters, bool[] opens, int from, int to)
        {
            var text = letters.AsSpan(from, to - from);
            switch (base_)
            {
                case 'っ': // dobla la consonante que sigue
                    if (text.Length == 0) return 0.3f;
                    return text.Length == 1 && to < letters.Length && (letters[to] == text[0] || text[0] == 't' && letters.AsSpan(to).StartsWith("ch")) ? 0 : text.Length;
                case 'ー': // alarga la vocal anterior
                    if (text.Length == 0) return 0.1f;
                    return text.Length == 1 && from > 0 && (text[0] == letters[from - 1] || text[0] == 'u' && letters[from - 1] == 'o') ? 0 : text.Length;
            }
            // Una vocal larga puede ir escrita con una sola letra.
            var best = text.Length == 0 ? "うおいあえ".Contains(base_) ? 0.45f : 1.5f : float.MaxValue;
            foreach (var r in _readings) best = Math.Min(best, Distance(r, text));
            return best;
        }
    }

    /// <summary>Se lee de muchas maneras, pero siempre en sílabas completas.</summary>
    private sealed class Kanji(int segment) : Token(segment, 10)
    {
        public override float Cost(string letters, bool[] opens, int from, int to)
        {
            var size = to - from;
            if (size == 0) return 1.2f;
            char last = letters[to - 1], next = to < letters.Length ? letters[to] : '\0';
            var usual = (size - 3.5f) * (size - 3.5f) * 0.02f;
            var end = Vowel(last) || next == '\0' || opens[to] ? 0
                : last == 'n' && !Vowel(next) && next != 'y' ? 0
                : last is >= 'a' and <= 'z' && (last == next || last == 't' && next == 'c') ? 0.02f : 1;
            char before = from > 0 ? letters[from - 1] : '\0', opening = letters[from], second = from + 1 < letters.Length ? letters[from + 1] : '\0';
            var start = opens[from] ? 0
                : opening == 'n' && second != '\0' && !Vowel(second) && second != 'y' ? 1
                : before == '\0' || Vowel(before) || before == 'n' || before == opening || before == 't' && opening == 'c' ? 0f : 1;
            var vowels = 0;
            for (var i = from; i < to; i++) if (Vowel(letters[i])) vowels++;
            return 0.05f + usual + end + start + (vowels == 0 ? 1 : 0);
        }
    }

    private sealed class Hangul(int segment, char letter) : Token(segment, 7)
    {
        private static readonly string[] Starts = "g kk n d tt r m b pp s ss  j jj ch k t p h".Split(' '), Vowels = "a ae ya yae eo e yeo ye o wa wae oe yo u wo we wi yu eu ui i".Split(' '),
            Ends = " k k k n n n t l k m l l l p l m p p t t ng t t k t p t".Split(' ');
        private readonly string _reading = Starts[(letter - 0xac00) / 588] + Vowels[(letter - 0xac00) % 588 / 28] + Ends[(letter - 0xac00) % 28];
        public override float Cost(string letters, bool[] opens, int from, int to) => Distance(_reading, letters.AsSpan(from, to - from)) * 0.4f;
    }

    private sealed class Foreign(int segment, string word) : Token(segment, word.Length + 3)
    {
        public override float Cost(string letters, bool[] opens, int from, int to) =>
            from == to ? 1.5f : to - from < word.Length - 3 ? 1e29f : Distance(word, letters.AsSpan(from, to - from)) * 0.7f;
    }

    private static readonly Dictionary<char, string[]> Sounds = new (string Kana, string Latin)[]
    {
        ("あいうえお", "a i u e o"), ("かきくけこ", "ka ki ku ke ko"), ("がぎぐげご", "ga gi gu ge go"), ("さしすせそ", "sa shi/si su se so"),
        ("ざじずぜぞ", "za ji/zi zu ze zo"), ("たちつてと", "ta chi/ti tsu/tu te to"), ("だぢづでど", "da ji/di zu/du/dzu de do"), ("なにぬねの", "na ni nu ne no"),
        ("はひふへほ", "ha/wa hi fu/hu he/e ho"), ("ばびぶべぼ", "ba bi bu be bo"), ("ぱぴぷぺぽ", "pa pi pu pe po"), ("まみむめも", "ma mi mu me mo"),
        ("やゆよ", "ya yu yo"), ("らりるれろ", "ra ri ru re ro"), ("わゐゑをん", "wa i/wi e/we o/wo n/m"), ("ゔ", "vu/bu"),
        ("ぁぃぅぇぉ", "a i u e o"), ("ゃゅょゎ", "ya yu yo wa"), ("ゕゖ", "ka ke/ka/ga")
    }.SelectMany(row => row.Kana.Zip(row.Latin.Split(' '))).ToDictionary(p => p.First, p => p.Second.Split('/'));

    private static string[] Readings(char kana, char? small)
    {
        if (!Sounds.TryGetValue(kana, out var readings)) return [""];
        if (small is not { } s) return readings;
        var ending = Sounds[s][0];
        return readings.SelectMany(r =>
        {
            var consonant = r[..^1];
            return "ゃゅょ".Contains(s) && consonant is "sh" or "ch" or "j" ? new[] { consonant + ending[1..], consonant + ending }
                : consonant == "" ? ["w" + ending, "y" + ending] : [consonant + ending];
        }).ToArray();
    }

    private static int Distance(string left, ReadOnlySpan<char> right)
    {
        Span<int> previous = stackalloc int[right.Length + 1], current = stackalloc int[right.Length + 1];
        for (var i = 0; i <= right.Length; i++) previous[i] = i;
        for (var row = 1; row <= left.Length; row++)
        {
            current[0] = row;
            for (var column = 1; column <= right.Length; column++)
                current[column] = Math.Min(previous[column - 1] + (left[row - 1] == right[column - 1] ? 0 : 1), Math.Min(previous[column], current[column - 1]) + 1);
            current.CopyTo(previous);
        }
        return previous[right.Length];
    }
}
