using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ZeroDay.Engine.Presentation;

namespace ZeroDay.Game
{
    public sealed partial class FrontEnd
    {
        // form values survive screen rebuilds (for example toggling a fade), but passwords are cleared when leaving the screen
        private string _formServer = "", _formName = "", _formEmail = "", _formPassword = "", _formConfirm = "";
        private bool _serverLoaded;
        private Text _formError;
        private bool _formBusy;

        private void LoadServerDefault()
        {
            if (_serverLoaded) return;
            _serverLoaded = true;
            _formServer = Session.Backend.BaseUrl ?? "";
        }

        private UiTextField Field(Transform card, string label, string placeholder, float y, float w, bool masked, int max, string value, Action<string> changed)
        {
            Txt(card, label, 14, Theme.Dim, TextAnchor.LowerLeft, Corner.TopLeft, 40, y - 24, 400, 22, true, true);
            var f = Ui.TextField(card, placeholder, Corner.TopLeft, 40, y, w, masked, max);
            f.SetValue(value);
            f.OnChanged = changed;
            return f;
        }

        private void SetFormError(string msg)
        {
            if (_formError != null) _formError.text = msg ?? "";
        }

        private void SocialRow(Transform card, float y, float w)
        {
            Txt(card, "OR CONTINUE WITH", 14, Theme.Dim, TextAnchor.MiddleCenter, Corner.TopLeft, 0, y - 6, w + 80, 24, true, true);
            UiKit.Box(card, "LineL", Theme.Line, Corner.TopLeft, 40, y + 6, w / 2f - 110f, 2);
            UiKit.Box(card, "LineR", Theme.Line, Corner.TopLeft, 40 + w / 2f + 110f, y + 6, w / 2f - 110f, 2);
            string[] names = { "GOOGLE", "MICROSOFT", "GITHUB" };
            float bw = (w - 24f) / 3f;
            for (int i = 0; i < names.Length; i++)
            {
                var b = Ui.Button(card, names[i], Corner.TopLeft, 40 + i * (bw + 12f), y + 30f, bw, 52, ButtonStyle.Chip, null);
                b.Interactable = false;
                b.OnBlockedClick = () => Toast("Social sign-in is not available yet. It needs server support that has not been built. Please use email for now.", true);
                Txt(b.transform, "SOON", 11, Theme.Amber, TextAnchor.UpperRight, Corner.TopRight, 8, 5, 60, 16, true, true);
            }
        }

        // ---------- sign in ----------

        private void BuildLogin(Transform parent)
        {
            LoadServerDefault();
            _formBusy = false;
            Txt(parent, "ESC  BACK", 16, Theme.A(Theme.Dim, 0.8f), TextAnchor.MiddleLeft, Corner.BottomLeft, 120, 64, 300, 56, true);
            Ui.Button(parent, "<  BACK", Corner.BottomLeft, 120, 64, 220, 56, ButtonStyle.Secondary, () => { _formPassword = ""; BackOne(); });
            BuildLogo(parent, 110, 70, 90, 800);
            Txt(parent, "Sign in to make your progress official: the server checks your scores, pay, ranks and certificates.", 22, Theme.Dim, TextAnchor.UpperLeft, Corner.TopLeft, 120, 190, 640, 120);

            const float cw = 700f, iw = cw - 80f;
            var card = Card(parent, Corner.TopRight, 160, 90, cw, 880);
            Txt(card, "SIGN IN", 56, Theme.Text, TextAnchor.UpperLeft, Corner.TopLeft, 40, 30, 500, 70, true, true);
            Txt(card, "Optional. You can also play offline.", 18, Theme.Dim, TextAnchor.UpperLeft, Corner.TopLeft, 42, 98, 600, 26);
            var server = Field(card, "SERVER ADDRESS", "https://your-zeroday-server", 168, iw, false, 200, _formServer, v => _formServer = v);
            var email = Field(card, "EMAIL", "name@example.com", 268, iw, false, 190, _formEmail, v => _formEmail = v);
            var pass = Field(card, "PASSWORD", "Your password", 368, iw - 120f, true, 200, _formPassword, v => _formPassword = v);
            var show = Ui.Button(card, "SHOW", Corner.TopLeft, 40 + iw - 108f, 368, 108, 58, ButtonStyle.Chip, null);
            show.OnClick = () => { pass.Masked = !pass.Masked; show.Label.text = pass.Masked ? "SHOW" : "HIDE"; pass.SetValue(pass.Value); };
            server.NextField = email; email.NextField = pass; pass.NextField = server;
            (string.IsNullOrEmpty(_formServer) ? server : (string.IsNullOrEmpty(_formEmail) ? email : pass)).Focus();

            _formError = Txt(card, "", 18, Theme.Danger, TextAnchor.UpperLeft, Corner.TopLeft, 42, 442, iw, 50);
            Action submit = null;
            var signIn = Ui.Button(card, "SIGN IN", Corner.TopLeft, 40, 500, iw, 64, ButtonStyle.Primary, () => { if (submit != null) submit(); });
            pass.OnSubmit = () => { if (submit != null) submit(); };
            email.OnSubmit = pass.OnSubmit;
            submit = () =>
            {
                if (_formBusy) return;
                var errors = FormValidation.ValidateLogin(_formEmail, _formPassword);
                string urlError = FormValidation.ValidateServerUrl(_formServer);
                email.Invalid = errors.ContainsKey("email"); pass.Invalid = errors.ContainsKey("password"); server.Invalid = urlError != null;
                if (urlError != null) { SetFormError(urlError); return; }
                if (errors.Count > 0) { string first; SetFormError(errors.TryGetValue("email", out first) ? first : errors["password"]); return; }
                _formBusy = true; signIn.Interactable = false; signIn.Label.text = "SIGNING IN...";
                SetFormError("");
                Session.Login(_formServer.Trim(), _formEmail.Trim(), _formPassword, (ok, error) =>
                {
                    if (!ok) { _formBusy = false; if (signIn != null) { signIn.Interactable = true; signIn.Label.text = "SIGN IN"; } SetFormError(error); return; }
                    _formPassword = "";
                    _pendingToast = "Signed in as " + Session.AccountName + ".";
                    Go(() => { _model.ResetTo(_inWorld ? FrontScreen.Pause : FrontScreen.Title); });
                });
            };

            Ui.Button(card, "Create an account", Corner.TopLeft, 40, 576, 260, 40, ButtonStyle.Link, () => { _formPassword = ""; Go(() => _model.Replace(FrontScreen.Register)); });
            Ui.Button(card, "Forgot password?", Corner.TopLeft, 40 + iw - 220f, 576, 220, 40, ButtonStyle.Link, () =>
                Toast("Password reset is not available in the game yet. Use the ZERO//DAY website's account page.", true));
            SocialRow(card, 650f, iw);
            Ui.Button(card, "PLAY OFFLINE AS GUEST", Corner.TopLeft, 40, 770, iw, 60, ButtonStyle.Secondary, () => { _formPassword = ""; ChooseGuestFromForm(); });
        }

        private void ChooseGuestFromForm()
        {
            _pendingToast = "Playing offline as a guest. Progress stays on this device and promotions are provisional.";
            _pendingToastError = false;
            Go(() => _model.ResetTo(_inWorld ? FrontScreen.Pause : FrontScreen.Title));
        }

        // ---------- register ----------

        private void BuildRegister(Transform parent)
        {
            LoadServerDefault();
            _formBusy = false;
            Txt(parent, "ESC  BACK", 16, Theme.A(Theme.Dim, 0.8f), TextAnchor.MiddleLeft, Corner.BottomLeft, 120, 64, 300, 56, true);
            Ui.Button(parent, "<  BACK", Corner.BottomLeft, 120, 64, 220, 56, ButtonStyle.Secondary, () => { _formPassword = _formConfirm = ""; BackOne(); });
            BuildLogo(parent, 110, 70, 90, 800);
            Txt(parent, "Create your ZERO//DAY account. It keeps your ranks, pay and Academy certificates safe on the server, and works on every device.", 22, Theme.Dim, TextAnchor.UpperLeft, Corner.TopLeft, 120, 190, 640, 140);

            const float cw = 700f, iw = cw - 80f;
            var card = Card(parent, Corner.TopRight, 160, 60, cw, 960);
            Txt(card, "CREATE ACCOUNT", 50, Theme.Text, TextAnchor.UpperLeft, Corner.TopLeft, 40, 26, 600, 64, true, true);
            var server = Field(card, "SERVER ADDRESS", "https://your-zeroday-server", 140, iw, false, 200, _formServer, v => _formServer = v);
            var name = Field(card, "NAME", "Your name", 236, iw, false, 80, _formName, v => _formName = v);
            var email = Field(card, "EMAIL", "name@example.com", 332, iw, false, 190, _formEmail, v => _formEmail = v);
            UiTextField pass = null;
            Text strengthLabel = null; var bars = new Image[4];
            Action<string> onPass = v =>
            {
                _formPassword = v;
                int st = FormValidation.PasswordStrength(v);
                Color[] cols = { Theme.Danger, Theme.Amber, Theme.Accent, Theme.Good };
                for (int i = 0; i < 4; i++) bars[i].color = i < st ? cols[Mathf.Max(0, st - 1)] : Theme.Line;
                strengthLabel.text = FormValidation.StrengthLabel(st).ToUpperInvariant();
            };
            pass = Field(card, "PASSWORD  (10+ CHARACTERS, LETTERS AND NUMBERS)", "Choose a password", 428, iw, true, 200, _formPassword, onPass);
            for (int i = 0; i < 4; i++) bars[i] = UiKit.Box(card, "Strength" + i, Theme.Line, Corner.TopLeft, 40 + i * 78f, 496, 70, 6);
            strengthLabel = Txt(card, "", 14, Theme.Dim, TextAnchor.MiddleLeft, Corner.TopLeft, 40 + 4 * 78f + 8f, 486, 120, 26, true, true);
            onPass(_formPassword);
            var confirm = Field(card, "CONFIRM PASSWORD", "Type it again", 552, iw, true, 200, _formConfirm, v => _formConfirm = v);
            server.NextField = name; name.NextField = email; email.NextField = pass; pass.NextField = confirm; confirm.NextField = server;
            (string.IsNullOrEmpty(_formServer) ? server : name).Focus();

            _formError = Txt(card, "", 18, Theme.Danger, TextAnchor.UpperLeft, Corner.TopLeft, 42, 626, iw, 50);
            Action submit = null;
            var create = Ui.Button(card, "CREATE ACCOUNT", Corner.TopLeft, 40, 690, iw, 64, ButtonStyle.Primary, () => { if (submit != null) submit(); });
            confirm.OnSubmit = () => { if (submit != null) submit(); };
            submit = () =>
            {
                if (_formBusy) return;
                var errors = FormValidation.ValidateRegister(_formName, _formEmail, _formPassword, _formConfirm);
                string urlError = FormValidation.ValidateServerUrl(_formServer);
                name.Invalid = errors.ContainsKey("name"); email.Invalid = errors.ContainsKey("email");
                pass.Invalid = errors.ContainsKey("password"); confirm.Invalid = errors.ContainsKey("confirm"); server.Invalid = urlError != null;
                if (urlError != null) { SetFormError(urlError); return; }
                if (errors.Count > 0)
                {
                    foreach (var key in new[] { "name", "email", "password", "confirm" }) { string msg; if (errors.TryGetValue(key, out msg)) { SetFormError(msg); return; } }
                }
                _formBusy = true; create.Interactable = false; create.Label.text = "CREATING...";
                SetFormError("");
                Session.Register(_formServer.Trim(), _formName.Trim(), _formEmail.Trim(), _formPassword, _formConfirm, (ok, error) =>
                {
                    if (!ok) { _formBusy = false; if (create != null) { create.Interactable = true; create.Label.text = "CREATE ACCOUNT"; } SetFormError(error); return; }
                    _formPassword = _formConfirm = "";
                    _pendingToast = "Account created. Welcome, " + Session.AccountName + ".";
                    Go(() => { _model.ResetTo(_inWorld ? FrontScreen.Pause : FrontScreen.Title); });
                });
            };
            Ui.Button(card, "Already have an account? Sign in", Corner.TopLeft, 40, 774, 420, 40, ButtonStyle.Link, () => { _formPassword = _formConfirm = ""; Go(() => _model.Replace(FrontScreen.Login)); });
            SocialRow(card, 842f, iw);
        }

        // ---------- account ----------

        private void BuildAccount(Transform parent)
        {
            var s = Session; var camp = s.Campaign;
            Ui.Button(parent, "<", Corner.TopLeft, 60, 40, 64, 64, ButtonStyle.Secondary, BackOne).Label.fontSize = 34;
            Txt(parent, "PLAYER PROFILE", 46, Theme.Text, TextAnchor.MiddleLeft, Corner.TopLeft, 150, 40, 900, 64, true, true);
            string[] tabNames = { "BASIC", "BADGES", "HISTORY", "SETTINGS" };
            FrontScreen[] tabTargets = { FrontScreen.Account, FrontScreen.Badges, FrontScreen.MissionSelect, FrontScreen.Settings };
            for (int ti = 0; ti < tabNames.Length; ti++)
            {
                var target = tabTargets[ti]; bool active = ti == 0;
                var tab = Ui.Button(parent, tabNames[ti], Corner.TopLeft, 60, 150 + ti * 100, 310, 80, ButtonStyle.Secondary, () => { if (target != FrontScreen.Account) Push(target); });
                Tint(tab, active ? new Color(0.92f, 0.94f, 0.97f, 0.96f) : Theme.A(Theme.Panel, 0.9f), active ? Color.white : Theme.AccentDark, active ? Theme.Bg0 : Theme.Text);
                tab.Label.fontSize = 28;
                if (active) UiKit.Box(tab.transform, "Active", Theme.Amber, Corner.TopRight, 0, 0, 8, 80);
            }
            var body = UiKit.Node("Body", parent);
            UiKit.Place(body, Corner.TopLeft, 410, 150, 1450, 770);

            var profile = Card(body, Corner.TopLeft, 0, 0, 690, 700, false);
            Txt(profile, "OPERATIVE PROFILE", 28, Theme.Accent, TextAnchor.UpperLeft, Corner.TopLeft, 30, 24, 630, 40, true, true);
            Txt(profile, "CALLSIGN", 14, Theme.Dim, TextAnchor.LowerLeft, Corner.TopLeft, 30, 90, 300, 22, true, true);
            var callsign = Ui.TextField(profile, "Your callsign", Corner.TopLeft, 30, 114, 630, false, 20);
            callsign.SetValue(camp.Profile.PlayerName);
            callsign.OnChanged = v =>
            {
                string n = v.Replace("<", "").Replace(">", "").Trim();
                if (n.Length > 0) { camp.Profile.Story.PlayerName = n; camp.Profile.PlayerName = n; }
            };
            Txt(profile, "RANK", 14, Theme.Dim, TextAnchor.UpperLeft, Corner.TopLeft, 30, 210, 300, 22, true, true);
            Txt(profile, camp.Profile.Rank.Title.ToUpperInvariant() + (camp.Profile.RankProvisional ? "  (PROVISIONAL)" : ""), 30, Theme.Amber, TextAnchor.UpperLeft, Corner.TopLeft, 30, 232, 630, 40, true, true);
            Txt(profile, "BALANCE", 14, Theme.Dim, TextAnchor.UpperLeft, Corner.TopLeft, 30, 290, 300, 22, true, true);
            Txt(profile, camp.Profile.Balance.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " credits (fictional)", 30, Theme.Text, TextAnchor.UpperLeft, Corner.TopLeft, 30, 312, 630, 40, true, true);
            Txt(profile, s.Online
                ? "Your scores, pay and promotions are verified by the server."
                : "Offline: your progress stays on this device. Promotions earned offline stay provisional until a server confirms them.",
                19, Theme.Dim, TextAnchor.UpperLeft, Corner.TopLeft, 30, 390, 630, 90);

            var acct = Card(body, Corner.TopLeft, 730, 0, 720, 700, false);
            Txt(acct, "ONLINE ACCOUNT", 28, Theme.Accent, TextAnchor.UpperLeft, Corner.TopLeft, 30, 24, 630, 40, true, true);
            if (s.Online)
            {
                UiKit.Box(acct, "Dot", Theme.Good, Corner.TopLeft, 30, 92, 14, 14);
                Txt(acct, "SIGNED IN", 20, Theme.Good, TextAnchor.UpperLeft, Corner.TopLeft, 54, 84, 300, 30, true, true);
                Txt(acct, s.AccountName == "" ? "Loading..." : s.AccountName, 38, Theme.Text, TextAnchor.UpperLeft, Corner.TopLeft, 30, 124, 650, 50, true, true);
                Txt(acct, "Server: " + (s.Backend.BaseUrl ?? ""), 17, Theme.Dim, TextAnchor.UpperLeft, Corner.TopLeft, 30, 182, 650, 26);
                Txt(acct, "Your sign-in is stored encrypted on this device.", 17, Theme.Dim, TextAnchor.UpperLeft, Corner.TopLeft, 30, 210, 650, 26);
                bool cloud = GameConfig.CloudSaveApproved;
                if (cloud)
                {
                    Ui.Button(acct, "SYNC CLOUD SAVE", Corner.TopLeft, 30, 270, 360, 60, ButtonStyle.Secondary, () => s.SyncCloud(msg => Toast(msg)));
                    if (s.HasCloudConflict)
                    {
                        Txt(acct, "Your PC and the cloud both changed. Pick one; the other is replaced.", 18, Theme.Amber, TextAnchor.UpperLeft, Corner.TopLeft, 30, 350, 650, 50);
                        Ui.Button(acct, "KEEP THIS PC'S SAVE", Corner.TopLeft, 30, 410, 315, 56, ButtonStyle.Secondary, () => s.ResolveCloudConflict(true, msg => Toast(msg)));
                        Ui.Button(acct, "USE THE CLOUD SAVE", Corner.TopLeft, 430, 410, 315, 56, ButtonStyle.Secondary, () => s.ResolveCloudConflict(false, msg => Toast(msg)));
                    }
                }
                else Txt(acct, "Cloud save: not enabled yet. It needs a server route that is still awaiting approval.", 18, Theme.Dim, TextAnchor.UpperLeft, Corner.TopLeft, 30, 270, 650, 50);
                Ui.Button(acct, "SIGN OUT", Corner.BottomLeft, 30, 30, 360, 60, ButtonStyle.Danger, () => { s.Logout(); Toast("Signed out."); Go(() => { }); });
            }
            else
            {
                Txt(acct, "Create an account or sign in to make your progress official. You keep playing either way.", 22, Theme.Text, TextAnchor.UpperLeft, Corner.TopLeft, 30, 90, 650, 90);
                Ui.Button(acct, "SIGN IN", Corner.TopLeft, 30, 210, 650, 66, ButtonStyle.Primary, () => Push(FrontScreen.Login));
                Ui.Button(acct, "CREATE ACCOUNT", Corner.TopLeft, 30, 292, 650, 62, ButtonStyle.Secondary, () => Push(FrontScreen.Register));
                Txt(acct, "Social sign-in (Google, Microsoft, GitHub) is planned and appears on the sign-in screen once the server supports it.", 17, Theme.Dim, TextAnchor.UpperLeft, Corner.TopLeft, 30, 390, 650, 70);
            }
        }
    }
}
