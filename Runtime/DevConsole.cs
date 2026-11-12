using System;
using System.Collections.Generic;
using UnityEngine;

namespace TentmanStudios.DevConsole {
    /// <summary>
    /// Entry point for running commands from code, tools and test harnesses, with or without the console UI.
    /// </summary>
    public static class DevConsole {
        private static readonly List<ITargetResolver> CustomResolvers = new();
        private static CommandExecutor executor;
        private static SuggestionEngine suggestions;

        /// <summary>
        /// Messages that are not Unity log lines: results of coroutine and Task commands.
        /// </summary>
        public static event Action<ConsoleMessage> Output;

        public static CommandRegistry Registry => Executor.Registry;

        /// <summary>
        /// Runs one command line. Safe to call from Unity CLI eval and playtest drivers.
        /// </summary>
        public static CommandResult Execute(string line) {
            return Executor.Execute(line);
        }

        /// <summary>
        /// Suggestions for the word at the caret, and the signature of the command being typed.
        /// </summary>
        public static SuggestionSet Suggest(string line, int caret) {
            suggestions ??= new SuggestionEngine(Registry);
            return suggestions.Suggest(line, caret);
        }

        /// <summary>
        /// Adds a resolver tried before the default scene search, e.g. one that returns project services.
        /// </summary>
        public static void AddTargetResolver(ITargetResolver resolver) {
            if (resolver == null) throw new ArgumentNullException(nameof(resolver));
            if (!CustomResolvers.Contains(resolver)) CustomResolvers.Add(resolver);
            executor = null;
        }

        private static CommandExecutor Executor {
            get {
                if (executor != null) return executor;

                var resolvers = new List<ITargetResolver>(CustomResolvers) { new SceneComponentResolver() };
                var created = new CommandExecutor(CommandRegistry.Discover(), new PlayModeCoroutineHost(), resolvers);
                created.Output += message => Output?.Invoke(message);
                executor = created;
                return executor;
            }
        }

        // Static state survives entering Play mode when domain reload is disabled; start each session clean.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() {
            executor = null;
            suggestions = null;
            CustomResolvers.Clear();
            Output = null;
        }
    }
}
