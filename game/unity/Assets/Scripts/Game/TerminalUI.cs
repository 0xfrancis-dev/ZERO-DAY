using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;
using ZeroDay.Engine.Presentation;

namespace ZeroDay.Game
{
    /// <summary>
    /// Displays a TerminalViewModel and forwards keyboard input to it. All terminal logic lives in the
    /// engine (tested without Unity); this class only handles keys, key-repeat, blinking and fonts.
    /// </summary>
    public class TerminalUI : MonoBehaviour
    {
        public GameObject panel;
        public Text outputText;
        public Text objectivesText;

        public static int ClosedFrame = -1;
        public bool IsOpen { get; private set; }
        public event Action Closed;

        private TerminalViewModel _vm;
        private Keyboard _subscribed;
        private int _lastVersion = -1, _openedFrame;
        private float _blink;
        private bool _cursorOn = true;
        private readonly Dictionary<KeyControl, float> _nextRepeat = new Dictionary<KeyControl, float>();

        private void Awake()
        {
            ApplyFonts();
            if (panel != null) panel.SetActive(false);
        }

        public void ApplyFonts()
        {
            int size = SettingsStore.TerminalFontSize;
            foreach (var t in new[] { outputText, objectivesText })
            {
                if (t == null) continue;
                t.font = UiFonts.Mono;
                t.fontSize = size;
                t.supportRichText = true;
            }
            if (objectivesText != null) objectivesText.fontSize = Mathf.Max(12, size - 3);
        }

        public void Open(TerminalViewModel vm)
        {
            _vm = vm;
            ApplyFonts();
            IsOpen = true;
            _openedFrame = Time.frameCount;
            _lastVersion = -1;
            _blink = 0f; _cursorOn = true;
            panel.SetActive(true);
            _subscribed = Keyboard.current;
            if (_subscribed != null) _subscribed.onTextInput += OnTextInput;
            Refresh();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            ClosedFrame = Time.frameCount;
            if (_subscribed != null) _subscribed.onTextInput -= OnTextInput;
            _subscribed = null;
            panel.SetActive(false);
            if (Closed != null) Closed();
        }

        private void OnTextInput(char c)
        {
            if (!IsOpen || _vm == null || Time.frameCount == _openedFrame) return; // ignore the 'E' that opened us
            if (c < 32 || c == 127) return;
            _vm.Insert(c);
        }

        private bool Repeat(KeyControl key)
        {
            if (key.wasPressedThisFrame) { _nextRepeat[key] = Time.unscaledTime + 0.4f; return true; }
            float t;
            if (key.isPressed && _nextRepeat.TryGetValue(key, out t) && Time.unscaledTime >= t)
            {
                _nextRepeat[key] = Time.unscaledTime + 0.035f;
                return true;
            }
            return false;
        }

        private int VisibleLines()
        {
            float lineHeight = Mathf.Max(1f, outputText.fontSize * 1.2f);
            return Mathf.CeilToInt(outputText.rectTransform.rect.height / lineHeight) + 8;
        }

        private void Update()
        {
            if (!IsOpen || _vm == null) return;
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.escapeKey.wasPressedThisFrame) { Close(); return; }

            bool ctrl = kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed;
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) _vm.Submit();
            if (Repeat(kb.backspaceKey)) _vm.Backspace();
            if (Repeat(kb.deleteKey)) _vm.Delete();
            if (Repeat(kb.leftArrowKey)) _vm.Left();
            if (Repeat(kb.rightArrowKey)) _vm.Right();
            if (Repeat(kb.upArrowKey)) _vm.HistoryUp();
            if (Repeat(kb.downArrowKey)) _vm.HistoryDown();
            if (kb.tabKey.wasPressedThisFrame) _vm.Tab();
            if (kb.homeKey.wasPressedThisFrame) _vm.Home();
            if (kb.endKey.wasPressedThisFrame) _vm.End();
            if (kb.pageUpKey.wasPressedThisFrame) _vm.ScrollBy(VisibleLines() - 10);
            if (kb.pageDownKey.wasPressedThisFrame) _vm.ScrollBy(-(VisibleLines() - 10));

            if (ctrl)
            {
                if (kb.lKey.wasPressedThisFrame) _vm.Clear();
                if (kb.cKey.wasPressedThisFrame) _vm.CancelLine();
                if (kb.vKey.wasPressedThisFrame)
                    _vm.InsertText((GUIUtility.systemCopyBuffer ?? "").Replace('\r', ' ').Replace('\n', ' '));
            }

            var mouse = Mouse.current;
            if (mouse != null)
            {
                float wheel = mouse.scroll.ReadValue().y;
                if (wheel > 0f) _vm.ScrollBy(3);
                else if (wheel < 0f) _vm.ScrollBy(-3);
            }

            _blink += Time.unscaledDeltaTime;
            bool flip = false;
            if (_blink >= 0.5f) { _blink = 0f; _cursorOn = !_cursorOn; flip = true; }
            if (flip || _vm.Version != _lastVersion) Refresh();
        }

        private void Refresh()
        {
            _lastVersion = _vm.Version;
            outputText.text = _vm.Render(VisibleLines(), _cursorOn, true);
            if (objectivesText != null) objectivesText.text = _vm.RenderObjectives(true);
        }
    }
}
