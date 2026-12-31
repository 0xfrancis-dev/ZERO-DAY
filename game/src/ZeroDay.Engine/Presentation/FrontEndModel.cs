using System;
using System.Collections.Generic;

namespace ZeroDay.Engine.Presentation
{
    public enum FrontScreen { Splash, Notice, Loading, Entry, Title, Login, Register, Account, MissionSelect, Lab, Badges, Settings, Credits, Pause }

    /// <summary>
    /// The menu flow as plain logic: which screen is showing and where Back goes. The Unity side only draws the current screen.
    /// Boot screens (Splash, Notice, Loading) can never be returned to; Title is the root once the game has started.
    /// </summary>
    public sealed class FrontEndModel
    {
        private readonly List<FrontScreen> _stack = new List<FrontScreen>();

        public FrontEndModel() { _stack.Add(FrontScreen.Splash); }

        public FrontScreen Current { get { return _stack[_stack.Count - 1]; } }
        public int Depth { get { return _stack.Count; } }
        public bool InBoot { get { return Current == FrontScreen.Splash || Current == FrontScreen.Notice || Current == FrontScreen.Loading; } }

        /// <summary>True when Back would go somewhere. Never true on boot screens.</summary>
        public bool CanGoBack { get { return !InBoot && _stack.Count > 1 && !IsBoot(_stack[_stack.Count - 2]); } }

        public static bool IsBoot(FrontScreen s) { return s == FrontScreen.Splash || s == FrontScreen.Notice || s == FrontScreen.Loading; }

        /// <summary>
        /// The next boot step: Splash -> Notice (first launch only) -> Loading -> Entry (sign-in hub) -> Title.
        /// Entry is skipped when the player is already signed in (<paramref name="skipEntry"/>).
        /// </summary>
        public FrontScreen Advance(bool noticeAlreadyAccepted, bool skipEntry = false)
        {
            switch (Current)
            {
                case FrontScreen.Splash: Replace(noticeAlreadyAccepted ? FrontScreen.Loading : FrontScreen.Notice); break;
                case FrontScreen.Notice: Replace(FrontScreen.Loading); break;
                case FrontScreen.Loading: Replace(skipEntry ? FrontScreen.Title : FrontScreen.Entry); break;
            }
            return Current;
        }

        public void Push(FrontScreen s)
        {
            if (InBoot || s == Current || IsBoot(s)) return;
            _stack.Add(s);
        }

        /// <summary>Back. Returns false when there is nothing to go back to.</summary>
        public bool Back()
        {
            if (!CanGoBack) return false;
            _stack.RemoveAt(_stack.Count - 1);
            return true;
        }

        public void Replace(FrontScreen s)
        {
            _stack[_stack.Count - 1] = s;
        }

        /// <summary>Jump to a root screen (Title for the main menu, Pause while in the world), clearing the stack.</summary>
        public void ResetTo(FrontScreen root)
        {
            _stack.Clear();
            _stack.Add(root);
        }

        /// <summary>Breadcrumb text such as "ACCOUNT" or "SETTINGS" for the screen header.</summary>
        public static string Heading(FrontScreen s)
        {
            switch (s)
            {
                case FrontScreen.Login: return "SIGN IN";
                case FrontScreen.Register: return "CREATE ACCOUNT";
                case FrontScreen.Account: return "ACCOUNT";
                case FrontScreen.MissionSelect: return "ASSIGNMENTS";
                case FrontScreen.Lab: return "TRAINING LAB";
                case FrontScreen.Badges: return "BADGES";
                case FrontScreen.Settings: return "SETTINGS";
                case FrontScreen.Credits: return "CREDITS";
                case FrontScreen.Pause: return "PAUSED";
                case FrontScreen.Notice: return "BEFORE YOU PLAY";
                case FrontScreen.Entry: return "WELCOME";
                default: return "";
            }
        }
    }

    /// <summary>Opacity of the splash logo over time: fade in, hold, fade out. Used for each splash card.</summary>
    public static class SplashTimeline
    {
        public const float FadeIn = 0.7f, Hold = 1.4f, FadeOut = 0.7f;
        public static float Duration { get { return FadeIn + Hold + FadeOut; } }

        public static float Alpha(float t)
        {
            if (t <= 0f || t >= Duration) return 0f;
            if (t < FadeIn) return Ease(t / FadeIn);
            if (t < FadeIn + Hold) return 1f;
            return Ease(1f - (t - FadeIn - Hold) / FadeOut);
        }

        private static float Ease(float x) { return x * x * (3f - 2f * x); }   // smoothstep
    }

    /// <summary>Weighted loading steps so the progress bar moves smoothly and never goes backwards or past 100%.</summary>
    public sealed class LoadingPlan
    {
        private readonly List<string> _labels = new List<string>();
        private readonly List<float> _weights = new List<float>();
        private int _done;

        public void Add(string label, float weight) { _labels.Add(label); _weights.Add(Math.Max(0.01f, weight)); }
        public int Count { get { return _labels.Count; } }
        public bool Finished { get { return _done >= _labels.Count; } }

        public string CurrentLabel { get { return Finished ? "Ready" : _labels[_done]; } }

        public void CompleteStep() { if (_done < _labels.Count) _done++; }

        /// <summary>0..1. <paramref name="stepFraction"/> is how far the current step is (0..1).</summary>
        public float Progress(float stepFraction)
        {
            if (_labels.Count == 0) return 1f;
            float total = 0f, doneW = 0f;
            for (int i = 0; i < _weights.Count; i++) { total += _weights[i]; if (i < _done) doneW += _weights[i]; }
            if (!Finished) doneW += _weights[_done] * Math.Max(0f, Math.Min(1f, stepFraction));
            return Math.Max(0f, Math.Min(1f, doneW / total));
        }
    }

    /// <summary>Short true-to-the-game hints for the loading screen. No fake claims: every line describes real behaviour.</summary>
    public static class LoadingTips
    {
        private static readonly string[] Tips =
        {
            "Type help to list every command. Type help followed by a command name, such as help grep, to see how it works.",
            "Type objectives to see your tasks, and hint if you get stuck.",
            "Collect proof with evidence add. A good investigator can show where every finding came from.",
            "The server checks your score. The game only records what you typed, never a number.",
            "Replaying a passed mission is practice: no pay, no rank change.",
            "Every exercise runs in a fictional simulation. Nothing you type touches your real computer.",
            "Beginner difficulty adds plain-language explanations to help. Advanced leaves you to work it out.",
            "Press Esc at any time to open the pause menu.",
            "Talk to your colleagues between missions. Trust changes what they will share.",
            "The Training Lab teaches Linux, PowerShell, networking and Python with no pressure and no pay.",
            "Certificates come from the ZERO//DAY Academy website. They are course completion records, not government accreditation.",
            "Reduce motion in Settings turns off idle animation and screen flicker.",
            "Your sign-in token is encrypted on this device and never stored in plain text.",
        };

        public static int Count { get { return Tips.Length; } }
        public static string Tip(int index) { return Tips[((index % Tips.Length) + Tips.Length) % Tips.Length]; }
        public static IEnumerable<string> All() { return Tips; }
    }
}
