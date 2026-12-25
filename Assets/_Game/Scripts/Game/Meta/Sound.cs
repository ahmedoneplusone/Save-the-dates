using System.Collections.Generic;
using UnityEngine;

namespace Alhaq.Game.Meta
{
    /// <summary>
    /// Sound effects and music from Resources/Audio. Effects come from a small pool with a per-sound rate limit,
    /// so twenty balls hitting at once stay pleasant; numbered variants (break_1..3) are picked at random.
    /// Music crossfades between the map, play, boss and title loops.
    /// </summary>
    public sealed class Sound
    {
        public static Sound I { get; private set; }

        readonly GameObject _go;
        readonly AudioSource[] _pool = new AudioSource[12];
        readonly AudioSource _musicA, _musicB;
        // The kid's lines have a channel of their own. They used to share the twelve effect channels, which are handed out
        // in turn: a big combo plays more than twelve hits and breaks while he is still talking, so his channel came
        // round again and his last line was cut off mid-word. Now only his own next line can interrupt him.
        readonly AudioSource _voice;
        AudioSource _musicOn;
        readonly Dictionary<string, AudioClip[]> _clips = new Dictionary<string, AudioClip[]>();
        readonly Dictionary<string, float> _lastPlayed = new Dictionary<string, float>();
        string _track;
        float _fade = 1f;
        int _next;
        public bool SfxOn = true, MusicOn = true, HapticsOn = true;
        const float MusicVolume = 0.55f;

        // Ducking: while the kid speaks (any voice_ clip) the music dips about 8 dB and the ambience a little, so the
        // music never covers his words; it dips in ~60 ms and comes back over ~350 ms once he has finished. His short
        // grunt as he takes aim dips it only about 3 dB, so aiming again and again doesn't pump the music.
        const float DuckLevel = 0.4f, DuckLight = 0.7f;

        /// <summary>How young the kid sounds. His lines were recorded in a 10-year-old's voice when the hero was update 1.2's
        /// teen; the little kid (حمودي) is younger. Every voice_ clip is played this much faster, which raises the pitch and
        /// the mouth's resonances together, the way the same voice sounds from a smaller child (1 = as recorded; the
        /// clips themselves are not changed).</summary>
        public const float KidVoice = 1.12f;
        /// <summary>Her lines are his clips played higher (update 1.7), until she has a voice of her own.</summary>
        public const float RoyaVoice = 1.32f;
        public static float VoicePitch = KidVoice;
        float _duck = 1f, _duckUntil, _duckTo = DuckLevel;

        public Sound(Transform parent)
        {
            I = this;
            _go = new GameObject("Sound");
            _go.transform.SetParent(parent, false);
            for (int i = 0; i < _pool.Length; i++)
            {
                _pool[i] = _go.AddComponent<AudioSource>();
                _pool[i].playOnAwake = false;
            }
            _voice = _go.AddComponent<AudioSource>();
            _voice.playOnAwake = false;
            _musicA = _go.AddComponent<AudioSource>();
            _musicB = _go.AddComponent<AudioSource>();
            _amb = _go.AddComponent<AudioSource>();
            foreach (var m in new[] { _musicA, _musicB, _amb }) { m.loop = true; m.playOnAwake = false; m.volume = 0; }
            _musicOn = _musicA;
        }

        // ------------------------------------------------------------------ ambience: one quiet loop under the play screen
        readonly AudioSource _amb;
        string _ambName;
        const float AmbienceVolume = 0.32f;

        /// <summary>The background bed for the level's time of day (birds, crickets, wind and fire, cicadas); null for none.</summary>
        public void Ambience(string name)
        {
            if (name == _ambName) return;
            _ambName = name;
            var clip = string.IsNullOrEmpty(name) ? null : Resources.Load<AudioClip>("Audio/" + name);
            _amb.clip = clip;
            _amb.volume = 0f;
            _ambLevel = 0f;
            if (clip != null && SfxOn) _amb.Play(); else _amb.Stop();
        }

        float _ambLevel;

        void TickAmbience(float dt)
        {
            bool on = SfxOn && _amb.clip != null;
            if (on && !_amb.isPlaying) _amb.Play();
            _ambLevel = Mathf.MoveTowards(_ambLevel, on ? AmbienceVolume : 0f, dt * 0.6f);
            _amb.volume = _ambLevel * Mathf.Lerp(0.6f, 1f, (_duck - DuckLevel) / (1f - DuckLevel));
            if (!on && _amb.isPlaying && _ambLevel <= 0f) _amb.Stop();
        }

        AudioClip[] Clips(string name)
        {
            if (_clips.TryGetValue(name, out var c)) return c;
            var list = new List<AudioClip>();
            var one = Resources.Load<AudioClip>("Audio/" + name);
            if (one != null) list.Add(one);
            for (int i = 1; i <= 6; i++)
            {
                var v = Resources.Load<AudioClip>("Audio/" + name + "_" + i);
                if (v != null) list.Add(v); else if (i > 1) break;
            }
            c = list.ToArray();
            _clips[name] = c;
            return c;
        }

        /// <summary>Play an effect. minGap stops the same sound stacking up inside a few milliseconds.</summary>
        public void Play(string name, float volume = 1f, float pitch = 1f, float minGap = 0.03f)
        {
            if (!SfxOn || string.IsNullOrEmpty(name)) return;
            var clips = Clips(name);
            if (clips.Length == 0) return;
            float now = Time.unscaledTime;
            if (_lastPlayed.TryGetValue(name, out float last) && now - last < minGap) return;
            _lastPlayed[name] = now;
            bool voice = name.StartsWith("voice_");
            // رؤيا has her own recorded lines (update 1.7): play roya_<clip> at natural pitch when she is the one playing;
            // only where she has no clip of her own (a line she never says) does she fall back to his, raised in pitch.
            bool royaReal = false;
            if (voice && Alhaq.Core.HeroPlaying.Roya)
            {
                var rc = Clips("roya_" + name);
                if (rc.Length > 0) { clips = rc; royaReal = true; }
            }
            // his grunts and gasps (aiming, kicking, a near miss) never interrupt a line he is in the middle of
            bool small = name == "voice_ready" || name.StartsWith("voice_nv") || name.StartsWith("voice_kick");
            bool ownChannel = voice && !(small && _voice.isPlaying);
            var src = ownChannel ? _voice : _pool[_next];
            if (!ownChannel) _next = (_next + 1) % _pool.Length;
            src.clip = clips[clips.Length == 1 ? 0 : Random.Range(0, clips.Length)];
            if (voice) pitch *= royaReal ? 1f : VoicePitch;
            src.volume = volume;
            src.pitch = pitch;
            src.Play();
            if (voice)
            {
                float level = name == "voice_ready" ? DuckLight : DuckLevel;
                if (now >= _duckUntil || level < _duckTo) _duckTo = level;
                _duckUntil = Mathf.Max(_duckUntil, now + src.clip.length / Mathf.Max(0.1f, pitch) + 0.1f);
            }
        }

        readonly List<(float at, string name, float volume)> _later = new List<(float, string, float)>();

        /// <summary>Play an effect a moment from now (a voice line after the combo sting).</summary>
        public void PlayLater(string name, float delay, float volume = 1f)
        {
            if (string.IsNullOrEmpty(name)) return;
            _later.Add((Time.unscaledTime + delay, name, volume));
        }

        readonly Dictionary<string, AudioClip[]> _music = new Dictionary<string, AudioClip[]>();
        static readonly Dictionary<string, string> Borrow = new Dictionary<string, string> { { "title", "map" }, { "boss", "play" } };
        readonly Dictionary<string, (int key, int pick)> _picked = new Dictionary<string, (int, int)>();
        int _key = int.MinValue;

        /// <summary>The tracks for one slot: music_play_a, music_play_b, ... (or the single music_play).</summary>
        AudioClip[] MusicClips(string slot)
        {
            if (_music.TryGetValue(slot, out var c)) return c;
            var list = new List<AudioClip>();
            for (char v = 'a'; v <= 'h'; v++)
            {
                var clip = Resources.Load<AudioClip>("Audio/music_" + slot + "_" + v);
                if (clip != null) list.Add(clip);
            }
            if (list.Count == 0)
            {
                var one = Resources.Load<AudioClip>("Audio/music_" + slot);
                if (one != null) list.Add(one);
            }
            c = list.ToArray();
            _music[slot] = c;
            return c;
        }

        /// <summary>
        /// Switch the music: title, map, play or boss. Every slot has a few tracks; a new key (a new level, the map
        /// after a level) picks one at random, never the one heard last time in that slot, so players don't hear
        /// the same loop level after level. The same key (a retry, a revive) keeps the same track.
        /// </summary>
        public void Music(string track, int key = 0)
        {
            // a slot with no tracks of its own borrows another's: the title plays the map's, a boss level the play
            // tracks (the music is four voice-only loops: music_play_a/b and music_map_a/b). The title and the first
            // map then share one pick, so the music carries straight on from the title into the map.
            if (track != null && Borrow.TryGetValue(track, out var lender) && MusicClips(track).Length == 0) track = lender;
            if (track == _track && key == _key) return;
            _track = track;
            _key = key;
            AudioClip clip = null;
            if (!string.IsNullOrEmpty(track))
            {
                var clips = MusicClips(track);
                if (clips.Length > 0)
                {
                    int pick;
                    bool seen = _picked.TryGetValue(track, out var last);
                    if (seen && last.key == key) pick = last.pick;
                    else if (clips.Length == 1) pick = 0;
                    else if (!seen) pick = Random.Range(0, clips.Length);
                    else
                    {
                        pick = Random.Range(0, clips.Length - 1);
                        if (pick >= last.pick) pick++;
                    }
                    _picked[track] = (key, pick);
                    clip = clips[Mathf.Clamp(pick, 0, clips.Length - 1)];
                }
            }
            if (clip != null && clip == _musicOn.clip && _musicOn.isPlaying) return;   // same loop carries on
            var incoming = _musicOn == _musicA ? _musicB : _musicA;
            incoming.clip = clip;
            incoming.volume = 0;
            if (clip != null && MusicOn) incoming.Play();
            _musicOn = incoming;
            _fade = 0f;
        }

        public void SetMusic(bool on)
        {
            MusicOn = on;
            if (!on) { _musicA.Stop(); _musicB.Stop(); }
            else if (_musicOn.clip != null && !_musicOn.isPlaying) { _musicOn.Play(); _fade = 0f; }
        }

        public void Tick(float dt)
        {
            for (int i = _later.Count - 1; i >= 0; i--)
            {
                if (Time.unscaledTime < _later[i].at) continue;
                var (_, name, volume) = _later[i];
                _later.RemoveAt(i);
                Play(name, volume, 1f, 0f);
            }
            float duckTo = Time.unscaledTime < _duckUntil ? _duckTo : 1f;
            _duck += (duckTo - _duck) * (1f - Mathf.Exp(-dt / (duckTo < _duck ? 0.06f : 0.35f)));
            TickAmbience(dt);
            var other = _musicOn == _musicA ? _musicB : _musicA;
            if (_fade < 1f) _fade = Mathf.Min(1f, _fade + dt / 0.8f);
            _musicOn.volume = MusicOn ? MusicVolume * _fade * _duck : 0;
            other.volume = MusicOn ? MusicVolume * (1f - _fade) * _duck : 0;
            if (_fade >= 1f && other.isPlaying) other.Stop();
        }

        /// <summary>A very short buzz on phones that support it (Android); nothing elsewhere.</summary>
        public void Buzz(int ms = 12)
        {
            if (!HapticsOn) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    if (vibrator == null) return;
                    using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                    {
                        if (version.GetStatic<int>("SDK_INT") >= 26)
                        {
                            using (var effect = new AndroidJavaClass("android.os.VibrationEffect"))
                            using (var oneShot = effect.CallStatic<AndroidJavaObject>("createOneShot", (long)ms, 80))
                                vibrator.Call("vibrate", oneShot);
                        }
                        else vibrator.Call("vibrate", (long)ms);
                    }
                }
            }
            catch
            {
                // Fallback: a full-length buzz. This reference is also what makes Unity add the
                // VIBRATE permission to the Android manifest, which the short buzz above needs.
                if (ms >= 40) Handheld.Vibrate();
            }
#elif UNITY_IOS && !UNITY_EDITOR
            // the Taptic Engine (AlhaqHaptics.mm): a light tap for the small ones, medium, heavy for the big moments
            try { AlhaqHaptics_Tap(ms < 15 ? 0 : ms < 35 ? 1 : 2); }
            catch { if (ms >= 40) Handheld.Vibrate(); }
#endif
        }

#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void AlhaqHaptics_Tap(int strength);
#endif
    }
}
