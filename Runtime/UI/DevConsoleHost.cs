using System;
using System.Collections.Concurrent;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace TentmanStudios.DevConsole {
    /// <summary>
    /// The running console: owns the UIDocument, listens for the toggle action, and feeds Unity
    /// log messages and command output into the view.
    /// </summary>
    [AddComponentMenu("")]
    [RequireComponent(typeof(UIDocument))]
    public sealed class DevConsoleHost : MonoBehaviour {
        private const int MaxTraceLines = 8;

        private readonly ConcurrentQueue<(LogLine line, OpenOnLogLevel severity)> pending = new();
        private DevConsoleSettings settings;
        private DevConsoleView view;
        private InputAction toggleAction;
        private int toggleFrame = -1;

        public static DevConsoleHost Instance { get; private set; }
        public bool IsOpen => view != null && view.IsOpen;
        public DevConsoleView View => view;

        internal static DevConsoleHost Create(DevConsoleSettings settings) {
            var go = new GameObject("[Dev Console]");
            DontDestroyOnLoad(go);
            go.SetActive(false);

            var document = go.AddComponent<UIDocument>();
            document.panelSettings = settings.PanelSettings;
            document.visualTreeAsset = settings.VisualTree;

            var host = go.AddComponent<DevConsoleHost>();
            host.settings = settings;
            go.SetActive(true);
            return host;
        }

        public void SetOpen(bool open, bool focusInput = true) {
            if (view == null || open == view.IsOpen) return;

            view.SetOpen(open, focusInput);
            DevConsole.RaiseOpenChanged(open);
        }

        private void OnEnable() {
            if (Instance != null && Instance != this) {
                Debug.LogError("Dev Console: a second console host was created; destroying it.", this);
                Destroy(gameObject);
                return;
            }

            Instance = this;
            var root = GetComponent<UIDocument>().rootVisualElement;
            // The document root fills the screen; only the console panel itself should catch the pointer.
            root.pickingMode = PickingMode.Ignore;
            root.styleSheets.Add(settings.StyleSheet);

            view = new DevConsoleView(root, settings, IsToggleKeystroke);
            view.CloseRequested += () => SetOpen(false);

            toggleAction = settings.ToggleAction.action;
            toggleAction.performed += OnTogglePerformed;
            toggleAction.Enable();

            Application.logMessageReceivedThreaded += OnLogMessage;
            DevConsole.Output += OnCommandOutput;
        }

        private void OnDisable() {
            if (toggleAction != null) toggleAction.performed -= OnTogglePerformed;
            Application.logMessageReceivedThreaded -= OnLogMessage;
            DevConsole.Output -= OnCommandOutput;
            view?.Dispose();
            view = null;
            if (Instance == this) Instance = null;
        }

        private void Update() {
            // Something may disable the whole actions asset (e.g. a gameplay input controller); keep the toggle alive.
            if (!toggleAction.enabled) toggleAction.Enable();

            while (pending.TryDequeue(out var entry)) {
                view.AddLine(entry.line);
                if (!IsOpen && ShouldOpenFor(entry.severity)) SetOpen(true, false);
            }
        }

        private void OnTogglePerformed(InputAction.CallbackContext context) {
            toggleFrame = Time.frameCount;
            SetOpen(!IsOpen);
        }

        /// <summary>
        /// The toggle key also arrives as a keystroke in the text field, in the same or next frame.
        /// </summary>
        private bool IsToggleKeystroke() {
            return toggleAction.WasPressedThisFrame() || Time.frameCount - toggleFrame <= 1;
        }

        /// <summary>
        /// Severity uses the setting's own scale: Exception is the most severe, Warning the least.
        /// </summary>
        private bool ShouldOpenFor(OpenOnLogLevel severity) {
            var threshold = settings.OpenOnLog;
            if (threshold == OpenOnLogLevel.Never || severity == OpenOnLogLevel.Never) return false;
            return severity <= threshold;
        }

        private void OnLogMessage(string message, string stackTrace, LogType type) {
            var (lineType, severity) = type switch {
                LogType.Warning => (LogLineType.Warning, OpenOnLogLevel.Warning),
                LogType.Error or LogType.Assert => (LogLineType.Error, OpenOnLogLevel.Error),
                LogType.Exception => (LogLineType.Error, OpenOnLogLevel.Exception),
                _ => (LogLineType.Log, OpenOnLogLevel.Never)
            };

            pending.Enqueue((new LogLine(message, lineType, true), severity));

            if (type == LogType.Exception && !string.IsNullOrEmpty(stackTrace)) {
                var traceLines = stackTrace.Trim().Split('\n');
                var trace = string.Join("\n", traceLines, 0, Math.Min(MaxTraceLines, traceLines.Length));
                pending.Enqueue((new LogLine(trace, LogLineType.Trace, false), OpenOnLogLevel.Never));
            }
        }

        private void OnCommandOutput(ConsoleMessage message) {
            var type = message.Type switch {
                ConsoleMessageType.Result => LogLineType.Result,
                ConsoleMessageType.Warning => LogLineType.Warning,
                ConsoleMessageType.Error => LogLineType.Error,
                _ => LogLineType.Log
            };

            pending.Enqueue((new LogLine(message.Text, type, false), OpenOnLogLevel.Never));
        }
    }
}
