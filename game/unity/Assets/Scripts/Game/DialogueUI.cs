using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;
using ZeroDay.Engine.Narrative;
using ZeroDay.Engine.Presentation;

namespace ZeroDay.Game
{
    /// <summary>
    /// Dialogue box. Choose with number keys 1-9, or Up/Down then Enter/Space. Esc leaves the conversation.
    /// All wording and rules come from the engine (DialogueRunner / DialogueView).
    /// </summary>
    public class DialogueUI : MonoBehaviour
    {
        public GameObject panel;
        public Text bodyText;

        public static int ClosedFrame = -1;
        public bool IsOpen { get; private set; }
        public event Action Closed;

        private DialogueRunner _runner;
        private int _selected, _openedFrame, _lastVersion = -1;

        private void Awake()
        {
            if (bodyText != null)
            {
                bodyText.font = UiFonts.Sans;
                bodyText.fontSize = Mathf.Max(20, SettingsStore.TerminalFontSize + 4);
                bodyText.supportRichText = true;
            }
            if (panel != null) panel.SetActive(false);
        }

        public void Open(DialogueRunner runner)
        {
            _runner = runner;
            _selected = 0;
            _lastVersion = -1;
            _openedFrame = Time.frameCount;
            IsOpen = true;
            bodyText.fontSize = Mathf.Max(20, SettingsStore.TerminalFontSize + 4);
            panel.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            AudioManager.StopSpeech();
            ClosedFrame = Time.frameCount;
            panel.SetActive(false);
            if (Closed != null) Closed();
        }

        private void Update()
        {
            if (!IsOpen || _runner == null) return;
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.escapeKey.wasPressedThisFrame) { Close(); return; }
            if (Time.frameCount == _openedFrame) return;

            int count = _runner.ChoiceTexts.Count;
            if (kb.upArrowKey.wasPressedThisFrame) { _selected = (_selected + count - 1) % count; Refresh(true); }
            if (kb.downArrowKey.wasPressedThisFrame) { _selected = (_selected + 1) % count; Refresh(true); }

            KeyControl[] digits =
            {
                kb.digit1Key, kb.digit2Key, kb.digit3Key, kb.digit4Key, kb.digit5Key,
                kb.digit6Key, kb.digit7Key, kb.digit8Key, kb.digit9Key
            };
            for (int i = 0; i < digits.Length && i < count; i++)
                if (digits[i].wasPressedThisFrame) { Pick(i); return; }

            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) Pick(_selected);
        }

        private void Pick(int index)
        {
            _runner.Choose(index);
            _selected = 0;
            if (!_runner.IsActive) { Close(); return; }
            Refresh();
        }

        private void Refresh(bool force = false)
        {
            if (!force && _runner.Version == _lastVersion) return;
            bool newLine = _runner.Version != _lastVersion;
            _lastVersion = _runner.Version;
            if (newLine && _runner.IsActive) AudioManager.Speak(_runner.Speaker.Id, _runner.NodeId, _runner.Text);
            bodyText.text = DialogueView.Render(_runner, _selected, true);
        }
    }
}
