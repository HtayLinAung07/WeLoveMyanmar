using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Eldoria
{
    [Serializable]
    public sealed class FirebaseAuthConfig
    {
        public string apiKey;
        public string projectId;
    }

    /// <summary>
    /// Firebase Identity Toolkit client for account registration, email verification,
    /// password reset, and login. The web API key is a public client identifier, not
    /// a service credential. Never put a service-account key in a game build.
    /// </summary>
    public sealed class FirebaseAuthService : MonoBehaviour
    {
        private const string Endpoint = "https://identitytoolkit.googleapis.com/v1/";
        private FirebaseAuthConfig config;

        public bool IsConfigured { get { return config != null && !string.IsNullOrWhiteSpace(config.apiKey); } }

        private void Awake()
        {
            TextAsset asset = Resources.Load<TextAsset>("FirebaseAuthConfig");
            if (asset == null) return;
            try { config = JsonUtility.FromJson<FirebaseAuthConfig>(asset.text); }
            catch (Exception ex) { Debug.LogWarning("Firebase Auth config could not be read: " + ex.Message); }
            if (!IsConfigured) config = null;
        }

        public IEnumerator Register(string username, string email, string password, Action<bool, AccountRecord, string> completed)
        {
            username = (username ?? string.Empty).Trim();
            email = (email ?? string.Empty).Trim();
            if (!System.Text.RegularExpressions.Regex.IsMatch(username, @"^[A-Za-z0-9_]{3,18}$"))
            {
                completed(false, null, "Username must be 3–18 letters, numbers, or underscores.");
                yield break;
            }
            if (string.IsNullOrWhiteSpace(email) || password == null || password.Length < 8 || password.Length > 128)
            {
                completed(false, null, "Enter a valid email and a password of at least 8 characters.");
                yield break;
            }

            AuthToken token = null;
            yield return Post<EmailPasswordRequest,AuthToken>("accounts:signUp", new EmailPasswordRequest { email = email, password = password, returnSecureToken = true }, result => token = result);
            if (token == null || string.IsNullOrEmpty(token.idToken))
            {
                completed(false, null, lastError ?? "Firebase could not create the account.");
                yield break;
            }

            ProfileUpdate update = new ProfileUpdate { idToken = token.idToken, displayName = username, returnSecureToken = true };
            AuthToken updated = null;
            yield return Post<ProfileUpdate,AuthToken>("accounts:update", update, result => updated = result);
            if (updated != null && !string.IsNullOrEmpty(updated.idToken)) token = updated;

            EmailActionRequest verify = new EmailActionRequest { requestType = "VERIFY_EMAIL", idToken = token.idToken };
            EmailActionResponse emailResult = null;
            yield return Post<EmailActionRequest,EmailActionResponse>("accounts:sendOobCode", verify, result => emailResult = result);
            if (emailResult == null)
            {
                completed(false, null, "Account created, but Firebase could not send the verification email. Sign in after verifying, or check Firebase email settings.");
                yield break;
            }
            completed(false, null, "Account created. Check your email for Firebase’s verification link, then sign in.");
        }

        public IEnumerator Login(string usernameOrEmail, string password, Action<bool, AccountRecord, string> completed)
        {
            string email = usernameOrEmail == null ? string.Empty : usernameOrEmail.Trim();
            if (email.IndexOf('@') < 0)
            {
                completed(false, null, "Firebase sign-in uses your email address.");
                yield break;
            }
            AuthToken token = null;
            yield return Post<EmailPasswordRequest,AuthToken>("accounts:signInWithPassword", new EmailPasswordRequest { email = email, password = password, returnSecureToken = true }, result => token = result);
            if (token == null || string.IsNullOrEmpty(token.idToken))
            {
                completed(false, null, lastError ?? "Those sign-in details did not match an account.");
                yield break;
            }

            AccountLookup lookup = null;
            yield return Post<IdTokenRequest,AccountLookup>("accounts:lookup", new IdTokenRequest { idToken = token.idToken }, result => lookup = result);
            FirebaseUserInfo user = lookup != null && lookup.users != null && lookup.users.Length > 0 ? lookup.users[0] : null;
            if (user == null)
            {
                completed(false, null, lastError ?? "Firebase could not load this account.");
                yield break;
            }
            if (!user.emailVerified)
            {
                EmailActionResponse resend = null;
                yield return Post<EmailActionRequest,EmailActionResponse>("accounts:sendOobCode", new EmailActionRequest { requestType = "VERIFY_EMAIL", idToken = token.idToken }, result => resend = result);
                completed(false, null, resend != null
                    ? "Verify your email using the link Firebase just sent, then sign in again."
                    : "Verify your email before signing in. Check Firebase email settings if no link arrives.");
                yield break;
            }

            string displayName = string.IsNullOrWhiteSpace(user.displayName) ? email.Split('@')[0] : user.displayName;
            completed(true, new AccountRecord { username = displayName, email = user.email, authUid = user.localId, emailVerified = true }, null);
        }

        public IEnumerator SendPasswordReset(string email, Action<bool, string> completed)
        {
            if (string.IsNullOrWhiteSpace(email) || email.IndexOf('@') <= 0)
            {
                completed(false, "Enter the email address for your Firebase account.");
                yield break;
            }
            EmailActionResponse response = null;
            yield return Post<EmailActionRequest,EmailActionResponse>("accounts:sendOobCode", new EmailActionRequest { requestType = "PASSWORD_RESET", email = email.Trim() }, result => response = result);
            completed(response != null,
                response != null ? "If that address belongs to an account, Firebase has sent a password reset link." : (lastError ?? "Firebase could not send a reset email."));
        }

        private string lastError;

        private IEnumerator Post<TRequest, TResponse>(string method, TRequest payload, Action<TResponse> completed) where TResponse : class
        {
            lastError = null;
            string url = Endpoint + method + "?key=" + UnityWebRequest.EscapeURL(config.apiKey);
            byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));
            using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(body);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success)
                {
                    lastError = FriendlyError(request.downloadHandler == null ? string.Empty : request.downloadHandler.text);
                    completed(null);
                    yield break;
                }
                try { completed(JsonUtility.FromJson<TResponse>(request.downloadHandler.text)); }
                catch { lastError = "Firebase returned an unreadable response."; completed(null); }
            }
        }

        private static string FriendlyError(string json)
        {
            FirebaseErrorEnvelope envelope = null;
            try { envelope = JsonUtility.FromJson<FirebaseErrorEnvelope>(json); } catch { }
            string code = envelope != null && envelope.error != null ? envelope.error.message : string.Empty;
            if (code.IndexOf("EMAIL_EXISTS", StringComparison.OrdinalIgnoreCase) >= 0) return "That email already has an account.";
            if (code.IndexOf("INVALID_EMAIL", StringComparison.OrdinalIgnoreCase) >= 0) return "Enter a valid email address.";
            if (code.IndexOf("WEAK_PASSWORD", StringComparison.OrdinalIgnoreCase) >= 0) return "Choose a longer password.";
            if (code.IndexOf("OPERATION_NOT_ALLOWED", StringComparison.OrdinalIgnoreCase) >= 0) return "Enable Email/Password sign-in in Firebase Authentication settings.";
            if (code.IndexOf("TOO_MANY_ATTEMPTS", StringComparison.OrdinalIgnoreCase) >= 0) return "Firebase temporarily limited requests. Try again later.";
            if (code.IndexOf("INVALID_LOGIN_CREDENTIALS", StringComparison.OrdinalIgnoreCase) >= 0 || code.IndexOf("INVALID_PASSWORD", StringComparison.OrdinalIgnoreCase) >= 0 || code.IndexOf("EMAIL_NOT_FOUND", StringComparison.OrdinalIgnoreCase) >= 0) return "Those sign-in details did not match an account.";
            return "Firebase request failed. Check the network, API key restrictions, and Firebase Authentication settings.";
        }

        [Serializable] private sealed class EmailPasswordRequest { public string email; public string password; public bool returnSecureToken; }
        [Serializable] private sealed class ProfileUpdate { public string idToken; public string displayName; public bool returnSecureToken; }
        [Serializable] private sealed class EmailActionRequest { public string requestType; public string idToken; public string email; }
        [Serializable] private sealed class IdTokenRequest { public string idToken; }
        [Serializable] private sealed class AuthToken { public string idToken; public string localId; public string email; }
        [Serializable] private sealed class EmailActionResponse { public string email; }
        [Serializable] private sealed class AccountLookup { public FirebaseUserInfo[] users; }
        [Serializable] private sealed class FirebaseUserInfo { public string localId; public string email; public string displayName; public bool emailVerified; }
        [Serializable] private sealed class FirebaseErrorEnvelope { public FirebaseError error; }
        [Serializable] private sealed class FirebaseError { public string message; }
    }
}
