#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
#define TF_NEW_INPUT
#endif
using UnityEngine;
#if TF_NEW_INPUT
using UnityEngine.InputSystem;
#endif

namespace Timberfall
{
    public enum Btn { W, A, S, D, Up, Down, Left, Right, Shift, Space, C, Ctrl, E, F, G, T, R, P, H, Q, Z, Esc, N1, N2, N3, N4, N5, N6, N7, N8, N9, M, B, L, J, V, F1 }

    // One place that reads keyboard and mouse, so the game works with either the old
    // Input Manager or the new Input System package (Unity 6 templates use the new one).
    public static class GameInput
    {
#if TF_NEW_INPUT
        static Key ToKey(Btn b)
        {
            switch (b)
            {
                case Btn.W: return Key.W; case Btn.A: return Key.A; case Btn.S: return Key.S; case Btn.D: return Key.D;
                case Btn.Up: return Key.UpArrow; case Btn.Down: return Key.DownArrow; case Btn.Left: return Key.LeftArrow; case Btn.Right: return Key.RightArrow;
                case Btn.Shift: return Key.LeftShift; case Btn.Space: return Key.Space; case Btn.C: return Key.C; case Btn.Ctrl: return Key.LeftCtrl;
                case Btn.E: return Key.E; case Btn.F: return Key.F; case Btn.G: return Key.G; case Btn.T: return Key.T; case Btn.R: return Key.R;
                case Btn.P: return Key.P; case Btn.H: return Key.H; case Btn.Q: return Key.Q; case Btn.Z: return Key.Z;
                case Btn.N1: return Key.Digit1; case Btn.N2: return Key.Digit2; case Btn.N3: return Key.Digit3; case Btn.N4: return Key.Digit4; case Btn.N5: return Key.Digit5;
                case Btn.N6: return Key.Digit6; case Btn.N7: return Key.Digit7; case Btn.N8: return Key.Digit8; case Btn.N9: return Key.Digit9;
                case Btn.M: return Key.M; case Btn.B: return Key.B; case Btn.L: return Key.L; case Btn.J: return Key.J; case Btn.V: return Key.V; case Btn.F1: return Key.F1;
                default: return Key.Escape;
            }
        }
        public static bool Held(Btn b) { var k = Keyboard.current; return k != null && k[ToKey(b)].isPressed; }
        public static bool Down(Btn b) { var k = Keyboard.current; return k != null && k[ToKey(b)].wasPressedThisFrame; }
        public static Vector2 Look { get { var m = Mouse.current; return m == null ? Vector2.zero : m.delta.ReadValue() * 0.1f; } }
        public static float Scroll { get { var m = Mouse.current; return m == null ? 0f : m.scroll.ReadValue().y / 120f; } }
        static UnityEngine.InputSystem.Controls.ButtonControl MB(int i)
        {
            var m = Mouse.current; if (m == null) return null;
            return i == 0 ? m.leftButton : i == 1 ? m.rightButton : m.middleButton;
        }
        public static bool MouseDown(int i) { var b = MB(i); return b != null && b.wasPressedThisFrame; }
        public static bool MouseHeld(int i) { var b = MB(i); return b != null && b.isPressed; }
        public static bool MouseUp(int i) { var b = MB(i); return b != null && b.wasReleasedThisFrame; }
#else
        static KeyCode ToKey(Btn b)
        {
            switch (b)
            {
                case Btn.W: return KeyCode.W; case Btn.A: return KeyCode.A; case Btn.S: return KeyCode.S; case Btn.D: return KeyCode.D;
                case Btn.Up: return KeyCode.UpArrow; case Btn.Down: return KeyCode.DownArrow; case Btn.Left: return KeyCode.LeftArrow; case Btn.Right: return KeyCode.RightArrow;
                case Btn.Shift: return KeyCode.LeftShift; case Btn.Space: return KeyCode.Space; case Btn.C: return KeyCode.C; case Btn.Ctrl: return KeyCode.LeftControl;
                case Btn.E: return KeyCode.E; case Btn.F: return KeyCode.F; case Btn.G: return KeyCode.G; case Btn.T: return KeyCode.T; case Btn.R: return KeyCode.R;
                case Btn.P: return KeyCode.P; case Btn.H: return KeyCode.H; case Btn.Q: return KeyCode.Q; case Btn.Z: return KeyCode.Z;
                case Btn.N1: return KeyCode.Alpha1; case Btn.N2: return KeyCode.Alpha2; case Btn.N3: return KeyCode.Alpha3; case Btn.N4: return KeyCode.Alpha4; case Btn.N5: return KeyCode.Alpha5;
                case Btn.N6: return KeyCode.Alpha6; case Btn.N7: return KeyCode.Alpha7; case Btn.N8: return KeyCode.Alpha8; case Btn.N9: return KeyCode.Alpha9;
                case Btn.M: return KeyCode.M; case Btn.B: return KeyCode.B; case Btn.L: return KeyCode.L; case Btn.J: return KeyCode.J; case Btn.V: return KeyCode.V; case Btn.F1: return KeyCode.F1;
                default: return KeyCode.Escape;
            }
        }
        public static bool Held(Btn b) { return Input.GetKey(ToKey(b)); }
        public static bool Down(Btn b) { return Input.GetKeyDown(ToKey(b)); }
        public static Vector2 Look { get { return new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")); } }
        public static float Scroll { get { return Input.mouseScrollDelta.y; } }
        public static bool MouseDown(int i) { return Input.GetMouseButtonDown(i); }
        public static bool MouseHeld(int i) { return Input.GetMouseButton(i); }
        public static bool MouseUp(int i) { return Input.GetMouseButtonUp(i); }
#endif
    }
}
