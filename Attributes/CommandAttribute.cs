using System;
using System.Diagnostics;
using UnityEngine.Scripting;

namespace TentmanStudios.DevConsole {
    /// <summary>
    /// Marks a method as a console command. With no name, the method name is used.
    /// </summary>
    /// <remarks>
    /// The conditionals drop every use of this attribute from builds without the console,
    /// so command methods carry no console metadata into production. In console builds,
    /// deriving from PreserveAttribute stops managed code stripping from removing
    /// methods that are only ever called through reflection.
    /// </remarks>
    [Conditional("UNITY_EDITOR"), Conditional(DevConsoleDefines.Symbol)]
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true, Inherited = false)]
    public sealed class CommandAttribute : PreserveAttribute {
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
