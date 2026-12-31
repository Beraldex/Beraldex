using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace FugaLotada.Online
{
    /// <summary>JSON mínimo, sem reflexão: funciona igual no navegador, no celular e nos testes.</summary>
    public sealed class Json
    {
        public static readonly Json Null = new Json();
        readonly object value; // string, double, bool, Dictionary, List ou null

        public Json(object value = null) { this.value = value; }

        public bool IsNull => value == null;
        public string Text => value as string ?? "";
        public int Int => value is double d ? (int)d : 0;
        public long Long => value is double d ? (long)d : 0;
        public bool Bool => value is bool b && b;
        public Json this[string key] => value is Dictionary<string, Json> map && map.TryGetValue(key, out var v) ? v : Null;
        public IReadOnlyList<Json> Items => value as List<Json> ?? Empty;
        static readonly List<Json> Empty = new List<Json>();

        // ---------------------------------------------------------------- escrita

        /// <summary>Monta um objeto: Write("a", 1, "b", "texto").</summary>
        public static string Write(params object[] pairs)
        {
            var s = new StringBuilder("{");
            for (int i = 0; i + 1 < pairs.Length; i += 2)
            {
                if (i > 0) s.Append(',');
                Quote(s, (string)pairs[i]);
                s.Append(':');
                Append(s, pairs[i + 1]);
            }
            return s.Append('}').ToString();
        }

        public string ToText()
        {
            var s = new StringBuilder();
            WriteTo(s);
            return s.ToString();
        }

        void WriteTo(StringBuilder s)
        {
            if (value is Dictionary<string, Json> map)
            {
                s.Append('{');
                bool first = true;
                foreach (var pair in map)
                {
                    if (!first) s.Append(',');
                    first = false;
                    Quote(s, pair.Key);
                    s.Append(':');
                    pair.Value.WriteTo(s);
                }
                s.Append('}');
            }
            else if (value is List<Json> list)
            {
                s.Append('[');
                for (int i = 0; i < list.Count; i++) { if (i > 0) s.Append(','); list[i].WriteTo(s); }
                s.Append(']');
            }
            else Append(s, value);
        }

        /// <summary>Um pedaço que já é JSON.</summary>
        public readonly struct Raw { public readonly string Text; public Raw(string text) { Text = text; } }

        public static Raw Array(IEnumerable<string> items) => new Raw("[" + string.Join(",", items) + "]");

        static void Append(StringBuilder s, object v)
        {
            switch (v)
            {
                case null: s.Append("null"); break;
                case Raw raw: s.Append(raw.Text); break;
                case string text: Quote(s, text); break;
                case bool b: s.Append(b ? "true" : "false"); break;
                default: s.Append(System.Convert.ToString(v, CultureInfo.InvariantCulture)); break;
            }
        }

        static void Quote(StringBuilder s, string text)
        {
            s.Append('"');
            foreach (char c in text)
                if (c == '"' || c == '\\') s.Append('\\').Append(c);
                else if (c < ' ') s.Append("\\u").Append(((int)c).ToString("x4"));
                else s.Append(c);
            s.Append('"');
        }

        // ---------------------------------------------------------------- leitura

        /// <summary>Lê um JSON; texto inválido vira Null, nunca um erro.</summary>
        public static Json Parse(string text)
        {
            if (string.IsNullOrEmpty(text)) return Null;
            int i = 0;
            var v = Read(text, ref i, 0);
            if (v == null) return Null;
            Skip(text, ref i);
            return i == text.Length ? v : Null;
        }

        static void Skip(string t, ref int i) { while (i < t.Length && (t[i] == ' ' || t[i] == '\n' || t[i] == '\r' || t[i] == '\t')) i++; }

        static Json Read(string t, ref int i, int depth)
        {
            Skip(t, ref i);
            if (i >= t.Length || depth > 30) return null;
            char c = t[i];
            if (c == '"') { var s = ReadText(t, ref i); return s == null ? null : new Json(s); }
            if (c == '{')
            {
                var map = new Dictionary<string, Json>();
                i++; Skip(t, ref i);
                if (i < t.Length && t[i] == '}') { i++; return new Json(map); }
                while (true)
                {
                    Skip(t, ref i);
                    if (i >= t.Length || t[i] != '"') return null;
                    var key = ReadText(t, ref i);
                    Skip(t, ref i);
                    if (key == null || i >= t.Length || t[i++] != ':') return null;
                    var v = Read(t, ref i, depth + 1);
                    if (v == null) return null;
                    map[key] = v;
                    Skip(t, ref i);
                    if (i >= t.Length) return null;
                    if (t[i] == ',') { i++; continue; }
                    return t[i++] == '}' ? new Json(map) : null;
                }
            }
            if (c == '[')
            {
                var list = new List<Json>();
                i++; Skip(t, ref i);
                if (i < t.Length && t[i] == ']') { i++; return new Json(list); }
                while (true)
                {
                    var v = Read(t, ref i, depth + 1);
                    if (v == null) return null;
                    list.Add(v);
                    Skip(t, ref i);
                    if (i >= t.Length) return null;
                    if (t[i] == ',') { i++; continue; }
                    return t[i++] == ']' ? new Json(list) : null;
                }
            }
            foreach (var (word, v) in Words)
                if (string.CompareOrdinal(t, i, word, 0, word.Length) == 0) { i += word.Length; return new Json(v); }
            int start = i;
            while (i < t.Length && (char.IsDigit(t[i]) || t[i] == '-' || t[i] == '+' || t[i] == '.' || t[i] == 'e' || t[i] == 'E')) i++;
            return double.TryParse(t.Substring(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture, out double d) ? new Json(d) : null;
        }

        static readonly (string word, object value)[] Words = { ("true", true), ("false", false), ("null", null) };

        static string ReadText(string t, ref int i)
        {
            var s = new StringBuilder();
            for (i++; i < t.Length; i++)
            {
                char c = t[i];
                if (c == '"') { i++; return s.ToString(); }
                if (c != '\\') { s.Append(c); continue; }
                if (++i >= t.Length) return null;
                switch (t[i])
                {
                    case 'n': s.Append('\n'); break;
                    case 't': s.Append('\t'); break;
                    case 'r': s.Append('\r'); break;
                    case 'b': s.Append('\b'); break;
                    case 'f': s.Append('\f'); break;
                    case 'u':
                        if (i + 4 >= t.Length || !int.TryParse(t.Substring(i + 1, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int code)) return null;
                        s.Append((char)code);
                        i += 4;
                        break;
                    default: s.Append(t[i]); break;
                }
            }
            return null;
        }
    }
}
