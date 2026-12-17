using System;
using System.Collections.Generic;
using Godot;

namespace ImmuneVector.Audio
{
    /// <summary>
    /// Lightweight procedural dark-field SFX synthesizer using cached 16-bit PCM AudioStreamWav clips.
    /// Zero external asset dependencies, instant startup, low mobile CPU overhead.
    /// </summary>
    public partial class BioAudioEngine : Node
    {
        public bool Muted { get; set; }

        private const int SampleRate = 22050;
        private readonly Dictionary<string, AudioStreamWav> _clips = new Dictionary<string, AudioStreamWav>();
        private readonly List<AudioStreamPlayer> _pool = new List<AudioStreamPlayer>();
        private int _poolCursor;

        private static readonly float[] HealingChordFreqs = { 392f, 523.25f, 659.25f };
        private static readonly float[] BioNodeArpFreqs = { 523.25f, 659.25f, 783.99f, 1046.5f };
        private static readonly float[] StageClearArpFreqs = { 440f, 554.37f, 659.25f, 880f, 1108.73f };

        public override void _Ready()
        {
            for (int i = 0; i < 12; i++)
            {
                var p = new AudioStreamPlayer();
                AddChild(p);
                _pool.Add(p);
            }

            BuildClips();
        }

        public void Play(string name, float volumeDb = -6f, float pitchScale = 1.0f)
        {
            if (Muted || !_clips.TryGetValue(name, out var clip) || _pool.Count == 0)
                return;

            AudioStreamPlayer player = _pool[_poolCursor];
            _poolCursor = (_poolCursor + 1) % _pool.Count;
            player.Stream = clip;
            player.VolumeDb = volumeDb;
            player.PitchScale = pitchScale;
            player.Play();
        }

        private void BuildClips()
        {
            _clips["turn_snap"] = SynthTone(0.032f, 880f, 1140f, 0.16f, wave: 0);
            _clips["healing_cut"] = SynthChord(0.24f, HealingChordFreqs, 0.34f);
            _clips["cauterize_cut"] = SynthCauterize(0.46f);
            _clips["virus_excised"] = SynthTone(0.11f, 520f, 1340f, 0.30f, wave: 0);
            _clips["bionode_pickup"] = SynthArp(0.32f, BioNodeArpFreqs, 0.34f);
            _clips["lysosome_bomb"] = SynthLysosome(0.55f);
            _clips["laser_shot"] = SynthTone(0.075f, 1280f, 460f, 0.22f, wave: 1);
            _clips["turret_fire"] = SynthTone(0.085f, 980f, 380f, 0.20f, wave: 0);
            _clips["boss_shot"] = SynthTone(0.11f, 340f, 160f, 0.22f, wave: 2);
            _clips["mitosis_split"] = SynthPulse(0.24f, 320f, 580f, 0.26f);
            _clips["clot_pulse"] = SynthTone(0.22f, 260f, 620f, 0.32f, wave: 1);
            _clips["shield_deflect"] = SynthTone(0.14f, 720f, 340f, 0.32f, wave: 1);
            _clips["regrowth_warn"] = SynthPulse(0.30f, 210f, 275f, 0.28f);
            _clips["fuse_ignite"] = SynthTone(0.18f, 960f, 1480f, 0.26f, wave: 2);
            _clips["player_hit"] = SynthHit(0.36f);
            _clips["stage_clear"] = SynthArp(0.62f, StageClearArpFreqs, 0.38f);
            _clips["wolf_howl"] = SynthWolfHowl(1.28f);
            _clips["nose_plop"] = SynthNosePlop(1.15f);
        }

        private static AudioStreamWav CreateWav(short[] pcm)
        {
            byte[] bytes = new byte[pcm.Length * 2];
            Buffer.BlockCopy(pcm, 0, bytes, 0, bytes.Length);
            return new AudioStreamWav
            {
                Format = AudioStreamWav.FormatEnum.Format16Bits,
                MixRate = SampleRate,
                Stereo = false,
                Data = bytes
            };
        }

        private static AudioStreamWav SynthTone(float duration, float startHz, float endHz, float gain, int wave)
        {
            int count = Math.Max(1, (int)(SampleRate * duration));
            short[] pcm = new short[count];
            double phase = 0.0;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = startHz + (endHz - startHz) * t;
                phase += 2.0 * Math.PI * freq / SampleRate;

                float sample = wave switch
                {
                    1 => MathF.Sign(MathF.Sin((float)phase)) * 0.45f + MathF.Sin((float)phase) * 0.55f,
                    2 => ((float)(phase / Math.PI) % 2f) - 1f,
                    _ => MathF.Sin((float)phase)
                };

                float env = MathF.Sin(MathF.Min(1f, t * 10f) * MathF.PI * 0.5f) * (1f - t) * (1f - t);
                pcm[i] = (short)(Math.Clamp(sample * env * gain, -1f, 1f) * short.MaxValue);
            }
            return CreateWav(pcm);
        }

        private static AudioStreamWav SynthChord(float duration, float[] freqs, float gain)
        {
            int count = Math.Max(1, (int)(SampleRate * duration));
            short[] pcm = new short[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float sec = (float)i / SampleRate;
                float sum = 0f;
                for (int f = 0; f < freqs.Length; f++)
                    sum += MathF.Sin(2f * MathF.PI * freqs[f] * sec);
                sum /= freqs.Length;
                float env = MathF.Min(1f, t * 18f) * MathF.Pow(1f - t, 1.8f);
                pcm[i] = (short)(Math.Clamp(sum * env * gain, -1f, 1f) * short.MaxValue);
            }
            return CreateWav(pcm);
        }

        private static AudioStreamWav SynthCauterize(float duration)
        {
            int count = Math.Max(1, (int)(SampleRate * duration));
            short[] pcm = new short[count];
            float[] chord = { 261.63f, 329.63f, 392.0f, 523.25f, 783.99f };
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float sec = (float)i / SampleRate;
                float sub = MathF.Sin(2f * MathF.PI * (120f - 65f * t) * sec) * MathF.Exp(-t * 6.5f) * 0.55f;
                float chime = 0f;
                for (int c = 0; c < chord.Length; c++)
                    chime += MathF.Sin(2f * MathF.PI * chord[c] * sec);
                chime = (chime / chord.Length) * MathF.Min(1f, t * 14f) * MathF.Pow(1f - t, 1.5f) * 0.52f;
                pcm[i] = (short)(Math.Clamp((sub + chime) * 0.85f, -1f, 1f) * short.MaxValue);
            }
            return CreateWav(pcm);
        }

        private static AudioStreamWav SynthLysosome(float duration)
        {
            int count = Math.Max(1, (int)(SampleRate * duration));
            short[] pcm = new short[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float sec = (float)i / SampleRate;
                float sweep = MathF.Sin(2f * MathF.PI * (180f + 740f * MathF.Pow(t, 0.7f)) * sec) * 0.45f;
                float boom = MathF.Sin(2f * MathF.PI * (110f - 70f * t) * sec) * MathF.Exp(-t * 5.0f) * 0.65f;
                float env = MathF.Min(1f, t * 20f) * MathF.Pow(1f - t, 1.2f);
                pcm[i] = (short)(Math.Clamp((sweep + boom) * env * 0.85f, -1f, 1f) * short.MaxValue);
            }
            return CreateWav(pcm);
        }

        private static AudioStreamWav SynthArp(float duration, float[] notes, float gain)
        {
            int count = Math.Max(1, (int)(SampleRate * duration));
            short[] pcm = new short[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float sec = (float)i / SampleRate;
                int noteIdx = Math.Min(notes.Length - 1, (int)(t * notes.Length));
                float localT = (t * notes.Length) - noteIdx;
                float f = notes[noteIdx];
                float sig = MathF.Sin(2f * MathF.PI * f * sec) * 0.75f + MathF.Sin(4f * MathF.PI * f * sec) * 0.25f;
                float env = MathF.Min(1f, localT * 16f) * (1f - localT * 0.55f) * (1f - t * 0.35f);
                pcm[i] = (short)(Math.Clamp(sig * env * gain, -1f, 1f) * short.MaxValue);
            }
            return CreateWav(pcm);
        }

        private static AudioStreamWav SynthPulse(float duration, float f1, float f2, float gain)
        {
            int count = Math.Max(1, (int)(SampleRate * duration));
            short[] pcm = new short[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float sec = (float)i / SampleRate;
                float mod = 0.5f + 0.5f * MathF.Sin(t * MathF.PI * 6f);
                float sig = MathF.Sin(2f * MathF.PI * (f1 + (f2 - f1) * mod) * sec);
                float env = MathF.Sin(t * MathF.PI);
                pcm[i] = (short)(Math.Clamp(sig * env * gain, -1f, 1f) * short.MaxValue);
            }
            return CreateWav(pcm);
        }

        private static AudioStreamWav SynthHit(float duration)
        {
            int count = Math.Max(1, (int)(SampleRate * duration));
            short[] pcm = new short[count];
            var rng = new Random(42);
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float sec = (float)i / SampleRate;
                float drop = MathF.Sin(2f * MathF.PI * (190f - 140f * t) * sec) * 0.65f;
                float noise = ((float)rng.NextDouble() * 2f - 1f) * 0.45f * MathF.Exp(-t * 8f);
                float env = MathF.Pow(1f - t, 1.4f);
                pcm[i] = (short)(Math.Clamp((drop + noise) * env * 0.6f, -1f, 1f) * short.MaxValue);
            }
            return CreateWav(pcm);
        }

        private static AudioStreamWav SynthWolfHowl(float duration)
        {
            int count = Math.Max(1, (int)(SampleRate * duration));
            short[] pcm = new short[count];
            double p0 = 0.0, p1 = 0.0, p2 = 0.0;
            for (int i = 0; i < count; i++)
            {
                float sec = (float)i / SampleRate;
                float u = (float)i / count;
                float rise = MathF.Min(1f, u / 0.24f);
                float fall = MathF.Max(0f, (u - 0.66f) / 0.34f);
                float baseF = 220f + 410f * (1f - MathF.Pow(1f - rise, 2.3f)) - 240f * fall * fall;
                float vib = MathF.Sin(sec * 32f) * (15f + 13f * rise) * (1f - 0.35f * fall);
                float f = MathF.Max(150f, baseF + vib);
                p0 += 2.0 * Math.PI * f / SampleRate;
                p1 += 2.0 * Math.PI * (f * 2.0f) / SampleRate;
                p2 += 2.0 * Math.PI * (f * 3.0f) / SampleRate;
                float sig = MathF.Sin((float)p0) + MathF.Sin((float)p1) * 0.34f + MathF.Sin((float)p2) * 0.14f;
                float env = MathF.Min(1f, sec / 0.085f) * MathF.Pow(MathF.Max(0f, 1f - fall), 1.3f);
                float s = MathF.Tanh(sig * 1.15f) * env * 0.56f;
                pcm[i] = (short)(Math.Clamp(s, -1f, 1f) * short.MaxValue);
            }
            return CreateWav(pcm);
        }

        private static AudioStreamWav SynthNosePlop(float duration)
        {
            int count = Math.Max(1, (int)(SampleRate * duration));
            short[] pcm = new short[count];
            double p0 = 0.0, p1 = 0.0, p2 = 0.0, p3 = 0.0;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float pop = 0f;
                if (t < 0.09f)
                {
                    p0 += 2.0 * Math.PI * (260f + (t / 0.09f) * 640f) / SampleRate;
                    pop = MathF.Sin((float)p0) * MathF.Exp(-t * 26f) * 0.72f;
                }
                float slide = 0f;
                if (t >= 0.05f && t < 0.56f)
                {
                    float st = t - 0.05f;
                    p1 += 2.0 * Math.PI * (610f * MathF.Exp(-st * 3.2f) + 165f) / SampleRate;
                    slide = MathF.Sin((float)p1) * MathF.Exp(-st * 4.2f) * 0.40f;
                }
                float boing1 = 0f;
                if (t >= 0.56f && t < 0.92f)
                {
                    float bt = t - 0.56f;
                    p2 += 2.0 * Math.PI * (210f + 160f * MathF.Exp(-bt * 14f) + MathF.Sin(bt * 68f) * 28f) / SampleRate;
                    boing1 = MathF.Sin((float)p2) * MathF.Exp(-bt * 9.5f) * 0.66f;
                }
                float plop2 = 0f;
                if (t >= 0.92f)
                {
                    float pt = t - 0.92f;
                    p3 += 2.0 * Math.PI * (155f + 90f * MathF.Exp(-pt * 18f)) / SampleRate;
                    plop2 = MathF.Sin((float)p3) * MathF.Exp(-pt * 14f) * 0.58f;
                }
                float s = MathF.Tanh((pop + slide + boing1 + plop2) * 1.15f) * 0.72f;
                pcm[i] = (short)(Math.Clamp(s, -1f, 1f) * short.MaxValue);
            }
            return CreateWav(pcm);
        }
    }
}
