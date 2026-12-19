using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Eldoria
{
    public static class SaveService
    {
        private static string SavePath(AccountRecord account)
        {
            byte[] bytes;
            string identity = string.IsNullOrWhiteSpace(account.authUid) ? account.username : "firebase:" + account.authUid;
            using (SHA256 sha = SHA256.Create())
                bytes = sha.ComputeHash(Encoding.UTF8.GetBytes((identity ?? "guest").ToLowerInvariant()));
            return Path.Combine(LocalAccountService.DataDirectory, "Saves", BitConverter.ToString(bytes).Replace("-", "").Substring(0, 24) + ".json");
        }

        public static GameSave Load(AccountRecord account)
        {
            try
            {
                string path = SavePath(account);
                if (File.Exists(path))
                {
                    GameSave save = JsonUtility.FromJson<GameSave>(File.ReadAllText(path));
                    if (save != null) { save.EnsureDefaults(); return save; }
                }
            }
            catch (Exception ex) { Debug.LogWarning("Could not read this character's save: " + ex.Message); }
            GameSave fresh = new GameSave();
            fresh.EnsureDefaults();
            return fresh;
        }

        public static void Save(AccountRecord account, GameSave save)
        {
            if (account == null || save == null) return;
            string path = SavePath(account);
            string directory = Path.GetDirectoryName(path);
            Directory.CreateDirectory(directory);
            WriteAtomically(path, JsonUtility.ToJson(save, true));
        }

        internal static void WriteAtomically(string path, string contents)
        {
            string directory = Path.GetDirectoryName(path);
            Directory.CreateDirectory(directory);
            string temp = path + ".tmp";
            string backup = path + ".bak";
            File.WriteAllText(temp, contents, Encoding.UTF8);
            if (!File.Exists(path)) { File.Move(temp, path); return; }

            try
            {
                if (File.Exists(backup)) File.Delete(backup);
                File.Replace(temp, path, backup);
            }
            catch (PlatformNotSupportedException)
            {
                ReplaceWithRollback(temp, path, backup);
            }
            catch (IOException)
            {
                ReplaceWithRollback(temp, path, backup);
            }
        }

        private static void ReplaceWithRollback(string temp, string path, string backup)
        {
            if (File.Exists(backup)) File.Delete(backup);
            File.Copy(path, backup, true);
            try
            {
                File.Delete(path);
                File.Move(temp, path);
            }
            catch
            {
                if (File.Exists(path)) File.Delete(path);
                if (File.Exists(backup)) File.Copy(backup, path, true);
                throw;
            }
        }
    }
}
