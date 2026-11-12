using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace TentmanStudios.DevConsole.Tests {
    public class SuggestionTests {
        private SuggestionEngine engine;

        [SetUp]
        public void SetUp() {
            var registry = CommandRegistry.FromTypes(new[] { typeof(TestCommands), typeof(TestTarget), typeof(SuggestCommands) });
            engine = new SuggestionEngine(registry);
        }

        [Test]
        public void EmptyLine_SuggestsEveryCommand() {
            var set = Suggest("");
            Assert.That(set.Items.Count, Is.GreaterThan(10));
            Assert.That(set.Items.All(i => i.Kind == SuggestionKind.Command), Is.True);
            Assert.That(set.Command, Is.Null);
        }

        [Test]
        public void CommandPrefix_ComesFirstInNameOrder() {
            var labels = Labels(Suggest("test.a"));
            Assert.That(labels.Take(3), Is.EqualTo(new[] { "test.add", "test.alias-a", "test.alias-b" }));
        }

        [Test]
        public void CommandWordStartAndFuzzy_Match() {
            Assert.That(Labels(Suggest("ali")), Does.Contain("test.alias-a"));
            Assert.That(Labels(Suggest("ali")), Does.Not.Contain("test.add"));
            Assert.That(Labels(Suggest("tfr")), Does.Contain("test.fruit"));
        }

        [Test]
        public void CommandSuggestion_DetailIsDescriptionOrUsage() {
            var set = Suggest("test.ad");
            Assert.That(set.Items[0].Detail, Is.EqualTo("Adds two numbers."));
            Assert.That(Suggest("test.ech").Items[0].Detail, Is.EqualTo("test.echo <text:string>"));
        }

        [Test]
        public void EnumParameter_SuggestsAllValuesInDeclaredOrder() {
            var set = Suggest("test.hand ");
            Assert.That(Labels(set), Is.EqualTo(new[] { "Single", "FullHouse", "LargeStraight" }));
            Assert.That(set.Command.Name, Is.EqualTo("test.hand"));
            Assert.That(set.ActiveParameter, Is.EqualTo(0));
        }

        [Test]
        public void EnumParameter_MatchesWordInsideValue() {
            Assert.That(Labels(Suggest("test.hand ho")), Is.EqualTo(new[] { "FullHouse" }));
        }

        [Test]
        public void OpenQuote_StillSuggestsAndReplacesFromTheQuote() {
            var set = Suggest("test.hand \"full h");
            Assert.That(Labels(set), Is.EqualTo(new[] { "FullHouse" }));
            Assert.That(set.ReplaceStart, Is.EqualTo(10));
        }

        [Test]
        public void Apply_ReplacesWordAndAddsSpaceAtEnd() {
            const string line = "test.hand fu";
            var set = Suggest(line);
            var result = set.Apply(line, set.Items[0], out var caret);
            Assert.That(result, Is.EqualTo("test.hand FullHouse "));
            Assert.That(caret, Is.EqualTo(result.Length));
        }

        [Test]
        public void Apply_MidWordReplacesWholeWordWithoutExtraSpace() {
            const string line = "test.hand Full more";
            var set = engine.Suggest(line, 12);
            Assert.That(set.ReplaceEnd, Is.EqualTo(14));
            var result = set.Apply(line, set.Items.Single(i => i.Label == "FullHouse"), out var caret);
            Assert.That(result, Is.EqualTo("test.hand FullHouse more"));
            Assert.That(caret, Is.EqualTo(19));
        }

        [Test]
        public void SourceValues_AreDistinctFilteredAndQuotedWhenNeeded() {
            Assert.That(Labels(Suggest("test.fruit ")), Is.EqualTo(new[] { "Apple", "Blood Orange", "Banana" }));

            var orange = Suggest("test.fruit bl").Items.Single();
            Assert.That(orange.Label, Is.EqualTo("Blood Orange"));
            Assert.That(orange.InsertText, Is.EqualTo("\"Blood Orange\""));

            Assert.That(Labels(Suggest("test.fruit orange")), Is.EqualTo(new[] { "Blood Orange" }));
        }

        [Test]
        public void SecondParameter_BoolSuggestions() {
            var set = Suggest("test.fruit Apple ");
            Assert.That(Labels(set), Is.EqualTo(new[] { "true", "false" }));
            Assert.That(set.ActiveParameter, Is.EqualTo(1));
        }

        [Test]
        public void PastLastParameter_HasSignatureButNoItems() {
            var set = Suggest("test.add 1 2 ");
            Assert.That(set.Items, Is.Empty);
            Assert.That(set.Command.Name, Is.EqualTo("test.add"));
            Assert.That(set.ActiveParameter, Is.EqualTo(-1));
        }

        [Test]
        public void ParamsArguments_StayOnTheParamsParameter() {
            Assert.That(Suggest("test.sum x 1 2 ").ActiveParameter, Is.EqualTo(1));
        }

        [Test]
        public void BracketGroup_ShowsSignatureOnly() {
            var set = Suggest("test.vec [1, 2");
            Assert.That(set.Items, Is.Empty);
            Assert.That(set.ActiveParameter, Is.EqualTo(0));
        }

        [Test]
        public void UnknownCommand_HasNoSuggestions() {
            Assert.That(Suggest("nope ").Items, Is.Empty);
            Assert.That(Suggest("nope ").Command, Is.Null);
        }

        [Test]
        public void ThrowingSource_LogsAndSuggestsNothing() {
            LogAssert.Expect(LogType.Exception, new Regex("source boom"));
            Assert.That(Suggest("test.throwing ").Items, Is.Empty);
        }

        [Test]
        public void Registry_RejectsInvalidSuggestSources() {
            var error = Assert.Throws<CommandDefinitionException>(() => CommandRegistry.FromTypes(new[] { typeof(BadSuggestCommands) }));
            Assert.That(error.Problems, Has.Count.EqualTo(2));
            Assert.That(error.Message, Does.Contain("doesn't implement ISuggestionSource"));
            Assert.That(error.Message, Does.Contain("public parameterless constructor"));
        }

        [Test]
        public void Help_SuggestsCommandNamesFromRealRegistry() {
            var set = DevConsole.Suggest("help comm", 9);
            Assert.That(set.Items.Select(i => i.Label), Does.Contain("commands"));
        }

        private SuggestionSet Suggest(string line) => engine.Suggest(line, line.Length);

        private static string[] Labels(SuggestionSet set) => set.Items.Select(i => i.Label).ToArray();
    }
}
