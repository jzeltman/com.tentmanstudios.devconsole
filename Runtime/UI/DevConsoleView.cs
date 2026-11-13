using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace TentmanStudios.DevConsole {
    /// <summary>
    /// Drives the console's visual tree: log, input, suggestion popup, signature hint and favourites.
    /// Knows nothing about input devices; the host decides when it opens and closes.
    /// </summary>
    public sealed class DevConsoleView {
        private const string OpenClass = "dev-console--open";
        private const string SuggestionsVisibleClass = "dev-console__suggestions--visible";
        private const string HintVisibleClass = "dev-console__hint--visible";
        private const string FavouritesEmptyClass = "dev-console__favourites--empty";
        private const string LineClass = "dev-console__line";
        private const string CursorOffClass = "dev-console__input--cursor-off";
        private const int MaxVisibleSuggestions = 8;
        private const int HistorySize = 10;
        private const long CursorBlinkMs = 530;
        private const string Placeholder = "Type a command and press Enter.   Tab completes.   Try  commands  to list them, or  help commands  for usage.";

        private static readonly Dictionary<LogLineType, string> LineTypeClasses = new() {
            { LogLineType.Log, null },
            { LogLineType.Command, "dev-console__line--command" },
            { LogLineType.Result, "dev-console__line--result" },
            { LogLineType.Warning, "dev-console__line--warning" },
            { LogLineType.Error, "dev-console__line--error" },
            { LogLineType.Trace, "dev-console__line--trace" }
        };

        private readonly DevConsoleSettings settings;
        private readonly VisualElement container;
        private readonly ScrollView favourites;
        private readonly ListView log;
        private readonly ListView suggestionList;
        private readonly Label hint;
        private readonly TextField input;
        private readonly List<LogLine> lines = new();
        private readonly Func<bool> isToggleKeyEvent;
        private readonly CommandHistory history = new(HistorySize);

        private SuggestionSet suggestions = SuggestionSet.Empty;
        private bool scrollPending;

        /// <summary>
        /// Raised when the user asks to close from inside the console (Escape with no suggestions showing).
        /// </summary>
        public event Action CloseRequested;

        public bool IsOpen => container.ClassListContains(OpenClass);
        public IReadOnlyList<LogLine> Lines => lines;
        public string InputText => input.value;
        public IReadOnlyList<string> History => history.Entries;

        /// <param name="isToggleKeyEvent">True while the toggle key's own keystroke is being delivered, so it isn't typed into the field.</param>
        public DevConsoleView(VisualElement root, DevConsoleSettings settings, Func<bool> isToggleKeyEvent) {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.isToggleKeyEvent = isToggleKeyEvent ?? (() => false);

            container = Require<VisualElement>(root, "dev-console");
            favourites = Require<ScrollView>(root, "favourites");
            log = Require<ListView>(root, "log");
            suggestionList = Require<ListView>(root, "suggestions");
            hint = Require<Label>(root, "hint");
            input = Require<TextField>(root, "input");

            SetUpLog();
            SetUpSuggestions();
            SetUpInput();
            RebuildFavourites();
            settings.FavouritesChanged += RebuildFavourites;
        }

        public void Dispose() {
            settings.FavouritesChanged -= RebuildFavourites;
        }

        public void SetOpen(bool open, bool focusInput) {
            container.EnableInClassList(OpenClass, open);
            if (!open) {
                HideSuggestions();
                input.Blur();
                return;
            }

            ScrollToEnd();
            // Focus after the panel has laid out the newly displayed field, or the focus is lost.
            if (focusInput) input.schedule.Execute(() => input.Focus());
        }

        public void AddLine(LogLine line) {
            lines.Add(line);
            var overflow = lines.Count - settings.MaxLogLines;
            if (overflow > 0) lines.RemoveRange(0, overflow);

            var atEnd = IsScrolledToEnd();
            log.RefreshItems();
            if (atEnd) ScrollToEnd();
        }

        public void Clear() {
            lines.Clear();
            log.RefreshItems();
        }

        public string CopyText() {
            var text = new StringBuilder();
            foreach (var line in lines) text.AppendLine(line.Text);
            return text.ToString();
        }

        /// <summary>
        /// Runs a line as if typed: echoes it, then prints the result or error.
        /// </summary>
        public void Run(string line) {
            if (string.IsNullOrWhiteSpace(line)) return;

            history.Add(line);
            AddLine(new LogLine("> " + line, LogLineType.Command, false));
            var result = DevConsole.Execute(line);
            if (result.Message == null) return;

            var type = !result.Success ? LogLineType.Error : result.IsPending ? LogLineType.Log : LogLineType.Result;
            AddLine(new LogLine(result.Message, type, false));
        }

        private void SetUpLog() {
            log.itemsSource = lines;
            log.makeItem = () => {
                var label = new Label();
                label.AddToClassList(LineClass);
                label.selection.isSelectable = true;
                return label;
            };
            log.bindItem = (element, index) => {
                var label = (Label)element;
                var line = lines[index];
                label.enableRichText = line.RichText;
                label.text = line.Text;
                foreach (var typeClass in LineTypeClasses.Values) {
                    if (typeClass != null) label.RemoveFromClassList(typeClass);
                }

                var current = LineTypeClasses[line.Type];
                if (current != null) label.AddToClassList(current);
            };
        }

        private void SetUpSuggestions() {
            suggestionList.makeItem = () => {
                var row = new VisualElement();
                row.AddToClassList("dev-console__suggestion");
                var label = new Label { name = "label" };
                label.AddToClassList("dev-console__suggestion-label");
                var detail = new Label { name = "detail", enableRichText = false };
                detail.AddToClassList("dev-console__suggestion-detail");
                row.Add(label);
                row.Add(detail);
                // Single click accepts; the row's index is refreshed on every bind.
                row.RegisterCallback<PointerUpEvent>(_ => {
                    if (row.userData is int index) Accept(index);
                });
                return row;
            };
            suggestionList.bindItem = (element, index) => {
                var item = suggestions.Items[index];
                element.userData = index;
                element.Q<Label>("label").text = item.Label;
                element.Q<Label>("detail").text = item.Detail ?? string.Empty;
            };
            suggestionList.focusable = false;
        }

        private void SetUpInput() {
            input.isDelayed = false;
            input.selectAllOnFocus = false;
            input.selectAllOnMouseUp = false;
            // Shown while the field is empty, even with focus, so a first-time user sees how to start.
            input.textEdition.placeholder = Placeholder;
            input.textEdition.hidePlaceholderOnFocus = false;
            input.RegisterValueChangedCallback(_ => {
                // Recalled lines are set without notify, so any change here is an edit and ends history browsing.
                history.ResetBrowsing();
                input.schedule.Execute(RefreshSuggestions);
            });
            input.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            SetUpCursorBlink();

            // Keep Tab, arrows and Escape inside the field instead of moving focus or cancelling.
            input.RegisterCallback<NavigationMoveEvent>(Swallow, TrickleDown.TrickleDown);
            input.RegisterCallback<NavigationCancelEvent>(Swallow, TrickleDown.TrickleDown);
            input.RegisterCallback<NavigationSubmitEvent>(Swallow, TrickleDown.TrickleDown);
        }

        /// <summary>
        /// UI Toolkit draws a steady cursor at runtime; hide it every other tick while focused.
        /// Typing restarts the cycle so the cursor stays visible while keys are pressed.
        /// </summary>
        private void SetUpCursorBlink() {
            input.schedule.Execute(() => {
                if (HasFocus()) {
                    input.ToggleInClassList(CursorOffClass);
                } else {
                    input.RemoveFromClassList(CursorOffClass);
                }
            }).Every(CursorBlinkMs);
            input.RegisterCallback<KeyDownEvent>(_ => input.RemoveFromClassList(CursorOffClass), TrickleDown.TrickleDown);
            input.RegisterCallback<FocusInEvent>(_ => input.RemoveFromClassList(CursorOffClass));
        }

        private bool HasFocus() {
            var focused = input.focusController?.focusedElement as VisualElement;
            return focused != null && (focused == input || input.Contains(focused));
        }

        private void OnKeyDown(KeyDownEvent evt) {
            if (isToggleKeyEvent()) {
                Swallow(evt);
                return;
            }

            switch (evt.keyCode) {
                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                    Swallow(evt);
                    Submit();
                    return;
                case KeyCode.Tab:
                    Swallow(evt);
                    if (suggestions.Items.Count > 0) Accept(Mathf.Max(0, suggestionList.selectedIndex));
                    return;
                // Up/Down move through suggestions while the popup shows; otherwise they browse history.
                case KeyCode.UpArrow:
                    if (SuggestionsVisible) {
                        Swallow(evt);
                        MoveSelection(-1);
                    } else if (history.TryOlder(input.value, out var older)) {
                        Swallow(evt);
                        Recall(older);
                    }

                    return;
                case KeyCode.DownArrow:
                    if (SuggestionsVisible) {
                        Swallow(evt);
                        MoveSelection(1);
                    } else if (history.TryNewer(out var newer)) {
                        Swallow(evt);
                        Recall(newer);
                    }

                    return;
                case KeyCode.Escape:
                    Swallow(evt);
                    if (SuggestionsVisible) {
                        HideSuggestions();
                    } else {
                        CloseRequested?.Invoke();
                    }

                    return;
            }

            // Typed characters arrive as their own KeyDownEvent with no key code.
            if (evt.character == '\t' || evt.character == '\n' || evt.character == '\r') Swallow(evt);
        }

        private void Submit() {
            var line = input.value;
            input.value = string.Empty;
            HideSuggestions();
            Run(line);
        }

        private void Recall(string line) {
            // The field's change event is queued until the key event ends, so a guard flag would already be
            // cleared by then; skip the event instead, so recalling is not treated as an edit.
            input.SetValueWithoutNotify(line);
            HideSuggestions();
            input.SelectRange(line.Length, line.Length);
        }

        private void RefreshSuggestions() {
            var text = input.value ?? string.Empty;
            if (text.Trim().Length == 0) {
                HideSuggestions();
                return;
            }

            // An unfocused field reports caret 0; treat text set from code as typed up to its end.
            var caret = HasFocus() ? input.cursorIndex : text.Length;
            suggestions = DevConsole.Suggest(text, caret);
            ShowHint(suggestions);

            var visible = suggestions.Items.Count > 0 && !IsExactSoleMatch(text);
            suggestionList.EnableInClassList(SuggestionsVisibleClass, visible);
            if (!visible) return;

            suggestionList.itemsSource = suggestions.Items.ToList();
            // Fit the popup to its rows, up to MaxVisibleSuggestions, so a short list has no empty band.
            suggestionList.style.height = Mathf.Min(suggestions.Items.Count, MaxVisibleSuggestions) * suggestionList.fixedItemHeight + 2f;
            suggestionList.RefreshItems();
            suggestionList.SetSelectionWithoutNotify(new[] { 0 });
            suggestionList.ScrollToItem(0);
        }

        /// <summary>
        /// Hides the popup once the word already equals its only suggestion, e.g. after accepting it.
        /// </summary>
        private bool IsExactSoleMatch(string text) {
            if (suggestions.Items.Count != 1) return false;
            var word = text.Substring(suggestions.ReplaceStart, Math.Min(suggestions.ReplaceEnd, text.Length) - suggestions.ReplaceStart);
            return word == suggestions.Items[0].InsertText;
        }

        private void ShowHint(SuggestionSet set) {
            var command = set.Command;
            if (command == null) {
                hint.RemoveFromClassList(HintVisibleClass);
                return;
            }

            var text = new StringBuilder(Escape(command.Name));
            for (var i = 0; i < command.Parameters.Length; i++) {
                var isParams = command.HasParamsArray && i == command.Parameters.Length - 1;
                var part = Escape(CommandInfo.DescribeParameter(command.Parameters[i], isParams));
                text.Append(' ').Append(i == set.ActiveParameter ? $"<b><color=#FFFFFF>{part}</color></b>" : part);
            }

            if (command.Description != null) text.Append("  <i>").Append(Escape(command.Description)).Append("</i>");
            hint.text = text.ToString();
            hint.AddToClassList(HintVisibleClass);
        }

        private void Accept(int index) {
            if (index < 0 || index >= suggestions.Items.Count) return;

            var line = suggestions.Apply(input.value ?? string.Empty, suggestions.Items[index], out var caret);
            input.value = line;
            input.SelectRange(caret, caret);
            input.Focus();
        }

        private void MoveSelection(int delta) {
            var count = suggestions.Items.Count;
            if (count == 0) return;

            var next = (Mathf.Max(0, suggestionList.selectedIndex) + delta + count) % count;
            suggestionList.SetSelectionWithoutNotify(new[] { next });
            suggestionList.ScrollToItem(next);
        }

        private bool SuggestionsVisible => suggestionList.ClassListContains(SuggestionsVisibleClass);

        private void HideSuggestions() {
            suggestions = SuggestionSet.Empty;
            suggestionList.RemoveFromClassList(SuggestionsVisibleClass);
            hint.RemoveFromClassList(HintVisibleClass);
        }

        private void RebuildFavourites() {
            favourites.Clear();
            foreach (var favourite in settings.Favourites) {
                if (favourite == null) continue;
                var command = favourite.Command;
                var button = new Button(() => Run(command)) { text = favourite.Label, tooltip = command, focusable = false };
                button.AddToClassList("dev-console__favourite");
                favourites.Add(button);
            }

            favourites.EnableInClassList(FavouritesEmptyClass, favourites.childCount == 0);
        }

        private bool IsScrolledToEnd() {
            var scroller = log.Q<ScrollView>()?.verticalScroller;
            return scroller == null || scroller.value >= scroller.highValue - 2f;
        }

        private void ScrollToEnd() {
            if (scrollPending) return;
            scrollPending = true;
            // Wait for the list to lay out new rows before scrolling to them.
            log.schedule.Execute(() => {
                scrollPending = false;
                if (lines.Count > 0) log.ScrollToItem(lines.Count - 1);
            });
        }

        private void Swallow(EventBase evt) {
            evt.StopImmediatePropagation();
            input.focusController?.IgnoreEvent(evt);
        }

        private static string Escape(string text) => text.Replace("<", "<noparse><</noparse>");

        private static T Require<T>(VisualElement root, string name) where T : VisualElement {
            return root.Q<T>(name) ?? throw new InvalidOperationException($"Dev Console layout is missing a {typeof(T).Name} named '{name}'.");
        }
    }
}
