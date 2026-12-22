using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Eldoria
{
    /// <summary>Touch joystick, camera gestures, and shortcut buttons for phones and tablets.</summary>
    public sealed class MobileTouchControls : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern int Eldoria_IsTouchDevice();
#endif

        private static bool touchPlatformChecked;
        private static bool touchPlatformAvailable;

        /// <summary>
        /// WebGL reports itself as a desktop platform even in a phone browser. Ask the
        /// browser whether it supports touch so the on-screen controls also appear there.
        /// </summary>
        public static bool TouchInputAvailable
        {
            get
            {
                if (!touchPlatformChecked)
                {
#if UNITY_WEBGL && !UNITY_EDITOR
                    // Browser engines expose touch events on desktop too. Trust the
                    // WebGL device check so desktop players get the keyboard HUD only.
                    try { touchPlatformAvailable = Eldoria_IsTouchDevice() != 0; }
                    catch (System.Exception) { touchPlatformAvailable = Application.isMobilePlatform; }
#else
                    // Touch-enabled Windows laptops and monitors should still use the
                    // desktop controls; this overlay is for phones and tablets.
                    touchPlatformAvailable = Application.isMobilePlatform;
#endif
                    touchPlatformChecked = true;
                }
                return touchPlatformAvailable;
            }
        }

        public enum Action
        {
            Jump, Run, Attack, Interact, RideBus, RideCart, Pray, Climb, Sit, Stand, Pause,
            Inventory, Map, Journal, ZoomIn, ZoomOut
        }

        private enum FingerRole { Move, Look, Button }

        private static readonly Action[] ButtonActions =
        {
            Action.Inventory, Action.Map, Action.Journal,
            Action.Sit, Action.Stand, Action.Pause,
            Action.Interact, Action.RideBus, Action.RideCart,
            Action.Pray, Action.Climb,
            Action.Jump, Action.Run, Action.Attack,
            Action.ZoomIn, Action.ZoomOut
        };

        private static readonly string[] ButtonLabels =
        {
            "Bag  I", "Map  M", "Journal  J",
            "Sit / Fall  C", "Stand  V", "Pause  Esc",
            "Talk / Exit  E", "Bus  R", "Cart  K",
            "Pray  P", "Climb  B",
            "Jump  Space", "Run  Shift", "Attack",
            "Zoom +", "Zoom −"
        };

        private readonly Dictionary<int, FingerRole> fingerRoles = new Dictionary<int, FingerRole>();
        private readonly Dictionary<int, Action> buttonFingers = new Dictionary<int, Action>();
        private readonly Dictionary<Action, int> pendingActions = new Dictionary<Action, int>();
        private readonly HashSet<Action> heldActions = new HashSet<Action>();
        private readonly List<Touch> lookTouches = new List<Touch>(2);

        private GameBootstrap game;
        private int movementFinger = -1;
        private Vector2 movementOrigin;
        private Vector2 movementInput;
        private Vector2 lookDelta;
        private float pinchDelta;
        private float previousPinchDistance;
        private bool hadPinchDistance;
        private Texture2D whiteTexture;
        private GUIStyle buttonTextStyle;
        private GUIStyle hintStyle;

        private const int ButtonColumns = 3;

        public Vector2 MovementInput { get { return IsActive ? movementInput : Vector2.zero; } }
        public bool RunHeld { get { return IsActive && heldActions.Contains(Action.Run); } }
        public bool IsHeld(Action action) { return IsActive && heldActions.Contains(action); }
        private bool IsActive { get { return TouchInputAvailable && game != null && game.CanControl; } }

        public void Initialize(GameBootstrap owner) { game = owner; }

        private void Update()
        {
            if (!IsActive)
            {
                ClearTouchState();
                return;
            }

            movementInput = Vector2.zero;
            lookDelta = Vector2.zero;
            pinchDelta = 0f;
            lookTouches.Clear();
            Rect safe = Screen.safeArea;
            float scale = ControlScale(safe);

            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                Vector2 point = touch.position;
                if (touch.phase == TouchPhase.Began)
                {
                    if (movementFinger < 0 && IsMovementStart(point, safe, scale))
                    {
                        movementFinger = touch.fingerId;
                        movementOrigin = point;
                        fingerRoles[touch.fingerId] = FingerRole.Move;
                    }
                    else if (TryGetButton(point, safe, scale, out Action action))
                    {
                        fingerRoles[touch.fingerId] = FingerRole.Button;
                        buttonFingers[touch.fingerId] = action;
                        heldActions.Add(action);
                        pendingActions[action] = Time.frameCount;
                    }
                    else
                    {
                        fingerRoles[touch.fingerId] = FingerRole.Look;
                    }
                }

                if (!fingerRoles.TryGetValue(touch.fingerId, out FingerRole role)) continue;
                if (role == FingerRole.Move)
                {
                    float radius = JoystickRadius(scale);
                    movementInput = Vector2.ClampMagnitude((point - movementOrigin) / radius, 1f);
                }
                else if (role == FingerRole.Look)
                {
                    lookDelta += touch.deltaPosition;
                    if (touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled &&
                        point.x > Screen.width * 0.34f && !IsButtonPoint(point, safe, scale))
                        lookTouches.Add(touch);
                }

                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                {
                    if (touch.fingerId == movementFinger) movementFinger = -1;
                    if (buttonFingers.TryGetValue(touch.fingerId, out Action released))
                    {
                        heldActions.Remove(released);
                        buttonFingers.Remove(touch.fingerId);
                    }
                    fingerRoles.Remove(touch.fingerId);
                }
            }

            if (lookTouches.Count >= 2)
            {
                float distance = Vector2.Distance(lookTouches[0].position, lookTouches[1].position);
                if (hadPinchDistance) pinchDelta += distance - previousPinchDistance;
                previousPinchDistance = distance;
                hadPinchDistance = true;
            }
            else hadPinchDistance = false;
        }

        public bool Consume(Action action)
        {
            if (!pendingActions.TryGetValue(action, out int frame)) return false;
            pendingActions.Remove(action);
            return Time.frameCount - frame <= 2;
        }

        public Vector2 ConsumeLookDelta()
        {
            Vector2 value = lookDelta;
            lookDelta = Vector2.zero;
            return value;
        }

        public float ConsumePinchDelta()
        {
            float value = pinchDelta;
            pinchDelta = 0f;
            return value;
        }

        public void DrawOverlay()
        {
            if (!IsActive) return;
            if (whiteTexture == null)
            {
                whiteTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                whiteTexture.SetPixel(0, 0, Color.white);
                whiteTexture.Apply();
            }
            if (buttonTextStyle == null)
            {
                buttonTextStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = true,
                    fontStyle = FontStyle.Bold
                };
                hintStyle = new GUIStyle(buttonTextStyle) { fontStyle = FontStyle.Normal };
            }

            Rect safe = Screen.safeArea;
            float scale = ControlScale(safe);
            DrawJoystick(safe, scale);
            for (int i = 0; i < ButtonActions.Length; i++)
            {
                Rect rect = ButtonRect(i, safe, scale);
                bool pressed = heldActions.Contains(ButtonActions[i]);
                string label = ButtonLabels[i];
                if (ButtonActions[i] == Action.Run && game.ActiveVehicle != null && game.ActiveVehicle.IsRidingHorse)
                    label = "Gallop";
                DrawTouchButton(rect, label, pressed, scale);
            }

            float hintWidth = Mathf.Min(Screen.width * 0.36f, 420f * scale);
            Rect hintRect = new Rect((Screen.width - hintWidth) * 0.5f, Screen.height - safe.yMax + 12f * scale, hintWidth, 34f * scale);
            hintStyle.fontSize = Mathf.RoundToInt(12f * scale);
            hintStyle.normal.textColor = new Color(1f, 0.93f, 0.72f, 0.78f);
            GUI.Label(hintRect, "DRAG RIGHT TO LOOK  •  PINCH TO ZOOM", hintStyle);
        }

        private void DrawJoystick(Rect safe, float scale)
        {
            Vector2 center = movementFinger >= 0 ? movementOrigin : DefaultJoystickCenter(safe, scale);
            float radius = JoystickRadius(scale);
            DrawCircle(center, radius, new Color(0.025f, 0.045f, 0.047f, 0.46f));
            DrawCircle(center, radius * 0.91f, new Color(0.88f, 0.73f, 0.43f, 0.35f));
            Vector2 knob = center + movementInput * radius * 0.58f;
            DrawCircle(knob, radius * 0.43f, new Color(0.10f, 0.16f, 0.14f, movementFinger >= 0 ? 0.92f : 0.72f));
            DrawCircle(knob, radius * 0.38f, new Color(0.87f, 0.69f, 0.36f, 0.45f));
            buttonTextStyle.fontSize = Mathf.RoundToInt(12f * scale);
            buttonTextStyle.normal.textColor = new Color(1f, 0.96f, 0.84f, 0.9f);
            Rect label = new Rect(center.x - radius, Screen.height - center.y - 13f * scale, radius * 2f, 26f * scale);
            GUI.Label(label, movementFinger >= 0 ? string.Empty : "MOVE", buttonTextStyle);
        }

        private void DrawTouchButton(Rect bottomLeftRect, string label, bool pressed, float scale)
        {
            Rect rect = ToGuiRect(bottomLeftRect);
            Color old = GUI.color;
            GUI.color = pressed ? new Color(0.82f, 0.60f, 0.28f, 0.88f) : new Color(0.025f, 0.045f, 0.047f, 0.73f);
            GUI.DrawTexture(rect, whiteTexture);
            GUI.color = new Color(0.88f, 0.70f, 0.36f, pressed ? 0.92f : 0.58f);
            float border = Mathf.Max(1f, 1.4f * scale);
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, border), whiteTexture);
            GUI.DrawTexture(new Rect(rect.x, rect.yMax - border, rect.width, border), whiteTexture);
            GUI.DrawTexture(new Rect(rect.x, rect.y, border, rect.height), whiteTexture);
            GUI.DrawTexture(new Rect(rect.xMax - border, rect.y, border, rect.height), whiteTexture);
            GUI.color = old;
            buttonTextStyle.fontSize = Mathf.RoundToInt(13f * scale);
            buttonTextStyle.normal.textColor = pressed ? Color.white : new Color(0.95f, 0.94f, 0.86f, 0.98f);
            GUI.Label(new Rect(rect.x + 3f * scale, rect.y + 2f * scale, rect.width - 6f * scale, rect.height - 4f * scale), label, buttonTextStyle);
        }

        private void DrawCircle(Vector2 center, float radius, Color color)
        {
            Rect rect = new Rect(center.x - radius, Screen.height - center.y - radius, radius * 2f, radius * 2f);
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 1f, Color.white, 0f, radius);
            GUI.color = old;
        }

        private Rect ButtonRect(int index, Rect safe, float scale)
        {
            const float baseWidth = 84f;
            const float baseHeight = 48f;
            const float baseGap = 8f;
            float width = baseWidth * scale;
            float height = baseHeight * scale;
            float gap = baseGap * scale;
            float groupWidth = ButtonColumns * width + (ButtonColumns - 1) * gap;
            int row = index / ButtonColumns;
            int column = index % ButtonColumns;
            float x = safe.xMax - 18f * scale - groupWidth + column * (width + gap);
            float y = safe.yMin + 18f * scale + row * (height + gap);
            return new Rect(x, y, width, height);
        }

        private bool TryGetButton(Vector2 point, Rect safe, float scale, out Action action)
        {
            for (int i = 0; i < ButtonActions.Length; i++)
            {
                if (!ButtonRect(i, safe, scale).Contains(point)) continue;
                action = ButtonActions[i];
                return true;
            }
            action = default(Action);
            return false;
        }

        private bool IsButtonPoint(Vector2 point, Rect safe, float scale)
        {
            return TryGetButton(point, safe, scale, out _);
        }

        private static bool IsMovementStart(Vector2 point, Rect safe, float scale)
        {
            Vector2 center = DefaultJoystickCenter(safe, scale);
            return point.x < safe.xMin + 320f * scale && point.y < safe.yMin + 310f * scale &&
                   (point - center).magnitude < 205f * scale;
        }

        private static Vector2 DefaultJoystickCenter(Rect safe, float scale)
        {
            return new Vector2(safe.xMin + 142f * scale, safe.yMin + 128f * scale);
        }

        private static float JoystickRadius(float scale) { return 82f * scale; }
        private static float ControlScale(Rect safe) { return Mathf.Clamp(Mathf.Min(safe.height / 720f, safe.width / 1180f), 0.64f, 1.18f); }

        private static Rect ToGuiRect(Rect bottomLeftRect)
        {
            return new Rect(bottomLeftRect.x, Screen.height - bottomLeftRect.yMax, bottomLeftRect.width, bottomLeftRect.height);
        }

        private void ClearTouchState()
        {
            movementFinger = -1;
            movementInput = Vector2.zero;
            lookDelta = Vector2.zero;
            pinchDelta = 0f;
            hadPinchDistance = false;
            fingerRoles.Clear();
            buttonFingers.Clear();
            pendingActions.Clear();
            heldActions.Clear();
        }
    }
}
