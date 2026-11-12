using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace TentmanStudios.DevConsole {
    /// <summary>
    /// Runs command lines: tokenize, look up, bind, find the target, invoke, report.
    /// Coroutine and Task commands return a pending result and report their outcome through Output.
    /// </summary>
    public sealed class CommandExecutor {
        private readonly CommandRegistry registry;
        private readonly ICoroutineHost coroutineHost;
        private readonly IReadOnlyList<ITargetResolver> resolvers;

        public event Action<ConsoleMessage> Output;

        public CommandRegistry Registry => registry;

        public CommandExecutor(CommandRegistry registry, ICoroutineHost coroutineHost, IReadOnlyList<ITargetResolver> resolvers) {
            this.registry = registry ?? throw new ArgumentNullException(nameof(registry));
            this.coroutineHost = coroutineHost ?? throw new ArgumentNullException(nameof(coroutineHost));
            this.resolvers = resolvers ?? throw new ArgumentNullException(nameof(resolvers));
        }

        public CommandResult Execute(string line) {
            CommandInfo command = null;
            try {
                var tokens = CommandTokenizer.Tokenize(line);
                if (tokens.Count == 0) return CommandResult.Fail("Nothing to run.");

                var name = tokens[0].Text;
                if (!registry.TryGet(name, out command)) {
                    return CommandResult.Fail($"Unknown command '{name}'. Run 'commands' to list them.");
                }

                var arguments = CommandBinder.Bind(command, tokens.Skip(1).ToList());
                var target = command.IsStatic ? null : ResolveTarget(command);
                var returned = Invoke(command, target, arguments);
                return HandleReturn(command, returned);
            } catch (CommandInputException e) {
                return CommandResult.Fail(e.Message);
            } catch (Exception e) {
                UnityEngine.Debug.LogException(e);
                var label = command != null ? $"'{command.Name}' failed" : "Command failed";
                return CommandResult.Fail($"{label}: {e.GetType().Name}: {e.Message}");
            }
        }

        private object ResolveTarget(CommandInfo command) {
            foreach (var resolver in resolvers) {
                if (resolver.TryResolve(command.DeclaringType, out var target) && target != null) return target;
            }

            throw new CommandInputException($"'{command.Name}' needs an active {command.DeclaringType.Name}, and none was found.");
        }

        private static object Invoke(CommandInfo command, object target, object[] arguments) {
            try {
                return command.Method.Invoke(target, arguments);
            } catch (TargetInvocationException e) when (e.InnerException != null) {
                // Rethrow the command's own exception so the report names it, not the reflection wrapper.
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.InnerException).Throw();
                throw;
            }
        }

        private CommandResult HandleReturn(CommandInfo command, object returned) {
            var returnType = command.Method.ReturnType;
            if (returnType == typeof(void)) return CommandResult.Ok(null);

            if (returned is IEnumerator routine) {
                coroutineHost.Run(Track(command, routine));
                return CommandResult.Pending($"Started '{command.Name}'.");
            }

            if (returned is Task task) {
                if (task.IsCompleted) return TaskOutcome(command, task, null);

                var stopwatch = Stopwatch.StartNew();
                var scheduler = SynchronizationContext.Current != null ? TaskScheduler.FromCurrentSynchronizationContext() : TaskScheduler.Current;
                task.ContinueWith(t => {
                    var outcome = TaskOutcome(command, t, stopwatch.Elapsed);
                    Publish(outcome.Message, outcome.Success ? ConsoleMessageType.Result : ConsoleMessageType.Error);
                }, scheduler);
                return CommandResult.Pending($"Started '{command.Name}'.");
            }

            return CommandResult.Ok(ResultFormatter.Format(returned));
        }

        private CommandResult TaskOutcome(CommandInfo command, Task task, TimeSpan? elapsed) {
            var took = elapsed.HasValue ? $" in {elapsed.Value.TotalSeconds:0.0}s" : string.Empty;
            if (task.IsFaulted) {
                var error = task.Exception?.GetBaseException();
                if (error != null) UnityEngine.Debug.LogException(error);
                return CommandResult.Fail($"'{command.Name}' failed{took}: {error?.Message}");
            }

            if (task.IsCanceled) return CommandResult.Fail($"'{command.Name}' was cancelled{took}.");

            var resultProperty = task.GetType().IsGenericType ? task.GetType().GetProperty("Result") : null;
            if (resultProperty == null || resultProperty.PropertyType.Name == "VoidTaskResult") {
                return CommandResult.Ok(elapsed.HasValue ? $"Finished '{command.Name}'{took}." : null);
            }

            var value = ResultFormatter.Format(resultProperty.GetValue(task));
            return CommandResult.Ok(elapsed.HasValue ? $"Finished '{command.Name}'{took}: {value}" : value);
        }

        /// <summary>
        /// Steps the command's coroutine so its exceptions and completion are reported to the console.
        /// Yielded values pass through unchanged, so nested coroutines and wait instructions still work.
        /// </summary>
        private IEnumerator Track(CommandInfo command, IEnumerator routine) {
            var stopwatch = Stopwatch.StartNew();
            while (true) {
                object current;
                try {
                    if (!routine.MoveNext()) break;
                    current = routine.Current;
                } catch (Exception e) {
                    UnityEngine.Debug.LogException(e);
                    Publish($"'{command.Name}' failed after {stopwatch.Elapsed.TotalSeconds:0.0}s: {e.Message}", ConsoleMessageType.Error);
                    yield break;
                }

                yield return current;
            }

            Publish($"Finished '{command.Name}' in {stopwatch.Elapsed.TotalSeconds:0.0}s.", ConsoleMessageType.Result);
        }

        private void Publish(string text, ConsoleMessageType type) {
            Output?.Invoke(new ConsoleMessage(text, type));
        }
    }
}
