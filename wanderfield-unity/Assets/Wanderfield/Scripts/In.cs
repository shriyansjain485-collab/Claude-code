using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Wanderfield
{
    public enum K { W, A, S, D, Up, Down, Left, Right, Shift, Space, Ctrl, Escape, M, J, F, T, Tab, Plus, Minus, Enter }

    /// <summary>
    /// Works with either the new Input System package or the legacy Input Manager,
    /// whichever the project has enabled (Unity 6 templates default to the new one).
    /// </summary>
    public static class In
    {
#if ENABLE_INPUT_SYSTEM
        static Key Map(K k)
        {
            switch (k)
            {
                case K.W: return Key.W; case K.A: return Key.A; case K.S: return Key.S; case K.D: return Key.D;
                case K.Up: return Key.UpArrow; case K.Down: return Key.DownArrow; case K.Left: return Key.LeftArrow; case K.Right: return Key.RightArrow;
                case K.Shift: return Key.LeftShift; case K.Space: return Key.Space; case K.Ctrl: return Key.LeftCtrl; case K.Escape: return Key.Escape;
                case K.M: return Key.M; case K.J: return Key.J; case K.F: return Key.F; case K.T: return Key.T; case K.Tab: return Key.Tab;
                case K.Plus: return Key.Equals; case K.Minus: return Key.Minus; default: return Key.Enter;
            }
        }

        public static bool Held(K k)
        {
            var kb = Keyboard.current;
            if (kb == null) return false;
            if (k == K.Shift && kb[Key.RightShift].isPressed) return true;
            return kb[Map(k)].isPressed;
        }

        public static bool Down(K k)
        {
            var kb = Keyboard.current;
            return kb != null && kb[Map(k)].wasPressedThisFrame;
        }

        public static Vector2 Look()
        {
            var m = Mouse.current;
            Vector2 v = m != null ? m.delta.ReadValue() * 0.1f : Vector2.zero;
            var gp = Gamepad.current;
            if (gp != null) v += gp.rightStick.ReadValue() * 4f;
            return v;
        }

        public static Vector2 GamepadMove()
        {
            var gp = Gamepad.current;
            return gp != null ? gp.leftStick.ReadValue() : Vector2.zero;
        }

        public static bool GamepadJump() { var gp = Gamepad.current; return gp != null && gp.buttonSouth.wasPressedThisFrame; }
        public static bool GamepadSprint() { var gp = Gamepad.current; return gp != null && gp.leftStickButton.isPressed; }
        public static bool MouseClick() { var m = Mouse.current; return m != null && m.leftButton.wasPressedThisFrame; }
#else
        static KeyCode Map(K k)
        {
            switch (k)
            {
                case K.W: return KeyCode.W; case K.A: return KeyCode.A; case K.S: return KeyCode.S; case K.D: return KeyCode.D;
                case K.Up: return KeyCode.UpArrow; case K.Down: return KeyCode.DownArrow; case K.Left: return KeyCode.LeftArrow; case K.Right: return KeyCode.RightArrow;
                case K.Shift: return KeyCode.LeftShift; case K.Space: return KeyCode.Space; case K.Ctrl: return KeyCode.LeftControl; case K.Escape: return KeyCode.Escape;
                case K.M: return KeyCode.M; case K.J: return KeyCode.J; case K.F: return KeyCode.F; case K.T: return KeyCode.T; case K.Tab: return KeyCode.Tab;
                case K.Plus: return KeyCode.Equals; case K.Minus: return KeyCode.Minus; default: return KeyCode.Return;
            }
        }

        public static bool Held(K k) => Input.GetKey(Map(k)) || (k == K.Shift && Input.GetKey(KeyCode.RightShift));
        public static bool Down(K k) => Input.GetKeyDown(Map(k));
        public static Vector2 Look() => new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
        public static Vector2 GamepadMove() => Vector2.zero;
        public static bool GamepadJump() => false;
        public static bool GamepadSprint() => false;
        public static bool MouseClick() => Input.GetMouseButtonDown(0);
#endif

        public static Vector2 Move()
        {
            Vector2 v = Vector2.zero;
            if (Held(K.W) || Held(K.Up)) v.y += 1;
            if (Held(K.S) || Held(K.Down)) v.y -= 1;
            if (Held(K.D) || Held(K.Right)) v.x += 1;
            if (Held(K.A) || Held(K.Left)) v.x -= 1;
            v += GamepadMove();
            return Vector2.ClampMagnitude(v, 1f);
        }
    }
}
