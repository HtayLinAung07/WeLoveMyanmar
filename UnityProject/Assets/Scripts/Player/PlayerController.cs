using UnityEngine;

namespace Eldoria
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour
    {
        public GameBootstrap game;
        public Camera viewCamera;
        public float walkSpeed = 3.2f;
        public float runSpeed = 6.2f;
        public float jumpHeight = 1.45f;
        public float gravity = -23f;
        public float pitch = 6f;
        public bool IsDriving { get; private set; }

        private CharacterController motor;
        private ProceduralAvatar avatar;
        private float verticalVelocity;
        private float yaw;
        private float cameraDistance = 7.5f;
        private Vector3 cameraVelocity;
        private float attackCooldown;
        private WorldSeat activeSeat;
        private Transform parentBeforeSitting;
        private Vector3 fallReturnPosition;
        private Quaternion fallReturnRotation;
        private Vector3 fallStartPosition;
        private Quaternion fallStartRotation;
        private Vector3 fallTargetPosition;
        private Quaternion fallTargetRotation;
        private float fallTransitionRemaining;
        private const float FallTransitionDuration = 0.42f;
        private float prayerRemaining;

        public void Initialize(GameBootstrap owner, GameSave save, Camera cameraRef)
        {
            game = owner;
            motor = GetComponent<CharacterController>();
            viewCamera = cameraRef;
            if (save != null)
            {
                pitch = 6f;
                if (new Vector3(save.worldX, save.worldY, save.worldZ).sqrMagnitude > 20f)
                    transform.position = new Vector3(save.worldX, save.worldY, save.worldZ);
            }
            yaw = transform.eulerAngles.y;
            if (viewCamera != null)
            {
                Quaternion initialRotation = Quaternion.Euler(pitch, yaw, 0f);
                Vector3 focus = transform.position + Vector3.up * 1.48f;
                viewCamera.transform.SetPositionAndRotation(
                    focus - initialRotation * Vector3.forward * cameraDistance + Vector3.up * 0.55f,
                    initialRotation);
                cameraVelocity = Vector3.zero;
            }
            avatar = PlayerAvatarFactory.Build(transform, save.skinTone, save.hairStyle, save.outfit, false);
#if UNITY_WEBGL && !UNITY_EDITOR
            // Keep browser builds playable in embedded and touch browsers that reject
            // Unity's automatic pointer-lock request when the world is created.
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
#else
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
#endif
        }

        private void Update()
        {
            if (game == null) return;
            if (!game.CanControl)
            {
                if (avatar != null) avatar.Animate(0f, false);
                return;
            }
            float sensitivity = GameSettings.Sensitivity;
            MobileTouchControls touch = game.TouchControls;
            Vector2 look = touch != null ? touch.ConsumeLookDelta() : Vector2.zero;
            yaw += Input.GetAxisRaw("Mouse X") * sensitivity * 2.5f + look.x * sensitivity * 0.10f;
            pitch -= Input.GetAxisRaw("Mouse Y") * sensitivity * 2.0f + look.y * sensitivity * 0.10f;
            pitch = Mathf.Clamp(pitch, -8f, 62f);
            if (IsDriving)
            {
                avatar.Animate(0f, false);
                if (Input.GetKeyDown(KeyCode.E) || (touch != null && touch.Consume(MobileTouchControls.Action.Interact)))
                {
                    if (game.HasActiveBusJourney) game.TryExitBusAtStop();
                    else if (game.ActiveVehicle != null) game.ActiveVehicle.Exit();
                }
                return;
            }
            if (Input.GetKeyDown(KeyCode.P) || (touch != null && touch.Consume(MobileTouchControls.Action.Pray)))
            {
                BeginPrayer(transform.forward);
                if (prayerRemaining > 0f) game.ShowNotice("You pause for a respectful prayer. Press E or V to rise.", 5.5f);
            }
            if (prayerRemaining > 0f)
            {
                prayerRemaining -= Time.deltaTime;
                avatar.Animate(0f, false);
                bool rise = Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.V) ||
                    (touch != null && (touch.Consume(MobileTouchControls.Action.Interact) || touch.Consume(MobileTouchControls.Action.Stand)));
                if (prayerRemaining <= 0f || rise) EndPrayer();
                return;
            }
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.001f) cameraDistance = Mathf.Clamp(cameraDistance - scroll * 4f, 3.2f, 10f);
            if (touch != null)
            {
                cameraDistance = Mathf.Clamp(cameraDistance - touch.ConsumePinchDelta() * 0.012f, 3.2f, 10f);
                if (touch.Consume(MobileTouchControls.Action.ZoomIn)) cameraDistance = Mathf.Max(3.2f, cameraDistance - 0.75f);
                if (touch.Consume(MobileTouchControls.Action.ZoomOut)) cameraDistance = Mathf.Min(10f, cameraDistance + 0.75f);
            }

            if ((Input.GetKeyDown(KeyCode.C) || (touch != null && touch.Consume(MobileTouchControls.Action.Sit))) && !avatar.IsSeated) Sit();
            if ((Input.GetKeyDown(KeyCode.V) || (touch != null && touch.Consume(MobileTouchControls.Action.Stand))) && avatar.IsSeated) StandUp();
            if (avatar.IsFallen)
            {
                if (fallTransitionRemaining > 0f)
                {
                    float progress = 1f - fallTransitionRemaining / FallTransitionDuration;
                    float eased = Mathf.SmoothStep(0f, 1f, progress);
                    transform.SetPositionAndRotation(
                        Vector3.Lerp(fallStartPosition, fallTargetPosition, eased),
                        Quaternion.Slerp(fallStartRotation, fallTargetRotation, eased));
                    fallTransitionRemaining = Mathf.Max(0f, fallTransitionRemaining - Time.deltaTime);
                    if (fallTransitionRemaining <= 0f)
                        transform.SetPositionAndRotation(fallTargetPosition, fallTargetRotation);
                }
                avatar.Animate(0f, false);
                return;
            }
            if (avatar.IsSeated)
            {
                avatar.Animate(0f, false);
                return;
            }
            if (Input.GetKeyDown(KeyCode.B) || (touch != null && touch.Consume(MobileTouchControls.Action.Climb)))
            {
                avatar.PlayClimb();
                game.ShowNotice("Climbing stairs.", 2f);
            }

            Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            Vector3 right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
            Vector2 touchMove = touch != null ? touch.MovementInput : Vector2.zero;
            float verticalInput = Mathf.Clamp(Input.GetAxisRaw("Vertical") + touchMove.y, -1f, 1f);
            float horizontalInput = Mathf.Clamp(Input.GetAxisRaw("Horizontal") + touchMove.x, -1f, 1f);
            Vector3 input = forward * verticalInput + right * horizontalInput;
            input = Vector3.ClampMagnitude(input, 1f);
            bool moving = input.sqrMagnitude > 0.01f;
            bool running = moving && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || (touch != null && touch.RunHeld)) && game.Save.stamina > 1f;
            float speed = running ? runSpeed : walkSpeed;
            if (running) game.Save.stamina = Mathf.Max(0f, game.Save.stamina - 28f * Time.deltaTime);
            else game.Save.stamina = Mathf.Min(100f, game.Save.stamina + (moving ? 15f : 23f) * Time.deltaTime);

            if (motor.isGrounded)
            {
                if (verticalVelocity < 0f) verticalVelocity = -2.5f;
                if (Input.GetButtonDown("Jump") || (touch != null && touch.Consume(MobileTouchControls.Action.Jump)))
                {
                    verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                    avatar.PlayJump();
                }
            }
            verticalVelocity += gravity * Time.deltaTime;
            Vector3 motion = input * speed + Vector3.up * verticalVelocity;
            motor.Move(motion * Time.deltaTime);
            // Keep the controller on the procedural heightmap even on platforms
            // where a non-convex mesh collider misses a face during spawn.
            float groundHeight = GameWorldGenerator.GroundHeight(transform.position.x, transform.position.z);
            if (transform.position.y < groundHeight)
            {
                transform.position = new Vector3(transform.position.x, groundHeight, transform.position.z);
                verticalVelocity = -2.5f;
            }
            if (moving)
            {
                Quaternion target = Quaternion.LookRotation(input, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, Time.deltaTime * 13f);
            }
            avatar.Animate(moving ? speed : 0f, running);

            attackCooldown -= Time.deltaTime;
            if (Input.GetKeyDown(KeyCode.E) || (touch != null && touch.Consume(MobileTouchControls.Action.Interact)))
            {
                avatar.PlayGreeting();
                game.TryInteract();
            }
            if ((Input.GetMouseButtonDown(0) || (touch != null && touch.Consume(MobileTouchControls.Action.Attack))) && attackCooldown <= 0f)
            {
                attackCooldown = 0.52f;
                avatar.PlayAttack();
                game.TryAttack(transform.position, transform.forward);
            }
        }

        private void LateUpdate()
        {
            if (game == null || !game.CanControl || viewCamera == null) return;
            UpdateCamera(yaw, pitch, cameraDistance + (IsDriving ? 1.3f : 0f));
        }

        public void EnsureGroundContact()
        {
            if (motor == null || !motor.enabled || IsDriving || (avatar != null && avatar.IsSeated)) return;
            Vector3 position = transform.position;
            Vector3 bounded = GameWorldGenerator.ClampToWorldBounds(position);
            bool outsideWorld = (bounded - position).sqrMagnitude > 0.001f;
            position = bounded;
            float groundHeight = GameWorldGenerator.GroundHeight(position.x, position.z);
            if (!outsideWorld && position.y >= groundHeight) return;
            motor.enabled = false;
            if (position.y < groundHeight) position.y = groundHeight;
            transform.position = position;
            motor.enabled = true;
            verticalVelocity = -2.5f;
        }

        public void SetDriving(bool driving, bool horseback = false)
        {
            if (driving)
            {
                if (activeSeat != null) activeSeat.Release(this);
                activeSeat = null;
                parentBeforeSitting = null;
            }
            IsDriving = driving;
            if (motor != null) motor.enabled = !driving;
            if (avatar != null)
            {
                avatar.SetVisible(true);
                avatar.SetHorseRidingPose(driving && horseback);
                avatar.SetSeated(driving);
            }
        }

        public void BeginPrayer(Vector3 facingDirection)
        {
            if (prayerRemaining > 0f || avatar == null || IsDriving || avatar.IsSeated) return;
            facingDirection.y = 0f;
            if (facingDirection.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(facingDirection.normalized, Vector3.up);
                yaw = transform.eulerAngles.y;
            }
            prayerRemaining = 5.5f;
            if (motor != null) motor.enabled = false;
            avatar.SetPraying(true);
        }

        private void EndPrayer()
        {
            prayerRemaining = 0f;
            if (avatar != null) avatar.SetPraying(false);
            if (motor != null && !IsDriving) motor.enabled = true;
            verticalVelocity = -2.5f;
            if (game != null) game.ShowNotice("You rise from the prayer mat.", 2.2f);
        }

        private void Sit()
        {
            WorldSeat seat = WorldSeat.FindClosestAvailable(transform.position, 2.8f);
            if (seat != null && seat.TryClaim(this))
            {
                activeSeat = seat;
                parentBeforeSitting = transform.parent;
                transform.SetParent(seat.SitPoint, false);
                transform.localPosition = Vector3.zero;
                transform.localRotation = Quaternion.identity;
                if (motor != null) motor.enabled = false;
                avatar.SetSeated(true);
                game.ShowNotice("Sitting at the " + seat.seatName + ". Press V to stand.", 2.4f);
                return;
            }

            // Without an available seat, the traveler visibly tumbles down and can
            // use the same stand shortcut to get back up.
            parentBeforeSitting = transform.parent;
            fallReturnPosition = transform.position;
            fallReturnRotation = transform.rotation;
            fallStartPosition = transform.position;
            fallStartRotation = transform.rotation;
            fallTargetPosition = transform.position;
            fallTargetPosition.y = GameWorldGenerator.GroundHeight(transform.position.x, transform.position.z) + 0.08f;
            fallTargetRotation = transform.rotation * Quaternion.Euler(0f, 0f, 82f);
            fallTransitionRemaining = FallTransitionDuration;
            if (motor != null) motor.enabled = false;
            avatar.SetFallen(true);
            game.ShowNotice("No seat nearby. You fell to the ground. Press V to get up.", 2.8f);
        }

        private void StandUp()
        {
            Vector3 standPosition = transform.position;
            Quaternion standRotation = transform.rotation;
            Transform restoreParent = parentBeforeSitting;

            if (avatar.IsFallen)
            {
                standPosition = fallReturnPosition;
                standRotation = fallReturnRotation;
                fallTransitionRemaining = 0f;
            }
            else if (activeSeat != null)
            {
                Transform point = activeSeat.StandPoint;
                if (point != null)
                {
                    standPosition = point.position;
                    standRotation = point.rotation;
                }
                else standPosition += activeSeat.transform.forward * 0.9f;
                activeSeat.Release(this);
                activeSeat = null;
            }

            transform.SetParent(restoreParent, true);
            transform.SetPositionAndRotation(standPosition, standRotation);
            parentBeforeSitting = null;
            avatar.SetFallen(false);
            avatar.SetSeated(false);
            if (motor != null) motor.enabled = true;
            verticalVelocity = -2.5f;
        }

        private void UpdateCamera(float targetYaw, float targetPitch, float distance)
        {
            Quaternion rotation = Quaternion.Euler(targetPitch, targetYaw, 0f);
            Vector3 focus = transform.position + Vector3.up * 1.48f;
            Vector3 wanted = focus - rotation * Vector3.forward * distance + Vector3.up * 0.55f;
            Vector3 direction = wanted - focus;
            if (Physics.SphereCast(focus, 0.22f, direction.normalized, out RaycastHit hit, direction.magnitude, ~0, QueryTriggerInteraction.Ignore))
                wanted = focus + direction.normalized * Mathf.Max(0.8f, hit.distance - 0.18f);
            viewCamera.transform.position = Vector3.SmoothDamp(viewCamera.transform.position, wanted, ref cameraVelocity, 0.065f, Mathf.Infinity, Time.unscaledDeltaTime);
            viewCamera.transform.rotation = rotation;
        }

        public void TakeDamage(float amount)
        {
            if (game == null || !game.CanControl) return;
            game.Save.health = Mathf.Max(0f, game.Save.health - amount);
            if (game.Save.health <= 0f)
            {
                game.Save.health = 65f;
                game.Save.SetCoinBalance(game.Save.coins - 10);
                transform.position = GameWorldGenerator.SpawnPoint;
                game.ShowNotice("You wake at the village well. 10 coins were lost.");
            }
        }

        public void Heal(float amount) { if (game != null) game.Save.health = Mathf.Min(100f, game.Save.health + amount); }
    }
}
