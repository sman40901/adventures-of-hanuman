using UnityEngine;

namespace Hanuman.Game
{
    /// <summary>Plays effects by file name and fades between music tracks.</summary>
    public sealed class SoundPlayer : MonoBehaviour
    {
        [Range(0, 1)] public float musicVolume = .55f, effectVolume = .8f; public bool muted;
        ContentLoader content; AudioSource effects, music; string track = "";
        public void Setup(ContentLoader c) { content = c; if (effects != null) return; if (FindListener() == null) gameObject.AddComponent<AudioListener>(); effects = gameObject.AddComponent<AudioSource>(); music = gameObject.AddComponent<AudioSource>(); music.loop = true; music.playOnAwake = effects.playOnAwake = false; }
        static AudioListener FindListener() { foreach (var c in Camera.allCameras) if (c.TryGetComponent<AudioListener>(out var l)) return l; return null; }
        public void Effect(string id) { if (!muted && content.Sfx.TryGetValue(id, out var clip)) effects.PlayOneShot(clip, effectVolume); }
        public void Music(string id, bool paused, float dt)
        {
            float goal = muted ? 0 : musicVolume * (paused ? .3f : 1); bool change = id != track; music.volume = Mathf.MoveTowards(music.volume, change ? 0 : goal, dt * (change ? 1.6f : .8f));
            if (!change || music.isPlaying && music.volume > .01f) return; track = id; music.clip = content.Music.TryGetValue(id ?? "", out var clip) ? clip : null; if (music.clip != null) music.Play(); else music.Stop();
        }
    }
}
