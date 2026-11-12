using System;
using System.Collections.Generic;

namespace TentmanStudios.DevConsole {
    /// <summary>
    /// Short, C#-style type names for usage lines and error messages.
    /// </summary>
    public static class TypeNames {
        private static readonly Dictionary<Type, string> Aliases = new() {
            { typeof(bool), "bool" },
            { typeof(byte), "byte" },
            { typeof(sbyte), "sbyte" },
            { typeof(short), "short" },
            { typeof(ushort), "ushort" },
            { typeof(int), "int" },
            { typeof(uint), "uint" },
            { typeof(long), "long" },
            { typeof(ulong), "ulong" },
            { typeof(float), "float" },
            { typeof(double), "double" },
            { typeof(decimal), "decimal" },
            { typeof(char), "char" },
            { typeof(string), "string" },
            { typeof(object), "object" },
            { typeof(void), "void" }
        };

        public static string Friendly(Type type) {
            if (type == null) return "?";
            if (Aliases.TryGetValue(type, out var alias)) return alias;
            if (type.IsArray) return Friendly(type.GetElementType()) + "[]";
            return type.Name;
        }
    }
}
