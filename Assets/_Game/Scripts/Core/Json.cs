using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Alhaq.Core
{
    /// <summary>
    /// A small JSON reader and writer for level files and saves, so the core needs no engine or package.
    /// Objects read as Dictionary&lt;string, object&gt;, arrays as List&lt;object&gt;, numbers as double.
    /// </summary>
    public static class Json
    {
        public static object Parse(string text)
        {
            var p = new Parser(text);
            p.SkipWs();
            object v = p.Value();
            p.SkipWs();
            if (!p.End) throw new FormatException("Unexpected text after JSON at " + p.Pos);
            return v;
        }

        public static string Write(object value, bool pretty = false)
        {
            var sb = new StringBuilder();
            WriteValue(sb, value, pretty, 0);
            return sb.ToString();
        }

        // ---- reading helpers for parsed objects
        public static Dictionary<string, object> Obj(object o) => o as Dictionary<string, object>;
        public static List<object> Arr(object o) => o as List<object>;

        public static object Get(this Dictionary<string, object> d, string key) => d != null && d.TryGetValue(key, out var v) ? v : null;

        public static int Int(this Dictionary<string, object> d, string key, int fallback = 0)
        {
            var v = d.Get(key);
            return v is double x ? (int)Math.Round(x) : v is bool b ? (b ? 1 : 0) : fallback;
        }

        public static double Num(this Dictionary<string, object> d, string key, double fallback = 0) => d.Get(key) is double x ? x : fallback;
        public static string Str(this Dictionary<string, object> d, string key, string fallback = null) => d.Get(key) as string ?? fallback;
        public static bool Bool(this Dictionary<string, object> d, string key, bool fallback = false) => d.Get(key) is bool b ? b : fallback;

        sealed class Parser
        {
            readonly string _s;
            int _i;
            public Parser(string s) { _s = s ?? ""; }
            public int Pos => _i;
            public bool End => _i >= _s.Length;

            public void SkipWs()
            {
                while (_i < _s.Length && char.IsWhiteSpace(_s[_i])) _i++;
            }

            public object Value()
            {
                if (End) throw new FormatException("Unexpected end of JSON");
                char c = _s[_i];
                switch (c)
                {
                    case '{': return ObjectValue();
                    case '[': return ArrayValue();
                    case '"': return StringValue();
                    case 't': Expect("true"); return true;
                    case 'f': Expect("false"); return false;
                    case 'n': Expect("null"); return null;
                    default: return NumberValue();
                }
            }

            void Expect(string word)
            {
                if (string.CompareOrdinal(_s, _i, word, 0, word.Length) != 0) throw new FormatException("Expected " + word + " at " + _i);
                _i += word.Length;
            }

            Dictionary<string, object> ObjectValue()
            {
                var d = new Dictionary<string, object>();
                _i++;
                SkipWs();
                if (_s[_i] == '}') { _i++; return d; }
                while (true)
                {
                    SkipWs();
                    string key = StringValue();
                    SkipWs();
                    if (_s[_i] != ':') throw new FormatException("Expected : at " + _i);
                    _i++;
                    SkipWs();
                    d[key] = Value();
                    SkipWs();
                    if (_s[_i] == ',') { _i++; continue; }
                    if (_s[_i] == '}') { _i++; return d; }
                    throw new FormatException("Expected , or } at " + _i);
                }
            }

            List<object> ArrayValue()
            {
                var list = new List<object>();
                _i++;
                SkipWs();
                if (_s[_i] == ']') { _i++; return list; }
                while (true)
                {
                    SkipWs();
                    list.Add(Value());
                    SkipWs();
                    if (_s[_i] == ',') { _i++; continue; }
                    if (_s[_i] == ']') { _i++; return list; }
                    throw new FormatException("Expected , or ] at " + _i);
                }
            }

            string StringValue()
            {
                if (_s[_i] != '"') throw new FormatException("Expected string at " + _i);
                _i++;
                var sb = new StringBuilder();
                while (true)
                {
                    char c = _s[_i++];
                    if (c == '"') break;
                    if (c != '\\') { sb.Append(c); continue; }
                    char e = _s[_i++];
                    switch (e)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            sb.Append((char)int.Parse(_s.Substring(_i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                            _i += 4;
                            break;
                        default: throw new FormatException("Bad escape at " + _i);
                    }
                }
                return sb.ToString();
            }

            double NumberValue()
            {
                int start = _i;
                while (_i < _s.Length && "+-0123456789.eE".IndexOf(_s[_i]) >= 0) _i++;
                if (start == _i) throw new FormatException("Unexpected character '" + _s[_i] + "' at " + _i);
                return double.Parse(_s.Substring(start, _i - start), NumberStyles.Float, CultureInfo.InvariantCulture);
            }
        }

        static void WriteValue(StringBuilder sb, object v, bool pretty, int depth)
        {
            switch (v)
            {
                case null: sb.Append("null"); break;
                case string s: WriteString(sb, s); break;
                case bool b: sb.Append(b ? "true" : "false"); break;
                case int i: sb.Append(i.ToString(CultureInfo.InvariantCulture)); break;
                case long l: sb.Append(l.ToString(CultureInfo.InvariantCulture)); break;
                case float f: sb.Append(((double)f).ToString("R", CultureInfo.InvariantCulture)); break;
                case double d:
                    sb.Append(Math.Abs(d - Math.Round(d)) < 1e-9 && Math.Abs(d) < 1e15
                        ? ((long)Math.Round(d)).ToString(CultureInfo.InvariantCulture)
                        : d.ToString("R", CultureInfo.InvariantCulture));
                    break;
                case IDictionary<string, object> obj:
                {
                    sb.Append('{');
                    bool first = true;
                    foreach (var kv in obj)
                    {
                        if (!first) sb.Append(',');
                        first = false;
                        if (pretty) { sb.Append('\n'); sb.Append(' ', (depth + 1) * 2); }
                        WriteString(sb, kv.Key);
                        sb.Append(pretty ? ": " : ":");
                        WriteValue(sb, kv.Value, pretty, depth + 1);
                    }
                    if (pretty && obj.Count > 0) { sb.Append('\n'); sb.Append(' ', depth * 2); }
                    sb.Append('}');
                    break;
                }
                case System.Collections.IEnumerable list:
                {
                    sb.Append('[');
                    bool first = true;
                    foreach (var item in list)
                    {
                        if (!first) sb.Append(pretty && !(item is IDictionary<string, object>) ? ", " : ",");
                        first = false;
                        if (pretty && item is IDictionary<string, object>) { sb.Append('\n'); sb.Append(' ', (depth + 1) * 2); }
                        WriteValue(sb, item, pretty, depth + 1);
                    }
                    sb.Append(']');
                    break;
                }
                default: WriteString(sb, v.ToString()); break;
            }
        }

        static void WriteString(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }
    }
}
