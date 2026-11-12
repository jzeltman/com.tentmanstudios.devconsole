using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace TentmanStudios.DevConsole {
    /// <summary>
    /// Converts one token into a parameter value. The registry checks CanParse for every
    /// command parameter at startup, so an unsupported type fails there rather than when typed.
    /// </summary>
    public static class ArgumentParser {
        private static readonly HashSet<Type> IntegerTypes = new() {
            typeof(byte), typeof(sbyte), typeof(short), typeof(ushort), typeof(int), typeof(uint), typeof(long), typeof(ulong)
        };

        private static readonly HashSet<Type> RealTypes = new() {
            typeof(float), typeof(double), typeof(decimal)
        };

        private static readonly Dictionary<string, bool> BoolWords = new(StringComparer.OrdinalIgnoreCase) {
            { "true", true }, { "false", false },
            { "on", true }, { "off", false },
            { "yes", true }, { "no", false },
            { "1", true }, { "0", false }
        };

        public static IReadOnlyCollection<string> BoolValues => BoolWords.Keys;

        public static bool CanParse(Type type) {
            if (type == null) return false;
            if (type.IsArray) {
                var element = type.GetElementType();
                return type.GetArrayRank() == 1 && element != null && !element.IsArray && CanParse(element);
            }

            return type == typeof(string)
                || type == typeof(bool)
                || type == typeof(char)
                || type.IsEnum
                || IntegerTypes.Contains(type)
                || RealTypes.Contains(type)
                || type == typeof(Vector2)
                || type == typeof(Vector3)
                || type == typeof(Vector2Int)
                || type == typeof(Vector3Int);
        }

        public static object Parse(CommandToken token, Type type) {
            if (type.IsArray) return ParseArray(token, type.GetElementType());

            var text = token.Text;
            if (type == typeof(string)) return text;
            if (token.IsBracketGroup && !IsVector(type)) {
                throw new CommandInputException($"Expected a single {TypeNames.Friendly(type)}, not a group: {text}");
            }

            if (type == typeof(bool)) {
                if (BoolWords.TryGetValue(text, out var value)) return value;
                throw new CommandInputException($"'{text}' is not a bool. Use true/false, on/off, yes/no or 1/0.");
            }

            if (type == typeof(char)) {
                if (text.Length == 1) return text[0];
                throw new CommandInputException($"'{text}' is not a single character.");
            }

            if (type.IsEnum) return ParseEnum(text, type);

            if (IntegerTypes.Contains(type)) {
                if (decimal.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var integer)) {
                    try {
                        return Convert.ChangeType(integer, type, CultureInfo.InvariantCulture);
                    } catch (OverflowException) {
                        throw new CommandInputException($"{text} is out of range for {TypeNames.Friendly(type)}.");
                    }
                }

                throw new CommandInputException($"'{text}' is not a whole number ({TypeNames.Friendly(type)}).");
            }

            if (RealTypes.Contains(type)) {
                if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var real)) {
                    return Convert.ChangeType(real, type, CultureInfo.InvariantCulture);
                }

                throw new CommandInputException($"'{text}' is not a number ({TypeNames.Friendly(type)}).");
            }

            if (type == typeof(Vector2)) {
                var v = ParseComponents(token, 2, false);
                return new Vector2(v[0], v[1]);
            }

            if (type == typeof(Vector3)) {
                var v = ParseComponents(token, 3, false);
                return new Vector3(v[0], v[1], v[2]);
            }

            if (type == typeof(Vector2Int)) {
                var v = ParseComponents(token, 2, true);
                return new Vector2Int((int)v[0], (int)v[1]);
            }

            if (type == typeof(Vector3Int)) {
                var v = ParseComponents(token, 3, true);
                return new Vector3Int((int)v[0], (int)v[1], (int)v[2]);
            }

            throw new NotSupportedException($"Parameters of type {TypeNames.Friendly(type)} are not supported.");
        }

        /// <summary>
        /// Builds an array from a [a, b, c] group, or from loose tokens when filling a params parameter.
        /// </summary>
        public static Array ParseArray(IReadOnlyList<CommandToken> elements, Type elementType) {
            var array = Array.CreateInstance(elementType, elements.Count);
            for (var i = 0; i < elements.Count; i++) {
                array.SetValue(Parse(elements[i], elementType), i);
            }

            return array;
        }

        /// <summary>
        /// Lower-cased name with spaces, hyphens and underscores removed, so "full house",
        /// "full-house" and "FullHouse" all match.
        /// </summary>
        public static string NormalizeName(string name) {
            if (string.IsNullOrEmpty(name)) return string.Empty;
            var chars = name.Where(c => c != ' ' && c != '-' && c != '_').Select(char.ToLowerInvariant);
            return new string(chars.ToArray());
        }

        private static Array ParseArray(CommandToken token, Type elementType) {
            if (!token.IsBracketGroup || token.Text[0] != '[') {
                throw new CommandInputException($"Expected a list like [a, b, c] of {TypeNames.Friendly(elementType)}, got: {token.Text}");
            }

            return ParseArray(CommandTokenizer.SplitGroup(token), elementType);
        }

        private static object ParseEnum(string text, Type type) {
            var normalized = NormalizeName(text);
            foreach (var name in Enum.GetNames(type)) {
                if (NormalizeName(name) == normalized) return Enum.Parse(type, name);
            }

            throw new CommandInputException($"'{text}' is not a {type.Name}. Valid values: {string.Join(", ", Enum.GetNames(type))}.");
        }

        private static bool IsVector(Type type) {
            return type == typeof(Vector2) || type == typeof(Vector3) || type == typeof(Vector2Int) || type == typeof(Vector3Int);
        }

        private static float[] ParseComponents(CommandToken token, int count, bool integers) {
            var parts = token.IsBracketGroup
                ? CommandTokenizer.SplitGroup(token)
                : token.Text.Split(',').Select((p, i) => new CommandToken(p.Trim(), false, token.Start, token.End)).ToList();

            var label = integers ? $"{count} whole numbers" : $"{count} numbers";
            if (parts.Count != count) {
                throw new CommandInputException($"Expected {label} like [1, 2{(count == 3 ? ", 3" : string.Empty)}], got: {token.Text}");
            }

            var values = new float[count];
            for (var i = 0; i < count; i++) {
                var text = parts[i].Text;
                if (integers) {
                    if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var whole)) {
                        throw new CommandInputException($"'{text}' is not a whole number in {token.Text}.");
                    }

                    values[i] = whole;
                } else if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out values[i])) {
                    throw new CommandInputException($"'{text}' is not a number in {token.Text}.");
                }
            }

            return values;
        }
    }
}
