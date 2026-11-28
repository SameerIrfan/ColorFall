using System.Collections.Generic;
using UnityEngine;

namespace Colorfall.Services
{
    /// <summary>Music + pooled SFX (GDD 8). Clips load from Resources/Audio by name.</summary>
    public sealed class AudioService
    {
        readonly SaveService save;
        readonly GameObject host;
        readonly AudioSource[] music = new AudioSource[2];
        readonly List<AudioSource> sfx = new List<AudioSource>();
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        int activeMusic;
        string currentTrack;
        float duck = 1f;
        Tween fade;

        public AudioService(SaveService save, GameObject host)
        {
            this.save = save;
            this.host = host;
            for (int i = 0; i < 2; i++)
            {
                music[i] = host.AddComponent<AudioSource>();
                music[i].loop = true;
                music[i].playOnAwake = false;
                music[i].volume = 0f;
            }
            for (int i = 0; i < 12; i++)
            {
                var s = host.AddComponent<AudioSource>();
                s.playOnAwake = false;
                sfx.Add(s);
            }
        }

        AudioClip Clip(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (clips.TryGetValue(name, out var c)) return c;
            c = Resources.Load<AudioClip>("Audio/" + name);
            clips[name] = c;
            return c;
        }

        public float MusicVolume => save.Data.musicVolume;
        public float SfxVolume => save.Data.sfxVolume;

        public void SetMusicVolume(float v) { save.Data.musicVolume = Mathf.Clamp01(v); save.MarkDirty(); ApplyMusicVolume(); }
        public void SetSfxVolume(float v) { save.Data.sfxVolume = Mathf.Clamp01(v); save.MarkDirty(); }

        void ApplyMusicVolume()
        {
            if (fade != null && !fade.Killed) return;
            music[activeMusic].volume = save.Data.musicVolume * duck;
        }

        public void PlayMusic(string track, float crossfade = 1.4f)
        {
            if (currentTrack == track) return;
            var clip = Clip(track);
            currentTrack = track;
            if (clip == null) return;
            var from = music[activeMusic];
            activeMusic = 1 - activeMusic;
            var to = music[activeMusic];
            to.clip = clip;
            to.time = 0f;
            to.volume = 0f;
            to.Play();
            float fromStart = from.volume;
            fade?.Kill();
            fade = Tween.Run(crossfade, k =>
            {
                to.volume = save.Data.musicVolume * duck * k;
                from.volume = fromStart * (1f - k);
            }, Ease.InOutSine, () => { from.Stop(); fade = null; });
        }

        /// <summary>Temporarily lower music (restoration stinger, ads).</summary>
        public void Duck(float level, float seconds)
        {
            duck = level;
            ApplyMusicVolume();
            Tween.Delayed(seconds, () =>
            {
                Tween.Run(0.8f, k => { duck = Mathf.Lerp(level, 1f, k); ApplyMusicVolume(); });
            });
        }

        public void PauseAll(bool paused)
        {
            AudioListener.pause = paused;
        }

        public void Play(string name, float volume = 1f, float pitchJitter = 0.05f, float pitch = 1f, float minInterval = 0.04f)
        {
            if (save.Data.sfxVolume <= 0.001f) return;
            var clip = Clip(name);
            if (clip == null) return;
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(name, out var t) && now - t < minInterval) return;
            lastPlayed[name] = now;
            AudioSource src = null;
            foreach (var s in sfx) if (!s.isPlaying) { src = s; break; }
            if (src == null) src = sfx[0];
            src.clip = clip;
            src.volume = volume * save.Data.sfxVolume;
            src.pitch = pitch * (1f + Random.Range(-pitchJitter, pitchJitter));
            src.Play();
        }
    }
}
