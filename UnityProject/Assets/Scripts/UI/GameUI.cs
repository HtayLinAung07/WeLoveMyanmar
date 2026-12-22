using System.Collections.Generic;
using UnityEngine;

namespace Eldoria
{
    public sealed class GameUI : MonoBehaviour
    {
        public enum Page { Home, Login, Register, ForgotPassword, Customize, World, Pause, Inventory, Map, Journal, Settings, Dialog, Shop, Garage, HorseRental, Transit, BusFare, BusDestination, BusRide }
        public Page CurrentPage { get; private set; }

        private GameBootstrap game;
        private string username = string.Empty;
        private string email = string.Empty;
        private string password = string.Empty;
        private string resetEmail = string.Empty;
        private string characterName = string.Empty;
        private string formError = string.Empty;
        private string formNotice = string.Empty;
        private string fareError = string.Empty;
        private string horseRentalError = string.Empty;
        private bool authBusy;
        private int skin;
        private int hairstyle;
        private int outfit;
        private int selectedInventory;
        private int pendingBusDestinationStop = -1;
        public int PendingBusDestinationStop { get { return pendingBusDestinationStop; } }
        private Texture2D whiteTexture;
        private Texture2D circleTexture;
        private Texture2D dayIcon;
        private Texture2D nightIcon;
        private readonly Dictionary<int, GUIStyle> labels = new Dictionary<int, GUIStyle>();
        private GUIStyle boxStyle;
        private GUIStyle buttonStyle;
        private GUIStyle textFieldStyle;

        public void Initialize(GameBootstrap owner) { game = owner; }

        private void Update()
        {
            if (game == null || CurrentPage != Page.BusDestination) return;
            if (Input.GetKeyDown(KeyCode.UpArrow)) CyclePendingBusDestination(-1);
            else if (Input.GetKeyDown(KeyCode.DownArrow)) CyclePendingBusDestination(1);
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) ConfirmPendingBusDestination();
        }

        private void CyclePendingBusDestination(int direction)
        {
            int[] reachable = game.GetReachableBusStops();
            if (reachable == null || reachable.Length == 0) return;
            int currentIndex = 0;
            for (int i = 0; i < reachable.Length; i++)
                if (reachable[i] == pendingBusDestinationStop) { currentIndex = i; break; }
            currentIndex = (currentIndex + direction + reachable.Length) % reachable.Length;
            pendingBusDestinationStop = reachable[currentIndex];
        }

        public void SetPage(Page page)
        {
            if (page == Page.BusDestination && CurrentPage != Page.BusDestination)
            {
                pendingBusDestinationStop = game != null ? game.BusDestinationStop : -1;
                int[] reachable = game != null ? game.GetReachableBusStops() : new int[0];
                bool currentIsReachable = false;
                for (int i = 0; i < reachable.Length; i++)
                    if (reachable[i] == pendingBusDestinationStop) currentIsReachable = true;
                if (!currentIsReachable) pendingBusDestinationStop = reachable.Length > 0 ? reachable[0] : -1;
            }
            CurrentPage = page;
            // Keep the world simulation running while a player waits at a timetable.
            // Otherwise the bus freezes before it can arrive and the boarding option
            // can never become available on that screen.
            bool transitTimetable = page == Page.Transit;
            Time.timeScale = game != null && game.IsInWorld && page != Page.World && !transitTimetable ? 0f : 1f;
            bool worldView = page == Page.World;
#if UNITY_WEBGL && !UNITY_EDITOR
            // Some embedded/mobile browsers reject pointer lock and throw a browser
            // exception that stops the whole Unity player. Keep the pointer free on
            // WebGL; the game's mouse/touch look input still works without locking it.
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
#else
            Cursor.lockState = worldView ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !worldView;
#endif
            if (page == Page.Login || page == Page.Register || page == Page.ForgotPassword) { formError = string.Empty; formNotice = string.Empty; }
        }

        public void StageBusDestination(int stop)
        {
            if (game == null || CurrentPage != Page.BusDestination) return;
            int[] reachable = game.GetReachableBusStops();
            for (int i = 0; i < reachable.Length; i++)
            {
                if (reachable[i] != stop) continue;
                pendingBusDestinationStop = stop;
                return;
            }
        }

        public bool ConfirmPendingBusDestination()
        {
            if (game == null || CurrentPage != Page.BusDestination || pendingBusDestinationStop < 0) return false;
            int selected = pendingBusDestinationStop;
            game.SelectBusDestination(selected);
            return game.BusDestinationStop == selected;
        }

        private void OnGUI()
        {
            if (whiteTexture == null) { whiteTexture = new Texture2D(1, 1); whiteTexture.SetPixel(0, 0, Color.white); whiteTexture.Apply(); }
            if (circleTexture == null) circleTexture = CreateCircleTexture();
            if (dayIcon == null) dayIcon = Resources.Load<Texture2D>("UI/DayIcon");
            if (nightIcon == null) nightIcon = Resources.Load<Texture2D>("UI/NightIcon");
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1280f * scale) * 0.5f, (Screen.height - 720f * scale) * 0.5f, 0f), Quaternion.identity, Vector3.one * scale);
            SetupStyles();
            if (CurrentPage == Page.World) DrawWorldHud();
            else
            {
                if (game != null && game.IsInWorld) DrawRect(new Rect(0f, 0f, 1280f, 720f), new Color(0.01f,0.02f,0.02f,0.63f));
                else DrawBackground();
                switch (CurrentPage)
                {
                    case Page.Home: DrawHome(); break;
                    case Page.Login: DrawAccountForm(false); break;
                    case Page.Register: DrawAccountForm(true); break;
                    case Page.ForgotPassword: DrawForgotPassword(); break;
                    case Page.Customize: DrawCustomize(); break;
                    case Page.Pause: DrawPause(); break;
                    case Page.Inventory: DrawInventory(); break;
                    case Page.Map: DrawMap(); break;
                    case Page.Journal: DrawJournal(); break;
                    case Page.Settings: DrawSettings(); break;
                    case Page.Dialog: DrawDialog(); break;
                    case Page.Shop: DrawShop(); break;
                    case Page.Garage: DrawGarage(); break;
                    case Page.HorseRental: DrawHorseRental(); break;
                    case Page.Transit: DrawTransit(); break;
                    case Page.BusFare: DrawBusFare(); break;
                    case Page.BusDestination: DrawBusDestination(); break;
                    case Page.BusRide: DrawBusRide(); break;
                }
            }
            GUI.matrix = Matrix4x4.identity;
            if (game != null && game.TouchControls != null) game.TouchControls.DrawOverlay();
        }

        private void SetupStyles()
        {
            if (boxStyle == null)
            {
                boxStyle = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontSize = 17, normal = { textColor = new Color(0.89f, 0.90f, 0.86f) } };
                buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 17, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, fixedHeight = 48f, normal = { textColor = new Color(0.94f,0.94f,0.88f) } };
                textFieldStyle = new GUIStyle(GUI.skin.textField) { fontSize = 18, fixedHeight = 38f, padding = new RectOffset(12,12,8,8) };
            }
            GUI.skin.button.fontSize = 17;
        }

        private GUIStyle LabelStyle(int size, Color color, FontStyle weight = FontStyle.Normal, TextAnchor align = TextAnchor.MiddleLeft)
        {
            int key = size * 100 + (int)weight * 10 + (int)align;
            GUIStyle style;
            if (!labels.TryGetValue(key, out style))
            {
                style = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = weight, alignment = align, wordWrap = true, richText = true };
                labels[key] = style;
            }
            style.normal.textColor = color;
            return style;
        }

        private static readonly Color Ink = new Color(0.91f, 0.91f, 0.84f);
        private static readonly Color Muted = new Color(0.62f, 0.68f, 0.65f);
        private static readonly Color Gold = new Color(0.91f, 0.70f, 0.36f);
        private static readonly Color Panel = new Color(0.055f, 0.085f, 0.083f, 0.94f);
        private static readonly Color Deep = new Color(0.022f, 0.045f, 0.047f, 1f);

        private void DrawBackground()
        {
            DrawRect(new Rect(0f, 0f, 1280f, 720f), Deep);
            DrawRect(new Rect(0f, 0f, 1280f, 410f), new Color(0.15f,0.20f,0.20f,1f));
            DrawRect(new Rect(0f, 426f, 1280f, 294f), new Color(0.24f,0.17f,0.10f,1f));
            // Low warm horizon and a distant line of Bagan-style temple silhouettes.
            DrawPolygon(new Vector2[] { new Vector2(0,425),new Vector2(0,372),new Vector2(145,355),new Vector2(285,377),new Vector2(430,345),new Vector2(584,371),new Vector2(744,349),new Vector2(899,376),new Vector2(1068,346),new Vector2(1210,370),new Vector2(1280,355),new Vector2(1280,425) }, new Color(0.40f,0.28f,0.17f,1f));
            DrawPolygon(new Vector2[] { new Vector2(0,480),new Vector2(0,421),new Vector2(135,404),new Vector2(269,426),new Vector2(424,398),new Vector2(589,429),new Vector2(759,402),new Vector2(895,425),new Vector2(1054,394),new Vector2(1196,425),new Vector2(1280,411),new Vector2(1280,480) }, new Color(0.34f,0.22f,0.13f,1f));
            for (int i = 0; i < 7; i++)
            {
                float x = 90f + i * 180f;
                DrawPolygon(new Vector2[] { new Vector2(x-20f,393),new Vector2(x-18f,362),new Vector2(x-8f,346),new Vector2(x,325),new Vector2(x+8f,346),new Vector2(x+18f,362),new Vector2(x+20f,393) }, new Color(0.48f,0.32f,0.19f,0.88f));
            }
            for (int i = 0; i < 7; i++)
                DrawRect(new Rect(90f + i * 180f, 483f, 1f, 237f), new Color(0.22f,0.27f,0.20f,0.15f));
        }

        private void DrawHome()
        {
            DrawLabel("ELDORIA", new Rect(0, 108, 1280, 72), 62, Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
            DrawLabel("BAGAN  •  MYANMAR", new Rect(0, 177, 1280, 30), 17, Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
            DrawLabel("Walk the temple plain beside the Ayeyarwady.", new Rect(0, 211, 1280, 34), 18, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
            DrawPanel(new Rect(472, 292, 336, 330));
            DrawLabel("BEGIN YOUR JOURNEY", new Rect(494, 311, 292, 34), 16, Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
            if (DrawButton("Play as Guest", new Rect(520, 355, 240, 48))) game.PlayAsGuest();
            if (DrawButton("Sign in", new Rect(520, 413, 240, 48))) SetPage(Page.Login);
            if (DrawButton("Create an account", new Rect(520, 471, 240, 48))) SetPage(Page.Register);
            DrawLabel("Guest play saves on this device. Login is optional.", new Rect(496, 529, 288, 44), 13, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
            DrawLabel("Single-player  •  Play now or keep an account", new Rect(0, 636, 1280, 28), 14, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
            DrawLabel("Unity  •  C#  •  Procedural world", new Rect(0, 663, 1280, 22), 12, new Color(0.43f,0.51f,0.47f), FontStyle.Normal, TextAnchor.MiddleCenter);
        }

        private void DrawAccountForm(bool register)
        {
            DrawPanel(new Rect(395, 145, 490, 448));
            DrawLabel(register ? "CREATE YOUR ACCOUNT" : "WELCOME BACK", new Rect(432, 171, 416, 38), 25, Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
            DrawLabel(register ? (game.FirebaseAuthConfigured ? "Firebase will verify your email." : "Local account on this computer.") : (game.FirebaseAuthConfigured ? "Email sign-in • local accounts still accept usernames." : "Sign in with your local account."), new Rect(432, 211, 416, 28), 13, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
            DrawLabel(register ? "USERNAME" : (game.FirebaseAuthConfigured ? "EMAIL OR LOCAL USERNAME" : "USERNAME OR EMAIL"), new Rect(447, 251, 386, 22), 13, Muted, FontStyle.Bold);
            username = GUI.TextField(new Rect(447, 276, 386, 40), username, textFieldStyle);
            if (register)
            {
                DrawLabel("EMAIL", new Rect(447, 323, 386, 22), 13, Muted, FontStyle.Bold);
                email = GUI.TextField(new Rect(447, 348, 386, 40), email, textFieldStyle);
                DrawLabel("PASSWORD  •  8 CHARACTERS MINIMUM", new Rect(447, 395, 386, 22), 13, Muted, FontStyle.Bold);
                password = GUI.PasswordField(new Rect(447, 420, 386, 40), password, '●', textFieldStyle);
            }
            else
            {
                DrawLabel("PASSWORD", new Rect(447, 329, 386, 22), 13, Muted, FontStyle.Bold);
                password = GUI.PasswordField(new Rect(447, 354, 386, 40), password, '●', textFieldStyle);
            }
            Rect statusRect = register ? new Rect(447, 463, 386, 42) : new Rect(447, 433, 386, 67);
            if (!string.IsNullOrEmpty(formError)) DrawLabel(formError, statusRect, 13, new Color(0.97f,0.53f,0.43f), FontStyle.Normal, TextAnchor.MiddleCenter);
            if (!string.IsNullOrEmpty(formNotice)) DrawLabel(formNotice, statusRect, 13, Gold, FontStyle.Normal, TextAnchor.MiddleCenter);
            if (DrawButton(authBusy ? "Please wait…" : (register ? "Create account" : "Sign in"), new Rect(482, 512, 316, 46)) && !authBusy) SubmitAccount(register);
            if (!register && GUI.Button(new Rect(600, 405, 233, 26), "Forgot password?", GUIStyle.none))
            {
                resetEmail = username.Contains("@") ? username : string.Empty;
                SetPage(Page.ForgotPassword);
            }
            DrawLabel("< Back", new Rect(447, 560, 78, 26), 14, Muted);
            if (GUI.Button(new Rect(447, 560, 90, 28), GUIContent.none, GUIStyle.none)) SetPage(Page.Home);
        }

        private void SubmitAccount(bool register)
        {
            authBusy = true; formError = string.Empty; formNotice = string.Empty;
            if (register) game.RegisterAccount(username, email, password, CompleteAuthentication);
            else game.SignIn(username, password, CompleteAuthentication);
        }

        private void CompleteAuthentication(bool success, AccountRecord record, string message)
        {
            authBusy = false;
            password = string.Empty;
            if (!success)
            {
                if (CurrentPage == Page.Register && message != null && message.StartsWith("Account created", System.StringComparison.Ordinal)) formNotice = message;
                else formError = message;
                return;
            }
            formError = string.Empty; formNotice = string.Empty;
            game.Login(record);
            characterName = game.Save.characterName;
            skin = game.Save.skinTone; hairstyle = game.Save.hairStyle; outfit = game.Save.outfit;
        }

        private void DrawForgotPassword()
        {
            DrawPanel(new Rect(395, 173, 490, 380));
            DrawLabel("RESET YOUR PASSWORD", new Rect(432, 204, 416, 42), 25, Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
            DrawLabel(game.FirebaseAuthConfigured ? "Firebase sends a secure reset link to your email." : "Email reset is unavailable in local-only mode.", new Rect(432, 252, 416, 40), 14, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
            DrawLabel("ACCOUNT EMAIL", new Rect(447, 308, 386, 22), 13, Muted, FontStyle.Bold);
            resetEmail = GUI.TextField(new Rect(447, 334, 386, 40), resetEmail, textFieldStyle);
            if (!string.IsNullOrEmpty(formError)) DrawLabel(formError, new Rect(447, 384, 386, 48), 13, new Color(0.97f,0.53f,0.43f), FontStyle.Normal, TextAnchor.MiddleCenter);
            if (!string.IsNullOrEmpty(formNotice)) DrawLabel(formNotice, new Rect(447, 384, 386, 48), 13, Gold, FontStyle.Normal, TextAnchor.MiddleCenter);
            if (DrawButton("Send reset link", new Rect(482, 444, 316, 46)) && !authBusy)
            {
                authBusy = true; formError = string.Empty; formNotice = string.Empty;
                game.SendPasswordReset(resetEmail, (ok, message) =>
                {
                    authBusy = false;
                    if (ok) formNotice = message; else formError = message;
                });
            }
            if (DrawButton("Back to sign in", new Rect(482, 500, 316, 42))) SetPage(Page.Login);
        }

        private void DrawCustomize()
        {
            DrawPanel(new Rect(260, 82, 760, 560));
            DrawLabel("MAKE THIS WORLD YOURS", new Rect(310, 110, 660, 38), 27, Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
            DrawLabel("A name and a few details. You can change your look in a future visit.", new Rect(310, 150, 660, 28), 15, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
            DrawLabel("CHARACTER NAME", new Rect(340, 204, 300, 24), 13, Muted, FontStyle.Bold);
            characterName = GUI.TextField(new Rect(340, 233, 300, 42), characterName, textFieldStyle);
            DrawLabel("APPEARANCE", new Rect(340, 298, 300, 24), 13, Muted, FontStyle.Bold);
            skin = CycleSetting("Skin tone", skin, 4, new Rect(340, 331, 300, 48), new[] { "Sunlit", "Warm", "Umber", "Deep" });
            hairstyle = CycleSetting("Hairstyle", hairstyle, 3, new Rect(340, 392, 300, 48), new[] { "Short", "Ponytail", "Bun" });
            outfit = CycleSetting("Travel clothes", outfit, 4, new Rect(340, 453, 300, 48), new[] { "Wayfarer blue", "Forest green", "Plum", "Saffron" });
            DrawAvatarPreview(new Rect(700, 220, 235, 285));
            DrawLabel("WILLOWMERE IS JUST AHEAD", new Rect(660, 514, 315, 25), 14, Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
            if (DrawButton("Enter the world", new Rect(450, 565, 380, 48)))
                game.CreateCharacter(characterName, skin, hairstyle, outfit);
        }

        private int CycleSetting(string title, int value, int count, Rect rect, string[] choices)
        {
            DrawLabel(title, new Rect(rect.x, rect.y, 112, rect.height), 15, Ink);
            if (GUI.Button(new Rect(rect.x + 116, rect.y, 44, rect.height), "‹", buttonStyle)) value = (value + count - 1) % count;
            DrawLabel(choices[value % choices.Length], new Rect(rect.x + 161, rect.y, 126, rect.height), 15, Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
            if (GUI.Button(new Rect(rect.x + 286, rect.y, 44, rect.height), "›", buttonStyle)) value = (value + 1) % count;
            return value;
        }

        private void DrawAvatarPreview(Rect rect)
        {
            DrawPanel(rect);
            Color[] skins = { new Color(0.96f,0.76f,0.58f),new Color(0.78f,0.52f,0.34f),new Color(0.49f,0.31f,0.22f),new Color(0.31f,0.20f,0.17f) };
            Color[] outfits = { new Color(0.22f,0.48f,0.74f),new Color(0.30f,0.60f,0.37f),new Color(0.67f,0.36f,0.54f),new Color(0.84f,0.50f,0.20f) };
            Vector2 center = new Vector2(rect.center.x, rect.y + 118f);
            Color shirt = outfits[outfit % outfits.Length];
            Color skinColor = skins[skin % skins.Length];
            Color hairColor = new Color(0.29f, 0.18f, 0.11f);
            Color gold = new Color(0.83f, 0.65f, 0.31f);
            Color dark = new Color(0.035f, 0.075f, 0.068f, 0.98f);

            DrawRect(new Rect(rect.x + 1f, rect.y + 3f, rect.width - 2f, rect.height - 5f), dark);
            DrawEllipseFill(new Vector2(center.x, center.y + 9f), 91f, 111f, new Color(0.16f, 0.28f, 0.20f, 0.78f));
            DrawEllipseFill(new Vector2(rect.x + 186f, rect.y + 36f), 15f, 15f, new Color(0.82f, 0.65f, 0.32f, 0.88f));
            DrawEllipse(center, 89f, 111f, new Color(0.66f, 0.56f, 0.33f, 0.48f));
            DrawEllipseFill(new Vector2(center.x, rect.y + 225f), 108f, 27f, new Color(0.11f, 0.20f, 0.15f, 0.95f));

            // A small, hand-drawn portrait makes skin, hair, and clothing choices
            // visible before the player commits to the character.
            DrawEllipseFill(new Vector2(center.x, rect.y + 227f), 31f, 7f, new Color(0.015f, 0.025f, 0.022f, 0.78f));
            Color trousers = Color.Lerp(shirt, Color.black, 0.48f);
            DrawLine(new Vector2(center.x - 15f, rect.y + 191f), new Vector2(center.x - 20f, rect.y + 228f), 18f, trousers);
            DrawLine(new Vector2(center.x + 15f, rect.y + 191f), new Vector2(center.x + 20f, rect.y + 228f), 18f, trousers);
            DrawEllipseFill(new Vector2(center.x - 20f, rect.y + 231f), 13f, 5f, new Color(0.28f, 0.17f, 0.10f));
            DrawEllipseFill(new Vector2(center.x + 20f, rect.y + 231f), 13f, 5f, new Color(0.28f, 0.17f, 0.10f));

            DrawEllipseFill(new Vector2(center.x, rect.y + 162f), 48f, 48f, shirt);
            DrawLine(new Vector2(center.x - 34f, rect.y + 127f), new Vector2(center.x - 49f, rect.y + 171f), 15f, shirt);
            DrawLine(new Vector2(center.x - 49f, rect.y + 171f), new Vector2(center.x - 45f, rect.y + 181f), 12f, skinColor);
            DrawLine(new Vector2(center.x + 34f, rect.y + 127f), new Vector2(center.x + 46f, rect.y + 111f), 15f, shirt);
            DrawLine(new Vector2(center.x + 46f, rect.y + 111f), new Vector2(center.x + 42f, rect.y + 91f), 12f, skinColor);
            DrawEllipseFill(new Vector2(center.x + 48f, rect.y + 173f), 15f, 20f, new Color(0.38f, 0.24f, 0.14f));
            DrawLine(new Vector2(center.x + 26f, rect.y + 137f), new Vector2(center.x - 5f, rect.y + 183f), 4f, new Color(0.48f, 0.29f, 0.14f));
            DrawLine(new Vector2(center.x - 8f, rect.y + 183f), new Vector2(center.x + 8f, rect.y + 183f), 3f, gold);
            DrawLine(new Vector2(center.x - 30f, rect.y + 187f), new Vector2(center.x + 30f, rect.y + 187f), 3f, gold);
            for (int stripe = -2; stripe <= 2; stripe++)
                DrawLine(new Vector2(center.x + stripe * 8f, rect.y + 196f), new Vector2(center.x + stripe * 8f, rect.y + 209f), 1.5f, new Color(gold.r, gold.g, gold.b, 0.75f));

            float faceY = rect.y + 71f;
            DrawEllipseFill(new Vector2(center.x, faceY), 34f, 42f, hairColor);
            DrawEllipseFill(new Vector2(center.x, faceY + 4f), 28f, 34f, skinColor);
            DrawEllipseFill(new Vector2(center.x, faceY - 22f), hairstyle == 0 ? 31f : 28f, 17f, hairColor);
            DrawEllipseFill(new Vector2(center.x - 26f, faceY + 4f), 6f, 12f, skinColor);
            DrawEllipseFill(new Vector2(center.x + 26f, faceY + 4f), 6f, 12f, skinColor);
            if (hairstyle == 1) DrawEllipseFill(new Vector2(center.x + 25f, faceY + 26f), 8f, 19f, hairColor);
            else if (hairstyle == 2) DrawEllipseFill(new Vector2(center.x, faceY - 38f), 12f, 10f, hairColor);
            DrawPolyline(new[] { new Vector2(center.x - 18f, faceY - 8f), new Vector2(center.x - 10f, faceY - 11f) }, 2.5f, hairColor);
            DrawPolyline(new[] { new Vector2(center.x + 10f, faceY - 11f), new Vector2(center.x + 18f, faceY - 8f) }, 2.5f, hairColor);
            DrawEllipseFill(new Vector2(center.x - 11f, faceY + 1f), 4.8f, 3.2f, new Color(0.97f, 0.91f, 0.78f));
            DrawEllipseFill(new Vector2(center.x + 11f, faceY + 1f), 4.8f, 3.2f, new Color(0.97f, 0.91f, 0.78f));
            DrawEllipseFill(new Vector2(center.x - 11f, faceY + 1f), 1.9f, 2.3f, new Color(0.10f, 0.07f, 0.045f));
            DrawEllipseFill(new Vector2(center.x + 11f, faceY + 1f), 1.9f, 2.3f, new Color(0.10f, 0.07f, 0.045f));
            DrawPolyline(new[] { new Vector2(center.x, faceY + 3f), new Vector2(center.x - 2f, faceY + 12f), new Vector2(center.x + 1f, faceY + 14f) }, 1.4f, new Color(0.47f, 0.27f, 0.17f));
            DrawPolyline(new[] { new Vector2(center.x - 8f, faceY + 20f), new Vector2(center.x, faceY + 23f), new Vector2(center.x + 8f, faceY + 20f) }, 2f, new Color(0.40f, 0.13f, 0.12f));
            DrawEllipseFill(new Vector2(center.x - 20f, faceY + 10f), 4f, 2f, new Color(0.92f, 0.78f, 0.48f));
            DrawEllipseFill(new Vector2(center.x + 20f, faceY + 10f), 4f, 2f, new Color(0.92f, 0.78f, 0.48f));
            DrawLabel("YOUR BAGAN WANDERER", new Rect(rect.x + 10f, rect.y + 249f, rect.width - 20f, 22f), 11, gold, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        private void DrawWorldHud()
        {
            if (game == null || game.Save == null) return;
            DrawRect(new Rect(20, 20, 310, 138), new Color(0.025f,0.045f,0.047f,0.84f));
            DrawLabel(game.Save.characterName.ToUpperInvariant(), new Rect(38, 30, 270, 25), 17, Ink, FontStyle.Bold);
            DrawLabel("LEVEL " + game.Save.level + "   $" + game.Save.money + "   " + game.Save.coins + " COINS", new Rect(38, 55, 270, 22), 13, Gold, FontStyle.Bold);
            DrawLabel("VITALITY", new Rect(38, 84, 70, 18), 11, Muted, FontStyle.Bold);
            DrawBar(new Rect(111, 86, 196, 13), game.Save.health / 100f, new Color(0.72f,0.25f,0.23f));
            DrawLabel("STAMINA", new Rect(38, 111, 70, 18), 11, Muted, FontStyle.Bold);
            DrawBar(new Rect(111, 113, 196, 13), game.Save.stamina / 100f, new Color(0.31f,0.67f,0.43f));
            DrawLabel("XP", new Rect(38, 136, 70, 18), 11, Muted, FontStyle.Bold);
            DrawBar(new Rect(111, 138, 196, 9), game.Save.experience / (float)Mathf.Max(100, game.Save.level * 100), new Color(0.82f,0.64f,0.30f));

            DrawMinimap(new Rect(986, 23, 267, 267));
            DrawLabel("BAGAN TEMPLE PLAIN", new Rect(986, 294, 267, 24), 12, Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
            if (game.HasActiveBusJourney) DrawBusRideHud();
            if (game.HasNavigationTarget && game.Player != null)
            {
                Vector3 direction = game.NavigationTarget - game.Player.transform.position; direction.y = 0f;
                float angle = Vector3.SignedAngle(game.Player.transform.forward, direction, Vector3.up);
                string arrow = Mathf.Abs(angle) < 22f ? "↑" : angle > 0f ? "↗" : "↖";
                DrawRect(new Rect(412, 26, 456, 42), new Color(0.025f,0.045f,0.047f,0.86f));
                DrawLabel(arrow + "  " + game.NavigationLabel + "  •  " + direction.magnitude.ToString("0") + " m", new Rect(425,28,430,36),15,Gold,FontStyle.Bold,TextAnchor.MiddleCenter);
            }
            if (!MobileTouchControls.TouchInputAvailable)
            {
                if (game.ActiveVehicle != null && game.ActiveVehicle.IsRidingHorse)
                    DrawLabel("[W / S] horse walk    [A / D] steer    [HOLD SHIFT] gallop    [E] dismount", new Rect(356, 641, 570, 20), 13, Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
                else
                    DrawLabel("[WASD] move    [SHIFT] run    [SPACE] jump    [P] pray", new Rect(356, 641, 570, 20), 13, Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
                DrawLabel("[C] sit on a seat / fall if none    [V] stand    [B] climb", new Rect(356, 661, 570, 18), 12, Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
                DrawLabel("[E] interact    [R] bus (5 coins)    [K] horse cart    [LMB] strike    [I] pack    [M] map    [J] journal    [ESC] pause", new Rect(245, 683, 790, 19), 11, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
            }

            if (game.Save.questAccepted && !game.Save.questCompleted)
            {
                DrawRect(new Rect(20, 172, 310, 78), new Color(0.025f,0.045f,0.047f,0.78f));
                DrawLabel("A GIFT FOR WILLOWMERE", new Rect(38, 181, 272, 22), 13, Gold, FontStyle.Bold);
                DrawLabel("Gather moonleaf: " + Mathf.Min(game.Save.herbsCollected,3) + " / 3", new Rect(38, 207, 272, 28), 15, Ink);
            }
            DrawLabel("+", new Rect(624, 338, 32, 36), 18, new Color(1f,1f,1f,0.75f), FontStyle.Normal, TextAnchor.MiddleCenter);
            if (game.NoticeRemaining > 0f && !string.IsNullOrEmpty(game.Notice))
            {
                DrawRect(new Rect(345, 585, 590, 44), new Color(0.03f,0.06f,0.055f,0.91f));
                DrawLabel(game.Notice, new Rect(360, 589, 560, 34), 16, Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
            }
        }

        private void DrawMinimap(Rect rect)
        {
            DrawRect(rect, new Color(0.035f,0.08f,0.072f,0.9f));
            DrawCircle(new Vector2(rect.x + rect.width * 0.5f, rect.y + rect.height * 0.5f), 106f, new Color(0.21f,0.33f,0.23f,0.94f));
            Vector3 player = game.Player != null ? game.Player.transform.position : Vector3.zero;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                DrawCircle(new Vector2(rect.x + rect.width * 0.5f + Mathf.Sin(a) * 87f, rect.y + rect.height * 0.5f + Mathf.Cos(a) * 87f), 1.5f, new Color(0.53f,0.66f,0.50f,0.52f));
            }
            DrawMapDot(rect, new Vector2(2f, -2f), player, new Color(0.96f,0.77f,0.39f), 5f);
            DrawMapDot(rect, new Vector2(4f,-18f), player, new Color(0.30f,0.78f,0.88f), 3.5f);
            DrawMapDot(rect, new Vector2(56f,-190f), player, new Color(0.30f,0.78f,0.88f), 3.5f);
            DrawMapDot(rect, new Vector2(112f,-274f), player, new Color(0.30f,0.78f,0.88f), 3.5f);
            for (int i = 0; i < 9; i++)
            {
                float z = -75f + i * 19f;
                DrawMapDot(rect, new Vector2(GameWorldGenerator.Height(0,0) * 0f - 128f + Mathf.Sin(i * 0.29f) * 72f + Mathf.InverseLerp(285f,-300f,z) * 94f, z), player, new Color(0.25f,0.68f,0.78f), 2.1f);
            }
            DrawCircle(new Vector2(rect.x + rect.width * 0.5f, rect.y + rect.height * 0.5f), 4.6f, Gold);
            if (game.HasNavigationTarget) DrawMapDot(rect, new Vector2(game.NavigationTarget.x,game.NavigationTarget.z), player, new Color(1f,0.74f,0.25f), 5f);
            DrawLabel("N", new Rect(rect.x + rect.width * 0.5f - 12, rect.y + 7, 24, 20), 12, Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
            DrawLabel("M", new Rect(rect.x + 7, rect.y + rect.height - 26, 22, 18), 11, Muted, FontStyle.Bold);
        }

        private void DrawMapDot(Rect rect, Vector2 world, Vector3 player, Color color, float size)
        {
            Vector2 offset = new Vector2(world.x - player.x, world.y - player.z);
            if (offset.magnitude > 125f) return;
            Vector2 p = new Vector2(rect.x + rect.width * 0.5f + offset.x * 0.76f, rect.y + rect.height * 0.5f - offset.y * 0.76f);
            DrawCircle(p, size, color);
        }

        private void DrawPause()
        {
            DrawPanel(new Rect(425, 132, 430, 456));
            DrawLabel("PAUSED", new Rect(465, 164, 350, 56), 36, Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
            DrawLabel("Your journey is safely paused.", new Rect(465, 216, 350, 28), 15, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
            if (DrawButton("Resume", new Rect(500, 278, 280, 48))) SetPage(Page.World);
            if (DrawButton("Inventory", new Rect(500, 336, 280, 48))) SetPage(Page.Inventory);
            if (DrawButton("Settings", new Rect(500, 394, 280, 48))) SetPage(Page.Settings);
            if (DrawButton("Save & return to title", new Rect(500, 452, 280, 48))) game.ReturnToMenu();
            DrawLabel("Progress is saved automatically.", new Rect(465, 523, 350, 24), 13, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
        }

        private void DrawInventory()
        {
            DrawPanel(new Rect(285, 88, 710, 540));
            DrawLabel("TRAVEL PACK", new Rect(324, 116, 632, 40), 28, Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
            DrawLabel("A small collection gathered along the road.", new Rect(324, 155, 632, 27), 15, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
            GameSave save = game.Save;
            if (save.inventory == null || save.inventory.Count == 0)
                DrawLabel("Your pack is empty.", new Rect(370, 259, 540, 52), 19, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
            else
            {
                for (int i = 0; i < save.inventory.Count; i++)
                {
                    InventoryEntry item = save.inventory[i];
                    Rect row = new Rect(355, 205 + i * 54, 570, 45);
                    DrawRect(row, i == selectedInventory ? new Color(0.19f,0.25f,0.20f) : new Color(0.10f,0.15f,0.14f));
                    DrawLabel(item.displayName, new Rect(row.x + 17, row.y, 390, row.height), 16, Ink, FontStyle.Bold);
                    DrawLabel("× " + item.amount, new Rect(row.x + 442, row.y, 95, row.height), 16, Gold, FontStyle.Bold, TextAnchor.MiddleRight);
                    if (GUI.Button(row, GUIContent.none, GUIStyle.none)) selectedInventory = i;
                }
            }
            if (DrawButton("Use selected", new Rect(400, 497, 220, 46)))
            {
                if (save.inventory != null && selectedInventory >= 0 && selectedInventory < save.inventory.Count)
                {
                    string id = save.inventory[selectedInventory].itemId;
                    if (id == "potion") game.UseHealingTonic();
                    else if (id == "berry") game.UseBerries();
                    else game.ShowNotice("This item cannot be used right now.");
                    selectedInventory = 0;
                }
            }
            if (DrawButton("Close", new Rect(660, 497, 220, 46))) SetPage(Page.World);
            DrawLabel("Healing tonics restore 45 health. Wild berries restore health and stamina.", new Rect(345, 559, 590, 36), 13, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
        }

        private void DrawJournal()
        {
            DrawPanel(new Rect(308, 104, 664, 500));
            DrawLabel("JOURNAL", new Rect(347, 134, 586, 40), 29, Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
            DrawLabel("A GIFT FOR BAGAN", new Rect(363, 211, 554, 30), 19, Ink, FontStyle.Bold);
            string status = game.Save.questCompleted ? "COMPLETE" : game.Save.questAccepted ? "IN PROGRESS" : "AVAILABLE";
            DrawLabel(status, new Rect(363, 243, 554, 24), 13, Gold, FontStyle.Bold);
            DrawLabel("Mara asked you to gather three sprigs of moonleaf from the damp ground beside the Ayeyarwady, north of Nyaung U.", new Rect(363, 285, 554, 82), 16, Muted);
            int progress = Mathf.Min(game.Save.herbsCollected, 3);
            DrawLabel("Moonleaf gathered: " + progress + " / 3", new Rect(363, 385, 554, 32), 17, Ink, FontStyle.Bold);
            if (!game.Save.questAccepted && !game.Save.questCompleted)
                DrawLabel("Find Mara by the village well and press E to hear her request.", new Rect(363, 423, 554, 44), 14, Muted);
            else if (game.Save.questCompleted)
                DrawLabel("Mara rewarded you with a healing tonic and 40 coins.", new Rect(363, 423, 554, 44), 14, Muted);
            if (DrawButton("Close", new Rect(500, 518, 280, 48))) SetPage(Page.World);
        }

        private void DrawMap()
        {
            DrawRect(new Rect(0,0,1280,720), new Color(0.015f,0.03f,0.03f,0.96f));
            DrawLabel("WORLD MAP  •  BAGAN, MYANMAR", new Rect(0, 24, 1280, 44), 25, Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
            DrawLabel("Ayeyarwady River  /  Nyaung U  /  Bagan temple plain", new Rect(0, 67, 1280, 28), 15, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
            Rect map = new Rect(300, 117, 680, 510);
            DrawRect(map, new Color(0.39f,0.29f,0.18f,1f));
            DrawRect(new Rect(map.x + 2, map.y + 2, map.width - 4, map.height - 4), new Color(0.56f,0.42f,0.25f,1f));
            for (int ring = 0; ring < 8; ring++)
            {
                float rx = map.width * (0.08f + ring * 0.052f); float ry = map.height * (0.07f + ring * 0.052f);
                DrawEllipse(new Vector2(map.center.x, map.center.y), rx, ry, new Color(0.62f,0.71f,0.45f,0.12f));
            }
            for (int i = 0; i < 80; i++)
            {
                float x = Mathf.Repeat(i * 127.13f, map.width - 12f) + map.x + 6f;
                float y = Mathf.Repeat(i * 71.39f, map.height - 12f) + map.y + 6f;
                DrawCircle(new Vector2(x,y), i % 6 == 0 ? 2.5f : 1.3f, new Color(0.79f,0.78f,0.54f,0.28f));
            }
            Vector2[] river = new Vector2[45];
            Vector2[] road = new Vector2[GameWorldGenerator.MainRoadPointCount];
            for (int i = 0; i < river.Length; i++)
            {
                float t = (float)i / (river.Length - 1); float z = Mathf.Lerp(285f,-300f,t);
                float x = -178f + Mathf.Sin(t * Mathf.PI * 2.25f) * 72f + t * 94f;
                river[i] = MapPoint(map, x, z);
            }
            for (int i = 0; i < road.Length; i++)
            {
                Vector3 roadPoint = GameWorldGenerator.MainRoadPoint(i);
                road[i] = MapPoint(map, roadPoint.x, roadPoint.z);
            }
            DrawPolyline(river, 8f, new Color(0.30f,0.47f,0.43f));
            DrawPolyline(river, 2f, new Color(0.63f,0.70f,0.56f,0.75f));
            DrawPolyline(road, 7f, new Color(0.75f,0.49f,0.26f));
            DrawPolyline(road, game.HasActiveBusJourney ? 6f : 3f, new Color(0.25f,0.76f,0.86f,0.86f));
            for (int stop = 0; stop < WorldLocationCatalog.StopCount; stop++)
            {
                Vector3 stopPos = WorldLocationCatalog.BusStop(stop);
                DrawMapMarker(map, new Vector2(stopPos.x,stopPos.z), WorldLocationCatalog.StopName(stop).ToUpperInvariant(), new Color(0.36f,0.84f,0.89f), game.HasActiveBusJourney ? 7f : 5f);
            }
            DrawMapMarker(map, new Vector2(2f,-2f), "NYAUNG U", new Color(0.98f,0.77f,0.37f), 8f);
            DrawMapMarker(map, new Vector2(28f,-42f), "TEMPLE PLAIN", new Color(0.84f,0.77f,0.56f), 5f);
            DrawMapMarker(map, new Vector2(110f,-220f), "NEW BAGAN", new Color(0.90f,0.43f,0.34f), 6f);
            WorldMapLocation[] locations=WorldLocationCatalog.All();
            DrawLabel("DESTINATIONS",new Rect(54,110,224,24),12,Gold,FontStyle.Bold,TextAnchor.MiddleCenter);
            for(int i=0;i<locations.Length;i++)
            {
                Rect buttonRect=new Rect(50,137+i*52,232,42);
                if(GUI.Button(buttonRect,locations[i].category+"  •  "+locations[i].label,buttonStyle)) game.SetNavigationTarget(locations[i].position,locations[i].label);
            }
            Vector3 player = game.Player != null ? game.Player.transform.position : Vector3.zero;
            DrawMapMarker(map, new Vector2(player.x,player.z), "YOU", new Color(0.96f,0.95f,0.71f), 7f);
            for(int i=0;i<locations.Length;i++)
            {
                Color markerColor=locations[i].category=="Bus"?new Color(0.32f,0.76f,0.88f):locations[i].category=="Shop"||locations[i].category=="Café"?new Color(0.90f,0.67f,0.32f):new Color(0.78f,0.80f,0.67f);
                Vector2 p=MapPoint(map,locations[i].position.x,locations[i].position.z);
                DrawCircle(p,locations[i].category=="Bus"?4f:3f,markerColor);
            }
            if(game.HasNavigationTarget)
            {
                Vector2 here=MapPoint(map,player.x,player.z); Vector2 destination=MapPoint(map,game.NavigationTarget.x,game.NavigationTarget.z);
                DrawLine(here,destination,3f,new Color(1f,0.78f,0.27f,0.9f));
                DrawMapMarker(map,new Vector2(game.NavigationTarget.x,game.NavigationTarget.z),"DESTINATION",Gold,7f);
            }
            if (game.HasActiveBusJourney && game.BusDestinationStop >= 0)
            {
                Vector3 destinationPos = WorldLocationCatalog.BusStop(game.BusDestinationStop);
                Vector2 busHere = game.ActiveBus != null ? MapPoint(map, game.ActiveBus.transform.position.x, game.ActiveBus.transform.position.z) : MapPoint(map,player.x,player.z);
                Vector2 busDestination = MapPoint(map,destinationPos.x,destinationPos.z);
                DrawLine(busHere,busDestination,5f,new Color(1f,0.73f,0.25f,0.95f));
                DrawMapMarker(map,new Vector2(destinationPos.x,destinationPos.z),"YOUR STOP",new Color(1f,0.73f,0.25f),9f);
            }
            if(Event.current.type==EventType.MouseDown&&Event.current.button==0&&map.Contains(Event.current.mousePosition))
            {
                Vector2 pointer=Event.current.mousePosition;
                float x=Mathf.Lerp(-GameWorldGenerator.WorldEdge,GameWorldGenerator.WorldEdge,(pointer.x-map.x)/map.width);
                float z=Mathf.Lerp(GameWorldGenerator.WorldEdge,-GameWorldGenerator.WorldEdge,(pointer.y-map.y)/map.height);
                x=Mathf.Clamp(x,-GameWorldGenerator.WorldEdge+8f,GameWorldGenerator.WorldEdge-8f);
                z=Mathf.Clamp(z,-GameWorldGenerator.WorldEdge+8f,GameWorldGenerator.WorldEdge-8f);
                game.SetNavigationTarget(new Vector3(x,GameWorldGenerator.Height(x,z),z),"Waypoint");
                Event.current.Use();
            }
            DrawLabel("N", new Rect(map.x + map.width/2 - 12, map.y - 24, 24, 20), 15, Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
            if (game.HasNavigationTarget && DrawButton("Cancel route",new Rect(1010,603,190,40))) game.SetNavigationTarget(null,null);
            if (DrawButton("Close map", new Rect(500, 653, 280, 46))) SetPage(Page.World);
            DrawLabel("[M] Close", new Rect(1010, 659, 200, 26), 13, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
        }

        private void DrawShop()
        {
            DrawPanel(new Rect(330,82,620,556));
            bool cafe = game.CurrentShopId == "cafe";
            DrawLabel(cafe ? "RIVERSTONE CAFÉ" : "WILLOWMERE MARKET", new Rect(370,110,540,42),27,Gold,FontStyle.Bold,TextAnchor.MiddleCenter);
            DrawLabel("Available balance: $" + game.Save.money, new Rect(390,157,500,28),16,Ink,FontStyle.Bold,TextAnchor.MiddleCenter);
            if (cafe)
            {
                DrawLabel("Fresh from the river road", new Rect(390,198,500,24),14,Muted,FontStyle.Normal,TextAnchor.MiddleCenter);
                if (DrawButton("Buy Riverstone coffee  •  $22", new Rect(410,244,460,48))) game.PurchaseShopItem("coffee");
                if (DrawButton("Buy wild berries  •  $15", new Rect(410,304,460,48))) game.PurchaseShopItem("berry");
                if(game.Save.deliveryJobAccepted&&!game.Save.deliveryJobCompleted&&DrawButton("Deliver Nyaung U parcel  •  collect $160 + 35 XP",new Rect(410,372,460,46))) game.CompleteDeliveryJob();
                if(game.Save.deliveryJobAccepted&&!game.Save.deliveryJobCompleted) DrawLabel("Delivery parcel in your inventory",new Rect(410,423,460,22),12,Gold,FontStyle.Normal,TextAnchor.MiddleCenter);
            }
            else
            {
                DrawLabel("Supplies and local work", new Rect(390,198,500,24),14,Muted,FontStyle.Normal,TextAnchor.MiddleCenter);
                if (DrawButton("Buy healing tonic  •  $55", new Rect(410,244,460,48))) game.PurchaseShopItem("potion");
                if (DrawButton("Buy wild berries  •  $15", new Rect(410,304,460,48))) game.PurchaseShopItem("berry");
                bool delivered = game.Save.completedMissions != null && game.Save.completedMissions.Contains("Market delivery");
                DrawLabel(delivered ? "Market delivery • complete" : game.Save.deliveryJobAccepted?"Market delivery • take the parcel to Riverstone Café":"One-time parcel delivery • reward $160 + 35 XP", new Rect(410,372,460,30),14,delivered?Muted:Ink,FontStyle.Bold,TextAnchor.MiddleCenter);
                if (!delivered && !game.Save.deliveryJobAccepted && DrawButton("Take delivery job", new Rect(410,410,460,46))) game.StartDeliveryJob();
            }
            DrawLabel("RECENT TRANSACTIONS", new Rect(410,474,460,24),13,Gold,FontStyle.Bold,TextAnchor.MiddleCenter);
            int count = game.Save.transactions == null ? 0 : Mathf.Min(3,game.Save.transactions.Count);
            for (int i=0;i<count;i++)
            {
                MoneyTransaction tx=game.Save.transactions[i];
                string change=(tx.amount<0?"−$":"+$")+Mathf.Abs(tx.amount);
                DrawLabel(tx.description+"  •  "+change+"  •  balance $"+tx.balanceAfter,new Rect(410,502+i*25,460,24),12,Muted,FontStyle.Normal,TextAnchor.MiddleCenter);
            }
            if (DrawButton("Close",new Rect(500,590,280,42))) SetPage(Page.World);
        }

        private void DrawGarage()
        {
            DrawPanel(new Rect(285,74,710,574));
            DrawLabel("BAGAN CARRIAGE YARD",new Rect(330,102,620,42),28,Gold,FontStyle.Bold,TextAnchor.MiddleCenter);
            DrawLabel("Balance  $"+game.Save.money+"     Rentals last 30 real-time minutes",new Rect(350,146,580,28),14,Muted,FontStyle.Normal,TextAnchor.MiddleCenter);
            DrawLabel("BICYCLES  •  $350 BUY  /  $35 RENT",new Rect(370,202,540,27),15,Ink,FontStyle.Bold);
            if(DrawButton("Buy",new Rect(380,236,210,44))) game.BuyVehicle("bicycle");
            if(DrawButton("Rent",new Rect(610,236,210,44))) game.RentVehicleType("bicycle");
            DrawLabel("MOTORCYCLES  •  $1,250 BUY  /  $120 RENT",new Rect(370,298,540,27),15,Ink,FontStyle.Bold);
            if(DrawButton("Buy",new Rect(380,332,210,44))) game.BuyVehicle("motorcycle");
            if(DrawButton("Rent",new Rect(610,332,210,44))) game.RentVehicleType("motorcycle");
            DrawLabel("BURMESE HORSE CART  •  $3,600 BUY  /  $240 RENT",new Rect(370,394,540,27),15,Ink,FontStyle.Bold);
            if(DrawButton("Buy cart",new Rect(380,428,210,44))) game.BuyVehicle("horse_cart");
            if(DrawButton("Rent cart",new Rect(610,428,210,44))) game.RentVehicleType("horse_cart");
            DrawLabel("YOUR VEHICLES",new Rect(370,486,540,22),13,Gold,FontStyle.Bold);
            int count=game.Save.vehicles==null?0:Mathf.Min(3,game.Save.vehicles.Count);
            for(int i=0;i<count;i++)
            {
                VehicleRecord vehicle=game.Save.vehicles[i];
                string state=vehicle.rented?"rental • expires "+new System.DateTime(vehicle.rentalExpiryUtcTicks).ToLocalTime().ToString("t"):"owned";
                DrawLabel(vehicle.displayName+"  —  "+state,new Rect(370,510+i*23,540,22),12,Muted);
            }
            if(DrawButton("Close",new Rect(500,596,280,42))) SetPage(Page.World);
        }

        private void DrawHorseRental()
        {
            DrawPanel(new Rect(245,72,790,576));
            DrawLabel("NYAUNG U HORSE STABLE",new Rect(285,96,710,40),27,Gold,FontStyle.Bold,TextAnchor.MiddleCenter);
            DrawLabel("Choose a horse to rent for 30 minutes. Payment uses coins.",new Rect(300,139,680,26),15,Muted,FontStyle.Normal,TextAnchor.MiddleCenter);
            DrawLabel("COIN BALANCE  " + game.Save.coins,new Rect(335,174,610,25),14,Gold,FontStyle.Bold,TextAnchor.MiddleCenter);
            string[] names = { "Chestnut trail horse", "Dark bay riding horse", "Pinto riding horse" };
            string[] notes = { "Calm pace • warm chestnut coat", "Steady pace • dark bay coat", "Quick pace • white and dark coat" };
            Color[] coats = { new Color(0.57f,0.25f,0.11f), new Color(0.16f,0.105f,0.075f), new Color(0.78f,0.73f,0.61f) };
            for (int i = 0; i < 3; i++)
            {
                int price = i + 1;
                Rect row = new Rect(315,211 + i * 102,650,86);
                DrawRect(row,new Color(0.10f,0.16f,0.15f,0.96f));
                DrawRect(new Rect(row.x + 12,row.y + 12,62,62),coats[i]);
                DrawLabel((i + 1).ToString("00"),new Rect(row.x + 13,row.y + 18,60,48),21,Ink,FontStyle.Bold,TextAnchor.MiddleCenter);
                DrawLabel(names[i],new Rect(row.x + 90,row.y + 9,300,31),17,Ink,FontStyle.Bold);
                DrawLabel(notes[i],new Rect(row.x + 90,row.y + 42,330,29),13,Muted);
                if (DrawButton("Rent  •  " + price + (price == 1 ? " coin" : " coins"),new Rect(row.x + 444,row.y + 20,190,46)))
                {
                    horseRentalError = string.Empty;
                    if (!game.RentHorse(i) && game.Save.coins < price) horseRentalError = "Not enough coins.";
                }
            }
            if (!string.IsNullOrEmpty(horseRentalError))
                DrawLabel(horseRentalError,new Rect(350,522,580,28),15,new Color(1f,0.43f,0.35f),FontStyle.Bold,TextAnchor.MiddleCenter);
            DrawLabel("Your rental is charged once and saved with your coin balance.",new Rect(330,554,620,26),12,Muted,FontStyle.Normal,TextAnchor.MiddleCenter);
            if (DrawButton("Back to world",new Rect(500,592,280,42))) { horseRentalError = string.Empty; SetPage(Page.World); }
        }

        private void DrawTransit()
        {
            int stop = Mathf.Clamp(game.SelectedTransitStop, 0, WorldLocationCatalog.StopCount - 1);
            DrawPanel(new Rect(300,90,680,540));
            DrawLabel("ROUTE A  •  PUBLIC SHUTTLE",new Rect(340,116,600,40),27,Gold,FontStyle.Bold,TextAnchor.MiddleCenter);
            DrawLabel("Circular service: Nyaung U  →  Old Bagan  →  New Bagan  →  Nyaung U",new Rect(340,157,600,28),14,Muted,FontStyle.Normal,TextAnchor.MiddleCenter);
            DrawLabel("Boarding at: "+WorldLocationCatalog.StopName(stop)+"     •     "+game.GetBusArrivalText(stop),new Rect(340,193,600,30),16,Ink,FontStyle.Bold,TextAnchor.MiddleCenter);
            DrawLabel("Available stops and destinations",new Rect(360,237,560,26),15,Gold,FontStyle.Bold);
            for (int i=0;i<WorldLocationCatalog.StopCount;i++)
            {
                Rect row = new Rect(365,268+i*54,550,46);
                DrawRect(row,new Color(0.10f,0.16f,0.15f,0.96f));
                DrawLabel(WorldLocationCatalog.StopName(i),new Rect(row.x+15,row.y+2,210,42),16,Ink,FontStyle.Bold);
                string route = i==stop ? "Board here" : "Route A • stop "+(i+1);
                DrawLabel(route,new Rect(row.x+230,row.y+2,150,42),13,Muted);
                DrawLabel(game.GetBusArrivalText(i),new Rect(row.x+380,row.y+2,155,42),12,i==stop?Gold:Muted,FontStyle.Normal,TextAnchor.MiddleRight);
            }
            DrawLabel("Ticket: exactly 5 coins per ride  •  Balance: "+game.Save.coins+" coins",new Rect(365,440,550,27),16,Gold,FontStyle.Bold,TextAnchor.MiddleCenter);
            DrawLabel("Changing or cancelling a destination during this ride is free.",new Rect(365,468,550,24),13,Muted,FontStyle.Normal,TextAnchor.MiddleCenter);
            bool canBoard = game.CanBoardBusAtSelectedStop();
            if (canBoard)
            {
                if(DrawButton("Board shuttle  •  5 coins",new Rect(420,512,440,48))) { fareError=string.Empty; game.RequestBusFareConfirmation(); }
            }
            else DrawLabel("Wait here. Press R when the doors open to pay 5 coins and board.",new Rect(390,514,500,44),15,Muted,FontStyle.Bold,TextAnchor.MiddleCenter);
            if(DrawButton("Close",new Rect(500,574,280,40))) SetPage(Page.World);
        }

        private void DrawBusFare()
        {
            DrawPanel(new Rect(390,188,500,350));
            DrawLabel("CONFIRM SHUTTLE TICKET",new Rect(425,216,430,42),26,Gold,FontStyle.Bold,TextAnchor.MiddleCenter);
            DrawLabel("Route A  •  "+WorldLocationCatalog.StopName(game.BusCurrentStop),new Rect(425,266,430,28),16,Ink,FontStyle.Bold,TextAnchor.MiddleCenter);
            DrawLabel("Ticket price",new Rect(455,318,180,32),16,Muted);
            DrawLabel("5 coins",new Rect(645,312,185,42),24,Gold,FontStyle.Bold,TextAnchor.MiddleRight);
            DrawLabel("Your balance: "+game.Save.coins+" coins",new Rect(455,360,375,27),15,Ink,FontStyle.Normal,TextAnchor.MiddleCenter);
            if (game.Save.coins < 5 || !string.IsNullOrEmpty(fareError))
                DrawLabel("Not enough coins.",new Rect(455,390,375,27),15,new Color(1f,0.43f,0.35f),FontStyle.Bold,TextAnchor.MiddleCenter);
            if(DrawButton("Confirm and board",new Rect(430,435,200,48)))
            {
                bool boarded = game.ConfirmBusBoarding();
                if (!boarded && game.Save.coins < 5) fareError="Not enough coins.";
            }
            if(DrawButton("Back",new Rect(650,435,200,48))) SetPage(Page.Transit);
        }

        private void DrawBusDestination()
        {
            DrawPanel(new Rect(330,96,620,528));
            DrawLabel("CHOOSE YOUR DESTINATION",new Rect(370,118,540,42),27,Gold,FontStyle.Bold,TextAnchor.MiddleCenter);
            DrawLabel("↑ / ↓ choose a stop • Enter confirms • Your 5 coin ticket is already paid.",new Rect(370,164,540,28),14,Muted,FontStyle.Normal,TextAnchor.MiddleCenter);
            int[] reachable=game.GetReachableBusStops();
            for(int i=0;i<reachable.Length;i++)
            {
                int destination=reachable[i];
                float distance=game.ActiveBus!=null?game.ActiveBus.GetDistanceToStop(destination):0f;
                float eta=game.ActiveBus!=null?game.ActiveBus.GetEtaSeconds(destination):0f;
                Rect row=new Rect(390,220+i*92,500,76);
                DrawRect(row,pendingBusDestinationStop==destination?new Color(0.19f,0.27f,0.18f,0.98f):new Color(0.10f,0.16f,0.15f,0.96f));
                DrawLabel(WorldLocationCatalog.StopName(destination),new Rect(row.x+18,row.y+7,250,30),19,Ink,FontStyle.Bold);
                DrawLabel("Distance "+distance.ToString("0")+" m  •  ETA "+FormatEta(eta),new Rect(row.x+18,row.y+40,300,24),13,Muted);
                if(DrawButton(pendingBusDestinationStop==destination?"Selected":"Choose",new Rect(row.x+350,row.y+15,130,46))) StageBusDestination(destination);
            }
            string selectedName=pendingBusDestinationStop>=0?WorldLocationCatalog.StopName(pendingBusDestinationStop):"Choose a stop above";
            DrawLabel("Selected destination: "+selectedName,new Rect(380,408,520,28),16,Gold,FontStyle.Bold,TextAnchor.MiddleCenter);
            if(pendingBusDestinationStop>=0 && DrawButton("Confirm ride to "+selectedName,new Rect(390,448,500,48)))
                ConfirmPendingBusDestination();
            if(DrawButton("Back to ride",new Rect(390,510,235,44))) SetPage(game.BusDecisionPending?Page.BusRide:Page.World);
            if(game.BusDestinationStop>=0 && DrawButton("Cancel current destination",new Rect(645,510,245,44))) game.CancelBusDestination();
            else DrawLabel("Changing destinations is free.",new Rect(645,510,245,44),13,Muted,FontStyle.Normal,TextAnchor.MiddleCenter);
        }

        private void DrawBusRide()
        {
            DrawPanel(new Rect(360,160,560,400));
            int stop=game.BusCurrentStop;
            DrawLabel("SHUTTLE STOP",new Rect(400,190,480,40),26,Gold,FontStyle.Bold,TextAnchor.MiddleCenter);
            DrawLabel(WorldLocationCatalog.StopName(stop)+" • doors open",new Rect(400,238,480,34),19,Ink,FontStyle.Bold,TextAnchor.MiddleCenter);
            DrawLabel("The bus is safely stopped. Choose where to ride next or exit here.",new Rect(415,284,450,48),15,Muted,FontStyle.Normal,TextAnchor.MiddleCenter);
            if(DrawButton("Choose / change destination",new Rect(430,356,420,48))) game.OpenBusDestinationSelection();
            if(DrawButton("Exit bus here",new Rect(430,416,420,48))) game.ExitBusAtStop();
            DrawLabel("A fare is charged once per boarding. No charge for changing stops.",new Rect(410,484,460,36),13,Gold,FontStyle.Normal,TextAnchor.MiddleCenter);
        }

        private void DrawBusRideHud()
        {
            Rect panel=new Rect(986,326,267,238);
            DrawRect(panel,new Color(0.025f,0.045f,0.047f,0.88f));
            DrawLabel("ROUTE A  •  ON BOARD",new Rect(998,334,243,24),13,Gold,FontStyle.Bold,TextAnchor.MiddleCenter);
            string destination=game.BusDestinationStop>=0?WorldLocationCatalog.StopName(game.BusDestinationStop):"Choose a stop";
            DrawLabel("Destination: "+destination,new Rect(1000,360,239,24),13,Ink,FontStyle.Bold);
            if(game.BusDestinationStop>=0)
                DrawLabel(game.GetBusDistanceToDestination().ToString("0")+" m  •  "+FormatEta(game.GetBusEtaToDestination()),new Rect(1000,384,239,22),12,Muted);
            else DrawLabel("Next stop: "+WorldLocationCatalog.StopName(game.BusNextStop),new Rect(1000,384,239,22),12,Muted);
            if(DrawButton("Change Destination",new Rect(1001,414,237,38))) game.OpenBusDestinationSelection();
            if(game.BusDestinationStop>=0 && DrawButton("Cancel Destination",new Rect(1001,459,237,38))) game.CancelBusDestination();
            if(game.ActiveBus!=null && game.ActiveBus.IsAtStop && game.ActiveBus.DoorsOpen)
            {
                if(DrawButton("Exit at this stop",new Rect(1001,504,237,38))) game.TryExitBusAtStop();
            }
            else DrawLabel("Exit is available at stops",new Rect(1001,505,237,32),11,Muted,FontStyle.Normal,TextAnchor.MiddleCenter);
            DrawLabel("[E] exit when doors are open",new Rect(1001,540,237,20),10,Muted,FontStyle.Normal,TextAnchor.MiddleCenter);
        }

        private static string FormatEta(float seconds)
        {
            if(seconds<60f) return Mathf.CeilToInt(Mathf.Max(0f,seconds))+" sec";
            return Mathf.CeilToInt(seconds/60f)+" min";
        }

        private void DrawSettings()
        {
            DrawPanel(new Rect(360, 104, 560, 516));
            DrawLabel("SETTINGS", new Rect(405, 126, 470, 42), 29, Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
            DrawLabel("Mouse sensitivity", new Rect(423, 184, 230, 28), 16, Ink);
            GameSettings.Sensitivity = GUI.HorizontalSlider(new Rect(656, 192, 220, 20), GameSettings.Sensitivity, 0.5f, 6f);
            DrawLabel(GameSettings.Sensitivity.ToString("0.0"), new Rect(875, 182, 40, 28), 15, Gold, FontStyle.Bold, TextAnchor.MiddleRight);
            DrawLabel("Master volume", new Rect(423, 236, 230, 28), 16, Ink);
            GameSettings.Volume = GUI.HorizontalSlider(new Rect(656, 244, 220, 20), GameSettings.Volume, 0f, 1f);
            DrawLabel(Mathf.RoundToInt(GameSettings.Volume * 100f) + "%", new Rect(875, 234, 40, 28), 15, Gold, FontStyle.Bold, TextAnchor.MiddleRight);
            DrawLabel("Graphics quality", new Rect(423, 286, 230, 28), 16, Ink);
            if (DrawButton(GameSettings.HighQuality ? "High" : "Low", new Rect(694, 278, 170, 40))) GameSettings.HighQuality = !GameSettings.HighQuality;
            DrawLabel("Time of day", new Rect(423, 333, 170, 28), 16, Ink);
            GameSettings.LightingMode mode = GameSettings.TimeOfDay;
            Rect dayButton = new Rect(423, 360, 190, 78);
            Rect nightButton = new Rect(627, 360, 190, 78);
            bool daySelected = mode == GameSettings.LightingMode.Day;
            bool nightSelected = mode == GameSettings.LightingMode.Night;
            if (DrawButton(string.Empty, dayButton)) game.SetTimeOfDay(GameSettings.LightingMode.Day);
            if (DrawButton(string.Empty, nightButton)) game.SetTimeOfDay(GameSettings.LightingMode.Night);
            DrawLightingChoice(dayButton, dayIcon, "DAY", daySelected);
            DrawLightingChoice(nightButton, nightIcon, "NIGHT", nightSelected);

            string cycleLabel = mode == GameSettings.LightingMode.Cycle ? "✓ Cycle" : "Cycle";
            string sunsetLabel = mode == GameSettings.LightingMode.Sunset ? "✓ Sunset" : "Sunset";
            if (DrawButton(cycleLabel, new Rect(461, 448, 150, 36))) game.SetTimeOfDay(GameSettings.LightingMode.Cycle);
            if (DrawButton(sunsetLabel, new Rect(627, 448, 150, 36))) game.SetTimeOfDay(GameSettings.LightingMode.Sunset);
            if (DrawButton(Screen.fullScreen ? "Windowed mode" : "Fullscreen", new Rect(423, 493, 394, 38))) Screen.fullScreen = !Screen.fullScreen;
            DrawLabel("Your lighting choice is saved on this device.", new Rect(413, 532, 454, 24), 13, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
            if (DrawButton(game.IsInWorld ? "Back" : "Return to title", new Rect(500, 565, 280, 42)))
            {
                GameSettings.Save();
                if (game.IsInWorld) SetPage(Page.Pause); else SetPage(Page.Home);
            }
        }

        private void DrawLightingChoice(Rect rect, Texture2D icon, string label, bool selected)
        {
            if (selected)
            {
                Color outline = new Color(0.98f, 0.76f, 0.39f, 0.95f);
                DrawRect(new Rect(rect.x, rect.y, rect.width, 2f), outline);
                DrawRect(new Rect(rect.x, rect.yMax - 2f, rect.width, 2f), outline);
                DrawRect(new Rect(rect.x, rect.y, 2f, rect.height), outline);
                DrawRect(new Rect(rect.xMax - 2f, rect.y, 2f, rect.height), outline);
            }
            if (icon != null)
            {
                Color previous = GUI.color;
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(rect.x + 9f, rect.y + 9f, 60f, 60f), icon, ScaleMode.ScaleToFit, true);
                GUI.color = previous;
            }
            DrawLabel(label, new Rect(rect.x + 76f, rect.y + 13f, rect.width - 83f, 27f), 16,
                selected ? Gold : Ink, FontStyle.Bold);
            DrawLabel(selected ? "Selected" : "Choose", new Rect(rect.x + 76f, rect.y + 39f, rect.width - 83f, 22f), 12,
                selected ? Gold : Muted, FontStyle.Normal);
        }

        private void DrawDialog()
        {
            DrawPanel(new Rect(340, 205, 600, 320));
            DrawLabel(game.DialogTitle, new Rect(382, 234, 516, 42), 23, Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
            DrawLabel(game.DialogBody, new Rect(398, 290, 484, 108), 17, Ink, FontStyle.Normal, TextAnchor.MiddleCenter);
            if (game.DialogHasQuestAction)
            {
                if (DrawButton("Accept quest", new Rect(405, 427, 220, 48))) game.AcceptGuideQuest();
                if (DrawButton("Maybe later", new Rect(655, 427, 220, 48))) SetPage(Page.World);
            }
            else if (DrawButton("Continue", new Rect(500, 438, 280, 48))) SetPage(Page.World);
            DrawLabel("Press E near a person or item to interact.", new Rect(382, 487, 516, 22), 12, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
        }

        private void DrawButtonLabel(string text, Rect rect, int size = 15, Color? color = null)
        {
            DrawLabel(text, rect, size, color ?? Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        private bool DrawButton(string text, Rect rect)
        {
            return GUI.Button(rect, text, buttonStyle);
        }

        private void DrawPanel(Rect rect)
        {
            DrawRect(new Rect(rect.x - 1, rect.y + 4, rect.width + 2, rect.height), new Color(0.015f,0.025f,0.023f,0.72f));
            DrawRect(rect, Panel);
            DrawRect(new Rect(rect.x, rect.y, rect.width, 2f), new Color(Gold.r,Gold.g,Gold.b,0.8f));
        }

        private void DrawLabel(string text, Rect rect, int size, Color color, FontStyle weight = FontStyle.Normal, TextAnchor align = TextAnchor.MiddleLeft)
        {
            GUI.Label(rect, text, LabelStyle(size, color, weight, align));
        }

        private void DrawBar(Rect rect, float value, Color color)
        {
            DrawRect(rect, new Color(0.01f,0.02f,0.02f,0.95f));
            DrawRect(new Rect(rect.x + 1, rect.y + 1, (rect.width - 2f) * Mathf.Clamp01(value), rect.height - 2f), color);
        }

        private void DrawRect(Rect rect, Color color)
        {
            Color previous = GUI.color; GUI.color = color; GUI.DrawTexture(rect, whiteTexture); GUI.color = previous;
        }

        private void DrawCircle(Vector2 center, float radius, Color color)
        {
            DrawEllipseFill(center, radius, radius, color);
        }

        private void DrawEllipseFill(Vector2 center, float radiusX, float radiusY, Color color)
        {
            if (circleTexture == null) circleTexture = CreateCircleTexture();
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(center.x - radiusX, center.y - radiusY, radiusX * 2f, radiusY * 2f), circleTexture);
            GUI.color = previous;
        }

        private static Texture2D CreateCircleTexture()
        {
            const int size = 64;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "Eldoria UI circle";
            texture.hideFlags = HideFlags.HideAndDontSave;
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - size * 0.5f) / (size * 0.5f);
                float dy = (y + 0.5f - size * 0.5f) / (size * 0.5f);
                float alpha = Mathf.Clamp01((1f - Mathf.Sqrt(dx * dx + dy * dy)) * 18f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void DrawEllipse(Vector2 center, float width, float height, Color color)
        {
            Color previous = GUI.color; GUI.color = color;
            for (int i = 0; i < 48; i++)
            {
                float a0 = i * Mathf.PI * 2f / 48f; float a1 = (i + 1) * Mathf.PI * 2f / 48f;
                DrawLine(new Vector2(center.x + Mathf.Cos(a0)*width, center.y + Mathf.Sin(a0)*height), new Vector2(center.x + Mathf.Cos(a1)*width, center.y + Mathf.Sin(a1)*height), 1.2f, color);
            }
            GUI.color = previous;
        }

        private void DrawPolyline(Vector2[] points, float thickness, Color color)
        {
            for (int i = 0; i < points.Length - 1; i++) DrawLine(points[i], points[i + 1], thickness, color);
        }

        private void DrawLine(Vector2 a, Vector2 b, float thickness, Color color)
        {
            Vector2 delta = b - a;
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            Color previous = GUI.color; GUI.color = color;
            Matrix4x4 matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, a);
            GUI.DrawTexture(new Rect(a.x, a.y - thickness * 0.5f, delta.magnitude, thickness), whiteTexture);
            GUI.matrix = matrix; GUI.color = previous;
        }

        private void DrawPolygon(Vector2[] points, Color color)
        {
            float minY = 0f, maxY = 720f;
            for (float y = minY; y <= maxY; y += 2f)
            {
                List<float> intersections = new List<float>();
                for (int i = 0; i < points.Length; i++)
                {
                    Vector2 a = points[i]; Vector2 b = points[(i + 1) % points.Length];
                    if ((a.y <= y && b.y > y) || (b.y <= y && a.y > y))
                        intersections.Add(a.x + (y - a.y) * (b.x - a.x) / (b.y - a.y));
                }
                intersections.Sort();
                for (int i = 0; i + 1 < intersections.Count; i += 2)
                    DrawRect(new Rect(intersections[i], y, intersections[i + 1] - intersections[i], 2f), color);
            }
        }

        private Vector2 MapPoint(Rect map, float x, float z)
        {
            return new Vector2(map.x + (x + GameWorldGenerator.WorldEdge) / (GameWorldGenerator.WorldEdge * 2f) * map.width,
                map.y + (GameWorldGenerator.WorldEdge - z) / (GameWorldGenerator.WorldEdge * 2f) * map.height);
        }

        private void DrawMapMarker(Rect map, Vector2 world, string text, Color color, float size)
        {
            Vector2 p = MapPoint(map, world.x, world.y);
            DrawCircle(p, size, color);
            DrawLabel(text, new Rect(p.x + 9, p.y - 11, 120, 22), 11, color, FontStyle.Bold);
        }
    }
}
