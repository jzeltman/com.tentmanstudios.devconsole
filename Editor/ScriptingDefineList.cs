using System;
using System.Collections.Generic;
using System.Linq;

namespace TentmanStudios.DevConsole.Editor {
    /// <summary>
    /// Adds and removes one symbol from a define list without disturbing the others or their order.
    /// </summary>
    public static class ScriptingDefineList {
        public static bool Contains(IEnumerable<string> defines, string symbol) {
            RequireSymbol(symbol);
            return defines != null && defines.Any(d => string.Equals(d?.Trim(), symbol, StringComparison.Ordinal));
        }

        public static string[] With(IEnumerable<string> defines, string symbol) {
            RequireSymbol(symbol);
            var list = Clean(defines);
            if (!list.Contains(symbol)) list.Add(symbol);
            return list.ToArray();
        }

        public static string[] Without(IEnumerable<string> defines, string symbol) {
            RequireSymbol(symbol);
            var list = Clean(defines);
            list.RemoveAll(d => d == symbol);
            return list.ToArray();
        }

        public static string[] Set(IEnumerable<string> defines, string symbol, bool enabled) {
            return enabled ? With(defines, symbol) : Without(defines, symbol);
        }

        private static List<string> Clean(IEnumerable<string> defines) {
            if (defines == null) return new List<string>();
            return defines.Select(d => d?.Trim()).Where(d => !string.IsNullOrEmpty(d)).ToList();
        }

        private static void RequireSymbol(string symbol) {
            if (string.IsNullOrWhiteSpace(symbol)) throw new ArgumentException("Symbol must not be empty.", nameof(symbol));
        }
    }
}
