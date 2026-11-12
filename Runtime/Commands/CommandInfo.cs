using System;
using System.Linq;
using System.Reflection;
using System.Text;

namespace TentmanStudios.DevConsole {
    /// <summary>
    /// One registered command: the method it calls and how it is shown to the user.
    /// </summary>
    public sealed class CommandInfo {
        public string Name { get; }
        public string Description { get; }
        public MethodInfo Method { get; }
        public ParameterInfo[] Parameters { get; }
        public bool IsStatic => Method.IsStatic;
        public Type DeclaringType => Method.DeclaringType;

        /// <summary>
        /// The last parameter is a C# params array.
        /// </summary>
        public bool HasParamsArray { get; }

        /// <summary>
        /// e.g. <c>dice.give &lt;dieName:string&gt; [slot:int = 1]</c>
        /// </summary>
        public string Usage { get; }

        public CommandInfo(string name, string description, MethodInfo method) {
            Name = name;
            Description = string.IsNullOrWhiteSpace(description) ? null : description;
            Method = method ?? throw new ArgumentNullException(nameof(method));
            Parameters = method.GetParameters();
            HasParamsArray = Parameters.Length > 0 && Parameters[^1].IsDefined(typeof(ParamArrayAttribute), false);
            Usage = BuildUsage();
        }

        public string Location => $"{DeclaringType?.FullName}.{Method.Name}";

        /// <summary>
        /// The parameter that the argument at this zero-based position fills. Every argument past
        /// the fixed parameters goes to a params array; otherwise there is no such parameter.
        /// </summary>
        public bool TryGetParameterForArgument(int argumentIndex, out ParameterInfo parameter, out Type valueType) {
            parameter = null;
            valueType = null;
            if (argumentIndex < 0 || Parameters.Length == 0) return false;

            var lastIndex = Parameters.Length - 1;
            if (argumentIndex >= lastIndex && HasParamsArray) {
                parameter = Parameters[lastIndex];
                valueType = parameter.ParameterType.GetElementType();
                return true;
            }

            if (argumentIndex > lastIndex) return false;
            parameter = Parameters[argumentIndex];
            valueType = parameter.ParameterType;
            return true;
        }

        public static string DescribeParameter(ParameterInfo parameter, bool isParams) {
            var type = isParams ? parameter.ParameterType.GetElementType() : parameter.ParameterType;
            var core = $"{parameter.Name}:{TypeNames.Friendly(type)}";
            if (isParams) return $"<{core}...>";
            if (parameter.HasDefaultValue) return $"[{core} = {FormatDefault(parameter.DefaultValue)}]";
            return $"<{core}>";
        }

        private string BuildUsage() {
            var usage = new StringBuilder(Name);
            for (var i = 0; i < Parameters.Length; i++) {
                usage.Append(' ').Append(DescribeParameter(Parameters[i], HasParamsArray && i == Parameters.Length - 1));
            }

            return usage.ToString();
        }

        private static string FormatDefault(object value) {
            return value switch {
                null => "null",
                string s => CommandTokenizer.Quote(s),
                bool b => b ? "true" : "false",
                IFormattable f => f.ToString(null, System.Globalization.CultureInfo.InvariantCulture),
                _ => value.ToString()
            };
        }

        public override string ToString() => Usage;

        internal bool NameMatches(string name) => string.Equals(Name, name, StringComparison.OrdinalIgnoreCase);

        internal static bool IsValidName(string name) => !string.IsNullOrEmpty(name) && !name.Any(c => char.IsWhiteSpace(c) || c == '"');
    }
}
