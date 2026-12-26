using System;
using System.Collections.Generic;

namespace ZeroDay.Engine.Presentation
{
    /// <summary>
    /// Client-side checks for the sign-in and registration screens. They exist only to give instant, friendly feedback:
    /// the server (Agent 1's AuthController) repeats every rule and stays the authority.
    /// Rules mirrored from AuthController::register: name 2-80, email valid and at most 190, password at least 10 with letters and numbers, confirmed.
    /// </summary>
    public static class FormValidation
    {
        public const int NameMin = 2, NameMax = 80, EmailMax = 190, PasswordMin = 10, PasswordMax = 200;

        public static string ValidateName(string name)
        {
            string n = (name ?? "").Trim();
            if (n.Length < NameMin) return "Enter your name (at least " + NameMin + " characters).";
            if (n.Length > NameMax) return "Name is too long (at most " + NameMax + " characters).";
            return null;
        }

        public static string ValidateEmail(string email)
        {
            string e = (email ?? "").Trim();
            if (e.Length == 0) return "Enter your email address.";
            if (e.Length > EmailMax) return "Email is too long.";
            if (e.IndexOf(' ') >= 0) return "Email cannot contain spaces.";
            int at = e.IndexOf('@');
            if (at <= 0 || at != e.LastIndexOf('@')) return "Enter a valid email address, like name@example.com.";
            string domain = e.Substring(at + 1);
            int dot = domain.LastIndexOf('.');
            if (dot < 1 || dot == domain.Length - 1 || domain.Contains("..")) return "Enter a valid email address, like name@example.com.";
            return null;
        }

        /// <summary>Registration password rule (login only checks "not empty", because old accounts follow the rule they were created under).</summary>
        public static string ValidateNewPassword(string password)
        {
            string p = password ?? "";
            if (p.Length < PasswordMin) return "Password must be at least " + PasswordMin + " characters.";
            if (p.Length > PasswordMax) return "Password is too long.";
            bool letter = false, digit = false;
            foreach (char c in p) { if (char.IsLetter(c)) letter = true; else if (char.IsDigit(c)) digit = true; }
            if (!letter) return "Password needs at least one letter.";
            if (!digit) return "Password needs at least one number.";
            return null;
        }

        public static string ValidateLoginPassword(string password)
        {
            return string.IsNullOrEmpty(password) ? "Enter your password." : null;
        }

        public static string ValidateConfirm(string password, string confirm)
        {
            return (password ?? "") == (confirm ?? "") ? null : "The two passwords do not match.";
        }

        /// <summary>The server URL a player may type. https is required unless the host is this computer (local development).</summary>
        public static string ValidateServerUrl(string url)
        {
            string u = (url ?? "").Trim();
            if (u.Length == 0) return "Enter the server address.";
            Uri uri;
            if (!Uri.TryCreate(u, UriKind.Absolute, out uri) || (uri.Scheme != "https" && uri.Scheme != "http")) return "The server address must start with https://";
            bool local = uri.Host == "localhost" || uri.Host == "127.0.0.1" || uri.Host == "::1" || uri.Host == "[::1]";
            if (uri.Scheme == "http" && !local) return "Use https:// so your password is encrypted on the way to the server.";
            return null;
        }

        /// <summary>Field name -> message, for the fields that fail. Empty when the form is fine.</summary>
        public static Dictionary<string, string> ValidateLogin(string email, string password)
        {
            var errors = new Dictionary<string, string>();
            Add(errors, "email", ValidateEmail(email));
            Add(errors, "password", ValidateLoginPassword(password));
            return errors;
        }

        public static Dictionary<string, string> ValidateRegister(string name, string email, string password, string confirm)
        {
            var errors = new Dictionary<string, string>();
            Add(errors, "name", ValidateName(name));
            Add(errors, "email", ValidateEmail(email));
            Add(errors, "password", ValidateNewPassword(password));
            if (!errors.ContainsKey("password")) Add(errors, "confirm", ValidateConfirm(password, confirm));
            return errors;
        }

        private static void Add(Dictionary<string, string> d, string field, string error) { if (error != null) d[field] = error; }

        /// <summary>0 (empty) .. 4 (strong), shown as a meter while typing. Advice only: the hard rule is ValidateNewPassword.</summary>
        public static int PasswordStrength(string password)
        {
            string p = password ?? "";
            if (p.Length == 0) return 0;
            bool lower = false, upper = false, digit = false, symbol = false;
            foreach (char c in p)
            {
                if (char.IsLower(c)) lower = true; else if (char.IsUpper(c)) upper = true;
                else if (char.IsDigit(c)) digit = true; else symbol = true;
            }
            int classes = (lower ? 1 : 0) + (upper ? 1 : 0) + (digit ? 1 : 0) + (symbol ? 1 : 0);
            int score = 0;
            if (p.Length >= PasswordMin) score++;
            if (p.Length >= 12) score++;
            if (classes >= 3) score++;
            if (p.Length >= 16 || (classes >= 4 && p.Length >= 12)) score++;
            if (ValidateNewPassword(p) != null) score = Math.Min(score, 1);
            return Math.Min(score, 4);
        }

        public static string StrengthLabel(int strength)
        {
            switch (strength) { case 0: return ""; case 1: return "Weak"; case 2: return "Fair"; case 3: return "Good"; default: return "Strong"; }
        }

        /// <summary>Turns the server's validation errors ({"errors":{"email":["..."]}} flattened to field->first message) into the same field keys the form uses.</summary>
        public static string FieldForServerKey(string key)
        {
            return key == "password_confirmation" ? "confirm" : key;
        }
    }
}
