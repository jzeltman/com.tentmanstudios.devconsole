using System;
using System.Diagnostics;

namespace TentmanStudios.DevConsole {
    /// <summary>
    /// Marks a method as a console command. With no name, the method name is used.
    /// </summary>
    /// <remarks>
    /// The conditionals drop every use of this attribute from builds without the console,
    /// so command methods carry no console metadata into production.
    /// </remarks>
    [Conditional("UNITY_EDITOR"), Conditional(DevConsoleDefines.Symbol)]
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true, Inherited = false)]
    public sealed class CommandAttribute : Attribute {
        public string Name { get; }
        public string Description { get; }

        public CommandAttribute() : this(null, null) {
        }

        public CommandAttribute(string name) : this(name, null) {
        }

        public CommandAttribute(string name, string description) {
            Name = name;
            Description = description;
        }
    }
}
