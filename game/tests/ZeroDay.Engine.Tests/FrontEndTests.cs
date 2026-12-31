using System;
using System.Collections.Generic;
using System.Linq;
using ZeroDay.Engine.Presentation;

namespace ZeroDay.Engine.Tests
{
    public static partial class Program
    {
        private static void RunFrontEndTests()
        {
            Run("form validation: registration rules mirror the server (name 2-80, email, password 10+ with letters and numbers, confirmed)", () =>
            {
                Check(FormValidation.ValidateName("A") != null, "1-char name rejected");
                Check(FormValidation.ValidateName("  Jo ") == null, "trimmed 2-char name accepted");
                Check(FormValidation.ValidateName(new string('x', 81)) != null, "81-char name rejected");
                Check(FormValidation.ValidateName(new string('x', 80)) == null, "80-char name accepted");
                foreach (var bad in new[] { "", "   ", "plain", "a@b", "@x.com", "a@@x.com", "a b@x.com", "a@x.", "a@.com", "a@x..com", null })
                    Check(FormValidation.ValidateEmail(bad) != null, "bad email rejected: " + bad);
                foreach (var ok in new[] { "a@x.co", "first.last+tag@mail.example.org" })
                    Check(FormValidation.ValidateEmail(ok) == null, "good email accepted: " + ok);
                Check(FormValidation.ValidateEmail(new string('a', 185) + "@x.com") != null, "email over 190 rejected");
                Check(FormValidation.ValidateNewPassword("short1") != null, "short");
                Check(FormValidation.ValidateNewPassword("onlyletterslong") != null, "no digit");
                Check(FormValidation.ValidateNewPassword("1234567890123") != null, "no letter");
                Check(FormValidation.ValidateNewPassword("goodpass1234") == null, "ok");
                Check(FormValidation.ValidateNewPassword("abcdefghij") != null, "10 letters but no digit");
                Check(FormValidation.ValidateNewPassword("abcdefghi1") == null, "11 chars with digit ok");
                Check(FormValidation.ValidateNewPassword("abcdefgh1") != null, "9 chars rejected");
                Check(FormValidation.ValidateNewPassword("abcdefghi1") == null, "exactly 10 accepted");
                Check(FormValidation.ValidateConfirm("a", "b") != null && FormValidation.ValidateConfirm("a", "a") == null, "confirm");
                Eq(0, FormValidation.ValidateRegister("Jo", "a@x.co", "goodpass1234", "goodpass1234").Count, "valid form has no errors");
                var errs = FormValidation.ValidateRegister("", "nope", "weak", "other");
                Check(errs.ContainsKey("name") && errs.ContainsKey("email") && errs.ContainsKey("password"), "all three field errors reported");
                Check(!errs.ContainsKey("confirm"), "confirm not reported while the password itself is invalid");
                Check(FormValidation.ValidateRegister("Jo", "a@x.co", "goodpass1234", "different1234").ContainsKey("confirm"), "mismatch reported");
                Eq(2, FormValidation.ValidateLogin("", "").Count, "login needs email and password");
                Eq(0, FormValidation.ValidateLogin("a@x.co", "old-short").Count, "login does not apply the new-password rule");
                Eq("confirm", FormValidation.FieldForServerKey("password_confirmation"), "server key mapped");
            });

            Run("form validation: server URL needs https except for this computer; strength meter is monotonic", () =>
            {
                Check(FormValidation.ValidateServerUrl("https://zeroday.example") == null, "https ok");
                Check(FormValidation.ValidateServerUrl("http://localhost:8000") == null, "http localhost ok");
                Check(FormValidation.ValidateServerUrl("http://127.0.0.1:8000/") == null, "http loopback ok");
                Check(FormValidation.ValidateServerUrl("http://zeroday.example") != null, "plain http to a remote host refused");
                Check(FormValidation.ValidateServerUrl("ftp://x.y") != null && FormValidation.ValidateServerUrl("") != null && FormValidation.ValidateServerUrl("not a url") != null, "junk refused");
                Eq(0, FormValidation.PasswordStrength(""), "empty");
                Check(FormValidation.PasswordStrength("abc") <= 1, "short is weak");
                Check(FormValidation.PasswordStrength("goodpass1234") >= 2, "valid is at least fair");
                Eq(4, FormValidation.PasswordStrength("Tr1cky-Passphrase-42!"), "long mixed is strong");
                Check(FormValidation.PasswordStrength("password") <= 1, "invalid password never scores above weak");
                Eq("Weak", FormValidation.StrengthLabel(1), "label");
            });

            Run("front-end flow: boot screens cannot be revisited, back works, resets clear the stack", () =>
            {
                var m = new FrontEndModel();
                Eq(FrontScreen.Splash, m.Current, "starts on the splash");
                Check(!m.CanGoBack, "no back on splash");
                m.Push(FrontScreen.Login); Eq(FrontScreen.Splash, m.Current, "cannot push during boot");
                Eq(FrontScreen.Notice, m.Advance(false), "first launch shows the notice");
                Eq(FrontScreen.Loading, m.Advance(false), "then loading");
                Eq(FrontScreen.Entry, m.Advance(false), "then the sign-in hub");
                Check(!m.CanGoBack, "the hub is a root");
                m.Push(FrontScreen.Login); Check(m.CanGoBack && m.Back() && m.Current == FrontScreen.Entry, "sign-in goes back to the hub");
                m.ResetTo(FrontScreen.Title);
                Check(!m.CanGoBack, "title is the root");
                var signedIn = new FrontEndModel(); signedIn.Advance(true); Eq(FrontScreen.Title, signedIn.Advance(true, true), "signed-in players skip the hub");
                m.Push(FrontScreen.Account); m.Push(FrontScreen.Login); m.Push(FrontScreen.Register);
                Eq(4, m.Depth, "depth");
                Check(m.CanGoBack && m.Back() && m.Current == FrontScreen.Login, "back to login");
                m.Push(FrontScreen.Login); Eq(FrontScreen.Login, m.Current, "pushing the same screen is ignored"); Eq(3, m.Depth, "depth unchanged");
                m.Push(FrontScreen.Loading); Eq(FrontScreen.Login, m.Current, "cannot push a boot screen");
                m.ResetTo(FrontScreen.Title); Eq(1, m.Depth, "reset clears");
                Check(!m.Back(), "nothing to go back to");
                var again = new FrontEndModel();
                Eq(FrontScreen.Loading, again.Advance(true), "accepted notice is skipped next time");
                m.ResetTo(FrontScreen.Pause); m.Push(FrontScreen.Settings); Check(m.Back() && m.Current == FrontScreen.Pause, "pause menu is a root too");
                foreach (FrontScreen s in Enum.GetValues(typeof(FrontScreen)))
                    if (!FrontEndModel.IsBoot(s) && s != FrontScreen.Title && s != FrontScreen.Pause || s == FrontScreen.Pause) Check(FrontEndModel.Heading(s).Length > 0, "heading for " + s);
            });

            Run("front-end: splash fade, loading progress and tips behave", () =>
            {
                Eq(0f, SplashTimeline.Alpha(0f), "starts invisible"); Eq(1f, SplashTimeline.Alpha(SplashTimeline.FadeIn + 0.1f), "holds at full"); Eq(0f, SplashTimeline.Alpha(SplashTimeline.Duration), "ends invisible");
                float prev = -1f;
                for (float t = 0f; t <= SplashTimeline.FadeIn; t += 0.05f) { float a = SplashTimeline.Alpha(t); Check(a >= prev - 1e-6f && a >= 0f && a <= 1f, "fade-in is monotonic and in range"); prev = a; }
                var plan = new LoadingPlan(); plan.Add("a", 1f); plan.Add("b", 3f);
                Eq(0f, plan.Progress(0f), "start"); Check(Math.Abs(plan.Progress(1f) - 0.25f) < 1e-5f, "first step is a quarter"); 
                Eq("a", plan.CurrentLabel, "label"); plan.CompleteStep(); Eq("b", plan.CurrentLabel, "next label");
                Check(Math.Abs(plan.Progress(0.5f) - 0.625f) < 1e-5f, "half of the heavy step");
                plan.CompleteStep(); Check(plan.Finished && plan.Progress(0f) == 1f && plan.CurrentLabel == "Ready", "finished is 100%"); plan.CompleteStep(); Eq(1f, plan.Progress(5f), "over-completing is harmless");
                Eq(1f, new LoadingPlan().Progress(0f), "an empty plan is already done");
                Check(LoadingTips.Count >= 8, "enough tips"); Eq(LoadingTips.Tip(0), LoadingTips.Tip(LoadingTips.Count), "tips wrap"); Check(LoadingTips.Tip(-1).Length > 10, "negative index safe");
                Check(LoadingTips.All().All(x => x.Length > 20 && x.Length < 160 && !x.Contains("TODO")), "tips are real sentences that fit the screen");
                Check(LoadingTips.All().Distinct().Count() == LoadingTips.Count, "no duplicate tips");
            });

            Run("music: three loops, right length, in range, deterministic, no click at the loop seam, not silent", () =>
            {
                foreach (MusicTrack t in Enum.GetValues(typeof(MusicTrack)))
                {
                    var a = MusicComposer.Generate(t);
                    int expected = (int)(MusicComposer.DurationSeconds(t) * MusicComposer.SampleRate);
                    Check(Math.Abs(a.Length - expected) <= 1, t + " length " + a.Length + " vs " + expected);
                    Check(MusicComposer.DurationSeconds(t) >= 28 && MusicComposer.DurationSeconds(t) <= 36, t + " is about 30 s");
                    float peak = 0, sumSq = 0, maxStep = 0;
                    for (int i = 0; i < a.Length; i++)
                    {
                        Check(!float.IsNaN(a[i]) && !float.IsInfinity(a[i]), "finite sample");
                        peak = Math.Max(peak, Math.Abs(a[i])); sumSq += a[i] * a[i];
                        if (i > 0) maxStep = Math.Max(maxStep, Math.Abs(a[i] - a[i - 1]));
                    }
                    Check(peak <= 1f && peak > 0.3f, t + " peak in range: " + peak);
                    Check(Math.Sqrt(sumSq / a.Length) > 0.03, t + " is audible");
                    float seam = Math.Abs(a[0] - a[a.Length - 1]);
                    Check(seam <= maxStep * 1.5f + 1e-3f, t + " loop seam " + seam + " vs largest normal step " + maxStep);
                    var b = MusicComposer.Generate(t);
                    Check(a.SequenceEqual(b), t + " is deterministic");
                }
                Check(!MusicComposer.Generate(MusicTrack.Menu).SequenceEqual(MusicComposer.Generate(MusicTrack.Tension)), "tracks differ");
            });

            Run("voice blips: every character has a distinct voice, only letters and digits are spoken, output is bounded and deterministic", () =>
            {
                var pitches = new HashSet<float>();
                foreach (var id in new[] { "maya", "elias", "shaw", "daniel", "ghost", "unknown" })
                {
                    var p = SpeechSynth.ProfileFor(id); pitches.Add(p.BasePitch);
                    foreach (char c in "aZ5q")
                    {
                        var b = SpeechSynth.Blip(p, c);
                        Check(b.Length > 200 && b.Length < ToneSynth.SampleRate / 5, id + " blip length sensible");
                        Check(b.All(x => Math.Abs(x) <= 1f && !float.IsNaN(x)), id + " blip bounded");
                        Check(b.Any(x => Math.Abs(x) > 0.02f), id + " blip audible");
                        Check(b.SequenceEqual(SpeechSynth.Blip(p, c)), id + " blip deterministic");
                    }
                }
                Eq(6, pitches.Count, "six distinct voices");
                Check(SpeechSynth.IsSpoken('a') && SpeechSynth.IsSpoken('7') && !SpeechSynth.IsSpoken(' ') && !SpeechSynth.IsSpoken('.'), "silence on spaces and punctuation");
                Check(!SpeechSynth.Blip(SpeechSynth.ProfileFor("maya"), 'a').SequenceEqual(SpeechSynth.Blip(SpeechSynth.ProfileFor("maya"), 'k')), "different letters differ");
                Eq("narrator", SpeechSynth.ProfileFor(null).Id, "null id falls back");
            });

            Run("characters: five named designs are complete and distinct; pedestrians vary but are repeatable", () =>
            {
                var seen = new HashSet<string>();
                foreach (var id in new[] { "maya", "elias", "shaw", "daniel", "ghost" })
                {
                    CharacterDesign d;
                    Check(CharacterDesigns.TryGet(id, out d), id + " has a design");
                    Eq(id, d.Id, "id"); Check(d.Height > 1.5f && d.Height < 2.1f && d.Build > 0.8f && d.Build < 1.25f, id + " proportions plausible");
                    foreach (var hex in new[] { d.SkinHex, d.HairHex, d.TopHex, d.BottomHex, d.ShoeHex })
                        Check(hex.Length == 7 && hex[0] == '#' && hex.Skip(1).All(Uri.IsHexDigit), id + " colour " + hex);
                    Check(d.Extras != null && d.Extras.Length > 0, id + " extras listed");
                    Check(seen.Add(d.TopHex + d.SkinHex + d.Hair), id + " looks different from the others");
                }
                CharacterDesign g; CharacterDesigns.TryGet("GHOST", out g);
                Check(g.Hair == HairStyle.Hood && g.Glow, "GHOST is a hooded silhouette");
                CharacterDesign nobody; Check(!CharacterDesigns.TryGet("nobody", out nobody) && !CharacterDesigns.TryGet(null, out nobody), "unknown ids have no design");
                var a1 = CharacterDesigns.Pedestrian(4); var a2 = CharacterDesigns.Pedestrian(4);
                Check(a1.TopHex == a2.TopHex && a1.Height == a2.Height && a1.Hair == a2.Hair, "same seed, same person");
                Check(Enumerable.Range(0, 30).Select(i => CharacterDesigns.Pedestrian(i).TopHex + CharacterDesigns.Pedestrian(i).SkinHex).Distinct().Count() >= 12, "crowd has variety");
                Check(Enumerable.Range(0, 200).All(i => CharacterDesigns.Pedestrian(i).Hair != HairStyle.Hood), "no pedestrian wears GHOST's hood");
            });

            Run("city plan: deterministic, inside the district, roads stay clear, nothing overlaps, sensible size and heights", () =>
            {
                foreach (int seed in new[] { 1, 2, 3, 42, 2024 })
                {
                    var plan = CityPlan.Generate(seed);
                    Check(plan.Buildings.Count >= 30 && plan.Buildings.Count <= 140, "building count " + plan.Buildings.Count + " (seed " + seed + ")");
                    foreach (var b in plan.Buildings)
                    {
                        Check(b.X - b.Width / 2f >= CityPlan.MinX && b.X + b.Width / 2f <= CityPlan.MaxX, "x inside the district");
                        Check(Math.Abs(b.Z) + b.Depth / 2f <= CityPlan.HalfZ, "z inside the district");
                        Check(!CityPlan.OnRoad(b, true), "building clear of road and sidewalk at " + b.X + "," + b.Z);
                        Check(b.Height >= 9f && b.Height <= 61f && b.Style >= 0 && b.Style < CityPlan.StyleCount, "height and style in range");
                    }
                    for (int i = 0; i < plan.Buildings.Count; i++)
                        for (int j = i + 1; j < plan.Buildings.Count; j++)
                            Check(!plan.Overlaps(plan.Buildings[i], plan.Buildings[j]), "buildings " + i + " and " + j + " overlap (seed " + seed + ")");
                    Check(plan.Lamps.Count >= 8, "street lights placed");
                    Check(plan.Lamps.All(l => !CityPlan.InCrossStreet(l.X) && Math.Abs(l.Z) > CityPlan.AvenueHalfWidth), "lights stand on the sidewalk, not in a junction");
                    Eq(1 + CityPlan.CrossStreetX.Length, plan.Roads.Count, "avenue plus cross streets");
                }
                var p1 = CityPlan.Generate(7); var p2 = CityPlan.Generate(7); var p3 = CityPlan.Generate(8);
                Check(p1.Buildings.SequenceEqual(p2.Buildings), "same seed, same city");
                Check(!p1.Buildings.SequenceEqual(p3.Buildings), "different seed, different city");
                Check(CityPlan.Generate(5).Buildings.Select(b => b.Style).Distinct().Count() >= 3, "several window styles used");
            });
        }
    }
}
