using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ZeroDay.Game
{
    public partial class GameSession
    {
        /// <summary>
        /// Creates an account with the server's existing auth/register route (name, email, password, password_confirmation, optional device_name),
        /// then stores the returned token exactly like a sign-in does. The server re-checks every rule; the game's own checks are only for quick feedback.
        /// </summary>
        public void Register(string url, string name, string email, string password, string confirm, Action<bool, string> done)
        {
            StartCoroutine(RegisterRoutine(url, name, email, password, confirm, done));
        }

        private IEnumerator RegisterRoutine(string url, string name, string email, string password, string confirm, Action<bool, string> done)
        {
            Busy = true;
            Backend.BaseUrl = url; Backend.Token = "";
            BackendResponse r = null;
            var body = new Dictionary<string, object>
            {
                { "name", name }, { "email", email }, { "password", password }, { "password_confirmation", confirm }, { "device_name", "pc-game" }
            };
            yield return Backend.Send("POST", ApiRoutes.Register, body, x => r = x);
            if (!r.Ok || !r.Body.ContainsKey("token")) { Busy = false; done(false, r.Ok ? "The server did not return a sign-in token." : r.Error); yield break; }

            Backend.Token = Convert.ToString(r.Body["token"]);
            PlayerPrefs.SetString(PrefUrl, url);
            if (!_vault.Save(Backend.Token)) Debug.LogWarning("Could not store the sign-in token securely; you will need to sign in again next time.");
            yield return RefreshAccount();
            Busy = false;
            done(true, "");
        }
    }
}
