using System;
using System.IO;
using UnityEngine;

namespace ZeroDay
{
    /// <summary>Crash-safe JSON persistence: writes to a temp file, swaps it in, keeps a .bak of the previous save.</summary>
    public static class JsonFile
    {
        public static bool Write(string path, object data)
        {
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

                string tmp = path + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(data, true));

                if (File.Exists(path)) File.Replace(tmp, path, path + ".bak");
                else File.Move(tmp, path);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[ZERO//DAY] Failed to write " + path + ": " + ex.Message);
                return false;
            }
        }

        /// <summary>Reads the file, falling back to the .bak copy if the main file is missing or corrupt.</summary>
        public static bool TryRead<T>(string path, out T data) where T : class
        {
            foreach (string candidate in new[] { path, path + ".bak" })
            {
                try
                {
                    if (!File.Exists(candidate)) continue;
                    T parsed = JsonUtility.FromJson<T>(File.ReadAllText(candidate));
                    if (parsed != null) { data = parsed; return true; }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[ZERO//DAY] Could not read " + candidate + ": " + ex.Message);
                }
            }
            data = null;
            return false;
        }
    }
}
