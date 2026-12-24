namespace Hanuman.Core
{
    /// <summary>What the player wants this step. Keyboard, gamepad, touch and test robots all produce one of these.</summary>
    public struct Intent
    {
        public float X, Y;          // -1..1, Y is down
        public bool Jump, Action;   // went down this step
        public bool JumpHeld, ActionHeld;
        public bool Any => Jump || Action;
    }
}
