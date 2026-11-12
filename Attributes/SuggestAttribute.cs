using System;
using System.Diagnostics;
using UnityEngine.Scripting;

namespace TentmanStudios.DevConsole {
    /// <summary>
    /// Supplies argument suggestions for a command parameter from a suggestion source type.
    /// The type must implement the console's ISuggestionSource; the registry rejects it otherwise.
    /// </summary>
    [Conditional("UNITY_EDITOR"), Conditional(DevConsoleDefines.Symbol)]
    [AttributeUsage(AttributeTargets.Parameter, AllowMultiple = false, Inherited = false)]
    public sealed class SuggestAttribute : PreserveAttribute {
        public Type SourceType { get; }

        public SuggestAttribute(Type sourceType) {
            SourceType = sourceType ?? throw new ArgumentNullException(nameof(sourceType));
        }
    }
}
