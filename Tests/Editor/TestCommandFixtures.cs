using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace TentmanStudios.DevConsole.Tests {
    public enum TestHand {
        Single,
        FullHouse,
        LargeStraight
    }

    internal static class TestCommands {
        [Command("test.add", "Adds two numbers.")]
        private static int Add(int a, int b = 2) => a + b;

        [Command("test.echo")]
        private static string Echo(string text) => text;

        [Command("test.hand")]
        private static TestHand Hand(TestHand hand) => hand;

        [Command("test.sum")]
        private static int Sum(string label, params int[] values) {
            var total = 0;
            foreach (var value in values) total += value;
            return total;
        }

        [Command("test.vec")]
        private static Vector3 Vec(Vector3 value) => value;

        [Command("test.list")]
        private static string[] List() => new[] { "a", "b" };

        [Command("test.map")]
        private static Dictionary<string, int> Map() => new() { { "x", 1 } };

        [Command("test.fail")]
        private static void Fail() => throw new InvalidOperationException("boom");

        [Command("test.void")]
        private static void Nothing() {
        }

        [Command("test.routine")]
        private static IEnumerator Routine() {
            yield return null;
            yield return 1;
        }

        [Command("test.routine-fail")]
        private static IEnumerator RoutineFail() {
            yield return null;
            throw new InvalidOperationException("routine boom");
        }

        [Command("test.task")]
        private static Task<int> TaskValue() => Task.FromResult(5);

        [Command]
        private static string DefaultName() => "default";

        [Command("test.alias-a"), Command("test.alias-b")]
        private static string Alias() => "alias";
    }

    internal sealed class FruitSource : ISuggestionSource {
        public IEnumerable<string> GetSuggestions(SuggestionContext context) {
            return new[] { "Apple", "Blood Orange", "Banana", "Apple" };
        }
    }

    internal sealed class ThrowingSource : ISuggestionSource {
        public IEnumerable<string> GetSuggestions(SuggestionContext context) {
            throw new InvalidOperationException("source boom");
        }
    }

    internal abstract class AbstractSource : ISuggestionSource {
        public abstract IEnumerable<string> GetSuggestions(SuggestionContext context);
    }

    internal static class SuggestCommands {
        [Command("test.fruit")]
        private static string Fruit([Suggest(typeof(FruitSource))] string fruit, bool ripe = true) => fruit;

        [Command("test.throwing")]
        private static void Throwing([Suggest(typeof(ThrowingSource))] string value) {
        }
    }

    internal static class BadSuggestCommands {
        [Command("bad.suggest-type")]
        private static void NotASource([Suggest(typeof(string))] string value) {
        }

        [Command("bad.suggest-abstract")]
        private static void Abstract([Suggest(typeof(AbstractSource))] string value) {
        }
    }

    internal sealed class TestTarget {
        private int count;

        [Command("test.count")]
        private int Increment() => ++count;
    }

    internal static class BadParameterCommands {
        [Command("bad.ref")]
        private static void Ref(ref int value) {
        }

        [Command("bad.type")]
        private static void Unsupported(object value) {
        }

        [Command("bad name")]
        private static void Spaced() {
        }
    }

    internal static class DuplicateCommandsA {
        [Command("dup.same")]
        private static void First() {
        }
    }

    internal static class DuplicateCommandsB {
        [Command("DUP.same")]
        private static void Second() {
        }
    }

    internal sealed class FakeCoroutineHost : ICoroutineHost {
        public readonly List<IEnumerator> Started = new();

        public void Run(IEnumerator routine) => Started.Add(routine);

        public void Drain() {
            foreach (var routine in Started) {
                while (routine.MoveNext()) {
                }
            }
        }
    }

    internal sealed class FakeResolver : ITargetResolver {
        public readonly TestTarget Target = new();

        public bool TryResolve(Type type, out object target) {
            target = type == typeof(TestTarget) ? Target : null;
            return target != null;
        }
    }
}
