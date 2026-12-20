using System;
using System.Collections;
using UnityEngine;

namespace Eldoria
{
    public struct WorldMapLocation
    {
        public string id;
        public string label;
        public string category;
        public Vector3 position;

        public WorldMapLocation(string id, string label, string category, Vector3 position)
        {
            this.id = id; this.label = label; this.category = category; this.position = position;
        }
    }

    public static class WorldLocationCatalog
    {
        public const int StopCount = 3;
        private static readonly string[] StopNames = { "Nyaung U", "Old Bagan", "New Bagan" };

        public static string StopName(int index) { return StopNames[Mathf.Clamp(index, 0, StopNames.Length - 1)]; }

        public static Vector3 BusStop(int index)
        {
            return GameWorldGenerator.BusStopRoadPosition(index);
        }

        public static int NextStop(int index) { return (Mathf.Clamp(index, 0, StopCount - 1) + 1) % StopCount; }

        public static int[] ReachableStops(int currentStop)
        {
            currentStop = Mathf.Clamp(currentStop, 0, StopCount - 1);
            return new[] { NextStop(currentStop), NextStop(NextStop(currentStop)) };
        }

        public static float SegmentLength(int fromStop, int toStop)
        {
            return GameWorldGenerator.BusRouteSegmentLength(fromStop, toStop);
        }

        public static Vector3 RoutePosition(int fromStop, int toStop, float progress)
        {
            return GameWorldGenerator.BusRoutePosition(fromStop, toStop, progress);
        }

        public static WorldMapLocation[] All()
        {
            return new[]
            {
                new WorldMapLocation("village", "Nyaung U", "Village", new Vector3(0f, GameWorldGenerator.Height(0f, 0f), 0f)),
                new WorldMapLocation("market", "Nyaung U Bazaar", "Shop", new Vector3(-19f, GameWorldGenerator.Height(-19f, 4f), 4f)),
                new WorldMapLocation("cafe", "Ayeyarwady Teahouse", "Café", new Vector3(22f, GameWorldGenerator.Height(22f, 13f), 13f)),
                new WorldMapLocation("garage", "Nyaung U Vehicle Yard", "Vehicles", new Vector3(-30f, GameWorldGenerator.Height(-30f, -25f), -25f)),
                new WorldMapLocation("stop_village", "Nyaung U bus stop", "Bus", BusStop(0)),
                new WorldMapLocation("trail", "Walk-in Buddha hall", "Landmark", new Vector3(48f, GameWorldGenerator.Height(48f, -46f), -46f)),
                new WorldMapLocation("stop_mid", "Old Bagan stop", "Bus", BusStop(1)),
                new WorldMapLocation("temple_plain", "Bagan temple plain", "Landmark", new Vector3(112f, GameWorldGenerator.Height(112f, -274f), -274f)),
                new WorldMapLocation("stop_new_bagan", "New Bagan bus stop", "Bus", BusStop(2)),
                new WorldMapLocation("ananda_temple", "Ananda walk-in Buddha temple", "Landmark", new Vector3(-176f, GameWorldGenerator.Height(-176f, 144f), 144f)),
                new WorldMapLocation("shwezigon_zedi", "Shwezigon-inspired zedi", "Landmark", new Vector3(-218f, GameWorldGenerator.Height(-218f, -88f), -88f))
            };
        }
    }

    public sealed class DoorToggle : MonoBehaviour
    {
        public Transform doorPanel;
        public Collider doorBlocker;
        public bool isOpen;
        private Quaternion closedRotation;
        private Quaternion openRotation;

        private void Awake()
        {
            if (doorPanel == null && transform.childCount > 0) doorPanel = transform.GetChild(0);
            if (doorPanel != null)
            {
                closedRotation = doorPanel.localRotation;
                openRotation = closedRotation * Quaternion.Euler(0f, -95f, 0f);
            }
        }

        public void Toggle()
        {
            isOpen = !isOpen;
            if (doorBlocker != null) doorBlocker.enabled = !isOpen;
            if (doorPanel != null) doorPanel.localRotation = isOpen ? openRotation : closedRotation;
        }
    }

    public sealed class BusDoorAnimator : MonoBehaviour
    {
        public Transform frontLeaf;
        public Transform rearLeaf;
        public bool IsOpen { get; private set; }
        private Vector3 frontClosed;
        private Vector3 rearClosed;
        private bool positionsCaptured;

        private void Awake()
        {
            CaptureClosedPositions();
        }

        public void SetOpen(bool open)
        {
            CaptureClosedPositions();
            IsOpen = open;
        }

        private void CaptureClosedPositions()
        {
            if (positionsCaptured) return;
            if (frontLeaf != null) frontClosed = frontLeaf.localPosition;
            if (rearLeaf != null) rearClosed = rearLeaf.localPosition;
            positionsCaptured = true;
        }

        private void Update()
        {
            float amount = 1f - Mathf.Exp(-Time.deltaTime * 8f);
            if (frontLeaf != null)
                frontLeaf.localPosition = Vector3.Lerp(frontLeaf.localPosition, frontClosed + (IsOpen ? new Vector3(0f, 0f, 0.46f) : Vector3.zero), amount);
            if (rearLeaf != null)
                rearLeaf.localPosition = Vector3.Lerp(rearLeaf.localPosition, rearClosed + (IsOpen ? new Vector3(0f, 0f, -0.46f) : Vector3.zero), amount);
        }
    }

    public sealed class SeatedBusCharacter : MonoBehaviour
    {
        private ProceduralAvatar avatar;

        private void Awake()
        {
            avatar = GetComponent<ProceduralAvatar>();
            if (avatar != null) avatar.SetSeated(true);
        }

        private void Update()
        {
            if (avatar != null) avatar.Animate(0f, false);
        }
    }

    public sealed class RideableVehicle : MonoBehaviour
    {
        public GameBootstrap game;
        public VehicleRecord record;
        public string vehicleType = "bicycle";
        public bool occupied;
        private Rigidbody body;
        private float acceleration = 25f;
        private float steering = 3.5f;
        private float topSpeed = 15f;

        public void Initialize(GameBootstrap owner, VehicleRecord vehicle)
        {
            game = owner; record = vehicle; vehicleType = vehicle.vehicleType;
            body = GetComponent<Rigidbody>();
            if (vehicleType == "motorcycle") { acceleration = 40f; steering = 2.8f; topSpeed = 28f; }
            else if (vehicleType == "car") { acceleration = 55f; steering = 1.8f; topSpeed = 38f; }
            else { acceleration = 18f; steering = 4.5f; topSpeed = 12f; }
        }

        private void Update()
        {
            if (!occupied || game == null || !game.CanControl || body == null) return;
            Vector2 touchMove = game.TouchControls != null ? game.TouchControls.MovementInput : Vector2.zero;
            float throttle = Mathf.Clamp(Input.GetAxisRaw("Vertical") + touchMove.y, -1f, 1f);
            float turn = Mathf.Clamp(Input.GetAxisRaw("Horizontal") + touchMove.x, -1f, 1f);
            Vector3 horizontalVelocity = body.linearVelocity; horizontalVelocity.y = 0f;
            if (horizontalVelocity.magnitude < topSpeed) body.AddForce(transform.forward * throttle * acceleration, ForceMode.Acceleration);
            if (horizontalVelocity.magnitude > 0.35f) body.AddTorque(Vector3.up * turn * steering * Mathf.Clamp01(horizontalVelocity.magnitude / 3f), ForceMode.Acceleration);
            if (Input.GetKey(KeyCode.Space) || (game.TouchControls != null && game.TouchControls.IsHeld(MobileTouchControls.Action.Jump)))
            {
                Vector3 velocity = body.linearVelocity;
                Vector3 flat = new Vector3(velocity.x, 0f, velocity.z);
                flat = Vector3.MoveTowards(flat, Vector3.zero, (vehicleType == "car" ? 19f : 12f) * Time.deltaTime);
                body.linearVelocity = new Vector3(flat.x, velocity.y, flat.z);
            }
            if (Input.GetKeyDown(KeyCode.E)) Exit();
        }

        public void Enter()
        {
            if (game == null || game.Player == null) return;
            if (Vector3.Distance(transform.position, game.Player.transform.position) > 4.5f)
            { game.ShowNotice("Move closer to the vehicle."); return; }
            if (occupied) return;
            occupied = true;
            game.BeginVehicleRide(this);
            game.ShowNotice("W / S accelerate and reverse • A / D steer • Space brake • E exit");
        }

        public void Exit()
        {
            if (!occupied || game == null) return;
            occupied = false;
            game.EndVehicleRide(this);
            if (record != null)
            {
                record.parkedX = transform.position.x; record.parkedY = transform.position.y; record.parkedZ = transform.position.z;
                game.SaveProgress();
            }
        }

        public void SetOccupied(bool value) { occupied = value; }
    }

    public sealed class BusRouteVehicle : MonoBehaviour
    {
        public float speed = 13f;
        public float dwellDuration = 12f;
        public int CurrentStop { get; private set; }
        public int NextStop { get; private set; }
        public bool IsAtStop { get; private set; }
        public bool DoorsOpen { get; private set; }
        public bool IsMoving { get { return !IsAtStop; } }
        public Transform passengerSeat;
        private Rigidbody body;
        private BusDoorAnimator doorAnimator;
        private AudioSource engineAudio;
        private AudioSource effectsAudio;
        private AudioClip doorClip;
        private AudioClip brakeClip;
        private AudioClip chimeClip;
        private float dwellRemaining;
        private float segmentProgress;
        private bool holdAtStopForPassenger;
        private bool passengerOnboard;
        private GameBootstrap game;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            if (body != null)
            {
                body.isKinematic = true;
                body.interpolation = RigidbodyInterpolation.Interpolate;
            }
            doorAnimator = GetComponent<BusDoorAnimator>();
        }

        public void Initialize(GameBootstrap owner, GameSave save)
        {
            game = owner;
            if (body == null) body = GetComponent<Rigidbody>();
            if (passengerSeat == null) passengerSeat = transform.Find("Passenger seat");
            InitializeAudio();

            if (save != null && save.busRideActive && save.busFarePaid)
            {
                CurrentStop = Mathf.Clamp(save.currentBusStop, 0, WorldLocationCatalog.StopCount - 1);
                NextStop = Mathf.Clamp(save.busNextStop, 0, WorldLocationCatalog.StopCount - 1);
                if (NextStop == CurrentStop) NextStop = WorldLocationCatalog.NextStop(CurrentStop);
                segmentProgress = Mathf.Clamp01(save.busSegmentProgress);
                IsAtStop = save.busAtStop;
                holdAtStopForPassenger = save.busDecisionPending;
                if (IsAtStop)
                {
                    segmentProgress = 0f;
                    SetPosition(StopPosition(CurrentStop));
                    dwellRemaining = holdAtStopForPassenger ? float.MaxValue : dwellDuration;
                    SetDoors(true, false);
                }
                else
                {
                    SetPosition(RouteRootPosition(CurrentStop, NextStop, segmentProgress));
                    SetDoors(false, false);
                }
            }
            else
            {
                CurrentStop = 0;
                NextStop = WorldLocationCatalog.NextStop(CurrentStop);
                segmentProgress = 0f;
                IsAtStop = true;
                dwellRemaining = dwellDuration;
                SetPosition(StopPosition(CurrentStop));
                SetDoors(true, false);
            }
        }

        private Vector3 StopPosition(int stop)
        {
            return WorldLocationCatalog.BusStop(stop) - Vector3.up * 0.2f;
        }

        private Vector3 RouteRootPosition(int fromStop, int toStop, float progress)
        {
            return WorldLocationCatalog.RoutePosition(fromStop, toStop, progress) - Vector3.up * 0.2f;
        }

        private void InitializeAudio()
        {
            engineAudio = gameObject.AddComponent<AudioSource>();
            engineAudio.clip = ProceduralAmbientAudio.CreateBusEngine();
            engineAudio.loop = true;
            engineAudio.spatialBlend = 1f;
            engineAudio.minDistance = 9f;
            engineAudio.maxDistance = 70f;
            engineAudio.dopplerLevel = 0.15f;
            engineAudio.volume = 0.06f;
            engineAudio.Play();

            effectsAudio = gameObject.AddComponent<AudioSource>();
            effectsAudio.spatialBlend = 1f;
            effectsAudio.minDistance = 7f;
            effectsAudio.maxDistance = 45f;
            effectsAudio.dopplerLevel = 0f;
            doorClip = ProceduralAmbientAudio.CreateBusDoorHiss();
            brakeClip = ProceduralAmbientAudio.CreateBusBrake();
            chimeClip = ProceduralAmbientAudio.CreateTransitChime();
        }

        private void Update()
        {
            if (game == null) return;
            if (engineAudio != null)
            {
                float targetVolume = Time.timeScale <= 0f ? 0f : IsMoving ? 0.19f : 0.055f;
                engineAudio.volume = Mathf.MoveTowards(engineAudio.volume, targetVolume, Time.unscaledDeltaTime * 0.28f);
                engineAudio.pitch = IsMoving ? 0.88f + Mathf.Sin(Time.time * 0.16f) * 0.035f : 0.76f;
            }
            if (IsAtStop)
            {
                if (holdAtStopForPassenger || Time.timeScale <= 0f) return;
                dwellRemaining -= Time.deltaTime;
                if (dwellRemaining <= 0f) DepartStop();
                return;
            }

            float segmentLength = Mathf.Max(0.1f, WorldLocationCatalog.SegmentLength(CurrentStop, NextStop));
            segmentProgress = Mathf.Clamp01(segmentProgress + speed * Time.deltaTime / segmentLength);
            Vector3 nextPosition = RouteRootPosition(CurrentStop, NextStop, segmentProgress);
            float lookAheadT = Mathf.Min(1f, segmentProgress + 0.015f);
            Vector3 heading = RouteRootPosition(CurrentStop, NextStop, lookAheadT) - transform.position;
            heading.y = 0f;
            if (heading.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(heading), Time.deltaTime * 2.8f);
            SetPosition(nextPosition);
            if (segmentProgress >= 1f) ArriveAtStop(NextStop);
        }

        private void DepartStop()
        {
            if (!IsAtStop || holdAtStopForPassenger) return;
            SetDoors(false, true);
            IsAtStop = false;
            NextStop = WorldLocationCatalog.NextStop(CurrentStop);
            segmentProgress = 0f;
        }

        private void ArriveAtStop(int stop)
        {
            CurrentStop = Mathf.Clamp(stop, 0, WorldLocationCatalog.StopCount - 1);
            NextStop = WorldLocationCatalog.NextStop(CurrentStop);
            segmentProgress = 0f;
            IsAtStop = true;
            dwellRemaining = dwellDuration;
            SetPosition(StopPosition(CurrentStop));
            SetDoors(true, true);
            if (effectsAudio != null && brakeClip != null) effectsAudio.PlayOneShot(brakeClip, 0.55f);
            if (effectsAudio != null && chimeClip != null) effectsAudio.PlayOneShot(chimeClip, 0.45f);
            if (game != null) game.OnBusReachedStop(this, CurrentStop);
        }

        private void SetPosition(Vector3 position)
        {
            if (body != null) body.MovePosition(position);
            else transform.position = position;
        }

        private void SetDoors(bool open, bool playAudio)
        {
            if (DoorsOpen == open) return;
            DoorsOpen = open;
            if (doorAnimator != null) doorAnimator.SetOpen(open);
            if (playAudio && effectsAudio != null && doorClip != null) effectsAudio.PlayOneShot(doorClip, 0.55f);
        }

        public bool CanBoardAt(int stop)
        {
            return IsAtStop && DoorsOpen && CurrentStop == Mathf.Clamp(stop, 0, WorldLocationCatalog.StopCount - 1);
        }

        public void SetPassengerOnboard(bool onboard)
        {
            passengerOnboard = onboard;
        }

        public void ResumeAfterPassengerChoice()
        {
            holdAtStopForPassenger = false;
            if (IsAtStop) dwellRemaining = Mathf.Min(dwellRemaining, 1.6f);
        }

        public void HoldForPassengerChoice()
        {
            holdAtStopForPassenger = true;
            dwellRemaining = float.MaxValue;
        }

        public int[] GetReachableStops()
        {
            int first = IsAtStop ? WorldLocationCatalog.NextStop(CurrentStop) : NextStop;
            return new[] { first, WorldLocationCatalog.NextStop(first) };
        }

        public float GetDistanceToStop(int stop)
        {
            stop = Mathf.Clamp(stop, 0, WorldLocationCatalog.StopCount - 1);
            if (IsAtStop && CurrentStop == stop) return 0f;
            float distance = 0f;
            int cursor;
            if (IsAtStop) cursor = CurrentStop;
            else
            {
                distance += WorldLocationCatalog.SegmentLength(CurrentStop, NextStop) * (1f - segmentProgress);
                cursor = NextStop;
            }
            for (int i = 0; i < WorldLocationCatalog.StopCount; i++)
            {
                if (cursor == stop) return distance;
                int next = WorldLocationCatalog.NextStop(cursor);
                distance += WorldLocationCatalog.SegmentLength(cursor, next);
                cursor = next;
            }
            return distance;
        }

        public float GetEtaSeconds(int stop)
        {
            float distance = GetDistanceToStop(stop);
            float eta = distance / Mathf.Max(1f, speed);
            if (distance > 0.1f)
            {
                int intermediateStops = Mathf.Max(0, Mathf.CeilToInt(distance / 175f) - 1);
                eta += intermediateStops * dwellDuration;
            }
            else if (!IsAtStop) eta = 0f;
            return eta;
        }

        public void PlayAnnouncementChime()
        {
            // Cab announcement cue; it is also used for the stop approach notification.
            if (effectsAudio != null && chimeClip != null) effectsAudio.PlayOneShot(chimeClip, 0.42f);
        }

        public void CaptureSave(GameSave save)
        {
            if (save == null) return;
            save.busAtStop = IsAtStop;
            save.busNextStop = NextStop;
            save.busSegmentProgress = IsAtStop ? 0f : segmentProgress;
            save.busWorldX = transform.position.x;
            save.busWorldY = transform.position.y;
            save.busWorldZ = transform.position.z;
            if (passengerOnboard) save.currentBusStop = CurrentStop;
        }
    }

    public sealed class AmbientWalker : MonoBehaviour
    {
        public Vector3[] route;
        public float speed = 1.15f;
        private int waypoint;
        private ProceduralAvatar avatar;

        public void Initialize(Vector3[] path, int startIndex, int appearance)
        {
            route = path; waypoint = Mathf.Clamp(startIndex, 0, route.Length - 1);
            avatar = PlayerAvatarFactory.Build(transform, appearance % 4, appearance % 3, (appearance + 1) % 4, true);
        }

        private void Update()
        {
            if (route == null || route.Length == 0) return;
            Vector3 target = route[waypoint]; target.y = GameWorldGenerator.Height(target.x, target.z);
            Vector3 before = transform.position;
            transform.position = Vector3.MoveTowards(before, target, speed * Time.deltaTime);
            Vector3 direction = transform.position - before; direction.y = 0f;
            if (direction.sqrMagnitude > 0.002f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), Time.deltaTime * 4f);
            if (Vector3.Distance(transform.position, target) < 0.3f) waypoint = (waypoint + 1) % route.Length;
            if (avatar != null) avatar.Animate(direction.magnitude / Mathf.Max(Time.deltaTime, 0.001f), false);
        }
    }

    public static class WorldVehicleFactory
    {
        public static RideableVehicle Spawn(GameBootstrap game, Transform parent, VehicleRecord record, Vector3 position)
        {
            if (game == null || record == null) return null;
            bool car = record.vehicleType == "car";
            bool motorcycle = record.vehicleType == "motorcycle";
            GameObject root = new GameObject(string.IsNullOrEmpty(record.displayName) ? record.vehicleType : record.displayName);
            root.transform.SetParent(parent, true); root.transform.position = position;
            BoxCollider collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, car ? 0.40f : 0.45f, 0f);
            collider.size = car ? new Vector3(1.9f,0.85f,3.4f) : new Vector3(0.8f,0.95f,2.1f);
            Rigidbody body = root.AddComponent<Rigidbody>();
            body.mass = car ? 1100f : motorcycle ? 220f : 28f;
            body.linearDamping = 0.55f; body.angularDamping = 2.6f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.centerOfMass = new Vector3(0f,-0.2f,0f);
            if (!car) body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

            Color paint = car ? new Color(0.20f,0.35f,0.54f) : motorcycle ? new Color(0.56f,0.22f,0.17f) : new Color(0.18f,0.42f,0.29f);
            AddVisual(root.transform, "Chassis", PrimitiveType.Cube, new Vector3(0f,0.46f,0f), car ? new Vector3(1.8f,0.62f,3.1f) : new Vector3(0.34f,0.30f,1.45f), paint);
            if (car)
            {
                AddVisual(root.transform, "Cabin", PrimitiveType.Cube, new Vector3(0f,1.0f,-0.25f), new Vector3(1.42f,0.63f,1.42f), new Color(0.28f,0.42f,0.49f));
                AddVisual(root.transform, "Front bumper", PrimitiveType.Cube, new Vector3(0f,0.30f,1.63f), new Vector3(1.84f,0.17f,0.22f), new Color(0.22f,0.23f,0.22f));
                for (int x = -1; x <= 1; x += 2)
                    for (int z = -1; z <= 1; z += 2)
                        AddVisual(root.transform, "Road wheel", PrimitiveType.Cylinder, new Vector3(x*0.91f,0.20f,z*1.05f), new Vector3(0.34f,0.12f,0.34f), new Color(0.07f,0.08f,0.08f)).transform.localRotation = Quaternion.Euler(0f,0f,90f);
            }
            else
            {
                AddVisual(root.transform, "Seat", PrimitiveType.Cube, new Vector3(0f,0.82f,-0.30f), new Vector3(0.42f,0.15f,0.72f), new Color(0.12f,0.12f,0.11f));
                AddVisual(root.transform, motorcycle ? "Fuel tank" : "Handlebar", PrimitiveType.Sphere, new Vector3(0f,0.76f,0.40f), new Vector3(0.52f,0.36f,0.56f), paint);
                AddVisual(root.transform, "Front wheel", PrimitiveType.Cylinder, new Vector3(0f,0.35f,0.82f), new Vector3(0.33f,0.10f,0.33f), new Color(0.06f,0.07f,0.07f)).transform.localRotation = Quaternion.Euler(0f,0f,90f);
                AddVisual(root.transform, "Rear wheel", PrimitiveType.Cylinder, new Vector3(0f,0.35f,-0.82f), new Vector3(0.33f,0.10f,0.33f), new Color(0.06f,0.07f,0.07f)).transform.localRotation = Quaternion.Euler(0f,0f,90f);
                if (motorcycle) AddVisual(root.transform, "Headlamp", PrimitiveType.Sphere, new Vector3(0f,0.86f,0.83f), new Vector3(0.28f,0.23f,0.18f), new Color(1f,0.79f,0.40f));
            }
            SphereCollider interact = root.AddComponent<SphereCollider>(); interact.isTrigger = true; interact.radius = 1.8f;
            WorldInteractable action = root.AddComponent<WorldInteractable>(); action.kind = WorldInteractable.InteractionKind.Vehicle;
            action.title = record.displayName; action.description = "Press E to ride";
            RideableVehicle vehicle = root.AddComponent<RideableVehicle>(); vehicle.Initialize(game, record);
            return vehicle;
        }

        private static GameObject AddVisual(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Color color)
        {
            GameObject part = GameObject.CreatePrimitive(type); part.name = name; part.transform.SetParent(parent, false);
            part.transform.localPosition = position; part.transform.localScale = scale;
            Renderer renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = RuntimeMaterial.Create(color, 0.22f);
            Collider collider = part.GetComponent<Collider>(); if (collider != null) UnityEngine.Object.Destroy(collider);
            return part;
        }
    }

    public static class ProceduralAmbientAudio
    {
        public static AudioClip CreateWind()
        {
            const int sampleRate=22050;
            const int durationSeconds=12;
            float[] samples=new float[sampleRate*durationSeconds];
            System.Random random=new System.Random(9917);
            float low=0f;
            for(int i=0;i<samples.Length;i++)
            {
                float noise=(float)(random.NextDouble()*2.0-1.0);
                low=low*0.992f+noise*0.008f;
                float gust=0.62f+0.38f*Mathf.Sin(i/(float)sampleRate*0.31f);
                samples[i]=Mathf.Clamp((low*0.26f+noise*0.018f)*gust,-0.24f,0.24f);
            }
            AudioClip clip=AudioClip.Create("Ayeyarwady evening wind",samples.Length,1,sampleRate,false);
            clip.SetData(samples,0);
            return clip;
        }

        public static AudioClip CreateBusEngine()
        {
            const int sampleRate = 22050;
            const int seconds = 3;
            float[] samples = new float[sampleRate * seconds];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)sampleRate;
                float modulation = 0.82f + 0.18f * Mathf.Sin(t * 2.1f);
                samples[i] = modulation * (Mathf.Sin(t * Mathf.PI * 2f * 54f) * 0.10f + Mathf.Sin(t * Mathf.PI * 2f * 108f) * 0.035f);
            }
            AudioClip clip = AudioClip.Create("Bagan shuttle diesel idle", samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public static AudioClip CreateBusDoorHiss() { return CreateTransitTone("Bus door air hiss", 720f, 0.16f, 0.08f); }
        public static AudioClip CreateBusBrake() { return CreateTransitTone("Bus air brake", 190f, 0.24f, 0.12f); }
        public static AudioClip CreateTransitChime() { return CreateTransitTone("Transit stop chime", 880f, 0.18f, 0.075f); }

        private static AudioClip CreateTransitTone(string name, float frequency, float duration, float amplitude)
        {
            const int sampleRate = 22050;
            int length = Mathf.Max(1, Mathf.CeilToInt(sampleRate * duration));
            float[] samples = new float[length];
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)sampleRate;
                float envelope = Mathf.Sin(Mathf.PI * i / Mathf.Max(1, length - 1));
                float wave = Mathf.Sin(t * Mathf.PI * 2f * frequency);
                if (name == "Bus door air hiss") wave = Mathf.Sin(t * Mathf.PI * 2f * frequency) * 0.3f + Mathf.Sin(t * Mathf.PI * 2f * (frequency * 1.37f)) * 0.15f;
                if (name == "Bus air brake") wave = Mathf.Sin(t * Mathf.PI * 2f * frequency) * (0.6f + 0.4f * Mathf.Sin(t * 73f));
                if (name == "Transit stop chime" && t > duration * 0.45f) wave = Mathf.Sin(t * Mathf.PI * 2f * (frequency * 1.25f));
                samples[i] = wave * envelope * amplitude;
            }
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
