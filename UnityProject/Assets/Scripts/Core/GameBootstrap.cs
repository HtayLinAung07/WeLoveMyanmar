using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Eldoria
{
    public sealed class GameBootstrap : MonoBehaviour
    {
        public AccountRecord CurrentAccount { get; private set; }
        public GameSave Save { get; private set; }
        public PlayerController Player { get; private set; }
        public GameUI UI { get; private set; }
        public MobileTouchControls TouchControls { get; private set; }
        public bool IsInWorld { get; private set; }
        public bool CanControl { get { return IsInWorld && UI != null && UI.CurrentPage == GameUI.Page.World; } }
        public string Notice { get; private set; }
        public float NoticeRemaining { get; private set; }
        public string DialogTitle { get; private set; }
        public string DialogBody { get; private set; }
        public bool DialogHasQuestAction { get; private set; }
        public string CurrentShopId { get; private set; }
        public int CurrentBusStop { get; private set; }
        public int SelectedTransitStop { get; private set; }
        public bool HasNavigationTarget { get; private set; }
        public Vector3 NavigationTarget { get; private set; }
        public string NavigationLabel { get; private set; }
        public RideableVehicle ActiveVehicle { get; private set; }
        public BusRouteVehicle ActiveBus { get; private set; }
        public bool HasActiveBusJourney { get { return ActiveBus != null && Save != null && Save.busRideActive && Save.busFarePaid; } }
        public int BusDestinationStop { get { return Save != null ? Save.busDestinationStop : -1; } }
        public bool BusDecisionPending { get { return Save != null && Save.busDecisionPending; } }
        public int BusCurrentStop { get { return ActiveBus != null ? ActiveBus.CurrentStop : CurrentBusStop; } }
        public int BusNextStop { get { return ActiveBus != null ? ActiveBus.NextStop : WorldLocationCatalog.NextStop(CurrentBusStop); } }

        private GameObject worldRoot;
        private BusRouteVehicle routeBus;
        private PlayerInputProxy playerProxy;
        private FirebaseAuthService firebaseAuth;
        private readonly Dictionary<string, RideableVehicle> spawnedVehicles = new Dictionary<string, RideableVehicle>();
        private LineRenderer navigationLine;
        private Transform navigationMarker;
        private float autosaveTimer;
        private float transportSaveTimer;

        private void Awake()
        {
            if (MobileTouchControls.TouchInputAvailable) Input.simulateMouseWithTouches = true;
            GameSettings.Apply();
            Save = new GameSave(); Save.EnsureDefaults();
            UI = GetComponent<GameUI>();
            if (UI == null) UI = gameObject.AddComponent<GameUI>();
            UI.Initialize(this);
            TouchControls = GetComponent<MobileTouchControls>();
            if (TouchControls == null) TouchControls = gameObject.AddComponent<MobileTouchControls>();
            TouchControls.Initialize(this);
            firebaseAuth = GetComponent<FirebaseAuthService>();
            if (firebaseAuth == null) firebaseAuth = gameObject.AddComponent<FirebaseAuthService>();
            UI.SetPage(GameUI.Page.Home);
        }

        private void Update()
        {
            if (NoticeRemaining > 0f)
            {
                NoticeRemaining -= Time.unscaledDeltaTime;
                if (NoticeRemaining <= 0f) Notice = null;
            }
            if (!IsInWorld) return;
            if (Player != null)
            {
                Player.EnsureGroundContact();
            }
            if (HasNavigationTarget) UpdateNavigationVisuals();
            if (HasActiveBusJourney && routeBus != null && Save.busDestinationStop >= 0 && !Save.busApproachAnnounced)
            {
                if (routeBus.GetDistanceToStop(Save.busDestinationStop) <= 48f)
                {
                    Save.busApproachAnnounced = true;
                    ShowNotice("Approaching " + WorldLocationCatalog.StopName(Save.busDestinationStop) + ". Prepare to exit.", 5f);
                    routeBus.PlayAnnouncementChime();
                    SaveProgress();
                }
            }
            if (Input.GetKeyDown(KeyCode.R) || (TouchControls != null && TouchControls.Consume(MobileTouchControls.Action.RideBus))) HandleBusShortcut();
            if (Input.GetKeyDown(KeyCode.K) || (TouchControls != null && TouchControls.Consume(MobileTouchControls.Action.RideCart))) HandleCartShortcut();
            if (UI.CurrentPage == GameUI.Page.World)
            {
                if (Input.GetKeyDown(KeyCode.Escape) || (TouchControls != null && TouchControls.Consume(MobileTouchControls.Action.Pause))) UI.SetPage(GameUI.Page.Pause);
                else if (Input.GetKeyDown(KeyCode.I) || (TouchControls != null && TouchControls.Consume(MobileTouchControls.Action.Inventory))) UI.SetPage(GameUI.Page.Inventory);
                else if (Input.GetKeyDown(KeyCode.M) || (TouchControls != null && TouchControls.Consume(MobileTouchControls.Action.Map))) UI.SetPage(GameUI.Page.Map);
                else if (Input.GetKeyDown(KeyCode.J) || (TouchControls != null && TouchControls.Consume(MobileTouchControls.Action.Journal))) UI.SetPage(GameUI.Page.Journal);
            }
            autosaveTimer += Time.unscaledDeltaTime;
            if (autosaveTimer >= 15f) { autosaveTimer = 0f; SaveProgress(); }
            if (HasActiveBusJourney)
            {
                transportSaveTimer += Time.unscaledDeltaTime;
                if (transportSaveTimer >= 4f) { transportSaveTimer = 0f; SaveProgress(); }
            }
        }

        public bool FirebaseAuthConfigured { get { return firebaseAuth != null && firebaseAuth.IsConfigured; } }

        public void SetTimeOfDay(GameSettings.LightingMode mode)
        {
            GameSettings.TimeOfDay = mode;
            GameWorldRuntime runtime = worldRoot != null ? worldRoot.GetComponent<GameWorldRuntime>() : null;
            if (runtime != null) runtime.ApplyTimeOfDay();
            GameSettings.Save();
        }

        public void RegisterAccount(string newUsername, string email, string password, Action<bool, AccountRecord, string> completed)
        {
            if (FirebaseAuthConfigured)
            {
                StartCoroutine(firebaseAuth.Register(newUsername, email, password, completed));
                return;
            }
            AccountRecord record; string error;
            bool success = LocalAccountService.Register(newUsername, email, password, out record, out error);
            if (success && completed != null) completed(true, record, null);
            else if (completed != null) completed(false, null, error);
        }

        public void SignIn(string usernameOrEmail, string password, Action<bool, AccountRecord, string> completed)
        {
            if (FirebaseAuthConfigured)
            {
                if (string.IsNullOrEmpty(usernameOrEmail) || usernameOrEmail.IndexOf('@') < 0)
                {
                    AccountRecord localRecord; string localError;
                    bool localSuccess = LocalAccountService.Login(usernameOrEmail, password, out localRecord, out localError);
                    if (completed != null) completed(localSuccess, localRecord, localError);
                    return;
                }
                StartCoroutine(firebaseAuth.Login(usernameOrEmail, password, completed));
                return;
            }
            AccountRecord record; string error;
            bool success = LocalAccountService.Login(usernameOrEmail, password, out record, out error);
            if (success && completed != null) completed(true, record, null);
            else if (completed != null) completed(false, null, error);
        }

        public void SendPasswordReset(string email, Action<bool, string> completed)
        {
            if (!FirebaseAuthConfigured)
            {
                if (completed != null) completed(false, "Email reset needs a Firebase project. The current local-only account mode cannot send email.");
                return;
            }
            StartCoroutine(firebaseAuth.SendPasswordReset(email, completed));
        }

        public void Login(AccountRecord account)
        {
            CurrentAccount = account;
            Save = SaveService.Load(account);
            CurrentBusStop = Mathf.Clamp(Save.currentBusStop, 0, WorldLocationCatalog.StopCount - 1);
            ExpireRentals();
            if (!Save.characterCreated) UI.SetPage(GameUI.Page.Customize);
            else EnterWorld();
        }

        // A guest profile uses the same local save path as other accounts, but has
        // no login or registration requirement. This lets a new player move as soon
        // as they choose Play as Guest and preserves their progress on this device.
        public void PlayAsGuest()
        {
            AccountRecord guest = new AccountRecord { username = "Guest" };
            CurrentAccount = guest;
            Save = SaveService.Load(guest);
            Save.EnsureDefaults();
            CurrentBusStop = Mathf.Clamp(Save.currentBusStop, 0, WorldLocationCatalog.StopCount - 1);
            ExpireRentals();
            if (!Save.characterCreated)
            {
                Save.characterName = "Wanderer";
                Save.characterCreated = true;
                SaveService.Save(guest, Save);
            }
            EnterWorld();
        }

        public void CreateCharacter(string characterName, int skin, int hair, int outfit)
        {
            if (CurrentAccount == null) return;
            Save.characterName = string.IsNullOrWhiteSpace(characterName) ? CurrentAccount.username : characterName.Trim();
            Save.skinTone = skin; Save.hairStyle = hair; Save.outfit = outfit; Save.characterCreated = true;
            SaveService.Save(CurrentAccount, Save);
            EnterWorld();
        }

        private void EnterWorld()
        {
            if (worldRoot != null) Destroy(worldRoot);
            if (playerProxy != null) Destroy(playerProxy.gameObject);
            IsInWorld = true;
            worldRoot = GameWorldGenerator.Create(this);
            GameWorldRuntime runtime = worldRoot.GetComponent<GameWorldRuntime>();
            runtime.AddLighting(Save);
            routeBus = worldRoot.GetComponentInChildren<BusRouteVehicle>(true);
            if (routeBus != null) routeBus.Initialize(this, Save);
            Vector3 start = GameWorldGenerator.SpawnPoint;
            Vector3 savedPosition = new Vector3(Save.worldX, Save.worldY, Save.worldZ);
            if (IsValidSavedPosition(savedPosition)) start = savedPosition;
            start = GameWorldGenerator.ClampToWorldBounds(start);
            // Saved player positions can come from older builds with a raised spawn
            // offset. Re-seat the character root on the generated ground or road.
            if (!Save.busRideActive)
                start.y = GameWorldGenerator.GroundHeight(start.x, start.z);
            GameObject playerObject = new GameObject(Save.characterName);
            playerObject.transform.position = start;
            // Start along the village lane, with the pagoda on the left and stilt house on the right.
            playerObject.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            playerObject.transform.SetParent(worldRoot.transform, true);
            CharacterController controller = playerObject.AddComponent<CharacterController>();
            controller.height = 1.9f; controller.radius = 0.34f; controller.center = new Vector3(0f, 0.95f, 0f);
            controller.slopeLimit = 47f; controller.stepOffset = 0.36f; controller.skinWidth = 0.06f;
            controller.detectCollisions = true;
            playerProxy = playerObject.AddComponent<PlayerInputProxy>();
            GameObject cameraObject = Camera.main != null ? Camera.main.gameObject : new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.GetComponent<Camera>();
            if (camera == null) camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 64f; camera.nearClipPlane = 0.08f; camera.farClipPlane = 1500f;
            if (cameraObject.GetComponent<AudioListener>() == null) cameraObject.AddComponent<AudioListener>();
            Player = playerObject.AddComponent<PlayerController>();
            Player.Initialize(this, Save, camera);
            Player.transform.position = start;
            Player.transform.SetParent(worldRoot.transform, true);
            playerProxy.owner = this;
            spawnedVehicles.Clear();
            SpawnOwnedVehicles();
            SpawnPublicHorseCart();
            if (!Save.busRideActive && IsSpawnBlocked(Player.transform.position, Player.transform))
            {
                Player.transform.position = FindClearSpawn(GameWorldGenerator.SpawnPoint, Player.transform);
                Player.EnsureGroundContact();
            }
            if (Save.busRideActive && Save.busFarePaid && routeBus != null)
            {
                AttachPlayerToBus(routeBus);
                CurrentBusStop = Mathf.Clamp(Save.currentBusStop, 0, WorldLocationCatalog.StopCount - 1);
                if (Save.busDestinationStop >= 0)
                    SetNavigationTarget(WorldLocationCatalog.BusStop(Save.busDestinationStop), "Bus stop: " + WorldLocationCatalog.StopName(Save.busDestinationStop));
                ShowNotice("Your paid shuttle journey has been restored.");
            }
            UI.SetPage(GameUI.Page.World);
            if (HasActiveBusJourney && Save.busDecisionPending) UI.SetPage(GameUI.Page.BusRide);
            else if (!HasActiveBusJourney) ShowNotice("Welcome to Nyaung U, " + Save.characterName + ". Talk to Mara by the village well.");
            SaveProgress();
        }

        private static bool IsValidSavedPosition(Vector3 position)
        {
            return !float.IsNaN(position.x) && !float.IsInfinity(position.x) &&
                   !float.IsNaN(position.y) && !float.IsInfinity(position.y) &&
                   !float.IsNaN(position.z) && !float.IsInfinity(position.z) &&
                   Mathf.Abs(position.x) < GameWorldGenerator.WorldEdge - 5f &&
                   Mathf.Abs(position.z) < GameWorldGenerator.WorldEdge - 5f &&
                   position.y > -32f && position.y < 120f && position.sqrMagnitude > 20f;
        }

        private static Vector3 FindClearSpawn(Vector3 origin, Transform ignoreRoot = null)
        {
            origin = GameWorldGenerator.ClampToWorldBounds(origin);
            origin.y = GameWorldGenerator.GroundHeight(origin.x, origin.z);
            if (!IsSpawnBlocked(origin, ignoreRoot)) return origin;

            // Old saves can leave a character inside a house, tree, or vehicle.
            // Search around the village spawn until both the body and third-person
            // camera have clear space before giving control back to the player.
            for (int ring = 1; ring <= 6; ring++)
            {
                float radius = ring * 3.5f;
                for (int step = 0; step < 16; step++)
                {
                    float angle = step * (Mathf.PI * 2f / 16f);
                    Vector3 candidate = origin + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                    candidate = GameWorldGenerator.ClampToWorldBounds(candidate);
                    candidate.y = GameWorldGenerator.GroundHeight(candidate.x, candidate.z);
                    if (!IsSpawnBlocked(candidate, ignoreRoot)) return candidate;
                }
            }
            return origin;
        }

        private static bool IsSpawnBlocked(Vector3 position, Transform ignoreRoot = null)
        {
            Vector3 bottom = position + Vector3.up * 0.66f;
            Vector3 top = position + Vector3.up * 1.54f;
            Collider[] bodyHits = Physics.OverlapCapsule(bottom, top, 0.24f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; bodyHits != null && i < bodyHits.Length; i++)
            {
                Transform hit = bodyHits[i] != null ? bodyHits[i].transform : null;
                if (hit != null && (ignoreRoot == null || (hit != ignoreRoot && !hit.IsChildOf(ignoreRoot)))) return true;
            }

            Quaternion cameraRotation = Quaternion.Euler(6f, 0f, 0f);
            Vector3 focus = position + Vector3.up * 1.48f;
            Vector3 cameraPosition = focus - cameraRotation * Vector3.forward * 7.5f + Vector3.up * 0.55f;
            Vector3 cameraOffset = cameraPosition - focus;
            float cameraDistance = cameraOffset.magnitude;
            RaycastHit[] cameraHits = Physics.SphereCastAll(focus, 0.22f, cameraOffset.normalized,
                cameraDistance - 0.25f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; cameraHits != null && i < cameraHits.Length; i++)
            {
                Transform hit = cameraHits[i].transform;
                if (hit != null && (ignoreRoot == null || (hit != ignoreRoot && !hit.IsChildOf(ignoreRoot)))) return true;
            }
            return false;
        }

        public void ReturnToMenu()
        {
            SaveProgress();
            IsInWorld = false;
            if (worldRoot != null) Destroy(worldRoot);
            worldRoot = null; Player = null; playerProxy = null;
            spawnedVehicles.Clear(); ActiveVehicle = null; ActiveBus = null; routeBus = null;
            SetNavigationTarget(null, null);
            CurrentAccount = null;
            Time.timeScale = 1f;
            UI.SetPage(GameUI.Page.Home);
        }

        public void SaveProgress()
        {
            if (CurrentAccount == null || Save == null) return;
            if (Player != null)
            {
                Vector3 position = ActiveVehicle != null
                    ? ActiveVehicle.transform.position + ActiveVehicle.transform.right * 2f + Vector3.up * 0.2f
                    : ActiveBus != null ? ActiveBus.transform.position + ActiveBus.transform.right * 2f + Vector3.up * 0.2f : Player.transform.position;
                Save.worldX = position.x; Save.worldY = position.y; Save.worldZ = position.z;
            }
            if (routeBus != null) routeBus.CaptureSave(Save);
            Save.currentBusStop = Mathf.Clamp(CurrentBusStop, 0, WorldLocationCatalog.StopCount - 1);
            if (spawnedVehicles != null)
                foreach (KeyValuePair<string,RideableVehicle> pair in spawnedVehicles)
                    if (pair.Value != null && pair.Value.record != null)
                    {
                        pair.Value.record.parkedX=pair.Value.transform.position.x;
                        pair.Value.record.parkedY=pair.Value.transform.position.y;
                        pair.Value.record.parkedZ=pair.Value.transform.position.z;
                    }
            SaveService.Save(CurrentAccount, Save);
        }

        public bool TransactMoney(int amount, string description)
        {
            if (Save == null || amount == 0) return false;
            if (amount < 0 && Save.money < -amount) { ShowNotice("You do not have enough money."); return false; }
            Save.money = Mathf.Max(0, Save.money + amount);
            if (Save.transactions == null) Save.transactions = new System.Collections.Generic.List<MoneyTransaction>();
            Save.transactions.Insert(0, new MoneyTransaction { utcTicks = DateTime.UtcNow.Ticks, description = description, amount = amount, balanceAfter = Save.money });
            if (Save.transactions.Count > 40) Save.transactions.RemoveRange(40, Save.transactions.Count - 40);
            SaveProgress();
            ShowNotice((amount > 0 ? "+$" : "−$") + Mathf.Abs(amount) + "  •  " + description);
            return true;
        }

        public void CompleteMission(string missionId, int payment)
        {
            if (Save == null || string.IsNullOrEmpty(missionId)) return;
            if (Save.completedMissions.Contains(missionId)) { ShowNotice("You already completed that activity."); return; }
            Save.completedMissions.Add(missionId);
            TransactMoney(payment, "Completed " + missionId);
            AddExperience(35);
            SaveProgress();
        }

        public bool PurchaseVehicle(string type, string displayName, int price)
        {
            if (Save == null || Save.vehicles == null) return false;
            for (int i = 0; i < Save.vehicles.Count; i++)
                if (!Save.vehicles[i].rented && Save.vehicles[i].vehicleType == type)
                { ShowNotice("You already own a " + displayName + "."); return false; }
            if (!TransactMoney(-price, "Purchased " + displayName)) return false;
            Save.vehicles.Add(new VehicleRecord { vehicleId = type, vehicleType = type, displayName = displayName, rented = false });
            SaveProgress();
            return true;
        }

        public bool RentVehicle(string type, string displayName, int price, int minutes)
        {
            if (Save == null || !TransactMoney(-price, "Rented " + displayName)) return false;
            long expiry = DateTime.UtcNow.AddMinutes(minutes).Ticks;
            Save.vehicles.Add(new VehicleRecord { vehicleId = type + "_rental_" + expiry, vehicleType = type, displayName = displayName, rented = true, rentalExpiryUtcTicks = expiry });
            SaveProgress();
            return true;
        }

        private void ExpireRentals()
        {
            if (Save == null || Save.vehicles == null) return;
            long now = DateTime.UtcNow.Ticks;
            int removed = Save.vehicles.RemoveAll(v => v == null || (v.rented && v.rentalExpiryUtcTicks <= now));
            if (removed > 0) SaveProgress();
        }

        public void OpenShop(string shopId) { CurrentShopId = shopId ?? "market"; UI.SetPage(GameUI.Page.Shop); }
        public void OpenGarage() { UI.SetPage(GameUI.Page.Garage); }
        public void OpenHorseRental() { UI.SetPage(GameUI.Page.HorseRental); }

        public bool RentHorse(int style)
        {
            if (Save == null || Player == null || worldRoot == null || ActiveVehicle != null) return false;
            style = Mathf.Clamp(style, 0, 2);
            int[] prices = { 1, 2, 3 };
            string[] names = { "Bagan chestnut horse", "Bagan dark bay horse", "Bagan pinto horse" };
            int price = prices[style];
            if (Save.coins < price)
            {
                ShowNotice("Not enough coins.");
                return false;
            }

            string id = "rental_horse_" + Guid.NewGuid().ToString("N");
            VehicleRecord record = new VehicleRecord
            {
                vehicleId = id,
                vehicleType = "riding_horse_" + style,
                displayName = names[style],
                rented = true,
                rentalExpiryUtcTicks = DateTime.UtcNow.AddMinutes(30).Ticks
            };
            Save.SetCoinBalance(Save.coins - price);
            if (Save.coinTransactions == null) Save.coinTransactions = new List<CoinTransaction>();
            Save.coinTransactions.Insert(0, new CoinTransaction
            {
                transactionId = "horse:" + id,
                description = "30 minute horse rental: " + names[style],
                utcTicks = DateTime.UtcNow.Ticks,
                amount = -price,
                balanceAfter = Save.coins
            });
            if (Save.coinTransactions.Count > 40) Save.coinTransactions.RemoveRange(40, Save.coinTransactions.Count - 40);

            Vector3 spawn = Player.transform.position + Player.transform.forward * 3.3f;
            spawn.y = GameWorldGenerator.GroundHeight(spawn.x, spawn.z) + 0.02f;
            if (Save.vehicles == null) Save.vehicles = new List<VehicleRecord>();
            Save.vehicles.Add(record);
            RideableVehicle horse = WorldVehicleFactory.Spawn(this, worldRoot.transform, record, spawn);
            if (horse == null)
            {
                Save.SetCoinBalance(Save.coins + price);
                Save.vehicles.Remove(record);
                Save.coinTransactions.RemoveAt(0);
                ShowNotice("The stable could not prepare that horse. No coins were charged.");
                return false;
            }
            spawnedVehicles[id] = horse;
            SaveProgress();
            UI.SetPage(GameUI.Page.World);
            ShowNotice(names[style] + " rented for " + price + (price == 1 ? " coin." : " coins."));
            horse.Enter();
            return true;
        }
        public void OpenTransit(int stopIndex)
        {
            if (HasActiveBusJourney) { OpenBusDestinationSelection(); return; }
            SelectedTransitStop = Mathf.Clamp(stopIndex, 0, WorldLocationCatalog.StopCount - 1);
            if (CanBoardBusAtSelectedStop())
            {
                RequestBusFareConfirmation();
                return;
            }
            UI.SetPage(GameUI.Page.Transit);
        }

        public void InteractWithBusStop(int stopIndex)
        {
            if (HasActiveBusJourney) { OpenBusDestinationSelection(); return; }
            SelectedTransitStop = Mathf.Clamp(stopIndex, 0, WorldLocationCatalog.StopCount - 1);
            if (CanBoardBusAtSelectedStop())
            {
                RequestBusFareConfirmation();
                return;
            }
            UI.SetPage(GameUI.Page.Transit);
            ShowNotice("Route A timetable opened. Wait here for the shuttle; the arrival estimate keeps updating.", 4f);
        }

        public void OpenBusBoarding(BusRouteVehicle bus)
        {
            if (HasActiveBusJourney) { OpenBusDestinationSelection(); return; }
            if (bus == null)
            {
                OpenTransit(CurrentBusStop);
                return;
            }
            SelectedTransitStop = bus.IsAtStop ? bus.CurrentStop : bus.NextStop;
            if (CanBoardBusAtSelectedStop())
            {
                RequestBusFareConfirmation();
                return;
            }
            UI.SetPage(GameUI.Page.Transit);
            ShowNotice("Wait for Route A to stop and open its doors before boarding.", 4f);
        }

        private void HandleBusShortcut()
        {
            if (UI == null || Player == null) return;

            switch (UI.CurrentPage)
            {
                case GameUI.Page.World:
                    if (HasActiveBusJourney)
                    {
                        OpenBusDestinationSelection();
                        return;
                    }
                    TryBoardBusWithShortcut();
                    break;
                case GameUI.Page.Transit:
                    if (CanBoardBusAtSelectedStop()) ConfirmBusBoarding();
                    else ShowNotice("Wait for Route A to stop and open its doors. Boarding costs 5 coins.");
                    break;
                case GameUI.Page.BusFare:
                    ConfirmBusBoarding();
                    break;
                case GameUI.Page.BusRide:
                    OpenBusDestinationSelection();
                    break;
            }
        }

        private void HandleCartShortcut()
        {
            if (!CanControl || Player == null) return;
            if (ActiveVehicle != null && ActiveVehicle.vehicleType == "horse_cart")
            {
                ActiveVehicle.Exit();
                return;
            }
            if (ActiveBus != null || ActiveVehicle != null)
            {
                ShowNotice("Exit your current ride before boarding a horse cart.");
                return;
            }
            Collider[] hits = Physics.OverlapSphere(Player.transform.position, 7f, ~0, QueryTriggerInteraction.Collide);
            RideableVehicle closest = null;
            float best = 7f;
            for (int i = 0; i < hits.Length; i++)
            {
                RideableVehicle candidate = hits[i].GetComponentInParent<RideableVehicle>();
                if (candidate == null || candidate.vehicleType != "horse_cart") continue;
                float distance = Vector3.Distance(Player.transform.position, candidate.transform.position);
                if (distance >= best) continue;
                closest = candidate;
                best = distance;
            }
            if (closest != null) closest.Enter();
            else ShowNotice("Move close to a Bagan horse cart, then tap Cart to ride.");
        }

        private void TryBoardBusWithShortcut()
        {
            if (routeBus == null)
            {
                ShowNotice("Route A is unavailable right now.");
                return;
            }

            int nearestStop = -1;
            float nearestDistance = float.MaxValue;
            Vector3 playerPosition = Player.transform.position;
            for (int i = 0; i < WorldLocationCatalog.StopCount; i++)
            {
                Vector3 stop = WorldLocationCatalog.BusStop(i);
                float distance = Vector2.Distance(new Vector2(playerPosition.x, playerPosition.z), new Vector2(stop.x, stop.z));
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestStop = i;
                }
            }

            if (nearestStop < 0 || nearestDistance > 12f)
            {
                ShowNotice("Go to a Route A bus shelter. Press R to ride for 5 coins.");
                return;
            }

            SelectedTransitStop = nearestStop;
            if (routeBus.CanBoardAt(nearestStop))
            {
                if (CanBoardBusAtSelectedStop())
                {
                    // Pressing R at the open doors is the player's fare confirmation.
                    ConfirmBusBoarding();
                    return;
                }
                ShowNotice("Move closer to the open bus doors to board for 5 coins.");
                return;
            }

            UI.SetPage(GameUI.Page.Transit);
            ShowNotice("Route A timetable opened. Press R when the doors open to pay 5 coins and board.", 5f);
        }

        public float GetBusArrivalSeconds(int stop)
        {
            return routeBus != null ? routeBus.GetEtaSeconds(stop) : -1f;
        }

        public string GetBusArrivalText(int stop)
        {
            if (routeBus == null) return "Route A unavailable";
            if (routeBus.CanBoardAt(stop)) return "At stop now • doors open";
            float seconds = routeBus.GetEtaSeconds(stop);
            if (seconds < 0f) return "No arrival estimate";
            if (seconds < 60f) return "Estimated arrival: " + Mathf.CeilToInt(seconds) + " sec";
            return "Estimated arrival: " + Mathf.CeilToInt(seconds / 60f) + " min";
        }

        public bool CanBoardBusAtSelectedStop()
        {
            return routeBus != null && routeBus.CanBoardAt(SelectedTransitStop) &&
                Player != null && Vector3.Distance(Player.transform.position, routeBus.transform.position) <= 9f;
        }

        public void RequestBusFareConfirmation()
        {
            if (!CanBoardBusAtSelectedStop())
            {
                ShowNotice("Wait beside the arriving bus with its doors open.");
                return;
            }
            UI.SetPage(GameUI.Page.BusFare);
        }

        public bool ConfirmBusBoarding()
        {
            if (Save == null || routeBus == null || !CanBoardBusAtSelectedStop())
            {
                ShowNotice("The shuttle has left. Wait for its next arrival.");
                UI.SetPage(GameUI.Page.Transit);
                return false;
            }
            if (Save.busRideActive && Save.busFarePaid)
            {
                AttachPlayerToBus(routeBus);
                UI.SetPage(GameUI.Page.BusDestination);
                return true;
            }
            const int fare = 5;
            if (Save.coins < fare)
            {
                ShowNotice("Not enough coins.");
                return false;
            }

            string rideId = Guid.NewGuid().ToString("N");
            Save.SetCoinBalance(Save.coins - fare);
            if (Save.coinTransactions == null) Save.coinTransactions = new List<CoinTransaction>();
            Save.coinTransactions.Insert(0, new CoinTransaction
            {
                transactionId = "bus:" + rideId,
                description = "Route A shuttle ticket",
                utcTicks = DateTime.UtcNow.Ticks,
                amount = -fare,
                balanceAfter = Save.coins
            });
            if (Save.coinTransactions.Count > 40) Save.coinTransactions.RemoveRange(40, Save.coinTransactions.Count - 40);
            Save.busRideActive = true;
            Save.busFarePaid = true;
            Save.busRideId = rideId;
            Save.busDestinationStop = -1;
            Save.busDestinationCancelled = false;
            Save.busDecisionPending = false;
            Save.busApproachAnnounced = false;
            CurrentBusStop = routeBus.CurrentStop;
            Save.currentBusStop = CurrentBusStop;
            routeBus.ResumeAfterPassengerChoice();
            AttachPlayerToBus(routeBus);
            SaveProgress();
            UI.SetPage(GameUI.Page.BusDestination);
            ShowNotice("Ticket paid • 5 coins. Choose your stop.");
            return true;
        }

        private void AttachPlayerToBus(BusRouteVehicle bus)
        {
            if (Player == null || bus == null) return;
            ActiveBus = bus;
            bus.SetPassengerOnboard(true);
            Transform seat = bus.passengerSeat != null ? bus.passengerSeat : bus.transform;
            Player.transform.SetParent(seat, false);
            Player.transform.localPosition = Vector3.zero;
            Player.transform.localRotation = Quaternion.identity;
            Player.SetDriving(true);
        }

        public int[] GetReachableBusStops()
        {
            return ActiveBus != null ? ActiveBus.GetReachableStops() : WorldLocationCatalog.ReachableStops(CurrentBusStop);
        }

        public void OpenBusDestinationSelection()
        {
            if (!HasActiveBusJourney) { ShowNotice("Board the shuttle before selecting a destination."); return; }
            UI.SetPage(GameUI.Page.BusDestination);
        }

        public void SelectBusDestination(int stop)
        {
            if (!HasActiveBusJourney || ActiveBus == null) return;
            int[] reachable = ActiveBus.GetReachableStops();
            bool valid = false;
            for (int i = 0; i < reachable.Length; i++) if (reachable[i] == stop) valid = true;
            if (!valid) { ShowNotice("Choose a stop ahead on Route A."); return; }
            Save.busDestinationStop = stop;
            Save.busDestinationCancelled = false;
            Save.busDecisionPending = false;
            Save.busApproachAnnounced = false;
            SetNavigationTarget(WorldLocationCatalog.BusStop(stop), "Bus stop: " + WorldLocationCatalog.StopName(stop));
            ActiveBus.ResumeAfterPassengerChoice();
            UI.SetPage(GameUI.Page.World);
            ShowNotice("Next stop: " + WorldLocationCatalog.StopName(ActiveBus.NextStop) + " • destination: " + WorldLocationCatalog.StopName(stop) + ".");
            SaveProgress();
        }

        public void CancelBusDestination()
        {
            if (!HasActiveBusJourney || ActiveBus == null) return;
            Save.busDestinationStop = -1;
            Save.busDestinationCancelled = true;
            Save.busApproachAnnounced = false;
            SetNavigationTarget(null, null);
            Save.busDecisionPending = ActiveBus.IsAtStop && ActiveBus.DoorsOpen;
            if (Save.busDecisionPending)
            {
                ActiveBus.HoldForPassengerChoice();
                UI.SetPage(GameUI.Page.BusRide);
            }
            else UI.SetPage(GameUI.Page.World);
            SaveProgress();
            ShowNotice(Save.busDecisionPending ? "Choose a new stop or exit here." : "Destination cancelled • exit or choose again at the next stop.");
        }

        public void TryExitBusAtStop()
        {
            if (!HasActiveBusJourney || ActiveBus == null) return;
            if (!ActiveBus.IsAtStop || !ActiveBus.DoorsOpen)
            {
                ShowNotice("You can only exit at a stopped bus stop.");
                return;
            }
            ExitBusAtStop();
        }

        public void ExitBusAtStop()
        {
            if (!HasActiveBusJourney || ActiveBus == null || Player == null) return;
            BusRouteVehicle bus = ActiveBus;
            if (!bus.IsAtStop || !bus.DoorsOpen) { ShowNotice("You can only exit at a stopped bus stop."); return; }
            int stop = bus.CurrentStop;
            Player.transform.SetParent(worldRoot != null ? worldRoot.transform : null, true);
            Player.transform.position = WorldLocationCatalog.BusStop(stop) + bus.transform.right * 2.1f;
            Player.SetDriving(false);
            Player.EnsureGroundContact();
            bus.SetPassengerOnboard(false);
            bus.ResumeAfterPassengerChoice();
            ActiveBus = null;
            CurrentBusStop = stop;
            Save.currentBusStop = stop;
            Save.busRideActive = false;
            Save.busFarePaid = false;
            Save.busRideId = string.Empty;
            Save.busDestinationStop = -1;
            Save.busDestinationCancelled = false;
            Save.busDecisionPending = false;
            Save.busApproachAnnounced = false;
            SetNavigationTarget(null, null);
            UI.SetPage(GameUI.Page.World);
            SaveProgress();
            ShowNotice("You exited at " + WorldLocationCatalog.StopName(stop) + ".");
        }

        public void OnBusReachedStop(BusRouteVehicle bus, int stop)
        {
            if (bus == null) return;
            bool passengerIsOnThisBus = HasActiveBusJourney && ActiveBus == bus;
            if (!passengerIsOnThisBus)
            {
                bus.PlayAnnouncementChime();
                return;
            }
            CurrentBusStop = stop;
            Save.currentBusStop = stop;
            Save.busDecisionPending = Save.busDestinationCancelled || Save.busDestinationStop < 0 || Save.busDestinationStop == stop;
            if (Save.busDecisionPending)
            {
                bus.HoldForPassengerChoice();
                UI.SetPage(GameUI.Page.BusRide);
                ShowNotice(Save.busDestinationStop == stop
                    ? "Arrived at " + WorldLocationCatalog.StopName(stop) + ". The bus is stopped and its doors are open."
                    : "Safe stop: " + WorldLocationCatalog.StopName(stop) + ". Choose a destination or exit.", 8f);
            }
            else
            {
                ShowNotice("Route A • next stop " + WorldLocationCatalog.StopName(WorldLocationCatalog.NextStop(stop)) + ".", 4.5f);
            }
            SaveProgress();
        }

        public float GetBusDistanceToDestination()
        {
            return HasActiveBusJourney && ActiveBus != null && Save.busDestinationStop >= 0
                ? ActiveBus.GetDistanceToStop(Save.busDestinationStop) : 0f;
        }

        public float GetBusEtaToDestination()
        {
            return HasActiveBusJourney && ActiveBus != null && Save.busDestinationStop >= 0
                ? ActiveBus.GetEtaSeconds(Save.busDestinationStop) : 0f;
        }

        public void AnnounceBusStop(int stop)
        {
            if (HasActiveBusJourney)
                ShowNotice("Now arriving at " + WorldLocationCatalog.StopName(stop) + ". Next: " + WorldLocationCatalog.StopName(WorldLocationCatalog.NextStop(stop)) + ".", 4f);
        }

        public void PurchaseShopItem(string itemId)
        {
            string name; int price; int amount;
            if (itemId == "berry") { name = "Wild berries"; price = 15; amount = 1; }
            else if (itemId == "potion") { name = "Healing tonic"; price = 55; amount = 1; }
            else if (itemId == "coffee") { name = "Riverstone coffee"; price = 22; amount = 1; }
            else { ShowNotice("That item is not for sale."); return; }
            if (!TransactMoney(-price, "Bought " + name)) return;
            Save.AddItem(itemId, name, amount);
            SaveProgress();
        }

        public void StartDeliveryJob()
        {
            if (Save.completedMissions.Contains("Market delivery")) { ShowNotice("You already completed this delivery."); return; }
            if (Save.deliveryJobAccepted) { ShowNotice("Take the parcel to Riverstone Café."); return; }
            Save.deliveryJobAccepted = true;
            Save.AddItem("parcel","Nyaung U delivery parcel",1);
            SaveProgress();
            ShowNotice("Delivery started: take the parcel to Riverstone Café.");
        }

        public void CompleteDeliveryJob()
        {
            if (!Save.deliveryJobAccepted || Save.deliveryJobCompleted || !Save.RemoveItem("parcel",1))
            { ShowNotice("Pick up the parcel from the market first."); return; }
            Save.deliveryJobCompleted = true;
            CompleteMission("Market delivery",160);
        }

        public bool BuyVehicle(string type)
        {
            string displayName; int price;
            if (type == "bicycle") { displayName = "Willow commuter bicycle"; price = 350; }
            else if (type == "motorcycle") { displayName = "Pinecrest motorcycle"; price = 1250; }
            else { displayName = "Bagan Burmese horse cart"; price = 3600; type = "horse_cart"; }
            bool success = PurchaseVehicle(type, displayName, price);
            if (success) SpawnOwnedVehicles();
            return success;
        }

        public bool RentVehicleType(string type)
        {
            string displayName; int price;
            if (type == "bicycle") { displayName = "rental bicycle"; price = 35; }
            else if (type == "motorcycle") { displayName = "rental motorcycle"; price = 120; }
            else { displayName = "rental Bagan horse cart"; price = 240; type = "horse_cart"; }
            bool success = RentVehicle(type, displayName, price, 30);
            if (success) SpawnOwnedVehicles();
            return success;
        }

        public void SetNavigationTarget(Vector3? destination, string label)
        {
            HasNavigationTarget = destination.HasValue;
            if (!HasNavigationTarget)
            {
                NavigationLabel = null;
                if (navigationLine != null) Destroy(navigationLine.gameObject);
                if (navigationMarker != null) Destroy(navigationMarker.gameObject);
                navigationLine = null; navigationMarker = null;
                return;
            }
            NavigationTarget = destination.Value;
            NavigationLabel = string.IsNullOrWhiteSpace(label) ? "Waypoint" : label;
            if (worldRoot == null) return;
            if (navigationLine == null)
            {
                GameObject lineObject = new GameObject("GPS route"); lineObject.transform.SetParent(worldRoot.transform, false);
                navigationLine = lineObject.AddComponent<LineRenderer>();
                navigationLine.useWorldSpace = true; navigationLine.positionCount = 24;
                navigationLine.widthMultiplier = 0.34f; navigationLine.numCapVertices = 3;
                navigationLine.material = RuntimeMaterial.Create(new Color(1f,0.72f,0.24f), 0.15f);
                navigationLine.startColor = new Color(1f,0.81f,0.37f,0.88f); navigationLine.endColor = new Color(1f,0.53f,0.23f,0.92f);
                navigationLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Sphere); marker.name = "GPS destination";
                Collider markerCollider = marker.GetComponent<Collider>(); if (markerCollider != null) Destroy(markerCollider);
                marker.transform.localScale = Vector3.one * 1.5f;
                marker.GetComponent<Renderer>().sharedMaterial = RuntimeMaterial.Create(new Color(1f,0.73f,0.26f), 0.3f);
                marker.transform.SetParent(worldRoot.transform, false); navigationMarker = marker.transform;
            }
            UpdateNavigationVisuals();
            SaveProgress();
        }

        private void UpdateNavigationVisuals()
        {
            if (!HasNavigationTarget || Player == null || navigationLine == null) return;
            Vector3 start = Player.transform.position;
            for (int i = 0; i < navigationLine.positionCount; i++)
            {
                float t = (float)i / (navigationLine.positionCount - 1);
                float x = Mathf.Lerp(start.x, NavigationTarget.x, t);
                float z = Mathf.Lerp(start.z, NavigationTarget.z, t);
                navigationLine.SetPosition(i, new Vector3(x, GameWorldGenerator.Height(x, z) + 1.05f, z));
            }
            if (navigationMarker != null)
            {
                Vector3 markerPos = NavigationTarget;
                markerPos.y = GameWorldGenerator.Height(markerPos.x, markerPos.z) + 2f + Mathf.Sin(Time.time * 2f) * 0.35f;
                navigationMarker.position = markerPos;
            }
        }

        private void SpawnOwnedVehicles()
        {
            if (worldRoot == null || Save == null || Player == null || Save.vehicles == null) return;
            for (int i = 0; i < Save.vehicles.Count; i++)
            {
                VehicleRecord record = Save.vehicles[i];
                if (record == null || string.IsNullOrEmpty(record.vehicleType) || spawnedVehicles.ContainsKey(record.vehicleId)) continue;
                Vector3 position;
                if (Mathf.Abs(record.parkedX) + Mathf.Abs(record.parkedZ) > 1f &&
                    Mathf.Abs(record.parkedX) < GameWorldGenerator.WorldEdge && Mathf.Abs(record.parkedZ) < GameWorldGenerator.WorldEdge)
                    position = new Vector3(record.parkedX, record.parkedY, record.parkedZ);
                else
                {
                    Vector3 garage = new Vector3(-30f + spawnedVehicles.Count * 3.4f, 0f, -16f);
                    position = new Vector3(garage.x, GameWorldGenerator.Height(garage.x, garage.z) + 0.05f, garage.z);
                }
                // Older saves can contain a parked horse below today's terrain
                // height or beyond the generated mesh. Re-seat every ground vehicle
                // on this build's surface before creating its visual model.
                position = GameWorldGenerator.ClampToWorldBounds(position);
                // A horse can be saved at the exact spot where its rider logged
                // out. Move nearby restored vehicles back to the stable so they
                // cannot fill the camera when the traveler returns.
                if (Player != null && Vector2.Distance(
                    new Vector2(position.x, position.z),
                    new Vector2(Player.transform.position.x, Player.transform.position.z)) < 9f)
                {
                    Vector3 stablePosition = new Vector3(-38f + spawnedVehicles.Count * 3.6f, 0f, -18f);
                    position = GameWorldGenerator.ClampToWorldBounds(stablePosition);
                }
                position.y = GameWorldGenerator.GroundHeight(position.x, position.z) + 0.02f;
                RideableVehicle vehicle = WorldVehicleFactory.Spawn(this, worldRoot.transform, record, position);
                if (vehicle != null) spawnedVehicles[record.vehicleId] = vehicle;
            }
        }

        private void SpawnPublicHorseCart()
        {
            if (worldRoot == null || Player == null) return;
            VehicleRecord publicCart = new VehicleRecord
            {
                vehicleId = "public_bagan_horse_cart",
                vehicleType = "horse_cart",
                displayName = "Bagan public horse cart",
                rented = false
            };
            WorldVehicleFactory.Spawn(this, worldRoot.transform, publicCart, WorldLocationCatalog.BusStop(0));
        }

        public void BeginVehicleRide(RideableVehicle vehicle)
        {
            if (Player == null || vehicle == null) return;
            ActiveVehicle = vehicle;
            bool horseMount = vehicle.vehicleType.StartsWith("riding_horse_");
            Transform seat = (vehicle.passengerOnly || horseMount) && vehicle.passengerSeat != null ? vehicle.passengerSeat : vehicle.transform;
            Player.transform.SetParent(seat, false);
            Player.transform.localPosition = vehicle.passengerOnly || horseMount ? Vector3.zero : new Vector3(0f, vehicle.vehicleType == "car" ? -0.8f : 0.05f, 0f);
            Player.transform.localRotation = Quaternion.identity;
            Player.SetDriving(true, horseMount);
        }

        public void EndVehicleRide(RideableVehicle vehicle)
        {
            if (Player == null || ActiveVehicle != vehicle) return;
            Player.transform.SetParent(worldRoot != null ? worldRoot.transform : null, true);
            Player.transform.position = vehicle.transform.position + vehicle.transform.right * 1.7f + Vector3.up * 0.2f;
            Player.SetDriving(false);
            Player.EnsureGroundContact();
            ActiveVehicle = null;
        }

        public void ShowNotice(string text, float seconds = 3.5f)
        {
            Notice = text; NoticeRemaining = seconds;
        }

        public void OpenGuideDialog()
        {
            if (Save.questCompleted)
            {
                OpenDialog("Mara, Nyaung U guide", "You’ve helped the village. Follow the laterite road through the Bagan temple plain and take care in the afternoon heat.", false);
                return;
            }
            if (Save.questAccepted)
            {
                int remaining = Mathf.Max(0, 3 - Save.herbsCollected);
                OpenDialog("Mara, Nyaung U guide", "Look for moonleaf in the damp ground beside the Ayeyarwady. " + remaining + " more sprig" + (remaining == 1 ? "" : "s") + " to go.", false);
                return;
            }
            OpenDialog("Mara, Nyaung U guide", "The Ayeyarwady banks are full of moonleaf after the rains. Gather three sprigs and I’ll show you the old road through the Bagan temple plain.", true);
        }

        public void OpenDialog(string title, string body, bool hasQuestAction)
        {
            DialogTitle = title; DialogBody = body; DialogHasQuestAction = hasQuestAction;
            UI.SetPage(GameUI.Page.Dialog);
        }

        public void PrayAtShrine(WorldInteractable shrine)
        {
            if (!CanControl || Player == null || shrine == null) return;
            Player.BeginPrayer(shrine.transform.forward);
            ShowNotice("You bow for a quiet prayer before the Buddha. Press E or V to rise.", 5.5f);
            SaveProgress();
        }

        public void AcceptGuideQuest()
        {
            Save.questAccepted = true;
            ShowNotice("Quest started: A gift for Bagan");
            SaveProgress(); UI.SetPage(GameUI.Page.World);
        }

        public void CollectHerb(WorldInteractable pickup, int amount)
        {
            if (Save == null) return;
            Save.herbsCollected += amount;
            Save.AddItem("herb", "Moonleaf", amount);
            ShowNotice("Moonleaf collected  •  " + Save.herbsCollected + " / 3");
            Destroy(pickup.gameObject);
            if (Save.questAccepted && !Save.questCompleted && Save.herbsCollected >= 3)
            {
                Save.questCompleted = true;
            if (!Save.completedMissions.Contains("A Gift for Willowmere")) Save.completedMissions.Add("A Gift for Willowmere");
                Save.AddItem("potion", "Healing tonic", 1);
                Save.SetCoinBalance(Save.coins + 40);
            TransactMoney(40,"Quest reward: A Gift for Willowmere");
                AddExperience(100);
                ShowNotice("Quest complete  •  +40 coins  •  +1 healing tonic");
            }
            SaveProgress();
        }

        public void CollectPickup(WorldInteractable pickup, string id, string name, int amount)
        {
            Save.AddItem(id, name, amount);
            if (id == "coin") Save.SetCoinBalance(Save.coins + amount);
            ShowNotice(name + " collected  •  +" + amount);
            Destroy(pickup.gameObject);
            SaveProgress();
        }

        public void TryInteract()
        {
            if (!CanControl || Player == null) return;
            Collider[] hits = Physics.OverlapSphere(Player.transform.position + Player.transform.forward * 0.65f, 3.3f, ~0, QueryTriggerInteraction.Collide);
            WorldInteractable best = null;
            float bestDistance = float.MaxValue;
            Vector3 eye = Player.transform.position + Vector3.up * 1.2f;
            for (int i = 0; i < hits.Length; i++)
            {
                WorldInteractable candidate = hits[i].GetComponentInParent<WorldInteractable>();
                if (candidate == null) continue;
                Vector3 offset = candidate.transform.position - eye;
                float distance = offset.magnitude;
                if (distance < bestDistance && (distance < 1.4f || Vector3.Dot(Player.transform.forward, offset.normalized) > -0.1f))
                { best = candidate; bestDistance = distance; }
            }
            if (best != null) best.Activate(this);
            else ShowNotice("Nothing nearby to interact with.", 1.6f);
        }

        public void TryAttack(Vector3 origin, Vector3 forward)
        {
            if (!CanControl) return;
            Collider[] hits = Physics.OverlapSphere(origin + forward * 0.85f + Vector3.up * 0.75f, 2.15f, ~0, QueryTriggerInteraction.Collide);
            EnemyAI target = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < hits.Length; i++)
            {
                EnemyAI enemy = hits[i].GetComponentInParent<EnemyAI>();
                if (enemy == null) continue;
                Vector3 direction = enemy.transform.position - origin; direction.y = 0f;
                if (direction.sqrMagnitude > 0.01f && Vector3.Dot(forward, direction.normalized) < 0.08f) continue;
                float distance = direction.sqrMagnitude;
                if (distance < bestDistance) { bestDistance = distance; target = enemy; }
            }
            if (target != null) target.TakeHit(28);
        }

        public void AddExperience(int amount)
        {
            Save.experience += amount;
            while (Save.experience >= Save.level * 100)
            {
                Save.experience -= Save.level * 100;
                Save.level++;
                Save.health = 100f; Save.stamina = 100f;
                ShowNotice("Level up! You are now level " + Save.level + ".");
            }
            SaveProgress();
        }

        public bool UseHealingTonic()
        {
            if (Save.health >= 100f) { ShowNotice("Your health is already full."); return false; }
            if (!Save.RemoveItem("potion", 1)) { ShowNotice("You have no healing tonics."); return false; }
            Save.health = Mathf.Min(100f, Save.health + 45f);
            ShowNotice("Healing tonic used  •  +45 health"); SaveProgress(); return true;
        }

        public bool UseBerries()
        {
            if (!Save.RemoveItem("berry", 1)) { ShowNotice("You have no wild berries."); return false; }
            Save.health = Mathf.Min(100f, Save.health + 12f);
            Save.stamina = Mathf.Min(100f, Save.stamina + 26f);
            ShowNotice("Wild berries eaten  •  +12 health  •  +26 stamina"); SaveProgress(); return true;
        }

        private void OnApplicationPause(bool paused) { if (paused) SaveProgress(); }
        private void OnApplicationFocus(bool hasFocus) { if (!hasFocus) SaveProgress(); }
        private void OnApplicationQuit() { SaveProgress(); Time.timeScale = 1f; GameSettings.Save(); }
    }

    /// <summary>Intentionally empty input hook used to keep scene object setup explicit.</summary>
    public sealed class PlayerInputProxy : MonoBehaviour
    {
        public GameBootstrap owner;
    }
}
