using System;
using UnityEngine;
using UnityEngine.UI;

namespace ZeroDay
{
    /// <summary>Modal settings screen shared by the main menu and the in-game pause menu.</summary>
    public static class SettingsPanel
    {
        public static GameObject Show(Transform canvas, Action onClose)
        {
            SettingsManager sm = SettingsManager.Instance;
            Image overlay = UIFactory.Panel(canvas, "SettingsOverlay", new Color(0f, 0f, 0f, 0.85f));
            RectTransform card = UIFactory.CenteredCard(overlay.transform, new Vector2(1100f, 900f), "SETTINGS");
            GameObject overlayGo = overlay.gameObject;

            SliderRow(card, "MASTER VOLUME", sm.Settings.masterVolume, 0f, 1f, v => sm.SetMasterVolume(v), true);
            SliderRow(card, "MUSIC VOLUME", sm.Settings.musicVolume, 0f, 1f, v => sm.SetMusicVolume(v), true);
            SliderRow(card, "SOUND EFFECTS VOLUME", sm.Settings.sfxVolume, 0f, 1f, v => sm.SetSfxVolume(v), true);
            SliderRow(card, "MOUSE SENSITIVITY", sm.Settings.mouseSensitivity, 0.1f, 10f, v => sm.SetMouseSensitivity(v), false);

            // Graphics quality (cycles through the project's quality levels)
            RectTransform qRow = Row(card, "GRAPHICS QUALITY");
            Button qBtn = null;
            qBtn = UIFactory.MakeButton(qRow, QualityName(), () =>
            {
                int count = QualitySettings.names.Length;
                sm.SetQuality((QualitySettings.GetQualityLevel() + 1) % count);
                UIFactory.SetButtonLabel(qBtn, QualityName());
            }, 22);
            UIFactory.Size(qBtn.gameObject, prefW: 420f, flexW: 1f);

            // Resolution (cycles through supported resolutions)
            RectTransform rRow = Row(card, "DISPLAY RESOLUTION");
            Button rBtn = null;
            rBtn = UIFactory.MakeButton(rRow, ResolutionName(), () =>
            {
                Vector2Int[] list = sm.GetResolutions();
                if (list.Length == 0) return;
                int idx = Array.FindIndex(list, r => r.x == Screen.width && r.y == Screen.height);
                Vector2Int next = list[(idx + 1) % list.Length];
                sm.SetResolution(next.x, next.y, Screen.fullScreen);
                UIFactory.SetButtonLabel(rBtn, next.x + " x " + next.y);
            }, 22);
            UIFactory.Size(rBtn.gameObject, prefW: 420f, flexW: 1f);

            RectTransform fRow = Row(card, "FULLSCREEN");
            Button fBtn = null;
            fBtn = UIFactory.MakeButton(fRow, Screen.fullScreen ? "ON" : "OFF", () =>
            {
                bool next = !Screen.fullScreen;
                sm.SetResolution(Screen.width, Screen.height, next);
                UIFactory.SetButtonLabel(fBtn, next ? "ON" : "OFF");
            }, 22);
            UIFactory.Size(fBtn.gameObject, prefW: 420f, flexW: 1f);

            UIFactory.Divider(card, new Color(1f, 1f, 1f, 0.1f));

            RectTransform bottom = UIFactory.Rect("Buttons", card);
            UIFactory.HLayout(bottom, 20f);
            UIFactory.Size(bottom.gameObject, prefH: 64f);
            UIFactory.MakeButton(bottom, "RESET PROGRESS", () =>
            {
                UIFactory.ConfirmModal(canvas, "RESET PROGRESS",
                    "This permanently erases all mission progress, unlocks and scores. Settings are kept.\n\nAre you sure?",
                    "YES, ERASE", "CANCEL", () =>
                    {
                        SaveManager.Instance.ResetProgress();
                        if (SOCUIManager.Instance == null && MainMenuController.Instance != null) MainMenuController.Instance.RefreshMenu();
                    });
            }, 22, UiPalette.Red);
            UIFactory.MakeButton(bottom, "CLOSE", () =>
            {
                sm.Commit();
                UnityEngine.Object.Destroy(overlayGo);
                if (onClose != null) onClose();
            }, 22);
            return overlayGo;
        }

        static string QualityName()
        {
            string[] names = QualitySettings.names;
            int lvl = Mathf.Clamp(QualitySettings.GetQualityLevel(), 0, names.Length - 1);
            return names.Length == 0 ? "DEFAULT" : names[lvl].ToUpperInvariant();
        }

        static string ResolutionName() { return Screen.width + " x " + Screen.height; }

        static RectTransform Row(RectTransform parent, string label)
        {
            RectTransform row = UIFactory.Rect(label + " Row", parent);
            UIFactory.HLayout(row, 16f);
            UIFactory.Size(row.gameObject, prefH: 56f);
            Text t = UIFactory.Label(row, label, 22, UiPalette.Text, TextAnchor.MiddleLeft);
            UIFactory.Size(t.gameObject, prefW: 360f, minW: 360f);
            return row;
        }

        static void SliderRow(RectTransform parent, string label, float value, float min, float max,
                              Action<float> onChange, bool percent)
        {
            RectTransform row = Row(parent, label);
            Text valueText = null;
            Slider s = UIFactory.MakeSlider(row, min, max, value, v =>
            {
                onChange(v);
                if (valueText != null) valueText.text = Format(v, max, percent);
            });
            UIFactory.Size(s.gameObject, flexW: 1f);
            valueText = UIFactory.Label(row, Format(value, max, percent), 22, UiPalette.Cyan, TextAnchor.MiddleRight);
            UIFactory.Size(valueText.gameObject, prefW: 90f, minW: 90f);
        }

        static string Format(float v, float max, bool percent)
        {
            return percent ? Mathf.RoundToInt(v / max * 100f) + "%" : v.ToString("0.0");
        }
    }
}
