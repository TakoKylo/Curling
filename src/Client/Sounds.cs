using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Audio;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Curling
{
    /// <summary>
    /// What plays the recordings that came with the hall. Those of one kind are called after it with a number
    /// behind it (clack-1, clack-2): one of them is picked each time, never the same twice in a row.
    /// </summary>
    internal static class Sounds
    {
        private const int Voices = 24;

        // Only 32 sounds can be heard at once, and every player has some that go on all the time, mostly silent. With
        // more than that a new one has to wait for a place, and a clack would come late. So this many voices always
        // keep a place, by playing nothing.
        private const int Kept = 5;

        private sealed class Set
        {
            public AudioClip[] Clips;
            private int last = -1;

            public AudioClip Next()
            {
                int next = Random.Range(0, Clips.Length - (last < 0 || Clips.Length == 1 ? 0 : 1));
                if (last >= 0 && Clips.Length > 1 && next >= last) next++;
                last = next;
                return Clips[next];
            }
        }

        private static readonly Dictionary<string, Set> sets = new Dictionary<string, Set>();
        private static readonly List<AudioSource> voices = new List<AudioSource>();     // the first ones keep a place
        private static AudioClip nothing;

        /// <summary>The one of the game's pucks, for the same volume slider as everything else in the game.</summary>
        public static AudioMixerGroup Mixer { get; set; }

        private static Set Of(string set)
        {
            if (sets.TryGetValue(set, out var known)) return known;
            var clips = Bundle.Clips(set);
            if (clips.Length == 0) return null;
            return sets[set] = new Set { Clips = clips };
        }

        /// <summary>The first of a set, for what goes on for a while.</summary>
        public static AudioClip Clip(string set) => Of(set)?.Clips[0];

        /// <summary>Every frame while the hall is up.</summary>
        public static void Tick()
        {
            voices.RemoveAll(voice => !voice);
            if (!nothing)
            {
                nothing = AudioClip.Create("nothing", 4800, 1, 48000, false);
                nothing.SetData(new float[4800], 0);
            }
            while (voices.Count < Kept) voices.Add(Make("Curling Sound"));
            for (int i = 0; i < Kept; i++)
            {
                var voice = voices[i];
                if (voice.isPlaying) continue;
                voice.clip = nothing;
                voice.loop = true;
                // Loud, as far as the game can tell, or the place would go to something else.
                voice.volume = 1f;
                voice.spatialBlend = 0f;
                voice.outputAudioMixerGroup = Mixer;
                voice.Play();
            }
        }

        /// <summary>One of a set, at a place. Up to <paramref name="near"/> metres away it has its full volume, twice as far half of that.</summary>
        public static void Play(string set, Vector3 where, float volume, float near = 4f, float pitch = 1f, int priority = 128)
        {
            var from = Of(set);
            if (from == null || volume <= 0.003f) return;
            var voice = Free();
            voice.transform.position = where;
            voice.clip = from.Next();
            voice.loop = false;
            voice.volume = Mathf.Clamp01(volume);
            voice.pitch = pitch * Random.Range(0.96f, 1.04f);
            voice.minDistance = near;
            voice.spatialBlend = 1f;
            voice.priority = priority;
            voice.outputAudioMixerGroup = Mixer;
            voice.Play();
        }

        private static AudioSource Free()
        {
            voices.RemoveAll(voice => !voice);
            bool Waits(AudioSource voice) => nothing && voice.clip == nothing;
            var free = voices.FirstOrDefault(voice => Waits(voice) && !voice.isVirtual) ?? voices.FirstOrDefault(voice => Waits(voice) || !voice.isPlaying);
            if (free) return free;
            if (voices.Count >= Voices) return voices.OrderBy(voice => voice.clip.length - voice.time).First();
            voices.Add(Make("Curling Sound"));
            return voices[voices.Count - 1];
        }

        public static AudioSource Make(string name)
        {
            var made = new GameObject(name) { hideFlags = HideFlags.HideAndDontSave }.AddComponent<AudioSource>();
            Object.DontDestroyOnLoad(made.gameObject);
            made.playOnAwake = false;
            made.dopplerLevel = 0f;
            made.rolloffMode = AudioRolloffMode.Logarithmic;
            made.maxDistance = 120f;
            return made;
        }

        public static void Clean()
        {
            foreach (var voice in voices)
                if (voice) Object.Destroy(voice.gameObject);
            voices.Clear();
            sets.Clear();
            if (nothing) Object.Destroy(nothing);
            nothing = null;
            Mixer = null;
        }
    }

    /// <summary>A sound that goes on and is louder and higher the faster something moves. It rests when nothing moves.</summary>
    internal class MovingSound
    {
        private const float RestAfter = 0.6f;

        private readonly string set;
        private readonly float near;
        private readonly int priority;
        private AudioSource source;
        private float volume, quietFor;

        protected MovingSound(string set, float near, int priority)
        {
            this.set = set;
            this.near = near;
            this.priority = priority;
        }

        /// <param name="rise">How quickly it gets louder, and how quickly quieter: the share of the way for each second.</param>
        protected void Tick(Vector3 at, float loud, float pitch, float rise, float fall)
        {
            volume = Mathf.Lerp(volume, loud, 1f - Mathf.Exp(-Time.deltaTime * (loud > volume ? rise : fall)));
            if (volume < 0.004f && loud <= 0f)
            {
                volume = 0f;
                quietFor += Time.deltaTime;
                if (source && source.isPlaying && quietFor > RestAfter) source.Pause();
                if (source) source.volume = 0f;
                return;
            }
            quietFor = 0f;
            if (!source)
            {
                var clip = Sounds.Clip(set);
                if (!clip) return;
                source = Sounds.Make("Curling " + set);
                source.clip = clip;
                source.loop = true;
                source.minDistance = near;
                source.spatialBlend = 1f;
                source.priority = priority;
                source.time = Random.Range(0f, clip.length * 0.95f);
            }
            source.outputAudioMixerGroup = Sounds.Mixer;
            source.transform.position = at;
            source.volume = volume;
            source.pitch = pitch;
            if (!source.isPlaying) source.Play();
        }

        public void Stop()
        {
            if (source) Object.Destroy(source.gameObject);
            source = null;
        }
    }

    /// <summary>The rumble of a stone over the pebbles. Curling is called the roaring game for it.</summary>
    internal sealed class SlideSound : MovingSound
    {
        public SlideSound() : base("slide", 3.5f, 70) { }

        public void Tick(Vector3 at, float speed, bool onIce)
        {
            float share = Mathf.Clamp01(speed / 7f);
            float loud = speed < 0.02f ? 0f : 0.12f + 0.72f * Mathf.Pow(share, 0.75f);
            Tick(at + Vector3.up * 0.05f, onIce ? loud : loud * 0.45f, (onIce ? 0.74f : 0.5f) + 0.5f * share, 20f, 12f);
        }
    }

    /// <summary>A broom going back and forth on the ice. It stops at the end of every stroke, and the sound with it.</summary>
    internal sealed class SweepSound : MovingSound
    {
        private const float Slowest = 0.35f, Fast = 4.5f;

        public SweepSound() : base("sweep", 2.2f, 90) { }

        public void Tick(Vector3 at, float speed)
        {
            float share = Mathf.Clamp01((speed - Slowest) / (Fast - Slowest));
            Tick(at, share <= 0f ? 0f : 0.10f + 0.80f * Mathf.Pow(share, 0.8f), 0.82f + 0.36f * share, 45f, 28f);
        }
    }
}
