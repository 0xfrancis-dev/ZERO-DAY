using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace ZeroDay.Engine.Persistence
{
    /// <summary>
    /// Stores the account token encrypted on disk instead of in plaintext PlayerPrefs.
    /// Format: "ZV1" | salt(16) | iv(16) | AES-256-CBC ciphertext | HMAC-SHA256 over everything before it (encrypt-then-MAC).
    /// Keys come from PBKDF2 over a machine secret supplied by the host (in Unity: the device identifier plus a per-install random value).
    /// Honest limit: this protects the token from casual reading, copying the file to another PC, and tampering. Malware running as the
    /// same user on the same machine could still ask the game's own code for it. Tokens are revocable server-side (logout).
    /// </summary>
    public sealed class TokenVault
    {
        private const int Iterations = 20000;
        private static readonly byte[] Magic = Encoding.ASCII.GetBytes("ZV1");
        private readonly string _path, _machineSecret;

        public TokenVault(string path, string machineSecret) { _path = path; _machineSecret = machineSecret ?? ""; }

        public static byte[] Encrypt(string plain, string secret, byte[] salt = null, byte[] iv = null)
        {
            salt = salt ?? Random(16); iv = iv ?? Random(16);
            byte[] enc, mac; Keys(secret, salt, out enc, out mac);
            byte[] cipher;
            using (var aes = Aes.Create())
            {
                aes.Key = enc; aes.IV = iv; aes.Mode = CipherMode.CBC; aes.Padding = PaddingMode.PKCS7;
                var data = Encoding.UTF8.GetBytes(plain ?? "");
                using (var t = aes.CreateEncryptor()) cipher = t.TransformFinalBlock(data, 0, data.Length);
            }
            var body = Magic.Concat(salt).Concat(iv).Concat(cipher).ToArray();
            using (var h = new HMACSHA256(mac)) return body.Concat(h.ComputeHash(body)).ToArray();
        }

        /// <summary>Returns null when the data is damaged, edited, from another machine, or in an unknown format. Never throws.</summary>
        public static string Decrypt(byte[] blob, string secret)
        {
            try
            {
                if (blob == null || blob.Length < 3 + 16 + 16 + 16 + 32) return null;
                if (!blob.Take(3).SequenceEqual(Magic)) return null;
                var salt = blob.Skip(3).Take(16).ToArray(); var iv = blob.Skip(19).Take(16).ToArray();
                var body = blob.Take(blob.Length - 32).ToArray(); var tag = blob.Skip(blob.Length - 32).ToArray();
                byte[] enc, mac; Keys(secret, salt, out enc, out mac);
                using (var h = new HMACSHA256(mac))
                {
                    var expect = h.ComputeHash(body); int diff = 0;
                    for (int i = 0; i < 32; i++) diff |= expect[i] ^ tag[i];
                    if (diff != 0) return null;
                }
                using (var aes = Aes.Create())
                {
                    aes.Key = enc; aes.IV = iv; aes.Mode = CipherMode.CBC; aes.Padding = PaddingMode.PKCS7;
                    var cipher = body.Skip(35).ToArray();
                    using (var t = aes.CreateDecryptor()) return Encoding.UTF8.GetString(t.TransformFinalBlock(cipher, 0, cipher.Length));
                }
            }
            catch (CryptographicException) { return null; }
            catch (ArgumentException) { return null; }
        }

        public bool Save(string token)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path));
                string tmp = _path + ".tmp";
                File.WriteAllBytes(tmp, Encrypt(token, _machineSecret));
                if (File.Exists(_path)) File.Delete(_path);
                File.Move(tmp, _path);
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        public string Load()
        {
            try { return File.Exists(_path) ? Decrypt(File.ReadAllBytes(_path), _machineSecret) : null; }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        public void Clear()
        {
            try { if (File.Exists(_path)) File.Delete(_path); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }

        private static void Keys(string secret, byte[] salt, out byte[] enc, out byte[] mac)
        {
            using (var kdf = new Rfc2898DeriveBytes(Encoding.UTF8.GetBytes(secret ?? ""), salt, Iterations, HashAlgorithmName.SHA256))
            { var k = kdf.GetBytes(64); enc = k.Take(32).ToArray(); mac = k.Skip(32).ToArray(); }
        }

        private static byte[] Random(int n) { var b = new byte[n]; using (var r = RandomNumberGenerator.Create()) r.GetBytes(b); return b; }
    }
}
