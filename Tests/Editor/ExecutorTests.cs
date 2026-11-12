using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace TentmanStudios.DevConsole.Tests {
    public class ExecutorTests {
        private FakeCoroutineHost host;
        private FakeResolver resolver;
        private CommandExecutor executor;
        private List<ConsoleMessage> output;

        [SetUp]
        public void SetUp() {
            host = new FakeCoroutineHost();
            resolver = new FakeResolver();
            var registry = CommandRegistry.FromTypes(new[] { typeof(TestCommands), typeof(TestTarget) });
            executor = new CommandExecutor(registry, host, new ITargetResolver[] { resolver });
            output = new List<ConsoleMessage>();
            executor.Output += output.Add;
        }

        [Test]
        public void Registry_UsesMethodNameWhenNoneGiven_AndFindsPrivateMethods() {
            Assert.That(executor.Registry.TryGet("DefaultName", out _), Is.True);
            Assert.That(executor.Registry.TryGet("test.echo", out var echo), Is.True);
            Assert.That(echo.Method.IsPrivate, Is.True);
        }

        [Test]
        public void Registry_LookupIgnoresCase_AndSupportsAliases() {
            Assert.That(executor.Registry.TryGet("TEST.ADD", out _), Is.True);
            Assert.That(Run("test.alias-a").Message, Is.EqualTo("alias"));
            Assert.That(Run("test.alias-b").Message, Is.EqualTo("alias"));
        }

        [Test]
        public void Registry_ReportsEveryBadDeclarationAtOnce() {
            var error = Assert.Throws<CommandDefinitionException>(() => CommandRegistry.FromTypes(new[] { typeof(BadParameterCommands) }));
            Assert.That(error.Problems, Has.Count.EqualTo(3));
            Assert.That(error.Message, Does.Contain("ref/out"));
            Assert.That(error.Message, Does.Contain("unsupported type object"));
            Assert.That(error.Message, Does.Contain("'bad name'"));
        }

        [Test]
        public void Registry_RejectsDuplicateNamesIgnoringCase() {
            var error = Assert.Throws<CommandDefinitionException>(() =>
                CommandRegistry.FromTypes(new[] { typeof(DuplicateCommandsA), typeof(DuplicateCommandsB) }));
            Assert.That(error.Message, Does.Contain("declared more than once"));
        }

        [Test]
        public void Discover_SkipsTestAssemblies_AndIncludesBuiltIns() {
            var registry = CommandRegistry.Discover();
            Assert.That(registry.TryGet("test.add", out _), Is.False);
            Assert.That(registry.TryGet("help", out _), Is.True);
            Assert.That(registry.TryGet("commands", out _), Is.True);
        }

        [Test]
        public void Usage_ShowsTypesDefaultsAndParams() {
            executor.Registry.TryGet("test.add", out var add);
            executor.Registry.TryGet("test.sum", out var sum);
            Assert.That(add.Usage, Is.EqualTo("test.add <a:int> [b:int = 2]"));
            Assert.That(sum.Usage, Is.EqualTo("test.sum <label:string> <values:int...>"));
        }

        [Test]
        public void Execute_FillsDefaultsAndFormatsResult() {
            Assert.That(Run("test.add 3").Message, Is.EqualTo("5"));
            Assert.That(Run("test.add 3 4").Message, Is.EqualTo("7"));
        }

        [Test]
        public void Execute_QuotedStringAndEnum() {
            Assert.That(Run("test.echo \"Odd Repeater\"").Message, Is.EqualTo("Odd Repeater"));
            Assert.That(Run("test.hand \"full house\"").Message, Is.EqualTo("FullHouse"));
        }

        [Test]
        public void Execute_ParamsFromLooseTokensOrOneGroup() {
            Assert.That(Run("test.sum x 1 2 3").Message, Is.EqualTo("6"));
            Assert.That(Run("test.sum x [4, 5]").Message, Is.EqualTo("9"));
            Assert.That(Run("test.sum x").Message, Is.EqualTo("0"));
        }

        [Test]
        public void Execute_FormatsVectorsListsAndMaps() {
            Assert.That(Run("test.vec [1, 2, 3]").Message, Is.EqualTo(new Vector3(1, 2, 3).ToString(null, System.Globalization.CultureInfo.InvariantCulture)));
            Assert.That(Run("test.list").Message, Is.EqualTo("[a, b]"));
            Assert.That(Run("test.map").Message, Is.EqualTo("x: 1"));
        }

        [Test]
        public void Execute_VoidCommandSucceedsWithoutMessage() {
            var result = Run("test.void");
            Assert.That(result.Success, Is.True);
            Assert.That(result.Message, Is.Null);
        }

        [Test]
        public void Execute_InputErrorsFailWithUsage() {
            var missing = executor.Execute("test.add");
            Assert.That(missing.Success, Is.False);
            Assert.That(missing.Message, Does.Contain("Missing argument 'a'").And.Contain("Usage: test.add"));

            var extra = executor.Execute("test.add 1 2 3");
            Assert.That(extra.Message, Does.Contain("Too many arguments"));

            var badType = executor.Execute("test.add one");
            Assert.That(badType.Message, Does.Contain("Argument 'a'"));
        }

        [Test]
        public void Execute_UnknownAndEmpty_Fail() {
            Assert.That(executor.Execute("nope").Message, Does.Contain("Unknown command 'nope'"));
            Assert.That(executor.Execute("   ").Success, Is.False);
        }

        [Test]
        public void Execute_CommandException_FailsAndLogsIt() {
            LogAssert.Expect(LogType.Exception, new Regex("boom"));
            var result = executor.Execute("test.fail");
            Assert.That(result.Success, Is.False);
            Assert.That(result.Message, Is.EqualTo("'test.fail' failed: InvalidOperationException: boom"));
        }

        [Test]
        public void Execute_InstanceCommand_UsesResolvedTarget() {
            Assert.That(Run("test.count").Message, Is.EqualTo("1"));
            Assert.That(Run("test.count").Message, Is.EqualTo("2"));
            Assert.That(resolver.Target, Is.Not.Null);
        }

        [Test]
        public void Execute_InstanceCommand_WithoutTarget_Fails() {
            var registry = CommandRegistry.FromTypes(new[] { typeof(TestTarget) });
            var noTargets = new CommandExecutor(registry, host, new ITargetResolver[0]);
            var result = noTargets.Execute("test.count");
            Assert.That(result.Success, Is.False);
            Assert.That(result.Message, Does.Contain("needs an active TestTarget"));
        }

        [Test]
        public void Execute_Coroutine_IsPendingThenReportsFinish() {
            var result = executor.Execute("test.routine");
            Assert.That(result.IsPending, Is.True);
            Assert.That(host.Started, Has.Count.EqualTo(1));
            Assert.That(output, Is.Empty);

            host.Drain();
            Assert.That(output.Single().Type, Is.EqualTo(ConsoleMessageType.Result));
            Assert.That(output.Single().Text, Does.StartWith("Finished 'test.routine' in "));
        }

        [Test]
        public void Execute_CoroutineException_ReportsError() {
            LogAssert.Expect(LogType.Exception, new Regex("routine boom"));
            executor.Execute("test.routine-fail");
            host.Drain();
            Assert.That(output.Single().Type, Is.EqualTo(ConsoleMessageType.Error));
            Assert.That(output.Single().Text, Does.Contain("routine boom"));
        }

        [Test]
        public void Execute_CompletedTask_ReturnsItsResult() {
            var result = Run("test.task");
            Assert.That(result.IsPending, Is.False);
            Assert.That(result.Message, Is.EqualTo("5"));
        }

        [Test]
        public void DevConsole_HelpAndCommands_UseRealRegistry() {
            var help = DevConsole.Execute("help commands");
            Assert.That(help.Success, Is.True);
            Assert.That(help.Message, Does.StartWith("commands [filter:string = \"\"]"));

            var listed = DevConsole.Execute("commands hel");
            Assert.That(listed.Message, Does.StartWith("help <command:string>"));

            Assert.That(DevConsole.Execute("help nope").Message, Does.Contain("Unknown command 'nope'"));
        }

        private CommandResult Run(string line) {
            var result = executor.Execute(line);
            Assert.That(result.Success, Is.True, result.Message);
            return result;
        }
    }
}
