using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace OpenEmpires
{
    /// <summary>
    /// Mission 01 Android touch bridge.
    ///
    /// The desktop controls are driven by standalone InputActions bound to a Mouse plus a few
    /// Mouse.current reads. Instead of rewriting that gameplay code, this component feeds a
    /// virtual Mouse device from the Touchscreen so every existing select/command/placement path
    /// keeps working:
    ///
    ///   tap                 -> left click (select / place / cast)
    ///   one-finger drag     -> left-button drag (box select / wall drag / placement drag)
    ///   long press          -> right click (move / gather / attack / cancel placement)
    ///   two-finger drag     -> camera pan
    ///   pinch               -> camera zoom
    ///
    /// Touches that start over uGUI are left alone so buttons, minimaps and panels keep
    /// receiving native touch input through InputSystemUIInputModule.
    ///
    /// Only created in player builds on mobile platforms. Desktop and the Editor are untouched.
    /// </summary>
    [DefaultExecutionOrder(-900)]
    public class MobileTouchInput : MonoBehaviour
    {
        private const float LongPressSeconds = 0.5f;
        private const float MoveSlopPixels = 14f;
        private const float PinchZoomScale = 0.012f;
        private const int MaxTouches = 10;
        private const float HintSeconds = 30f;

        private enum Gesture
        {
            None,
            Single,
            Multi,
            Consumed,
        }

        private struct Finger
        {
            public bool down;
            public bool ignored;
            public int touchId;
            public Vector2 start;
            public Vector2 pos;
        }

        private static MobileTouchInput instance;
        private static GUIStyle hintStyle;

        private Mouse virtualMouse;
        private bool ownsVirtualMouse;

        private Vector2 mousePosition;
        private Vector2 lastQueuedPosition;
        private bool leftDown;
        private bool rightDown;
        private int rightReleaseFrame = -1;
        private float pendingScroll;

        private readonly Finger[] fingers = new Finger[MaxTouches];
        private readonly bool[] wasDown = new bool[MaxTouches];

        // Event-based quick-tap detector. Polling Touchscreen in Update can miss a tap that
        // begins and ends between two Updates (e.g. a fast BlueStacks mouse click). The
        // InputAction callbacks fire from the input update itself, so they see every press.
        private InputAction primaryTouchPress;
        private bool primaryObservedDown;

        private Gesture gesture = Gesture.None;
        private int primaryIndex = -1;
        private float pressStartTime;
        private bool movedBeyondSlop;

        private Vector2 multiMidpoint;
        private float multiDistance;
        private bool haveMultiBaseline;

        private UnitSelectionManager selectionManager;
        private RTSCameraController cameraController;

        private bool hintShown;
        private float hintHideTime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (!Application.isMobilePlatform) return;
            if (instance != null) return;

            var go = new GameObject("MobileTouchInput");
            instance = go.AddComponent<MobileTouchInput>();
            DontDestroyOnLoad(go);
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;

            // A dedicated mouse device means we never have to fight a physical mouse that the
            // Android host (e.g. BlueStacks) may also expose. Adding it makes it Mouse.current,
            // which is what VirtualCursor, UnitSelectionManager and RTSInputActions read.
            virtualMouse = InputSystem.AddDevice<Mouse>("OpenEmpiresVirtualTouchMouse");
            ownsVirtualMouse = true;

            mousePosition = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            lastQueuedPosition = mousePosition;
            QueueMouseState();

            primaryTouchPress = new InputAction(
                "OpenEmpiresPrimaryTouchPress", InputActionType.Button, "<Touchscreen>/primaryTouch/press");
            primaryTouchPress.performed += OnPrimaryTouchDown;
            primaryTouchPress.canceled += OnPrimaryTouchUp;
            primaryTouchPress.Enable();
        }

        private void OnPrimaryTouchDown(InputAction.CallbackContext ctx)
        {
            // Reset for this press; Update() sets it once polling has actually seen the touch.
            primaryObservedDown = false;
        }

        private void OnPrimaryTouchUp(InputAction.CallbackContext ctx)
        {
            bool observed = primaryObservedDown;
            primaryObservedDown = false;

            // A press that survived into an Update was handled by the polling gesture state
            // machine (including its release). Only synthesize the taps that fell completely
            // between two Update calls.
            if (observed) return;

            var touchscreen = Touchscreen.current;
            if (touchscreen == null) return;

            // Device reset/focus loss also cancels the action while the control is not pressed.
            if (touchscreen.primaryTouch.press.isPressed) return;

            Vector2 pos = touchscreen.primaryTouch.position.ReadValue();
            int touchId = touchscreen.primaryTouch.touchId.ReadValue();
            QuickTap(pos, touchId);
        }

        private void Start()
        {
            // Edge scrolling with a touch pointer makes the camera drift whenever a unit is
            // near the screen border. Two-finger pan replaces it on mobile.
            var cam = Camera.main;
            if (cam != null)
            {
                cameraController = cam.GetComponent<RTSCameraController>();
                if (cameraController != null)
                    cameraController.EnableEdgeScroll = false;
            }
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;

            if (primaryTouchPress != null)
            {
                primaryTouchPress.performed -= OnPrimaryTouchDown;
                primaryTouchPress.canceled -= OnPrimaryTouchUp;
                primaryTouchPress.Disable();
                primaryTouchPress.Dispose();
                primaryTouchPress = null;
            }

            if (ownsVirtualMouse && virtualMouse != null && virtualMouse.added)
                InputSystem.RemoveDevice(virtualMouse);
        }

        private void Update()
        {
            if (virtualMouse == null || !virtualMouse.added) return;

            if (selectionManager == null)
                selectionManager = UnitSelectionManager.Instance;

            if (cameraController == null)
            {
                var cam = Camera.main;
                if (cam != null) cameraController = cam.GetComponent<RTSCameraController>();
            }

            var touchscreen = Touchscreen.current;
            if (touchscreen == null) return;

            // Mark the primary press as handled by polling as soon as an Update observes it.
            if (touchscreen.primaryTouch.press.isPressed)
                primaryObservedDown = true;

            int frame = Time.frameCount;
            int touchCount = Mathf.Min(touchscreen.touches.Count, MaxTouches);

            for (int i = 0; i < touchCount; i++)
            {
                var touch = touchscreen.touches[i];
                bool down = touch.press.isPressed;
                Vector2 pos = touch.position.ReadValue();
                int touchId = touch.touchId.ReadValue();

                if (down)
                {
                    if (!wasDown[i])
                    {
                        wasDown[i] = true;
                        fingers[i] = new Finger
                        {
                            down = true,
                            ignored = IsPointerOverUI(pos, touchId),
                            touchId = touchId,
                            start = pos,
                            pos = pos,
                        };
                        OnFingerBegan(i);
                    }
                    else
                    {
                        fingers[i].pos = pos;
                        fingers[i].touchId = touchId;
                    }
                }
                else
                {
                    if (wasDown[i])
                    {
                        wasDown[i] = false;
                        fingers[i].pos = pos;
                        fingers[i].down = false;
                        OnFingerEnded(i);
                        fingers[i].ignored = false;
                    }
                }
            }

            // Release the synthesized right button one frame after a long press.
            if (rightDown && frame >= rightReleaseFrame)
            {
                rightDown = false;
                QueueMouseState();
            }

            if (gesture == Gesture.Single && primaryIndex >= 0)
            {
                Finger primary = fingers[primaryIndex];
                if (primary.down && !primary.ignored)
                {
                    SetPointer(primary.pos);

                    if (!movedBeyondSlop &&
                        (primary.pos - primary.start).sqrMagnitude > MoveSlopPixels * MoveSlopPixels)
                    {
                        movedBeyondSlop = true;
                    }

                    if (!movedBeyondSlop && Time.unscaledTime - pressStartTime >= LongPressSeconds)
                    {
                        // Cancel the pending left-button gesture without letting it perform a
                        // click-select on release, then turn the long press into a right click.
                        selectionManager?.CancelCurrentSelectGesture();
                        SetPointer(primary.pos);
                        leftDown = false;
                        rightDown = true;
                        rightReleaseFrame = frame + 1;
                        gesture = Gesture.Consumed;
                        QueueMouseState();
                    }
                }
            }

            if (gesture == Gesture.Multi)
            {
                if (TryGetTwoFingers(out Vector2 midpoint, out float distance))
                {
                    if (!haveMultiBaseline)
                    {
                        multiMidpoint = midpoint;
                        multiDistance = distance;
                        haveMultiBaseline = true;
                    }
                    else
                    {
                        Vector2 delta = midpoint - multiMidpoint;
                        if (cameraController != null)
                        {
                            if (delta.sqrMagnitude > 0.01f)
                                cameraController.PanByScreenDelta(delta);

                            float pinch = distance - multiDistance;
                            if (Mathf.Abs(pinch) > 0.5f)
                                cameraController.AddZoomInput(pinch * PinchZoomScale);
                        }

                        multiMidpoint = midpoint;
                        multiDistance = distance;
                    }
                }
                else
                {
                    haveMultiBaseline = false;
                }
            }
        }

        private void OnFingerBegan(int index)
        {
            if (fingers[index].ignored) return;

            if (gesture == Gesture.None)
            {
                primaryIndex = index;
                pressStartTime = Time.unscaledTime;
                movedBeyondSlop = false;
                SetPointer(fingers[index].start);
                leftDown = true;
                QueueMouseState();
                gesture = Gesture.Single;
            }
            else if (gesture == Gesture.Single && index != primaryIndex)
            {
                // Second finger: abandon the selection gesture (without activating the release)
                // and switch to pan/pinch.
                selectionManager?.CancelCurrentSelectGesture();
                leftDown = false;
                QueueMouseState();

                haveMultiBaseline = false;
                gesture = Gesture.Multi;
            }
        }

        private void OnFingerEnded(int index)
        {
            if (gesture == Gesture.Single && index == primaryIndex)
            {
                SetPointer(fingers[index].pos);
                leftDown = false;
                QueueMouseState();
                primaryIndex = -1;
                gesture = Gesture.None;
            }
            else if (gesture == Gesture.Multi)
            {
                if (CountActiveTrackedFingers() == 0)
                {
                    haveMultiBaseline = false;
                    gesture = Gesture.None;
                }
            }
            else if (gesture == Gesture.Consumed)
            {
                if (CountActiveTrackedFingers() == 0)
                    gesture = Gesture.None;
            }

            if (gesture == Gesture.Single && primaryIndex >= 0 && !fingers[primaryIndex].down)
            {
                // Should not happen, but never leave a stale gesture behind.
                leftDown = false;
                QueueMouseState();
                primaryIndex = -1;
                gesture = Gesture.None;
            }
        }

        private int CountActiveTrackedFingers()
        {
            int count = 0;
            for (int i = 0; i < MaxTouches; i++)
            {
                if (fingers[i].down && !fingers[i].ignored)
                    count++;
            }
            return count;
        }

        private bool TryGetTwoFingers(out Vector2 midpoint, out float distance)
        {
            Vector2 a = Vector2.zero;
            Vector2 b = Vector2.zero;
            int found = 0;

            for (int i = 0; i < MaxTouches; i++)
            {
                if (!fingers[i].down || fingers[i].ignored) continue;

                if (found == 0) a = fingers[i].pos;
                else if (found == 1) b = fingers[i].pos;
                found++;

                if (found >= 2) break;
            }

            if (found >= 2)
            {
                midpoint = (a + b) * 0.5f;
                distance = Vector2.Distance(a, b);
                return true;
            }

            midpoint = Vector2.zero;
            distance = 0f;
            return false;
        }

        private void QuickTap(Vector2 pos, int touchId)
        {
            if (gesture != Gesture.None || leftDown || rightDown) return;
            if (IsPointerOverUI(pos, touchId)) return;

            SetPointer(pos);
            leftDown = true;
            QueueMouseState();
            leftDown = false;
            QueueMouseState();
        }

        private void SetPointer(Vector2 pos)
        {
            mousePosition = pos;

            // Input System callbacks fire before the next Update, so sync the cached screen
            // position immediately as well. Otherwise a tap that teleports the virtual mouse
            // would be resolved against the previous touch's position.
            VirtualCursor.SetPositionImmediate(pos);
            selectionManager?.SyncPointerPosition(pos);
        }

        private void QueueMouseState()
        {
            var state = new MouseState
            {
                position = mousePosition,
                delta = mousePosition - lastQueuedPosition,
                scroll = new Vector2(0f, pendingScroll),
                buttons = 0,
            };

            if (leftDown) state = state.WithButton(MouseButton.Left);
            if (rightDown) state = state.WithButton(MouseButton.Right);

            pendingScroll = 0f;
            lastQueuedPosition = mousePosition;
            InputSystem.QueueStateEvent(virtualMouse, state);
        }

        private bool IsPointerOverUI(Vector2 screenPos, int touchId)
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null) return false;

            var data = new PointerEventData(eventSystem)
            {
                position = screenPos,
                pointerId = touchId,
            };

            var results = new List<RaycastResult>();
            eventSystem.RaycastAll(data, results);
            return results.Count > 0;
        }

        private void OnGUI()
        {
            if (!Application.isMobilePlatform) return;

            var bootstrap = GameBootstrapper.Instance;
            if (bootstrap == null || bootstrap.Simulation == null)
            {
                hintShown = false;
                return;
            }

            if (!hintShown)
            {
                hintShown = true;
                hintHideTime = Time.unscaledTime + HintSeconds;
            }

            if (Time.unscaledTime >= hintHideTime) return;

            if (hintStyle == null)
            {
                hintStyle = new GUIStyle(GUI.skin.box)
                {
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = true,
                };
            }

            hintStyle.fontSize = Mathf.Max(10, Mathf.RoundToInt(Screen.height * 0.021f));

            float alpha = Mathf.Clamp01((hintHideTime - Time.unscaledTime) / 2f);
            Color previousColor = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.Box(
                new Rect(Screen.width * 0.10f, Screen.height * 0.02f, Screen.width * 0.80f, Screen.height * 0.07f),
                "Tactil: tocar = seleccionar | arrastrar = caja | pulsar largo = orden | 2 dedos = mover camara | pinza = zoom",
                hintStyle);
            GUI.color = previousColor;
        }
    }
}
