using System;
using System.Collections;
using System.Globalization;
using System.Linq;
using System.Text;

namespace TentmanStudios.DevConsole {
    /// <summary>
    /// Turns a command's return value into console text.
    /// </summary>
    public static class ResultFormatter {
        private const int InlineLimit = 80;

        public static string Format(object value) {
            switch (value) {
                case null:
                    return "null";
                case string text:
                    return text;
                case bool flag:
                    return flag ? "true" : "false";
                case UnityEngine.Object unityObject:
                    return unityObject == null ? "null (destroyed)" : $"{unityObject.name} ({unityObject.GetType().Name})";
                case IFormattable formattable:
                    return formattable.ToString(null, CultureInfo.InvariantCulture);
                case IDictionary dictionary:
                    return FormatDictionary(dictionary);
                case IEnumerable sequence:
                    return FormatSequence(sequence);
                default:
                    return value.ToString();
            }
        }

        private static string FormatDictionary(IDictionary dictionary) {
            if (dictionary.Count == 0) return "{}";
            var lines = new StringBuilder();
            foreach (DictionaryEntry entry in dictionary) {
                if (lines.Length > 0) lines.Append('\n');
                lines.Append(Format(entry.Key)).Append(": ").Append(Format(entry.Value));
            }

            return lines.ToString();
        }

        private static string FormatSequence(IEnumerable sequence) {
            var items = sequence.Cast<object>().Select(Format).ToList();
            if (items.Count == 0) return "[]";

            var inline = $"[{string.Join(", ", items)}]";
            if (inline.Length <= InlineLimit && items.All(i => !i.Contains('\n'))) return inline;
            return string.Join("\n", items.Select(i => "- " + i));
        }
    }
}
