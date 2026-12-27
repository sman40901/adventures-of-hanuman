using Hanuman.Core;

namespace Hanuman.Game
{
    // The three parts of the game that touch the outside world. GameRoot takes any component on its own object that fits,
    // and adds the standard one if there is none. Saved games work the same way, through IProfileStore. To swap a part, write a component with its interface and drop it on the Hanuman object.

    /// <summary>Shows a frame. The standard one is FrameRenderer.</summary>
    public interface IFrameView { void Setup(ContentLoader content); void Show(Frame frame); }

    /// <summary>Plays effects and music by name. The standard one is SoundPlayer.</summary>
    public interface ISoundOutput { bool Muted { get; set; } void Setup(ContentLoader content); void Effect(string id); void Music(string id, bool paused, float dt); }

    /// <summary>Tells what the player wants. The standard one is PlayerInput, for keyboard and gamepad.</summary>
    public interface IInputSource
    {
        /// <summary>typing: letters go into a name, so they must not pause, mute or move.</summary>
        MenuInput ReadMenu(bool typing);
        bool PausePressed { get; } bool MutePressed { get; }
        /// <summary>Called once per screen frame. Remember presses here.</summary>
        void Gather();
        /// <summary>Called once per game step. Hands over what was remembered and forgets it.</summary>
        Intent Take();
        void Forget();
    }
}
