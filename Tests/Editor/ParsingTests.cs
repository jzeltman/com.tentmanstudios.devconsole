using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace TentmanStudios.DevConsole.Tests {
    public class ParsingTests {
        [Test]
        public void Tokenize_SplitsOnWhitespaceAndKeepsQuotesAndGroups() {
            var tokens = CommandTokenizer.Tokenize("dice.give  \"Odd Repeater\" [1, 2] (3 4) 5");
            Assert.That(tokens.Select(t => t.Text), Is.EqualTo(new[] { "dice.give", "Odd Repeater", "[1, 2]", "(3 4)", "5" }));
            Assert.That(tokens[1].IsQuoted, Is.True);
            Assert.That(tokens[2].IsBracketGroup, Is.True);
            Assert.That(tokens[1].Start, Is.EqualTo(11));
            Assert.That(tokens[1].End, Is.EqualTo(25));
        }

        [Test]
        public void Tokenize_UnescapesQuotesAndBackslashes() {
            var tokens = CommandTokenizer.Tokenize("say \"a \\\"b\\\" c\\\\\"");
            Assert.That(tokens[1].Text, Is.EqualTo("a \"b\" c\\"));
        }

        [Test]
        public void Tokenize_UnclosedQuoteOrGroup_Throws() {
            Assert.Throws<CommandInputException>(() => CommandTokenizer.Tokenize("say \"open"));
            Assert.Throws<CommandInputException>(() => CommandTokenizer.Tokenize("sum [1, 2"));
        }

        [Test]
        public void SplitGroup_CommaInsideQuotesStaysInElement() {
            var group = CommandTokenizer.Tokenize("[\"a, b\", c]")[0];
            Assert.That(CommandTokenizer.SplitGroup(group).Select(t => t.Text), Is.EqualTo(new[] { "a, b", "c" }));
        }

        [TestCase("plain", "plain")]
        [TestCase("Full House", "\"Full House\"")]
        [TestCase("say \"hi\"", "\"say \\\"hi\\\"\"")]
        [TestCase("", "\"\"")]
        public void Quote_RoundTripsThroughTokenizer(string value, string expected) {
            var quoted = CommandTokenizer.Quote(value);
            Assert.That(quoted, Is.EqualTo(expected));
            Assert.That(CommandTokenizer.Tokenize("cmd " + quoted).Last().Text, Is.EqualTo(value));
        }

        [Test]
        public void Parse_Primitives() {
            Assert.That(Parse<int>("-12"), Is.EqualTo(-12));
            Assert.That(Parse<float>("1.5"), Is.EqualTo(1.5f));
            Assert.That(Parse<double>("2e3"), Is.EqualTo(2000d));
            Assert.That(Parse<long>("9000000000"), Is.EqualTo(9000000000L));
            Assert.That(Parse<char>("x"), Is.EqualTo('x'));
            Assert.That(Parse<string>("anything"), Is.EqualTo("anything"));
        }

        [TestCase("true", true)]
        [TestCase("OFF", false)]
        [TestCase("yes", true)]
        [TestCase("0", false)]
        public void Parse_BoolSynonyms(string text, bool expected) {
            Assert.That(Parse<bool>(text), Is.EqualTo(expected));
        }

        [TestCase("FullHouse")]
        [TestCase("\"full house\"")]
        [TestCase("full-house")]
        [TestCase("FULL_HOUSE")]
        public void Parse_EnumIgnoresCaseSpacesAndHyphens(string text) {
            Assert.That(Parse<TestHand>(text), Is.EqualTo(TestHand.FullHouse));
        }

        [Test]
        public void Parse_UnknownEnum_ListsValidValues() {
            var error = Assert.Throws<CommandInputException>(() => Parse<TestHand>("Flush"));
            Assert.That(error.Message, Does.Contain("Single, FullHouse, LargeStraight"));
        }

        [Test]
        public void Parse_Vectors() {
            Assert.That(Parse<Vector3>("[1, 2.5, -3]"), Is.EqualTo(new Vector3(1f, 2.5f, -3f)));
            Assert.That(Parse<Vector2>("(4 5)"), Is.EqualTo(new Vector2(4f, 5f)));
            Assert.That(Parse<Vector2Int>("6,7"), Is.EqualTo(new Vector2Int(6, 7)));
            Assert.Throws<CommandInputException>(() => Parse<Vector3>("[1, 2]"));
            Assert.Throws<CommandInputException>(() => Parse<Vector2Int>("[1.5, 2]"));
        }

        [Test]
        public void Parse_ArrayFromGroup() {
            Assert.That(Parse<int[]>("[1, 2 3]"), Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.That(Parse<string[]>("[\"a b\", c]"), Is.EqualTo(new[] { "a b", "c" }));
            Assert.Throws<CommandInputException>(() => Parse<int[]>("1"));
        }

        [Test]
        public void Parse_BadNumbers_Throw() {
            Assert.Throws<CommandInputException>(() => Parse<int>("1.5"));
            Assert.Throws<CommandInputException>(() => Parse<int>("abc"));
            Assert.Throws<CommandInputException>(() => Parse<byte>("300"));
            Assert.Throws<CommandInputException>(() => Parse<int>("[1]"));
        }

        [Test]
        public void CanParse_RejectsNestedArraysAndObjects() {
            Assert.That(ArgumentParser.CanParse(typeof(int[])), Is.True);
            Assert.That(ArgumentParser.CanParse(typeof(int[][])), Is.False);
            Assert.That(ArgumentParser.CanParse(typeof(object)), Is.False);
        }

        private static T Parse<T>(string text) {
            return (T)ArgumentParser.Parse(CommandTokenizer.Tokenize(text)[0], typeof(T));
        }
    }
}
