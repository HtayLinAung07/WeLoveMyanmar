using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Eldoria
{
    /// <summary>Offline local accounts. Passwords are never stored in plaintext.</summary>
    public static class LocalAccountService
    {
        private const int Iterations = 600000;
        private const int SaltBytes = 16;
        private const int HashBytes = 32;
        private static readonly Regex EmailPattern = new Regex(@"^[^\s@]+@[^\s@]+\.[^\s@]+$", RegexOptions.Compiled);

        public static string DataDirectory
        {
            get
            {
#if UNITY_EDITOR
                return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "UserData", "Eldoria"));
#else
                return Path.Combine(Application.persistentDataPath, "Eldoria");
#endif
            }
        }
        private static string AccountsPath { get { return Path.Combine(DataDirectory, "accounts.json"); } }

        public static bool Register(string username, string email, string password, out AccountRecord record, out string error)
        {
            record = null;
            error = null;
            username = (username ?? string.Empty).Trim();
            email = (email ?? string.Empty).Trim();
            if (!Regex.IsMatch(username, @"^[A-Za-z0-9_]{3,18}$"))
            {
                error = "Username must be 3–18 letters, numbers, or underscores.";
                return false;
            }
            if (!EmailPattern.IsMatch(email) || email.Length > 120)
            {
                error = "Enter a valid email address.";
                return false;
            }
            if (string.IsNullOrEmpty(password) || password.Length < 8 || password.Length > 128)
            {
                error = "Password must be 8–128 characters.";
                return false;
            }

            AccountFile file = LoadAccounts();
            for (int i = 0; i < file.accounts.Count; i++)
            {
                AccountRecord existing = file.accounts[i];
                if (string.Equals(existing.username, username, StringComparison.OrdinalIgnoreCase))
                {
                    error = "That username is already registered.";
                    return false;
                }
                if (string.Equals(existing.email, email, StringComparison.OrdinalIgnoreCase))
                {
                    error = "That email is already registered.";
                    return false;
                }
            }

            byte[] salt = new byte[SaltBytes];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
            record = new AccountRecord
            {
                username = username,
                email = email,
                salt = Convert.ToBase64String(salt),
                passwordHashVersion = 1,
                passwordHash = Convert.ToBase64String(Derive(password, salt))
            };
            file.accounts.Add(record);
            SaveAccounts(file);
            return true;
        }

        public static bool Login(string usernameOrEmail, string password, out AccountRecord record, out string error)
        {
            record = null;
            error = null;
            string key = (usernameOrEmail ?? string.Empty).Trim();
            if (key.Length == 0 || string.IsNullOrEmpty(password))
            {
                error = "Enter your username or email and password.";
                return false;
            }
            AccountFile file = LoadAccounts();
            for (int i = 0; i < file.accounts.Count; i++)
            {
                AccountRecord candidate = file.accounts[i];
                if (!string.Equals(candidate.username, key, StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(candidate.email, key, StringComparison.OrdinalIgnoreCase)) continue;
                try
                {
                    byte[] salt = Convert.FromBase64String(candidate.salt);
                    byte[] expected = Convert.FromBase64String(candidate.passwordHash);
                    byte[] actual;
                    if (candidate.passwordHashVersion == 1) actual = Derive(password, salt);
                    else if (candidate.passwordHashVersion == 0) actual = DeriveLegacy(password, salt);
                    else continue;
                    if (ConstantTimeEquals(expected, actual))
                    {
                        record = candidate;
                        return true;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("A local account record could not be verified: " + ex.Message);
                }
                break;
            }
            error = "Those sign-in details did not match an account.";
            return false;
        }

        private static byte[] Derive(string password, byte[] salt)
        {
            using (Rfc2898DeriveBytes pbkdf2 = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256))
            {
                return pbkdf2.GetBytes(HashBytes);
            }
        }

        // Keep accounts created by prototype builds before hash versioning usable.
        private static byte[] DeriveLegacy(string password, byte[] salt)
        {
            using (HMACSHA256 hmac = new HMACSHA256(Encoding.UTF8.GetBytes(password)))
            {
                byte[] block = new byte[salt.Length + 4];
                Buffer.BlockCopy(salt, 0, block, 0, salt.Length);
                block[block.Length - 1] = 1;
                byte[] value = hmac.ComputeHash(block);
                byte[] result = (byte[])value.Clone();
                for (int i = 1; i < Iterations; i++)
                {
                    value = hmac.ComputeHash(value);
                    for (int j = 0; j < result.Length; j++) result[j] ^= value[j];
                }
                byte[] truncated = new byte[HashBytes];
                Buffer.BlockCopy(result, 0, truncated, 0, truncated.Length);
                return truncated;
            }
        }

        private static bool ConstantTimeEquals(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }

        private static AccountFile LoadAccounts()
        {
            try
            {
                if (File.Exists(AccountsPath))
                {
                    AccountFile loaded = JsonUtility.FromJson<AccountFile>(File.ReadAllText(AccountsPath));
                    if (loaded != null && loaded.accounts != null) return loaded;
                }
            }
            catch (Exception ex) { Debug.LogWarning("Could not read the local account file: " + ex.Message); }
            return new AccountFile();
        }

        private static void SaveAccounts(AccountFile file)
        {
            Directory.CreateDirectory(DataDirectory);
            SaveService.WriteAtomically(AccountsPath, JsonUtility.ToJson(file, true));
        }
    }
}
