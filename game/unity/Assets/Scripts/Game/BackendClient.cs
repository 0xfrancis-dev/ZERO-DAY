using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using ZeroDay.Engine.Persistence;

namespace ZeroDay.Game
{
    public sealed class BackendResponse
    {
        public bool Ok;
        public long Status;
        public Dictionary<string, object> Body = new Dictionary<string, object>();
        public string Error = "";
    }

    /// <summary>Minimal JSON-over-HTTPS client for the ZERO//DAY API. Run its coroutines with StartCoroutine.</summary>
    public sealed class BackendClient
    {
        public string BaseUrl = "";
        public string Token = "";

        /// <summary>Tokens and passwords must never cross the network in clear text, except to your own machine while developing.</summary>
        public static bool IsSafeUrl(string url)
        {
            if (url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return true;
            return url.StartsWith("http://localhost", StringComparison.OrdinalIgnoreCase) || url.StartsWith("http://127.0.0.1", StringComparison.OrdinalIgnoreCase);
        }

        public IEnumerator Send(string method, string path, Dictionary<string, object> body, Action<BackendResponse> done)
        {
            var result = new BackendResponse();
            string baseUrl = (BaseUrl ?? "").Trim().TrimEnd('/');
            if (baseUrl == "") { result.Error = "No server address is set."; done(result); yield break; }
            if (!IsSafeUrl(baseUrl)) { result.Error = "The server address must start with https:// (http:// is only allowed for localhost)."; done(result); yield break; }

            var req = new UnityWebRequest(baseUrl + "/api/v1/" + path.TrimStart('/'), method);
            if (body != null) req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(Json.Serialize(body)));
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("Accept", "application/json");
            if (!string.IsNullOrEmpty(Token)) req.SetRequestHeader("Authorization", "Bearer " + Token);
            req.timeout = 25;

            yield return req.SendWebRequest();

            result.Status = req.responseCode;
            string text = req.downloadHandler != null ? req.downloadHandler.text : "";
            try { var parsed = Json.Parse(text) as Dictionary<string, object>; if (parsed != null) result.Body = parsed; }
            catch (FormatException) { }

            if (req.result == UnityWebRequest.Result.ConnectionError)
                result.Error = "Could not reach the server.";
            else if (req.result == UnityWebRequest.Result.Success)
                result.Ok = true;
            else
                result.Error = ErrorText(result.Body, result.Status);
            req.Dispose();
            done(result);
        }

        private static string ErrorText(Dictionary<string, object> body, long status)
        {
            object msg;
            if (body.TryGetValue("errors", out msg))
            {
                var errors = msg as Dictionary<string, object>;
                if (errors != null)
                    foreach (var kv in errors)
                    {
                        var list = kv.Value as List<object>;
                        if (list != null && list.Count > 0) return Convert.ToString(list[0]);
                    }
            }
            if (body.TryGetValue("message", out msg) && msg is string) return (string)msg;
            return status == 401 ? "You are not signed in." : "The server refused the request (HTTP " + status + ").";
        }
    }
}
