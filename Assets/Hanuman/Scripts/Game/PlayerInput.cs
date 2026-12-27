using Hanuman.Core;
using UnityEngine;

namespace Hanuman.Game
{
    /// <summary>Keyboard and gamepad. Presses are kept until a game step uses them, so none are lost between steps.</summary>
    public sealed class PlayerInput : IInputSource
    {
        bool jump, action;
        static bool Held(params KeyCode[] keys) { foreach (var k in keys) if (Input.GetKey(k)) return true; return false; }
        static bool Down(params KeyCode[] keys) { foreach (var k in keys) if (Input.GetKeyDown(k)) return true; return false; }
        static readonly KeyCode[] JumpKeys = { KeyCode.Space, KeyCode.JoystickButton0 }, ActionKeys = { KeyCode.X, KeyCode.J, KeyCode.Return, KeyCode.JoystickButton2 };
        public bool PausePressed => Down(KeyCode.P, KeyCode.Escape, KeyCode.JoystickButton7);
        public bool MutePressed => Down(KeyCode.M);

        public void Gather() { jump |= Down(JumpKeys); action |= Down(ActionKeys); }
        static readonly KeyCode[] MenuKeys = { KeyCode.Return, KeyCode.KeypadEnter, KeyCode.JoystickButton0 };
        int lastX, lastY; float repeat;
        public MenuInput ReadMenu(bool typing)
        {
            int x = Way(Held(KeyCode.RightArrow), Held(KeyCode.LeftArrow), typing ? 0 : Axis("Horizontal")), y = Way(Held(KeyCode.DownArrow) || !typing && Held(KeyCode.S), Held(KeyCode.UpArrow) || !typing && Held(KeyCode.W), typing ? 0 : -Axis("Vertical")); float now = Time.unscaledTime;
            if (typing) { x = x != 0 ? x : Pad("Horizontal"); y = y != 0 ? y : -Pad("Vertical"); }
            // A held direction moves once, waits a little, and then keeps moving.
            bool fresh = x != lastX || y != lastY; bool go = fresh || now >= repeat; if (go) repeat = now + (fresh ? .4f : .12f); lastX = x; lastY = y;
            return new MenuInput { X = go ? x : 0, Y = go ? y : 0, Confirm = Down(MenuKeys) || !typing && Down(KeyCode.Space, KeyCode.X), Back = Down(KeyCode.Escape, KeyCode.JoystickButton1) || !typing && Down(KeyCode.P, KeyCode.Backspace, KeyCode.JoystickButton7), Erase = Down(KeyCode.JoystickButton2), Typed = typing ? Input.inputString : "" };
        }
        // Unity's axes also listen to A, D, W and S, which are letters while a name is typed.
        static int Pad(string axis) => Held(KeyCode.A, KeyCode.D, KeyCode.W, KeyCode.S) ? 0 : Way(false, false, Axis(axis));
        static int Way(bool more, bool less, float axis) => more == less ? (axis > .5f ? 1 : axis < -.5f ? -1 : 0) : more ? 1 : -1;
        public Intent Take()
        {
            var i = new Intent { Jump = jump, Action = action, JumpHeld = Held(JumpKeys), ActionHeld = Held(ActionKeys) }; jump = action = false;
            i.X = (Held(KeyCode.RightArrow, KeyCode.D) ? 1 : 0) - (Held(KeyCode.LeftArrow, KeyCode.A) ? 1 : 0); i.Y = (Held(KeyCode.DownArrow, KeyCode.S) ? 1 : 0) - (Held(KeyCode.UpArrow, KeyCode.W) ? 1 : 0);
            if (i.X == 0 && i.Y == 0) { i.X = Axis("Horizontal"); i.Y = -Axis("Vertical"); } return i;
        }
        static float Axis(string name) { try { return Input.GetAxisRaw(name); } catch (System.ArgumentException) { return 0; } }
        public void Forget() { jump = action = false; }
    }
}
