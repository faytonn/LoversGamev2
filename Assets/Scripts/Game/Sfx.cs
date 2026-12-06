using System.Collections.Generic;
using UnityEngine;

namespace LoversGame
{
    // All sounds and music are synthesized at startup (tiny chiptune synth), so no audio files are needed.
    public class Sfx : MonoBehaviour
    {
        public static Sfx I;

        const int SR = 22050;
        const float MusicVolume = 0.32f;

        public AudioClip Cozy, Dance, Romance, Morning;

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource oneShot, music;
        AudioClip pending;
        bool switching;
        static System.Random rng = new System.Random(1234);

        enum Wave { Sine, Square, Tri, Saw, Noise }

        void Awake()
        {
            I = this;
            oneShot = gameObject.AddComponent<AudioSource>();
            oneShot.playOnAwake = false;
            music = gameObject.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;
            music.volume = 0f;
            BuildSfx();
            BuildMusic();
        }

        public static void Play(string name, float volume = 1f)
        {
            AudioClip c;
            if (I != null && I.clips.TryGetValue(name, out c)) I.oneShot.PlayOneShot(c, volume);
        }

        public static void Music(AudioClip clip)
        {
            if (I == null) return;
            if (I.music.clip == clip && !I.switching) return;
            I.pending = clip;
            I.switching = true;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (switching)
            {
                music.volume = Mathf.MoveTowards(music.volume, 0f, dt * 1.5f);
                if (music.volume <= 0.001f)
                {
                    music.Stop();
                    music.clip = pending;
                    if (pending != null) music.Play();
                    switching = false;
                }
            }
            else if (music.clip != null)
            {
                music.volume = Mathf.MoveTowards(music.volume, MusicVolume, dt * 0.6f);
            }
        }

        // ---------- synth ----------

        static float Osc(Wave w, double phase, float duty)
        {
            float f = (float)(phase - System.Math.Floor(phase));
            switch (w)
            {
                case Wave.Sine: return Mathf.Sin(f * Mathf.PI * 2f);
                case Wave.Square: return f < duty ? 1f : -1f;
                case Wave.Tri: return 1f - 4f * Mathf.Abs(f - 0.5f);
                case Wave.Saw: return 2f * f - 1f;
                default: return (float)(rng.NextDouble() * 2.0 - 1.0);
            }
        }

        static void Note(float[] buf, float start, float dur, float freq, float vol, Wave w,
                         float attack = 0.005f, float release = 0.05f, float slide = 0f, float duty = 0.5f, bool wrap = false)
        {
            int s0 = Mathf.RoundToInt(start * SR);
            int n = Mathf.RoundToInt(dur * SR);
            double phase = 0;
            release = Mathf.Min(release, dur * 0.9f);
            for (int i = 0; i < n; i++)
            {
                int idx = s0 + i;
                if (wrap) idx %= buf.Length;
                else if (idx >= buf.Length) break;
                float t = i / (float)SR;
                float env = t < attack ? t / attack : 1f;
                float rem = dur - t;
                if (rem < release) env *= rem / release;
                float f = freq * (1f + slide * (t / dur));
                phase += f / SR;
                buf[idx] += Osc(w, phase, duty) * vol * env;
            }
        }

        static float Midi(int m) { return 440f * Mathf.Pow(2f, (m - 69) / 12f); }

        static AudioClip Make(string name, float[] buf)
        {
            for (int i = 0; i < buf.Length; i++) buf[i] = Mathf.Clamp(buf[i], -1f, 1f);
            var clip = AudioClip.Create(name, buf.Length, 1, SR, false);
            clip.SetData(buf, 0);
            return clip;
        }

        static float[] Buf(float seconds) { return new float[Mathf.CeilToInt(seconds * SR)]; }

        void Add(string name, float[] buf) { clips[name] = Make(name, buf); }

        // Soft, cozy sound design: sine/triangle "bells" with gentle attacks and short decays,
        // nothing buzzy or noisy, everything quiet. (Music below is unchanged.)
        static void Bell(float[] buf, float start, float freq, float dur, float vol, float decay = 9f, float overtone = 0.25f)
        {
            int s0 = Mathf.RoundToInt(start * SR);
            int n = Mathf.RoundToInt(dur * SR);
            for (int i = 0; i < n; i++)
            {
                int idx = s0 + i;
                if (idx >= buf.Length) break;
                float t = i / (float)SR;
                float env = Mathf.Min(1f, t / 0.004f) * Mathf.Exp(-decay * t);
                float v = Mathf.Sin(2f * Mathf.PI * freq * t) + overtone * Mathf.Sin(2f * Mathf.PI * freq * 2f * t);
                buf[idx] += v * vol * env;
            }
        }

        static void Glide(float[] buf, float start, float f0, float f1, float dur, float vol, bool tri = false)
        {
            int s0 = Mathf.RoundToInt(start * SR);
            int n = Mathf.RoundToInt(dur * SR);
            double ph = 0;
            for (int i = 0; i < n; i++)
            {
                int idx = s0 + i;
                if (idx >= buf.Length) break;
                float k = i / (float)n;
                float f = Mathf.Lerp(f0, f1, k * k * (3f - 2f * k));
                ph += f / SR;
                float x = (float)(ph - System.Math.Floor(ph));
                float v = tri ? 1f - 4f * Mathf.Abs(x - 0.5f) : Mathf.Sin(x * Mathf.PI * 2f);
                float env = Mathf.Min(1f, k * 30f) * Mathf.Pow(1f - k, 1.5f);
                buf[idx] += v * vol * env;
            }
        }

        static void Hush(float[] buf, float start, float dur, float vol)
        {
            // soft filtered noise (paper / rustle)
            int s0 = Mathf.RoundToInt(start * SR);
            int n = Mathf.RoundToInt(dur * SR);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                int idx = s0 + i;
                if (idx >= buf.Length) break;
                float k = i / (float)n;
                lp += ((float)(rng.NextDouble() * 2.0 - 1.0) - lp) * 0.08f;
                buf[idx] += lp * vol * Mathf.Sin(Mathf.PI * k);
            }
        }

        readonly AudioClip[] talkClips = new AudioClip[4];

        public static void Talk()
        {
            if (I == null) return;
            var c = I.talkClips[Random.Range(0, I.talkClips.Length)];
            if (c != null) I.oneShot.PlayOneShot(c, 1f);
        }

        void BuildSfx()
        {
            oneShot.volume = 0.6f;
            float[] b;

            // dialogue: tiny soft "pip", four pitches so speech feels alive
            float[] pitches = { 620f, 680f, 740f, 800f };
            for (int i = 0; i < 4; i++) { b = Buf(0.06f); Bell(b, 0, pitches[i], 0.06f, 0.07f, 60f, 0.1f); talkClips[i] = Make("talk" + i, b); }
            b = Buf(0.06f); Bell(b, 0, 700f, 0.06f, 0.07f, 60f, 0.1f); Add("talk", b);

            b = Buf(0.12f); Bell(b, 0, 1046f, 0.12f, 0.12f, 30f); Add("blip", b);
            b = Buf(0.22f); Bell(b, 0, 1318f, 0.1f, 0.12f, 28f); Bell(b, 0.06f, 1568f, 0.16f, 0.12f, 22f); Add("select", b);
            b = Buf(0.25f); Bell(b, 0, 880f, 0.12f, 0.1f, 24f); Bell(b, 0.07f, 1318f, 0.18f, 0.1f, 20f); Add("open", b);

            // new quest: music-box arpeggio
            b = Buf(0.9f);
            int[] q = { 79, 84, 88, 91 };
            for (int i = 0; i < q.Length; i++) Bell(b, i * 0.09f, Midi(q[i]), 0.6f, 0.11f, 7f, 0.3f);
            Add("quest", b);

            // coin: two little bells
            b = Buf(0.45f); Bell(b, 0, 1976f, 0.25f, 0.09f, 18f, 0.15f); Bell(b, 0.07f, 2637f, 0.35f, 0.09f, 12f, 0.15f); Add("coin", b);

            // chicken: two cute "bok"s
            b = Buf(0.32f); Glide(b, 0, 950f, 520f, 0.09f, 0.12f, true); Glide(b, 0.13f, 1050f, 560f, 0.1f, 0.12f, true); Add("cluck", b);

            Add("meow", MakeMeow());

            // right / wrong: a bright ding vs. a soft low "bonk" (no buzz)
            b = Buf(0.35f); Bell(b, 0, 1568f, 0.3f, 0.11f, 12f, 0.3f); Bell(b, 0.05f, 2093f, 0.3f, 0.07f, 12f); Add("good", b);
            b = Buf(0.3f); Glide(b, 0, 330f, 220f, 0.22f, 0.16f); Add("bad", b);

            // love up: sparkly chime
            b = Buf(0.8f);
            int[] h = { 88, 91, 96 };
            for (int i = 0; i < h.Length; i++) Bell(b, i * 0.07f, Midi(h[i]), 0.6f, 0.08f, 8f, 0.2f);
            Add("heart", b);

            // celebration: gentle music-box melody
            b = Buf(2.2f);
            int[] f = { 72, 76, 79, 84, 79, 84, 88 };
            float[] tm = { 0f, 0.14f, 0.28f, 0.42f, 0.7f, 0.84f, 0.98f };
            for (int i = 0; i < f.Length; i++) Bell(b, tm[i], Midi(f[i]), 1.1f, 0.1f, 4.5f, 0.3f);
            Bell(b, 0.98f, Midi(76), 1.1f, 0.06f, 3f); Bell(b, 0.98f, Midi(79), 1.1f, 0.06f, 3f);
            Add("fanfare", b);

            // door: two soft wooden knocks
            b = Buf(0.3f); Glide(b, 0, 260f, 160f, 0.08f, 0.16f); Glide(b, 0.11f, 240f, 150f, 0.08f, 0.13f); Add("door", b);
            b = Buf(0.35f); Hush(b, 0, 0.3f, 0.1f); Add("paper", b);
            b = Buf(0.2f); Glide(b, 0, 500f, 1100f, 0.14f, 0.1f); Add("pop", b);
            b = Buf(0.09f);
            Bell(b, 0f, 880f, 0.07f, 0.13f, 68f, 0.06f);
            Add("clock", b);
        }

        static float[] MakeMeow()
        {
            float dur = 0.42f;
            var b = Buf(dur);
            double phase = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)SR;
                float k = t / dur;
                float f = 640f + 380f * Mathf.Sin(Mathf.PI * Mathf.Pow(k, 0.6f)) + Mathf.Sin(t * 34f) * 12f;
                phase += f / SR;
                float env = Mathf.Min(1f, t / 0.04f) * Mathf.Clamp01((dur - t) / 0.16f);
                float x = (float)(phase - System.Math.Floor(phase));
                float v = Mathf.Sin(x * Mathf.PI * 2f) * 0.8f + (1f - 4f * Mathf.Abs(x - 0.5f)) * 0.2f;
                b[i] = v * env * 0.11f;
            }
            return b;
        }

        // ---------- music ----------

        void BuildMusic()
        {
            Cozy = Song("cozy", 96f,
                new[] { new[] { 60, 64, 67 }, new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 55, 59, 62 },
                        new[] { 60, 64, 67 }, new[] { 52, 55, 59 }, new[] { 53, 57, 60 }, new[] { 55, 59, 62 } },
                new[] { 2, 1, 0, 1, 2, 3, 2, -1 }, new[] { 0, -1, 1, 2, 1, -1, 0, -1 },
                Wave.Tri, 0.17f, false, Wave.Tri, 0.2f);

            Dance = Song("dance", 128f,
                new[] { new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 60, 64, 67 }, new[] { 55, 59, 62 },
                        new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 60, 64, 67 }, new[] { 55, 59, 62 } },
                new[] { 0, 2, 3, 2, 1, 2, 0, -1 }, new[] { 3, -1, 3, 2, 1, 0, 1, 2 },
                Wave.Square, 0.09f, true, Wave.Square, 0.1f);

            Romance = Song("romance", 72f,
                new[] { new[] { 53, 57, 60 }, new[] { 52, 55, 59 }, new[] { 50, 53, 57 }, new[] { 48, 52, 55 },
                        new[] { 46, 50, 53 }, new[] { 48, 52, 55 }, new[] { 53, 57, 60 }, new[] { 48, 52, 55 } },
                new[] { 0, 1, 2, 3, 2, 1, 0, 1 }, new[] { 2, -1, 3, -1, 2, 1, 0, -1 },
                Wave.Tri, 0.15f, false, Wave.Sine, 0.22f);

            Morning = MakeMorningTheme();
        }

        static AudioClip MakeMorningTheme()
        {
            var notes = Buf(12f);
            // A minor opens into C major over the same unhurried pulse.
            int[][] chords = { new[] { 45, 57, 60, 64 }, new[] { 41, 57, 60, 65 },
                new[] { 48, 55, 60, 64 }, new[] { 43, 55, 59, 62 } };
            for (int i = 0; i < chords.Length; i++)
            {
                float start = i * 3f;
                var chord = chords[i];
                foreach (int pitch in chord)
                    Note(notes, start, 2.85f, Midi(pitch), 0.062f, Wave.Sine, attack: 0.24f, release: 0.85f);
                Bell(notes, start + 0.18f, Midi(chord[3] + 12), 2f, 0.12f, 2.8f, 0.09f);
                if (i % 2 == 0) Bell(notes, start + 1.18f, Midi(chord[2] + 12), 1.65f, 0.09f, 2.8f, 0.08f);
            }
            return Make("morning by the window", notes);
        }

        static AudioClip Song(string name, float bpm, int[][] chords, int[] patA, int[] patB,
                              Wave lead, float leadVol, bool drums, Wave bass, float bassVol)
        {
            float beat = 60f / bpm;
            float eighth = beat / 2f;
            int bars = chords.Length;
            var buf = new float[Mathf.RoundToInt(bars * 4 * beat * SR)];

            for (int bar = 0; bar < bars; bar++)
            {
                int[] ch = chords[bar];
                float barStart = bar * 4 * beat;
                int[] pat = bar % 2 == 0 ? patA : patB;

                // lead (chord tones one octave up)
                for (int s = 0; s < 8; s++)
                {
                    int idx = pat[s];
                    if (idx < 0) continue;
                    int note = idx < 3 ? ch[idx] + 12 : ch[0] + 24;
                    Note(buf, barStart + s * eighth, eighth * 0.9f, Midi(note), leadVol, lead,
                         release: eighth * 0.5f, duty: 0.25f, wrap: true);
                }

                // soft chord pad on beats 1 and 3
                for (int k = 0; k < 2; k++)
                    foreach (int n in ch)
                        Note(buf, barStart + k * 2 * beat, beat * 1.8f, Midi(n), leadVol * 0.25f, Wave.Tri,
                             attack: 0.05f, release: beat, wrap: true);

                // bass
                if (drums)
                {
                    for (int s = 0; s < 8; s++)
                    {
                        int note = ch[0] - 12 + (s % 2 == 1 ? 12 : 0);
                        Note(buf, barStart + s * eighth, eighth * 0.8f, Midi(note), bassVol, bass, release: 0.03f, duty: 0.25f, wrap: true);
                    }
                    for (int bt = 0; bt < 4; bt++)
                    {
                        float t0 = barStart + bt * beat;
                        Note(buf, t0, 0.12f, 150f, 0.35f, Wave.Sine, slide: -0.65f, release: 0.06f, wrap: true);
                        Note(buf, t0 + eighth, 0.03f, 0, 0.06f, Wave.Noise, release: 0.02f, wrap: true);
                        if (bt % 2 == 1) Note(buf, t0, 0.09f, 0, 0.12f, Wave.Noise, release: 0.06f, wrap: true);
                    }
                }
                else
                {
                    for (int bt = 0; bt < 4; bt++)
                    {
                        int note = ch[bt % 2 == 0 ? 0 : 2] - 12;
                        Note(buf, barStart + bt * beat, beat * 0.9f, Midi(note), bassVol, bass, release: beat * 0.4f, wrap: true);
                    }
                }
            }
            return Make(name, buf);
        }
    }
}
