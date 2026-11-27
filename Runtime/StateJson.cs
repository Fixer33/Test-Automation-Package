using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Fixer33.TestAutomation
{
    /// <summary>Small JSON writer for state snapshots and smoke results (no dependencies).</summary>
    public static class StateJson
    {
        public static string Serialize(IEnumerable<KeyValuePair<string, object>> values)
        {
            var sb = new StringBuilder();
            WriteObject(sb, values);
            return sb.ToString();
        }

        public static string Serialize(object value)
        {
            var sb = new StringBuilder();
            Write(sb, value, 0);
            return sb.ToString();
        }

        private static void WriteObject(StringBuilder sb, IEnumerable<KeyValuePair<string, object>> values, int depth = 0)
        {
            sb.Append('{');
            bool first = true;
            foreach (var pair in values)
            {
                if (!first) sb.Append(',');
                first = false;
                WriteString(sb, pair.Key);
                sb.Append(':');
                Write(sb, pair.Value, depth + 1);
            }
            sb.Append('}');
        }

        private static void Write(StringBuilder sb, object value, int depth)
        {
            if (depth > 8) { WriteString(sb, "..."); return; }

            switch (value)
            {
                case null: sb.Append("null"); break;
                case string s: WriteString(sb, s); break;
                case bool b: sb.Append(b ? "true" : "false"); break;
                case float f: WriteNumber(sb, f); break;
                case double d: WriteNumber(sb, d); break;
                case int or long or short or byte or uint or ulong or ushort or sbyte or decimal:
                    sb.Append(Convert.ToString(value, CultureInfo.InvariantCulture)); break;
                case Enum e: WriteString(sb, e.ToString()); break;
                case Vector2 v2: sb.Append('['); WriteNumber(sb, v2.x); sb.Append(','); WriteNumber(sb, v2.y); sb.Append(']'); break;
                case Vector3 v3: sb.Append('['); WriteNumber(sb, v3.x); sb.Append(','); WriteNumber(sb, v3.y); sb.Append(','); WriteNumber(sb, v3.z); sb.Append(']'); break;
                case IEnumerable<KeyValuePair<string, object>> pairs: WriteObject(sb, pairs, depth); break;
                case IDictionary dict:
                    sb.Append('{');
                    bool firstEntry = true;
                    foreach (DictionaryEntry entry in dict)
                    {
                        if (!firstEntry) sb.Append(',');
                        firstEntry = false;
                        WriteString(sb, Convert.ToString(entry.Key, CultureInfo.InvariantCulture));
                        sb.Append(':');
                        Write(sb, entry.Value, depth + 1);
                    }
                    sb.Append('}');
                    break;
                case IEnumerable list:
                    sb.Append('[');
                    bool firstItem = true;
                    foreach (var item in list)
                    {
                        if (!firstItem) sb.Append(',');
                        firstItem = false;
                        Write(sb, item, depth + 1);
                    }
                    sb.Append(']');
                    break;
                default: WriteString(sb, value.ToString()); break;
            }
        }

        private static void WriteNumber(StringBuilder sb, double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) sb.Append("null");
            else sb.Append(Math.Round(value, 3).ToString(CultureInfo.InvariantCulture));
        }

        private static void WriteString(StringBuilder sb, string s)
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
