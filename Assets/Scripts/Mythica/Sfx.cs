using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mythica
{
    public enum SfxKind { Tap, Open, Close, Coin, Food, Crystal, Buy, Feed, Grow, LevelUp, Hatch, Place, Breed, Goal, Gift, Error, Pop }

    // Little sound effects, generated in code like the music. Notes are picked from A major/minor
    // so they sit nicely on top of the island's song.
    public static class Sfx
    {
        const int Rate = 32000;
        static readonly Dictionary<SfxKind, AudioClip> clips = new Dictionary<SfxKind, AudioClip>();
        static readonly Dictionary<SfxKind, float> lastPlayed = new Dictionary<SfxKind, float>();
        static AudioSource source;

        public static bool Enabled = true;

        public static void Play(SfxKind kind, float volume = 1f, float pitch = 1f)
        {
            if (!Enabled) return;
            var gm = GameManager.Instance;
            if (gm == null || !gm.Started) return;   // browsers block audio before the first click anyway
            float now = Time.unscaledTime;
            float last;
            // Many coins at once should sound like one jingle, not a wall of noise.
            if (lastPlayed.TryGetValue(kind, out last) && now - last < 0.06f) return;
            lastPlayed[kind] = now;

            if (source == null)
            {
                source = gm.gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                source.priority = 0;
            }
            source.pitch = pitch;
            source.PlayOneShot(Get(kind), volume * 0.7f);
        }

        // A slightly different pitch each time keeps repeated taps from sounding robotic.
        public static void PlayVaried(SfxKind kind, float volume = 1f)
        {
            Play(kind, volume, UnityEngine.Random.Range(0.94f, 1.06f));
        }

        static AudioClip Get(SfxKind kind)
        {
            AudioClip clip;
            if (clips.TryGetValue(kind, out clip) && clip != null) return clip;
            float[] buf = Render(kind);
            clip = AudioClip.Create("sfx-" + kind, buf.Length, 1, Rate, false);
            clip.SetData(buf, 0);
            return clips[kind] = clip;
        }

        static float Hz(int midi) { return 440f * Mathf.Pow(2f, (midi - 69) / 12f); }

        static float[] Render(SfxKind kind)
        {
            var rng = new System.Random((int)kind * 7919 + 13);
            switch (kind)
            {
                case SfxKind.Tap:
                {
                    var b = Buf(0.08f);
                    Sweep(b, 0f, 0.06f, 900f, 620f, 0.5f, Wave.Sine);
                    return Fin(b, 0.45f);
                }
                case SfxKind.Pop:
                {
                    var b = Buf(0.1f);
                    Sweep(b, 0f, 0.08f, 500f, 1100f, 0.6f, Wave.Sine);
                    return Fin(b, 0.5f);
                }
                case SfxKind.Open:
                {
                    var b = Buf(0.16f);
                    Sweep(b, 0f, 0.12f, 380f, 760f, 0.5f, Wave.Triangle);
                    Bell(b, 0.05f, Hz(88), 0.25f, 0.1f);
                    return Fin(b, 0.45f);
                }
                case SfxKind.Close:
                {
                    var b = Buf(0.12f);
                    Sweep(b, 0f, 0.1f, 700f, 340f, 0.5f, Wave.Triangle);
                    return Fin(b, 0.4f);
                }
                case SfxKind.Coin:
                {
                    var b = Buf(0.35f);
                    Bell(b, 0f, Hz(88), 0.6f, 0.07f);     // E6
                    Bell(b, 0.06f, Hz(93), 0.8f, 0.28f);  // A6
                    return Fin(b, 0.55f);
                }
                case SfxKind.Food:
                {
                    var b = Buf(0.35f);
                    Bell(b, 0f, Hz(76), 0.6f, 0.08f);
                    Bell(b, 0.07f, Hz(81), 0.8f, 0.25f);
                    return Fin(b, 0.55f);
                }
                case SfxKind.Crystal:
                {
                    var b = Buf(0.6f);
                    int[] notes = { 93, 97, 100, 105 };
                    for (int i = 0; i < notes.Length; i++) Bell(b, i * 0.05f, Hz(notes[i]), 0.6f, 0.4f);
                    return Fin(b, 0.5f);
                }
                case SfxKind.Buy:
                {
                    var b = Buf(0.45f);
                    Noise(b, 0f, 0.05f, 0.35f, rng);
                    Bell(b, 0.02f, Hz(81), 0.6f, 0.1f);
                    Bell(b, 0.09f, Hz(88), 0.6f, 0.1f);
                    Bell(b, 0.16f, Hz(93), 0.8f, 0.28f);
                    return Fin(b, 0.55f);
                }
                case SfxKind.Feed:
                {
                    // Three crunchy munches.
                    var b = Buf(0.42f);
                    for (int i = 0; i < 3; i++)
                    {
                        Noise(b, i * 0.12f, 0.07f, 0.7f, rng, 0.25f);
                        Sweep(b, i * 0.12f, 0.06f, 220f - i * 20f, 120f, 0.6f, Wave.Sine);
                    }
                    return Fin(b, 0.5f);
                }
                case SfxKind.Grow:
                {
                    var b = Buf(0.6f);
                    int[] notes = { 69, 73, 76, 81 };
                    for (int i = 0; i < notes.Length; i++) Tone(b, i * 0.07f, 0.16f, Hz(notes[i]), 0.5f, Wave.Triangle);
                    Bell(b, 0.28f, Hz(93), 0.5f, 0.3f);
                    return Fin(b, 0.55f);
                }
                case SfxKind.LevelUp:
                {
                    // A little fanfare: A major arpeggio and a held chord.
                    var b = Buf(1.3f);
                    int[] notes = { 69, 73, 76, 81 };
                    for (int i = 0; i < notes.Length; i++) Tone(b, i * 0.1f, 0.14f, Hz(notes[i]), 0.55f, Wave.Square);
                    foreach (int n in new[] { 81, 85, 88 }) Tone(b, 0.42f, 0.8f, Hz(n), 0.35f, Wave.Square);
                    for (int i = 0; i < 6; i++) Bell(b, 0.45f + i * 0.08f, Hz(93 + (i % 3) * 4), 0.25f, 0.3f);
                    return Fin(b, 0.6f);
                }
                case SfxKind.Hatch:
                {
                    var b = Buf(0.8f);
                    Noise(b, 0f, 0.04f, 0.8f, rng, 0.5f);          // crack
                    Noise(b, 0.09f, 0.05f, 0.7f, rng, 0.5f);       // crack
                    Sweep(b, 0.16f, 0.25f, 300f, 1200f, 0.5f, Wave.Triangle);
                    for (int i = 0; i < 5; i++) Bell(b, 0.3f + i * 0.06f, Hz(88 + i * 3), 0.35f, 0.3f);
                    return Fin(b, 0.55f);
                }
                case SfxKind.Place:
                {
                    var b = Buf(0.4f);
                    Sweep(b, 0f, 0.16f, 160f, 60f, 0.9f, Wave.Sine);
                    Noise(b, 0f, 0.05f, 0.3f, rng, 0.2f);
                    Bell(b, 0.08f, Hz(88), 0.3f, 0.25f);
                    return Fin(b, 0.55f);
                }
                case SfxKind.Breed:
                {
                    var b = Buf(0.9f);
                    int[] notes = { 76, 81, 85, 88, 93 };
                    for (int i = 0; i < notes.Length; i++) Bell(b, i * 0.09f, Hz(notes[i]), 0.45f, 0.4f);
                    return Fin(b, 0.5f);
                }
                case SfxKind.Goal:
                case SfxKind.Gift:
                {
                    var b = Buf(0.9f);
                    int[] notes = kind == SfxKind.Goal ? new[] { 81, 85, 88, 93 } : new[] { 76, 81, 88, 93 };
                    for (int i = 0; i < notes.Length; i++) Bell(b, i * 0.08f, Hz(notes[i]), 0.6f, 0.45f);
                    Tone(b, 0.24f, 0.4f, Hz(69), 0.3f, Wave.Triangle);
                    return Fin(b, 0.55f);
                }
                default: // Error
                {
                    var b = Buf(0.28f);
                    Tone(b, 0f, 0.1f, 233f, 0.4f, Wave.Square);
                    Tone(b, 0.12f, 0.12f, 196f, 0.4f, Wave.Square);
                    return Fin(b, 0.35f);
                }
            }
        }

        enum Wave { Sine, Triangle, Square }

        static float[] Buf(float seconds) { return new float[(int)(seconds * Rate)]; }

        static float Osc(Wave w, double phase)
        {
            double p = phase - Math.Floor(phase);
            switch (w)
            {
                case Wave.Triangle: return (float)(p < 0.5 ? 4 * p - 1 : 3 - 4 * p);
                // A soft square: a few odd harmonics instead of a harsh edge.
                case Wave.Square:
                    return (float)(Math.Sin(2 * Math.PI * p) + Math.Sin(6 * Math.PI * p) / 3 + Math.Sin(10 * Math.PI * p) / 5) * 0.8f;
                default: return (float)Math.Sin(2 * Math.PI * p);
            }
        }

        static void Tone(float[] b, float start, float dur, float hz, float vel, Wave w)
        {
            int s0 = (int)(start * Rate), n = (int)(dur * Rate);
            double phase = 0;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Min(1f, t / 0.005f) * Mathf.Min(1f, (dur - t) / 0.03f);
                phase += hz / Rate;
                b[s0 + i] += Osc(w, phase) * vel * env;
            }
        }

        static void Sweep(float[] b, float start, float dur, float fromHz, float toHz, float vel, Wave w)
        {
            int s0 = (int)(start * Rate), n = (int)(dur * Rate);
            double phase = 0;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float k = i / (float)n;
                float hz = Mathf.Lerp(fromHz, toHz, k);
                float env = Mathf.Min(1f, i / (Rate * 0.004f)) * (1f - k);
                phase += hz / Rate;
                b[s0 + i] += Osc(w, phase) * vel * env;
            }
        }

        // A bell: a sine with a quiet overtone and a long exponential tail.
        static void Bell(float[] b, float start, float hz, float vel, float decay)
        {
            int s0 = (int)(start * Rate);
            for (int i = 0; s0 + i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Min(1f, t / 0.003f) * Mathf.Exp(-t / decay);
                if (env < 0.001f && t > 0.01f) break;
                b[s0 + i] += (Mathf.Sin(2f * Mathf.PI * hz * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * hz * 2.76f * t)) * vel * env;
            }
        }

        // Noise, optionally darkened by a simple low-pass (smaller tone = darker).
        static void Noise(float[] b, float start, float dur, float vel, System.Random rng, float tone = 1f)
        {
            int s0 = (int)(start * Rate), n = (int)(dur * Rate);
            float y = 0f;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float x = (float)(rng.NextDouble() * 2.0 - 1.0);
                y += (x - y) * tone;
                float env = 1f - i / (float)n;
                b[s0 + i] += y * vel * env * env;
            }
        }

        static float[] Fin(float[] b, float target)
        {
            float peak = 0f;
            for (int i = 0; i < b.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(b[i]));
            if (peak > 1e-5f)
            {
                float g = target / peak;
                for (int i = 0; i < b.Length; i++) b[i] *= g;
            }
            // Short fade at the end so nothing clicks.
            int fade = Mathf.Min(b.Length, Rate / 100);
            for (int i = 0; i < fade; i++) b[b.Length - 1 - i] *= i / (float)fade;
            return b;
        }
    }
}
