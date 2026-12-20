using System;
using System.IO;
using System.Linq;

namespace ZeroDay.Engine.Persistence
{
    public interface ISaveStore
    {
        bool Exists(string slot);
        string Read(string slot);
        void Write(string slot, string json);
        void Delete(string slot);
    }

    /// <summary>
    /// Saves slots as files. Each write goes to a temp file first and the previous save is kept as
    /// "&lt;slot&gt;.bak", so a crash mid-write never destroys the last good save.
    /// In Unity pass Application.persistentDataPath.
    /// </summary>
    public sealed class FileSaveStore : ISaveStore
    {
        private readonly string _dir;

        public FileSaveStore(string directory) { _dir = directory; }

        private string PathFor(string slot)
        {
            string clean = new string((slot ?? "").Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == '.').ToArray());
            if (clean.Length == 0 || clean.StartsWith(".")) throw new ArgumentException("Invalid save slot name.");
            return Path.Combine(_dir, clean + ".zdsave");
        }

        public bool Exists(string slot) { return File.Exists(PathFor(slot)); }
        public string Read(string slot) { return File.ReadAllText(PathFor(slot)); }

        public void Write(string slot, string json)
        {
            Directory.CreateDirectory(_dir);
            string path = PathFor(slot), tmp = path + ".tmp";
            File.WriteAllText(tmp, json);
            if (File.Exists(path)) File.Copy(path, PathFor(slot + ".bak"), true);
            File.Copy(tmp, path, true);
            File.Delete(tmp);
        }

        public void Delete(string slot) { if (File.Exists(PathFor(slot))) File.Delete(PathFor(slot)); }
    }
}
