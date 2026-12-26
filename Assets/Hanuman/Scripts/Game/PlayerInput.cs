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
