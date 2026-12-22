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
                new WorldMapLocation("garage", "Nyaung U Carriage Yard", "Horse carts", new Vector3(-30f, GameWorldGenerator.Height(-30f, -25f), -25f)),
                new WorldMapLocation("horse_stable", "Nyaung U Horse Stable", "Horse rentals", new Vector3(-46f, GameWorldGenerator.Height(-46f, -21f), -21f)),
                new WorldMapLocation("stop_village", "Nyaung U bus stop", "Bus", BusStop(0)),
                new WorldMapLocation("road_pagoda", "Walk-in sunset pagoda", "Landmark", new Vector3(-12f, GameWorldGenerator.Height(-12f,22f), 22f)),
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

    /// <summary>Slow, main-road carriage service for passengers riding a Bagan cart.</summary>
    public sealed class HorseCartRoute : MonoBehaviour
    {
        public GameBootstrap game;
        public bool IsStopped { get; private set; }

        private Rigidbody body;
        private Transform[] wheels;
        private HorseCartGait gait;
        private int fromStop;
        private int toStop = 1;
        private float progress;
        private float stopRemaining = 8f;
        private float laneOffset = 3.3f;
        private float routeSpeed = 4.4f;
        private bool serviceStarted;

        public void Initialize(GameBootstrap owner, Rigidbody rigidbody, Transform[] wheelPivots, HorseCartGait horseGait, bool publicService, float offset)
        {
            game = owner;
            body = rigidbody;
            wheels = wheelPivots;
            gait = horseGait;
            laneOffset = offset;
            serviceStarted = publicService;
            stopRemaining = publicService ? 8f : 0f;
            IsStopped = true;
            SetCartPose(WorldLocationCatalog.BusStop(0), DirectionAt(0, 1, 0f));
        }

        public void BeginPassengerTrip()
        {
            if (serviceStarted) return;
            serviceStarted = true;
            fromStop = 0;
            toStop = 1;
            progress = 0f;
            stopRemaining = 2.5f;
            IsStopped = true;
            SetCartPose(WorldLocationCatalog.BusStop(0), DirectionAt(fromStop, toStop, 0f));
        }

        private void FixedUpdate()
        {
            if (!serviceStarted) return;
            if (stopRemaining > 0f)
            {
                stopRemaining -= Time.fixedDeltaTime;
                IsStopped = true;
                if (gait != null) gait.SetTravelSpeed(0f);
                return;
            }

            IsStopped = false;
            float segmentLength = Mathf.Max(1f, WorldLocationCatalog.SegmentLength(fromStop, toStop));
            float step = routeSpeed * Time.fixedDeltaTime / segmentLength;
            progress = Mathf.Min(1f, progress + step);
            Vector3 routePoint = WorldLocationCatalog.RoutePosition(fromStop, toStop, progress);
            Vector3 direction = DirectionAt(fromStop, toStop, progress);
            SetCartPose(routePoint, direction);
            if (wheels != null)
            {
                float spin = routeSpeed * Time.fixedDeltaTime / 0.67f * Mathf.Rad2Deg;
                for (int i = 0; i < wheels.Length; i++) if (wheels[i] != null) wheels[i].Rotate(Vector3.right, spin, Space.Self);
            }
            if (gait != null) gait.SetTravelSpeed(routeSpeed);

            if (progress >= 1f)
            {
                fromStop = toStop;
                toStop = WorldLocationCatalog.NextStop(fromStop);
                progress = 0f;
                stopRemaining = 8f;
                IsStopped = true;
                if (gait != null) gait.SetTravelSpeed(0f);
                if (game != null && game.ActiveVehicle != null && game.ActiveVehicle.transform == transform && game.ActiveVehicle.occupied)
                    game.ShowNotice("Horse cart stopped at " + WorldLocationCatalog.StopName(fromStop) + ". Press E to get off, or wait for it to continue.", 5f);
            }
        }

        private Vector3 DirectionAt(int start, int end, float t)
        {
            float ahead = Mathf.Min(1f, t + 0.018f);
            Vector3 a = WorldLocationCatalog.RoutePosition(start, end, t);
            Vector3 b = WorldLocationCatalog.RoutePosition(start, end, ahead);
            if ((b - a).sqrMagnitude < 0.001f)
            {
                int next = WorldLocationCatalog.NextStop(end);
                b = WorldLocationCatalog.RoutePosition(end, next, 0.025f);
            }
            Vector3 direction = b - a;
            direction.y = 0f;
            return direction.sqrMagnitude > 0.001f ? direction.normalized : transform.forward;
        }

        private void SetCartPose(Vector3 roadPoint, Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f) direction = Vector3.forward;
            Quaternion rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            Vector3 offset = rotation * Vector3.right * laneOffset;
            Vector3 position = roadPoint + offset;
            position.y = GameWorldGenerator.GroundHeight(position.x, position.z) + 0.02f;
            if (body != null) body.MovePosition(position);
            else transform.position = position;
            transform.rotation = rotation;
        }
    }

    /// <summary>Measured, alternating four-beat gait for the harnessed horse.</summary>
    public sealed class HorseCartGait : MonoBehaviour
    {
        private Transform[] upperLegs;
        private float travelSpeed;
        private float phase;
        private bool galloping;

        public void Initialize(Transform[] legs) { upperLegs = legs; }
        public void SetTravelSpeed(float speed) { travelSpeed = speed; galloping = false; }
        public void SetTravelSpeed(float speed, bool run) { travelSpeed = speed; galloping = run; }

        private void Update()
        {
            phase += Time.deltaTime * (travelSpeed > 0.1f ? (galloping ? 8.5f : 5.2f) : 1.1f);
            if (upperLegs == null) return;
            float amount = travelSpeed > 0.1f ? (galloping ? 0.47f : 0.24f) : 0.012f;
            for (int i = 0; i < upperLegs.Length; i++)
            {
                if (upperLegs[i] == null) continue;
                float offset = galloping ? (i == 0 || i == 3 ? 0f : Mathf.PI * 0.77f) : (i == 0 || i == 3 ? 0f : Mathf.PI);
                float stride = Mathf.Sin(phase + offset) * amount;
                upperLegs[i].localRotation = Quaternion.Euler(stride * Mathf.Rad2Deg, galloping ? Mathf.Sin(phase * 0.5f + i) * 3f : 0f, 0f);
            }
        }
    }

    public sealed class RideableVehicle : MonoBehaviour
    {
        public GameBootstrap game;
        public VehicleRecord record;
        public string vehicleType = "bicycle";
        public bool occupied;
        public bool passengerOnly;
        public Transform passengerSeat;
        private HorseCartRoute horseCartRoute;
        private HorseCartGait horseGait;
        private bool horseMount;
        private int horseStyle;
        private float horseCurrentSpeed;
        private bool horseRunning;
        private Rigidbody body;
        private float acceleration = 25f;
        private float steering = 3.5f;
        private float topSpeed = 15f;

        public bool IsRidingHorse { get { return horseMount && occupied; } }
        public bool HorseIsRunning { get { return IsRidingHorse && horseRunning; } }

        public void Initialize(GameBootstrap owner, VehicleRecord vehicle)
        {
            game = owner; record = vehicle; vehicleType = vehicle.vehicleType;
            passengerOnly = vehicleType == "horse_cart";
            horseMount = vehicleType.StartsWith("riding_horse_");
            horseCartRoute = GetComponent<HorseCartRoute>();
            body = GetComponent<Rigidbody>();
            if (horseMount)
            {
                int.TryParse(vehicleType.Substring("riding_horse_".Length), out horseStyle);
                horseStyle = Mathf.Clamp(horseStyle, 0, 2);
                topSpeed = 5.8f + horseStyle * 0.55f;
                acceleration = 4.2f;
                horseGait = GetComponentInChildren<HorseCartGait>();
            }
            else if (vehicleType == "motorcycle") { acceleration = 40f; steering = 2.8f; topSpeed = 28f; }
            else if (vehicleType == "car") { acceleration = 55f; steering = 1.8f; topSpeed = 38f; }
            else { acceleration = 18f; steering = 4.5f; topSpeed = 12f; }
        }

        private void Update()
        {
            if (!occupied || game == null || !game.CanControl || passengerOnly || (body == null && !horseMount)) return;
            Vector2 touchMove = game.TouchControls != null ? game.TouchControls.MovementInput : Vector2.zero;
            float throttle = Mathf.Clamp(Input.GetAxisRaw("Vertical") + touchMove.y, -1f, 1f);
            float turn = Mathf.Clamp(Input.GetAxisRaw("Horizontal") + touchMove.x, -1f, 1f);
            if (horseMount)
            {
                bool galloping = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ||
                    (game.TouchControls != null && game.TouchControls.RunHeld);
                bool paceChanged = horseRunning != galloping;
                horseRunning = galloping;
                if (paceChanged && Mathf.Abs(throttle) > 0.05f)
                    game.ShowNotice(galloping ? "Horse speed: gallop. Release Run to return to a walk." : "Horse speed: walk.");
                if (Mathf.Abs(turn) > 0.025f)
                    transform.Rotate(0f, turn * (galloping ? 76f : 58f) * Time.deltaTime, 0f, Space.Self);
                float pace = galloping ? topSpeed : 2.35f + horseStyle * 0.18f;
                float targetSpeed = Mathf.Abs(throttle) * pace;
                horseCurrentSpeed = Mathf.MoveTowards(horseCurrentSpeed, targetSpeed, acceleration * Time.deltaTime);
                float speed = horseCurrentSpeed;
                if (Mathf.Abs(throttle) > 0.02f && speed > 0.1f)
                {
                    Vector3 direction = transform.forward * Mathf.Sign(throttle);
                    float step = speed * Time.deltaTime;
                    RaycastHit[] hits = Physics.SphereCastAll(transform.position + Vector3.up * 1.0f, 0.42f, direction, step + 0.28f, ~0, QueryTriggerInteraction.Ignore);
                    bool blocked = false;
                    for (int i = 0; i < hits.Length; i++)
                    {
                        Transform hit = hits[i].transform;
                        if (hit == transform || hit.IsChildOf(transform) || hit == game.Player.transform || hit.IsChildOf(game.Player.transform)) continue;
                        blocked = true;
                        break;
                    }
                    if (!blocked)
                    {
                        Vector3 position = transform.position + direction * step;
                        position = GameWorldGenerator.ClampToWorldBounds(position);
                        position.y = GameWorldGenerator.GroundHeight(position.x, position.z) + 0.02f;
                        transform.position = position;
                    }
                }
                if (horseGait != null) horseGait.SetTravelSpeed(throttle * speed, galloping && speed > 0.25f);
                if (Input.GetKeyDown(KeyCode.E) || (game.TouchControls != null && game.TouchControls.Consume(MobileTouchControls.Action.Interact)))
                    Exit();
                return;
            }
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
            Vector3 boundedPosition = GameWorldGenerator.ClampToWorldBounds(body.position);
            if ((boundedPosition - body.position).sqrMagnitude > 0.001f)
            {
                boundedPosition.y = GameWorldGenerator.GroundHeight(boundedPosition.x, boundedPosition.z) + 0.02f;
                body.position = boundedPosition;
                body.linearVelocity = Vector3.zero;
            }
            if (Input.GetKeyDown(KeyCode.E)) Exit();
        }

        public void Enter()
        {
            if (game == null || game.Player == null) return;
            if (Vector3.Distance(transform.position, game.Player.transform.position) > 4.5f)
            { game.ShowNotice("Move closer to the vehicle."); return; }
            if (occupied) return;
            if (passengerOnly && horseCartRoute != null && !horseCartRoute.IsStopped)
            { game.ShowNotice("Wait beside the Bagan cart until the horse stops."); return; }
            occupied = true;
            if (passengerOnly && horseCartRoute != null) horseCartRoute.BeginPassengerTrip();
            game.BeginVehicleRide(this);
            game.ShowNotice(passengerOnly ? "Passenger aboard the Bagan horse cart. Look around freely; press E to get off at a stop." :
                horseMount ? "Horse mounted. Use W / S or the joystick to walk; hold Shift or tap Gallop to run. E dismounts." :
                "W / S accelerate and reverse • A / D steer • Space brake • E exit");
        }

        public void Exit()
        {
            if (!occupied || game == null) return;
            if (passengerOnly && horseCartRoute != null && !horseCartRoute.IsStopped)
            { game.ShowNotice("Please stay seated until the horse cart stops at the next village."); return; }
            occupied = false;
            horseRunning = false;
            horseCurrentSpeed = 0f;
            if (horseGait != null) horseGait.SetTravelSpeed(0f, false);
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
        private static readonly Material[] horseCoatVariants = new Material[3];

        public static RideableVehicle Spawn(GameBootstrap game, Transform parent, VehicleRecord record, Vector3 position)
        {
            if (game == null || record == null) return null;
            // Existing saves used the car record. Keep it compatible while rendering it as the requested Bagan carriage.
            if (record.vehicleType == "car")
            {
                record.vehicleType = "horse_cart";
                record.displayName = "Bagan Burmese horse cart";
            }
            if (record.vehicleType == "horse_cart") return SpawnHorseCart(game, parent, record, position);
            if (record.vehicleType.StartsWith("riding_horse_")) return SpawnRidingHorse(game, parent, record, position);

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

        private static RideableVehicle SpawnHorseCart(GameBootstrap game, Transform parent, VehicleRecord record, Vector3 position)
        {
            GameObject root = new GameObject(string.IsNullOrEmpty(record.displayName) ? "Bagan Burmese horse cart" : record.displayName);
            root.transform.SetParent(parent, true);
            root.transform.position = position;

            BoxCollider bodyCollider = root.AddComponent<BoxCollider>();
            bodyCollider.center = new Vector3(0f, 1.05f, -0.12f);
            bodyCollider.size = new Vector3(2.25f, 2.55f, 3.65f);
            Rigidbody body = root.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            HorseCartBuild built = BuildBurmeseCart(root.transform);
            SphereCollider boardingRange = root.AddComponent<SphereCollider>();
            boardingRange.isTrigger = true;
            boardingRange.center = new Vector3(0f, 1.15f, -0.15f);
            boardingRange.radius = 2.45f;
            WorldInteractable action = root.AddComponent<WorldInteractable>();
            action.kind = WorldInteractable.InteractionKind.Vehicle;
            action.title = "Bagan horse cart";
            action.description = "Board as a passenger when the cart is stopped";

            HorseCartRoute route = root.AddComponent<HorseCartRoute>();
            bool publicService = record.vehicleId == "public_bagan_horse_cart";
            float laneOffset = publicService ? 3.35f : 6.55f;
            route.Initialize(game, body, built.wheels, built.gait, publicService, laneOffset);
            RideableVehicle vehicle = root.AddComponent<RideableVehicle>();
            vehicle.passengerSeat = built.passengerSeat;
            vehicle.Initialize(game, record);
            return vehicle;
        }

        public static void CreateHorsePreview(Transform parent, Vector3 localPosition, int style)
        {
            style = Mathf.Clamp(style, 0, 2);
            GameObject preview = new GameObject(style == 0 ? "Chestnut stable horse" : style == 1 ? "Dark bay stable horse" : "Pinto stable horse");
            preview.transform.SetParent(parent, false);
            preview.transform.localPosition = localPosition;
            Color coat, light, mane;
            HorseColors(style, out coat, out light, out mane);
            BuildBayHorse(preview.transform, coat, light, mane, new Color(0.19f,0.075f,0.04f), new Color(0.56f,0.36f,0.13f), style, Vector3.zero, false);
        }

        private static RideableVehicle SpawnRidingHorse(GameBootstrap game, Transform parent, VehicleRecord record, Vector3 position)
        {
            int style = 0;
            int.TryParse(record.vehicleType.Substring("riding_horse_".Length), out style);
            style = Mathf.Clamp(style, 0, 2);
            GameObject root = new GameObject(string.IsNullOrEmpty(record.displayName) ? "Rented Bagan riding horse" : record.displayName);
            root.transform.SetParent(parent, true);
            root.transform.position = position;
            SphereCollider interactionRange = root.AddComponent<SphereCollider>();
            interactionRange.isTrigger = true;
            interactionRange.center = new Vector3(0f, 1.05f, 0.45f);
            interactionRange.radius = 2.2f;
            WorldInteractable action = root.AddComponent<WorldInteractable>();
            action.kind = WorldInteractable.InteractionKind.Vehicle;
            action.title = record.displayName;
            action.description = "Press E or tap Interact to mount";

            Color coat, light, mane;
            HorseColors(style, out coat, out light, out mane);
            BuildBayHorse(root.transform, coat, light, mane, new Color(0.19f,0.075f,0.04f), new Color(0.56f,0.36f,0.13f), style, Vector3.zero, false);
            Transform horse = root.transform.Find("Bay horse • Bagan cart harness");
            if (horse != null) BuildRidingTack(horse);
            Transform seat = new GameObject("Riding saddle seat").transform;
            seat.SetParent(root.transform, false);
            seat.localPosition = new Vector3(0f, 1.68f, -0.15f);
            seat.localRotation = Quaternion.identity;
            RideableVehicle vehicle = root.AddComponent<RideableVehicle>();
            vehicle.passengerSeat = seat;
            vehicle.Initialize(game, record);
            return vehicle;
        }

        private static void HorseColors(int style, out Color coat, out Color light, out Color mane)
        {
            if (style == 1)
            {
                coat = new Color(0.16f,0.10f,0.075f); light = new Color(0.31f,0.20f,0.14f); mane = new Color(0.045f,0.034f,0.029f);
            }
            else if (style == 2)
            {
                coat = new Color(0.72f,0.67f,0.56f); light = new Color(0.87f,0.81f,0.68f); mane = new Color(0.13f,0.085f,0.067f);
            }
            else
            {
                coat = new Color(0.49f,0.16f,0.055f); light = new Color(0.67f,0.25f,0.075f); mane = new Color(0.075f,0.037f,0.025f);
            }
        }

        private sealed class HorseCartBuild
        {
            public Transform passengerSeat;
            public Transform[] wheels;
            public HorseCartGait gait;
        }

        /// <summary>Build a detailed lacquered passenger carriage and a harnessed bay horse.</summary>
        private static HorseCartBuild BuildBurmeseCart(Transform root)
        {
            Color lacquer = new Color(0.55f, 0.075f, 0.055f);
            Color lacquerLight = new Color(0.72f, 0.15f, 0.075f);
            Color teak = new Color(0.25f, 0.105f, 0.055f);
            Color polishedTeak = new Color(0.40f, 0.20f, 0.085f);
            Color gold = new Color(0.82f, 0.55f, 0.17f);
            Color brass = new Color(0.54f, 0.36f, 0.13f);
            Color canvas = new Color(0.34f, 0.045f, 0.04f);
            Color canvasTrim = new Color(0.82f, 0.62f, 0.31f);
            Color upholstery = new Color(0.42f, 0.055f, 0.07f);
            Color horseCoat = new Color(0.37f, 0.12f, 0.055f);
            Color horseLight = new Color(0.50f, 0.20f, 0.085f);
            Color horseDark = new Color(0.105f, 0.055f, 0.04f);

            // Open passenger body: real plank proportions, lacquered panels and brass joinery.
            AddVisual(root, "Carved teak floor", PrimitiveType.Cube, new Vector3(0f, 0.61f, -0.18f), new Vector3(1.72f, 0.16f, 2.15f), teak);
            for (int plank = -3; plank <= 3; plank++)
                AddVisual(root, "Hand-fitted floor board", PrimitiveType.Cube, new Vector3(plank * 0.235f, 0.704f, -0.18f), new Vector3(0.018f, 0.012f, 2.02f), polishedTeak);
            for (int side = -1; side <= 1; side += 2)
            {
                AddVisual(root, "Painted carriage side panel", PrimitiveType.Cube, new Vector3(side * 0.84f, 0.97f, -0.22f), new Vector3(0.13f, 0.55f, 1.97f), lacquer);
                AddVisual(root, "Gold waistline inlay", PrimitiveType.Cube, new Vector3(side * 0.916f, 1.12f, -0.22f), new Vector3(0.018f, 0.035f, 1.80f), gold);
                AddVisual(root, "Lower lacquered panel", PrimitiveType.Cube, new Vector3(side * 0.90f, 0.77f, -0.22f), new Vector3(0.055f, 0.19f, 1.65f), lacquerLight);
                for (int stud = -2; stud <= 2; stud++)
                    AddVisual(root, "Brass panel stud", PrimitiveType.Sphere, new Vector3(side * 0.935f, 0.95f, stud * 0.32f - 0.22f), new Vector3(0.052f, 0.052f, 0.052f), brass);
                AddVisual(root, "Rear carved rail", PrimitiveType.Cube, new Vector3(side * 0.75f, 1.22f, -1.22f), new Vector3(0.16f, 0.12f, 0.22f), polishedTeak);
                AddVisual(root, "Canopy upright", PrimitiveType.Cylinder, new Vector3(side * 0.79f, 1.80f, -0.72f), new Vector3(0.075f, 0.66f, 0.075f), polishedTeak);
                AddVisual(root, "Canopy front upright", PrimitiveType.Cylinder, new Vector3(side * 0.79f, 1.78f, 0.43f), new Vector3(0.07f, 0.64f, 0.07f), polishedTeak);
            }
            AddVisual(root, "Rear seat back timber", PrimitiveType.Cube, new Vector3(0f, 1.16f, -1.12f), new Vector3(1.47f, 0.55f, 0.14f), polishedTeak);
            AddVisual(root, "Seat back upholstery", PrimitiveType.Cube, new Vector3(0f, 1.18f, -1.025f), new Vector3(1.31f, 0.39f, 0.065f), upholstery);
            AddVisual(root, "Passenger bench cushion", PrimitiveType.Cube, new Vector3(0f, 0.94f, -0.43f), new Vector3(1.42f, 0.19f, 0.70f), upholstery);
            AddVisual(root, "Gold piping along seat", PrimitiveType.Cube, new Vector3(0f, 1.035f, -0.78f), new Vector3(1.40f, 0.027f, 0.026f), gold);
            for (int tuft = -3; tuft <= 3; tuft++)
                AddVisual(root, "Seat upholstery tuft", PrimitiveType.Sphere, new Vector3(tuft * 0.19f, 1.045f, -0.45f), new Vector3(0.038f, 0.025f, 0.038f), canvasTrim);

            // Teak shafts and bridle traces visibly connect the animal to the carriage.
            AddBar(root, "Left carriage shaft", new Vector3(-0.67f, 0.80f, 0.25f), new Vector3(-0.57f, 0.89f, 2.63f), 0.068f, polishedTeak);
            AddBar(root, "Right carriage shaft", new Vector3(0.67f, 0.80f, 0.25f), new Vector3(0.57f, 0.89f, 2.63f), 0.068f, polishedTeak);
            AddBar(root, "Driver foot rail", new Vector3(-0.52f, 0.70f, 0.78f), new Vector3(0.52f, 0.70f, 0.78f), 0.045f, brass);

            Transform leftWheel = BuildSpokedWheel(root, -1.08f, -0.28f, teak, polishedTeak, gold, horseDark);
            Transform rightWheel = BuildSpokedWheel(root, 1.08f, -0.28f, teak, polishedTeak, gold, horseDark);
            // Small front support wheels and axle details give the carriage believable running gear.
            AddBar(root, "Forged rear axle", new Vector3(-1.03f, 0.74f, -0.28f), new Vector3(1.03f, 0.74f, -0.28f), 0.075f, horseDark);
            AddVisual(root, "Axle brass cap left", PrimitiveType.Sphere, new Vector3(-1.14f, 0.74f, -0.28f), new Vector3(0.18f, 0.18f, 0.18f), gold);
            AddVisual(root, "Axle brass cap right", PrimitiveType.Sphere, new Vector3(1.14f, 0.74f, -0.28f), new Vector3(0.18f, 0.18f, 0.18f), gold);

            // Canopy: curved fabric roof with stitched channels and a scalloped valance.
            GameObject canopy = new GameObject("Arched red woven canopy"); canopy.transform.SetParent(root, false);
            Mesh canopyMesh = BuildCanopyMesh();
            MeshFilter canopyFilter = canopy.AddComponent<MeshFilter>(); canopyFilter.sharedMesh = canopyMesh;
            canopy.AddComponent<MeshRenderer>().sharedMaterial = RuntimeMaterial.Create(canvas, 0.08f);
            AddCanopyBow(root, 0.47f, polishedTeak);
            AddCanopyBow(root, -1.37f, polishedTeak);
            AddVisual(root, "Gold canopy edge piping", PrimitiveType.Cube, new Vector3(0f, 2.09f, 0.53f), new Vector3(1.80f, 0.07f, 0.12f), canvasTrim);
            AddVisual(root, "Rear canopy valance", PrimitiveType.Cube, new Vector3(0f, 1.97f, -1.39f), new Vector3(1.82f, 0.30f, 0.08f), canvas);
            AddVisual(root, "Rear valance gold hem", PrimitiveType.Cube, new Vector3(0f, 1.81f, -1.445f), new Vector3(1.80f, 0.035f, 0.035f), canvasTrim);
            for (int pleat = -4; pleat <= 4; pleat++)
            {
                float x = pleat * 0.19f;
                AddVisual(root, "Canopy stitched seam", PrimitiveType.Cube, new Vector3(x, 2.46f + 0.18f * (1f - Mathf.Abs(x)), -0.42f), new Vector3(0.018f, 0.025f, 1.58f), lacquerLight);
            }

            // Human driver in traditional travel clothes, seated on the front bench.
            GameObject driver = new GameObject("Burmese cart driver"); driver.transform.SetParent(root, false);
            driver.transform.localPosition = new Vector3(0f, 0.77f, 1.12f);
            driver.transform.localRotation = Quaternion.identity;
            ProceduralAvatar driverAvatar = PlayerAvatarFactory.Build(driver.transform, 2, 0, 1, true);
            if (driverAvatar != null) driverAvatar.SetSeated(true);
            driver.AddComponent<SeatedBusCharacter>();

            Transform passengerSeat = new GameObject("Passenger sitting position").transform;
            passengerSeat.SetParent(root, false);
            passengerSeat.localPosition = new Vector3(0f, 0.71f, -0.43f);
            passengerSeat.localRotation = Quaternion.identity;

            HorseCartGait gait = BuildBayHorse(root, horseCoat, horseLight, horseDark, brass, gold);
            return new HorseCartBuild { passengerSeat = passengerSeat, wheels = new[] { leftWheel, rightWheel }, gait = gait };
        }

        private static HorseCartGait BuildBayHorse(Transform root, Color coat, Color coatLight, Color dark, Color harness, Color brass, int style = 0, Vector3? localPosition = null, bool cartHarness = true)
        {
            Transform horse = new GameObject("Bay horse • Bagan cart harness").transform;
            horse.SetParent(root, false);
            horse.localPosition = localPosition ?? new Vector3(0f, 0f, 2.55f);
            Material horseSurface = HorseCoat(style);
            AddSmoothHorseMesh(horse, "Continuous horse barrel and shoulder", BuildHorseBarrel(), Vector3.zero, horseSurface);
            AddSmoothHorseMesh(horse, "Muscular sloped horse neck", BuildHorseNeck(), Vector3.zero, horseSurface);
            AddHorseVisual(horse, "Throat", PrimitiveType.Sphere, new Vector3(0f, 1.75f, 1.42f), new Vector3(0.34f, 0.43f, 0.43f), coat, horseSurface);
            AddHorseVisual(horse, "Horse poll", PrimitiveType.Sphere, new Vector3(0f, 2.24f, 1.55f), new Vector3(0.38f, 0.40f, 0.43f), coatLight, horseSurface);
            AddVisual(horse, "Long bay muzzle", PrimitiveType.Capsule, new Vector3(0f, 2.02f, 1.88f), new Vector3(0.26f, 0.43f, 0.32f), new Color(0.29f, 0.105f, 0.055f)).transform.localRotation = Quaternion.Euler(70f, 0f, 0f);
            AddVisual(horse, "Soft muzzle", PrimitiveType.Sphere, new Vector3(0f, 1.90f, 2.08f), new Vector3(0.27f, 0.20f, 0.23f), new Color(0.25f, 0.095f, 0.07f));
            AddVisual(horse, "Lower jaw", PrimitiveType.Sphere, new Vector3(0f, 1.83f, 1.97f), new Vector3(0.23f, 0.16f, 0.27f), coat);
            for (int side = -1; side <= 1; side += 2)
            {
                AddVisual(horse, "Expressive dark eye", PrimitiveType.Sphere, new Vector3(side * 0.292f, 2.22f, 1.65f), new Vector3(0.071f, 0.082f, 0.075f), new Color(0.075f, 0.039f, 0.024f));
                AddVisual(horse, "Eye catchlight", PrimitiveType.Sphere, new Vector3(side * 0.348f, 2.25f, 1.69f), new Vector3(0.016f, 0.020f, 0.018f), new Color(0.83f, 0.70f, 0.50f));
                AddVisual(horse, "Nostril", PrimitiveType.Sphere, new Vector3(side * 0.14f, 1.96f, 2.27f), new Vector3(0.06f, 0.055f, 0.045f), dark);
                AddHorseVisual(horse, "Pointed ear", PrimitiveType.Capsule, new Vector3(side * 0.20f, 2.54f, 1.50f), new Vector3(0.13f, 0.31f, 0.13f), coat, horseSurface).transform.localRotation = Quaternion.Euler(-20f, 0f, side * 12f);
                AddVisual(horse, "Ear inner", PrimitiveType.Cube, new Vector3(side * 0.20f, 2.56f, 1.56f), new Vector3(0.045f, 0.16f, 0.035f), new Color(0.37f, 0.11f, 0.09f));
                AddBar(horse, "Leather bridle cheek strap", new Vector3(side * 0.34f, 2.37f, 1.48f), new Vector3(side * 0.27f, 1.96f, 2.0f), 0.027f, dark);
                if (cartHarness) AddVisual(horse, "Brass harness bell", PrimitiveType.Sphere, new Vector3(side * 0.45f, 1.08f, 1.04f), new Vector3(0.12f, 0.15f, 0.12f), brass);
            }
            // Flowing forelock and mane: layered dark strands follow the neck's crest.
            AddHorseVisual(horse, "Forelock", PrimitiveType.Sphere, new Vector3(0f, 2.48f, 1.51f), new Vector3(0.36f, 0.18f, 0.39f), dark, horseSurface);
            for (int strand = 0; strand < 5; strand++)
            {
                float x = (strand - 2) * 0.07f;
                AddCurvedBar(horse, "Flowing mane strand", new Vector3(x, 2.40f, 1.43f),
                    new Vector3(x * 1.7f, 2.01f, 1.34f), new Vector3(x * 1.45f, 1.55f, 1.22f), 4, 0.022f, dark);
            }
            AddCurvedBar(horse, "Tail bone", new Vector3(0f, 1.55f, -0.94f), new Vector3(0f, 1.05f, -1.20f), new Vector3(0f, 0.68f, -1.42f), 5, 0.075f, dark);
            for (int strand = -2; strand <= 2; strand++)
                AddCurvedBar(horse, "Tail hair", new Vector3(strand * 0.035f, 0.87f, -1.24f),
                    new Vector3(strand * 0.06f, 0.54f, -1.39f), new Vector3(strand * 0.09f, 0.26f, -1.53f), 3, 0.018f, dark);

            // Harness and red travel tassels, with steel rings at the traces.
            AddBar(horse, "Headstall brow band", new Vector3(-0.30f, 2.36f, 1.68f), new Vector3(0.30f, 2.36f, 1.68f), 0.035f, harness);
            if (cartHarness)
            {
                AddVisual(horse, "Padded leather collar", PrimitiveType.Capsule, new Vector3(0f, 1.30f, 0.94f), new Vector3(0.55f, 0.19f, 0.22f), new Color(0.19f, 0.075f, 0.04f)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                AddBar(horse, "Breast strap", new Vector3(-0.46f, 1.32f, 1.00f), new Vector3(0.46f, 1.32f, 1.00f), 0.055f, harness);
                AddBar(horse, "Belly harness", new Vector3(-0.40f, 0.89f, 0.23f), new Vector3(0.40f, 0.89f, 0.23f), 0.043f, harness);
                for (int side = -1; side <= 1; side += 2)
                {
                    AddBar(horse, "Rein to driver", new Vector3(side * 0.26f, 2.00f, 1.95f), new Vector3(side * 0.32f, 1.18f, 0.83f), 0.018f, new Color(0.16f, 0.055f, 0.032f));
                    AddBar(horse, "Longitudinal harness trace", new Vector3(side * 0.45f, 1.02f, 0.97f), new Vector3(side * 0.56f, 0.90f, 2.78f), 0.035f, harness);
                    AddVisual(horse, "Harness brass ring", PrimitiveType.Cylinder, new Vector3(side * 0.48f, 1.01f, 1.12f), new Vector3(0.13f, 0.025f, 0.13f), brass).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                }
            }

            Transform[] legs = new Transform[4];
            for (int leg = 0; leg < 4; leg++)
            {
                Transform pivot = new GameObject(leg < 2 ? "Foreleg gait pivot" : "Hindleg gait pivot").transform;
                pivot.SetParent(horse, false);
                pivot.localPosition = new Vector3((leg % 2 == 0 ? -0.36f : 0.36f), 0.92f, leg < 2 ? 0.73f : -0.56f);
                legs[leg] = pivot;
                Vector3 lower = leg < 2 ? new Vector3(0f, -0.38f, 0.07f) : new Vector3(0f, -0.36f, -0.02f);
                AddHorseVisual(pivot, "Slender upper leg", PrimitiveType.Capsule, new Vector3(0f, -0.35f, 0f), new Vector3(leg < 2 ? 0.145f : 0.17f, 0.41f, leg < 2 ? 0.145f : 0.17f), coat, horseSurface);
                AddHorseVisual(pivot, "Tapered lower leg", PrimitiveType.Capsule, lower, new Vector3(0.095f, 0.34f, 0.095f), coatLight, horseSurface);
                AddVisual(pivot, "Rounded dark hoof", PrimitiveType.Sphere, new Vector3(0f, -0.82f, 0.08f), new Vector3(0.20f, 0.105f, 0.25f), dark);
            }
            HorseCartGait gait = horse.gameObject.AddComponent<HorseCartGait>();
            gait.Initialize(legs);
            return gait;
        }

        private static void BuildRidingTack(Transform horse)
        {
            Color blanket = new Color(0.37f, 0.075f, 0.045f);
            Color leather = new Color(0.13f, 0.065f, 0.038f);
            Color brass = new Color(0.47f, 0.31f, 0.12f);
            AddVisual(horse, "Woven saddle blanket", PrimitiveType.Sphere, new Vector3(0f, 1.72f, -0.12f), new Vector3(0.57f, 0.105f, 0.88f), blanket);
            AddVisual(horse, "Leather saddle", PrimitiveType.Sphere, new Vector3(0f, 1.80f, -0.12f), new Vector3(0.47f, 0.13f, 0.59f), leather);
            AddVisual(horse, "Padded saddle seat", PrimitiveType.Sphere, new Vector3(0f, 1.89f, -0.12f), new Vector3(0.39f, 0.085f, 0.35f), new Color(0.20f, 0.105f, 0.055f));
            AddVisual(horse, "Saddle pommel", PrimitiveType.Sphere, new Vector3(0f, 1.93f, 0.18f), new Vector3(0.20f, 0.13f, 0.16f), leather);
            AddVisual(horse, "Saddle cantle", PrimitiveType.Sphere, new Vector3(0f, 1.92f, -0.42f), new Vector3(0.22f, 0.12f, 0.13f), leather);
            for (int side = -1; side <= 1; side += 2)
            {
                AddBar(horse, "Stirrup leather", new Vector3(side * 0.38f, 1.76f, -0.12f), new Vector3(side * 0.43f, 1.00f, -0.26f), 0.025f, leather);
                AddBar(horse, "Iron stirrup", new Vector3(side * 0.43f, 1.00f, -0.26f), new Vector3(side * 0.43f, 0.92f, -0.12f), 0.025f, brass);
                AddBar(horse, "Rein held by rider", new Vector3(side * 0.26f, 2.00f, 1.95f),
                    new Vector3(side * 0.29f, 2.56f, 0.18f), 0.012f, leather);
            }
        }

        private static void AddCurvedBar(Transform parent, string name, Vector3 start, Vector3 control, Vector3 end,
            int segments, float radius, Color color)
        {
            Vector3 previous = start;
            for (int i = 1; i <= segments; i++)
            {
                float t = i / (float)segments;
                float oneMinus = 1f - t;
                Vector3 next = oneMinus * oneMinus * start + 2f * oneMinus * t * control + t * t * end;
                AddBar(parent, name, previous, next, radius, color);
                previous = next;
            }
        }

        private static GameObject AddHorseVisual(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Color color, Material coatMaterial)
        {
            GameObject part = AddVisual(parent, name, type, position, scale, color);
            part.GetComponent<Renderer>().sharedMaterial = coatMaterial;
            return part;
        }

        private static void AddSmoothHorseMesh(Transform parent, string name, Mesh mesh, Vector3 position, Material material)
        {
            GameObject part = new GameObject(name); part.transform.SetParent(parent, false); part.transform.localPosition = position;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static Mesh BuildHorseBarrel()
        {
            float[] z = { -0.98f, -0.88f, -0.68f, -0.38f, 0.00f, 0.34f, 0.65f, 0.92f, 1.12f, 1.22f };
            float[] rx = { 0.08f, 0.27f, 0.43f, 0.52f, 0.55f, 0.54f, 0.48f, 0.39f, 0.28f, 0.08f };
            float[] ry = { 0.10f, 0.38f, 0.53f, 0.60f, 0.62f, 0.59f, 0.57f, 0.52f, 0.39f, 0.12f };
            return BuildBodyRings("Bay horse barrel", z, rx, ry, 1.18f, 32);
        }

        private static Mesh BuildHorseNeck()
        {
            Vector3[] centers = {
                new Vector3(0f, 1.43f, 0.72f), new Vector3(0f, 1.63f, 0.94f),
                new Vector3(0f, 1.84f, 1.16f), new Vector3(0f, 2.06f, 1.36f),
                new Vector3(0f, 2.22f, 1.50f), new Vector3(0f, 2.28f, 1.56f)
            };
            float[] rx = { 0.39f, 0.36f, 0.32f, 0.29f, 0.27f, 0.20f };
            float[] ry = { 0.31f, 0.32f, 0.31f, 0.29f, 0.27f, 0.20f };
            return BuildPathRings("Bay horse curved neck", centers, rx, ry, 28);
        }

        private static Mesh BuildBodyRings(string name, float[] z, float[] rx, float[] ry, float centerY, int segments)
        {
            Vector3[] centers = new Vector3[z.Length];
            for (int i = 0; i < z.Length; i++) centers[i] = new Vector3(0f, centerY, z[i]);
            return BuildPathRings(name, centers, rx, ry, segments);
        }

        private static Mesh BuildPathRings(string name, Vector3[] centers, float[] rx, float[] ry, int segments)
        {
            int rings = centers.Length;
            Vector3[] vertices = new Vector3[rings * (segments + 1)];
            Vector2[] uv = new Vector2[vertices.Length];
            int[] triangles = new int[(rings - 1) * segments * 6];
            for (int ring = 0; ring < rings; ring++)
            {
                Vector3 tangent = ring == rings - 1 ? (centers[ring] - centers[ring - 1]).normalized : (centers[ring + 1] - centers[ring]).normalized;
                Vector3 side = Vector3.right;
                Vector3 up = Vector3.Cross(tangent, side).normalized;
                for (int s = 0; s <= segments; s++)
                {
                    float angle = s * Mathf.PI * 2f / segments;
                    int index = ring * (segments + 1) + s;
                    vertices[index] = centers[ring] + side * (Mathf.Cos(angle) * rx[ring]) + up * (Mathf.Sin(angle) * ry[ring]);
                    uv[index] = new Vector2(s / (float)segments, ring / (float)(rings - 1));
                    if (ring < rings - 1 && s < segments)
                    {
                        int t = (ring * segments + s) * 6;
                        int nextRing = index + segments + 1;
                        triangles[t] = index; triangles[t + 1] = index + 1; triangles[t + 2] = nextRing;
                        triangles[t + 3] = index + 1; triangles[t + 4] = nextRing + 1; triangles[t + 5] = nextRing;
                    }
                }
            }
            Mesh mesh = new Mesh { name = name };
            mesh.vertices = vertices; mesh.uv = uv; mesh.triangles = triangles; mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        private static Material HorseCoat(int style)
        {
            style = Mathf.Clamp(style, 0, 2);
            if (horseCoatVariants[style] != null) return horseCoatVariants[style];
            Texture2D texture = new Texture2D(256, 256, TextureFormat.RGBA32, true);
            string[] labels = { "Chestnut", "Dark bay", "Pinto" };
            texture.name = labels[style] + " coat • fine hair grain";
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.filterMode = FilterMode.Trilinear;
            Color dark = style == 0 ? new Color(0.14f,0.038f,0.018f) : style == 1 ? new Color(0.025f,0.020f,0.018f) : new Color(0.42f,0.38f,0.32f);
            Color warm = style == 0 ? new Color(0.68f,0.29f,0.11f) : style == 1 ? new Color(0.25f,0.17f,0.12f) : new Color(0.94f,0.89f,0.78f);
            for (int y = 0; y < 256; y++)
            {
                for (int x = 0; x < 256; x++)
                {
                    float broad = Mathf.PerlinNoise(x * 0.018f, y * 0.012f);
                    float grain = Mathf.PerlinNoise(x * 0.19f, y * 0.055f);
                    float hair = Mathf.Sin(y * 2.3f + Mathf.Sin(x * 0.11f) * 1.7f) * 0.025f;
                    float shade = Mathf.Clamp01(0.38f + broad * 0.31f + grain * 0.18f + hair);
                    Color pixel = Color.Lerp(dark, warm, shade);
                    if (style == 2 && Mathf.PerlinNoise(x * 0.013f + 0.24f, y * 0.018f + 0.61f) > 0.64f)
                        pixel = Color.Lerp(new Color(0.12f,0.07f,0.055f), new Color(0.27f,0.16f,0.11f), grain);
                    texture.SetPixel(x, y, pixel);
                }
            }
            texture.Apply(true, true);
            Shader shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            Material material = new Material(shader);
            material.name = "Subtle natural " + labels[style].ToLowerInvariant() + " coat";
            material.color = Color.white;
            material.mainTexture = texture;
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.17f);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.17f);
            horseCoatVariants[style] = material;
            return material;
        }

        private static Transform BuildSpokedWheel(Transform root, float side, float z, Color innerWood, Color rimWood, Color inlay, Color rubber)
        {
            Transform wheel = new GameObject(side < 0f ? "Near hand-spoked cart wheel" : "Far hand-spoked cart wheel").transform;
            wheel.SetParent(root, false);
            wheel.localPosition = new Vector3(side, 0.76f, z);
            AddTorus(wheel, 0.65f, 0.075f, rubber, 40, 10, "Dark iron-bound tyre");
            AddTorus(wheel, 0.586f, 0.050f, rimWood, 40, 8, "Turned teak outer rim");
            AddTorus(wheel, 0.535f, 0.022f, inlay, 40, 6, "Brass wheel pinstripe");
            AddTorus(wheel, 0.16f, 0.058f, innerWood, 24, 8, "Heavy timber wheel hub");
            for (int spoke = 0; spoke < 16; spoke++)
            {
                float a = (float)(spoke * Math.PI * 2.0 / 16.0);
                Vector3 inner = new Vector3(0f, Mathf.Cos(a) * 0.13f, Mathf.Sin(a) * 0.13f);
                Vector3 outer = new Vector3(0f, Mathf.Cos(a) * 0.575f, Mathf.Sin(a) * 0.575f);
                AddBar(wheel, "Turned teak wheel spoke", inner, outer, spoke % 2 == 0 ? 0.038f : 0.032f, rimWood);
            }
            AddVisual(wheel, "Brass hub cap", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.25f, 0.16f, 0.25f), inlay).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            for (int pin = 0; pin < 12; pin++)
            {
                float a = pin * Mathf.PI * 2f / 12f;
                AddVisual(wheel, "Rim brass rivet", PrimitiveType.Sphere, new Vector3(-0.074f, Mathf.Cos(a) * 0.585f, Mathf.Sin(a) * 0.585f), new Vector3(0.042f, 0.042f, 0.042f), inlay);
            }
            return wheel;
        }

        private static void AddTorus(Transform parent, float majorRadius, float tubeRadius, Color color, int around, int cross, string name)
        {
            Mesh mesh = new Mesh { name = name };
            Vector3[] vertices = new Vector3[(around + 1) * (cross + 1)];
            Vector2[] uv = new Vector2[vertices.Length];
            int[] triangles = new int[around * cross * 6];
            for (int i = 0; i <= around; i++)
            {
                float theta = i * Mathf.PI * 2f / around;
                for (int j = 0; j <= cross; j++)
                {
                    float phi = j * Mathf.PI * 2f / cross;
                    float ringRadius = majorRadius + Mathf.Sin(phi) * tubeRadius;
                    int index = i * (cross + 1) + j;
                    vertices[index] = new Vector3(Mathf.Cos(phi) * tubeRadius, Mathf.Cos(theta) * ringRadius, Mathf.Sin(theta) * ringRadius);
                    uv[index] = new Vector2(i / (float)around, j / (float)cross);
                    if (i < around && j < cross)
                    {
                        int tri = (i * cross + j) * 6;
                        int next = index + cross + 1;
                        triangles[tri] = index; triangles[tri + 1] = next; triangles[tri + 2] = index + 1;
                        triangles[tri + 3] = index + 1; triangles[tri + 4] = next; triangles[tri + 5] = next + 1;
                    }
                }
            }
            mesh.vertices = vertices; mesh.uv = uv; mesh.triangles = triangles; mesh.RecalculateNormals(); mesh.RecalculateBounds();
            GameObject ring = new GameObject(name); ring.transform.SetParent(parent, false);
            ring.AddComponent<MeshFilter>().sharedMesh = mesh;
            ring.AddComponent<MeshRenderer>().sharedMaterial = RuntimeMaterial.Create(color, color == new Color(0.07f,0.08f,0.075f) ? 0.16f : 0.34f);
        }

        private static Mesh BuildCanopyMesh()
        {
            const int across = 18, along = 16;
            Vector3[] vertices = new Vector3[(across + 1) * (along + 1)];
            Vector2[] uv = new Vector2[vertices.Length];
            int[] triangles = new int[across * along * 6];
            for (int z = 0; z <= along; z++)
            {
                float v = z / (float)along;
                float localZ = Mathf.Lerp(-1.48f, 0.60f, v);
                for (int x = 0; x <= across; x++)
                {
                    float u = x / (float)across;
                    float side = Mathf.Lerp(-0.96f, 0.96f, u);
                    float arch = Mathf.Sqrt(Mathf.Max(0f, 1f - side * side / (0.96f * 0.96f)));
                    int index = z * (across + 1) + x;
                    vertices[index] = new Vector3(side, 2.18f + 0.38f * arch + Mathf.Sin(v * Mathf.PI) * 0.035f, localZ);
                    uv[index] = new Vector2(u, v);
                    if (x < across && z < along)
                    {
                        int t = (z * across + x) * 6;
                        triangles[t] = index; triangles[t + 1] = index + across + 1; triangles[t + 2] = index + 1;
                        triangles[t + 3] = index + 1; triangles[t + 4] = index + across + 1; triangles[t + 5] = index + across + 2;
                    }
                }
            }
            Mesh mesh = new Mesh { name = "Hand-sewn curved carriage canopy" };
            mesh.vertices = vertices; mesh.uv = uv; mesh.triangles = triangles; mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddCanopyBow(Transform parent, float z, Color color)
        {
            const int pieces = 14;
            Vector3 previous = new Vector3(-0.94f, 2.18f, z);
            for (int i = 1; i <= pieces; i++)
            {
                float x = Mathf.Lerp(-0.94f, 0.94f, i / (float)pieces);
                float arch = Mathf.Sqrt(Mathf.Max(0f, 1f - x * x / (0.94f * 0.94f)));
                Vector3 next = new Vector3(x, 2.18f + 0.38f * arch, z);
                AddBar(parent, "Bent teak canopy bow", previous, next, 0.035f, color);
                previous = next;
            }
        }

        private static GameObject AddBar(Transform parent, string name, Vector3 start, Vector3 end, float radius, Color color)
        {
            Vector3 direction = end - start;
            GameObject bar = AddVisual(parent, name, PrimitiveType.Cylinder, (start + end) * 0.5f,
                new Vector3(radius * 2f, Mathf.Max(0.01f, direction.magnitude * 0.5f), radius * 2f), color);
            if (direction.sqrMagnitude > 0.0001f) bar.transform.localRotation = Quaternion.FromToRotation(Vector3.up, direction.normalized);
            return bar;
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
