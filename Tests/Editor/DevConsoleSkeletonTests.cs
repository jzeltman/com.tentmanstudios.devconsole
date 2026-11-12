using System;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TentmanStudios.DevConsole.Tests {
    public class DevConsoleSkeletonTests {
        [TestCase(typeof(CommandAttribute))]
        [TestCase(typeof(SuggestAttribute))]
        public void Attributes_AreConditionalOnEditorOrConsoleDefine(Type attributeType) {
            var conditions = attributeType
                .GetCustomAttributes(typeof(ConditionalAttribute), false)
                .Cast<ConditionalAttribute>()
                .Select(c => c.ConditionString)
                .ToArray();

            Assert.That(conditions, Is.EquivalentTo(new[] { "UNITY_EDITOR", DevConsoleDefines.Symbol }));
        }

        [Test]
        public void Settings_WithNothingAssigned_ReportsEachMissingField() {
            var settings = ScriptableObject.CreateInstance<DevConsoleSettings>();
            try {
                var problems = settings.Validate();
                Assert.That(problems, Has.Some.Contains("Visual Tree"));
                Assert.That(problems, Has.Some.Contains("Style Sheet"));
                Assert.That(problems, Has.Some.Contains("Panel Settings"));
                Assert.That(problems, Has.Some.Contains("Toggle Action"));
            } finally {
                UnityEngine.Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void Settings_DuplicateOrIncompleteFavourites_AreReported() {
            var settings = ScriptableObject.CreateInstance<DevConsoleSettings>();
            try {
                var serialized = new SerializedObject(settings);
                var favourites = serialized.FindProperty("favourites");
                AddFavourite(favourites, "Full house", "dice.force-hand \"Full House\"");
                AddFavourite(favourites, "Full house", "dice.clear-forced-roll");
                AddFavourite(favourites, "Empty", "");
                serialized.ApplyModifiedPropertiesWithoutUndo();

                var problems = settings.Validate();
                Assert.That(problems, Has.Some.Contains("'Full house' is used more than once"));
                Assert.That(problems, Has.Some.Contains("'Empty' has no command"));
            } finally {
                UnityEngine.Object.DestroyImmediate(settings);
            }
        }

        private static void AddFavourite(SerializedProperty list, string label, string command) {
            list.arraySize++;
            var element = list.GetArrayElementAtIndex(list.arraySize - 1);
            element.FindPropertyRelative("label").stringValue = label;
            element.FindPropertyRelative("command").stringValue = command;
        }
    }
}
