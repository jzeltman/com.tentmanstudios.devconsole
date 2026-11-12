using System;
using NUnit.Framework;
using TentmanStudios.DevConsole.Editor;

namespace TentmanStudios.DevConsole.Tests {
    public class ScriptingDefineListTests {
        [Test]
        public void With_AddsSymbolOnceAndKeepsOrder() {
            var result = ScriptingDefineList.With(new[] { "A", "B" }, "DEV_CONSOLE");
            Assert.That(result, Is.EqualTo(new[] { "A", "B", "DEV_CONSOLE" }));

            var again = ScriptingDefineList.With(result, "DEV_CONSOLE");
            Assert.That(again, Is.EqualTo(new[] { "A", "B", "DEV_CONSOLE" }));
        }

        [Test]
        public void Without_RemovesOnlyThatSymbol() {
            var result = ScriptingDefineList.Without(new[] { "A", "DEV_CONSOLE", "B" }, "DEV_CONSOLE");
            Assert.That(result, Is.EqualTo(new[] { "A", "B" }));
        }

        [Test]
        public void Contains_IgnoresSurroundingWhitespaceButNotCase() {
            Assert.That(ScriptingDefineList.Contains(new[] { " DEV_CONSOLE " }, "DEV_CONSOLE"), Is.True);
            Assert.That(ScriptingDefineList.Contains(new[] { "dev_console" }, "DEV_CONSOLE"), Is.False);
            Assert.That(ScriptingDefineList.Contains(null, "DEV_CONSOLE"), Is.False);
        }

        [Test]
        public void With_DropsEmptyEntries() {
            var result = ScriptingDefineList.With(new[] { "A", "", "  ", null }, "DEV_CONSOLE");
            Assert.That(result, Is.EqualTo(new[] { "A", "DEV_CONSOLE" }));
        }

        [Test]
        public void EmptySymbol_Throws() {
            Assert.Throws<ArgumentException>(() => ScriptingDefineList.With(new[] { "A" }, " "));
        }
    }
}
