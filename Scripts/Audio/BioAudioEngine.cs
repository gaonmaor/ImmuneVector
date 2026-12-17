using System;
using System.Collections.Generic;
using Godot;

namespace ImmuneVector.Audio
{
    /// <summary>
    /// Procedural dark-field synthwave music & arcade SFX engine.
    /// Zero external audio files — generates seamless looping Title & Action synthwave tracks
    /// plus tactile escalating chimes, graze sparks, Fever fanfare, and Wonky Wolf splash cues.
    /// </summary>
    public partial class BioAudioEngine : Node
    {
        public bool SfxMuted { get; set; }
        public bool MusicMuted
        {
            get => _musicMuted;
            set
            {
                _musicMuted = value;
                if (_musicPlayer != null)
                {
                    if (_musicMuted) _musicPlayer.Stop();
                    else if (_activeMusicTrack != null) _musicPlayer.Play();
                }
            }
        }

        private bool _musicMuted;
        private const int SampleRate = 22050;
        private readonly Dictionary<string, AudioStreamWav> _clips = new Dictionary<string, AudioStreamWav>();
        private readonly List<AudioStreamPlayer> _pool = new List<AudioStreamPlayer>();
        private int _poolCursor;

        private AudioStreamPlayer _musicPlayer = null!;
        private AudioStreamWav _musicTitle = null!;
        private AudioStreamWav _musicAction = null!;
        private AudioStreamWav? _activeMusicTrack;

        private static readonly float[] HealingChordFreqs = { 392f, 523.25f, 659.25f };
        private static readonly float[] BioNodeArpFreqs = { 523.25f, 659.25f, 783.99f, 1046.5f };
        private static readonly float[] FeverArpFreqs = { 587.33f, 739.99f, 880f, 1174.66f, 1479.98f };
        private static readonly float[] StageClearArpFreqs = { 440f, 554.37f, 659.25f, 880f, 1108.73f };

        public override void _Ready()
        {
            for (int i = 0; i < 14; i++)
            {
                var p = new AudioStreamPlayer();
                AddChild(p);
                _pool.Add(p);
            }

            _musicPlayer = new AudioStreamPlayer { VolumeDb = -10f };
            AddChild(_musicPlayer);

            BuildClips();
            _musicTitle = SynthTitleMusic();
            _musicAction = SynthActionMusic();
        }

        public void SetMusicState(bool inGameplay, bool paused, bool fever, bool enraged, bool splashActive)
        {
            if (_musicPlayer == null) return;

            if (splashActive || _musicMuted)
            {
                if (_musicPlayer.Playing) _musicPlayer.Stop();
                return;
            }

            AudioStreamWav desired = inGameplay ? _musicAction : _musicTitle;
            if (_activeMusicTrack != desired || !_musicPlayer.Playing)
            {
                _activeMusicTrack = desired;
                _musicPlayer.Stream = desired;
                _musicPlayer.Play();
            }

            float targetDb = paused ? -17f : (inGameplay ? (fever ? -7.5f : -9.5f) : -11.5f);
            float targetPitch = !inGameplay ? 1.0f : (fever ? 1.07f : (enraged ? 1.04f : 1.0f));
            _musicPlayer.VolumeDb = Mathf.Lerp(_musicPlayer.VolumeDb, targetDb, 0.12f);
            _musicPlayer.PitchScale = Mathf.Lerp(_musicPlayer.PitchScale, targetPitch, 0.08f);
        }

        public void Play(string name, float volumeDb = -6f, float pitchScale = 1.0f)
        {
            if (SfxMuted || !_clips.TryGetValue(name, out var clip) || _pool.Count == 0)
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
            _clips["virus_excised"] = SynthTone(0.11f, 520f, 1380f, 0.30f, wave: 0);
            _clips["enzyme_collect"] = SynthTone(0.085f, 880f, 1520f, 0.25f, wave: 0);
            _clips["graze"] = SynthTone(0.075f, 1480f, 2240f, 0.24f, wave: 1);
            _clips["fever_start"] = SynthArp(0.45f, FeverArpFreqs, 0.38f);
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

        private static AudioStreamWav CreateWav(short[] pcm, bool loop = false)
        {
            byte[] bytes = new byte[pcm.Length * 2];
            Buffer.BlockCopy(pcm, 0, bytes, 0, bytes.Length);
            var wav = new AudioStreamWav
            {
                Format = AudioStreamWav.FormatEnum.Format16Bits,
                MixRate = SampleRate,
                Stereo = false,
                Data = bytes
            };
            if (loop)
            {
                wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
                wav.LoopBegin = 0;
                wav.LoopEnd = pcm.Length;
            }
            return wav;
        }

        /// <summary>
        /// Dreamy 100 BPM bioluminescent synthwave loop (4 bars = 9.6s) for Title & Menu screens.
        /// </summary>
        private static AudioStreamWav SynthTitleMusic()
        {
            const float bpm = 100f;
            float beatSec = 60f / bpm;
            float totalSec = beatSec * 16f;
            int count = (int)(SampleRate * totalSec);
            short[] pcm = new short[count];

            float[] bassRoots = { 73.42f, 58.27f, 87.31f, 65.41f }; // D2, Bb1, F2, C2
            float[][] arpChords =
            {
                new[] { 293.66f, 349.23f, 440.00f, 523.25f }, // Dm7
                new[] { 233.08f, 293.66f, 349.23f, 440.00f }, // Bbmaj7
                new[] { 261.63f, 349.23f, 440.00f, 523.25f }, // F
                new[] { 261.63f, 329.63f, 392.00f, 523.25f }  // C
            };

            double bassPh = 0.0, padPh1 = 0.0, padPh2 = 0.0, arpPh = 0.0;
            for (int i = 0; i < count; i++)
            {
                float sec = (float)i / SampleRate;
                float beatPos = sec / beatSec;
                int bar = Math.Min(3, (int)(beatPos / 4f));
                float subBeat = beatPos % 0.5f;
                int eighthIdx = (int)(beatPos * 2f) % 4;

                float bassF = bassRoots[bar];
                bassPh += 2.0 * Math.PI * bassF / SampleRate;
                padPh1 += 2.0 * Math.PI * (bassF * 2.005f) / SampleRate;
                padPh2 += 2.0 * Math.PI * (bassF * 2.995f) / SampleRate;

                float arpF = arpChords[bar][eighthIdx];
                arpPh += 2.0 * Math.PI * arpF / SampleRate;

                float pad = (MathF.Sin((float)bassPh) * 0.45f + MathF.Sin((float)padPh1) * 0.25f + MathF.Sin((float)padPh2) * 0.16f);
                float pulse = 0.72f + 0.28f * MathF.Sin(beatPos * MathF.PI * 2f);
                float arpEnv = MathF.Min(1f, subBeat * 24f) * MathF.Exp(-subBeat * 5.2f);
                float arp = (MathF.Sin((float)arpPh) * 0.75f + MathF.Sin((float)arpPh * 2f) * 0.25f) * arpEnv * 0.34f;

                // Soft heartbeat sub-kick on beats 0 & 2
                float b2 = beatPos % 2f;
                float kick = b2 < 0.18f
                    ? MathF.Sin(2f * MathF.PI * (92f - 52f * (b2 / 0.18f)) * b2) * MathF.Exp(-b2 * 18f) * 0.36f
                    : 0f;

                float mix = MathF.Tanh((pad * pulse * 0.42f + arp + kick) * 1.05f) * 0.58f;
                pcm[i] = (short)(Math.Clamp(mix, -1f, 1f) * short.MaxValue);
            }
            return CreateWav(pcm, loop: true);
        }

        /// <summary>
        /// Energetic 128 BPM retro-futurist arcade synthwave loop (8 bars = 15s) for active gameplay!
        /// </summary>
        private static AudioStreamWav SynthActionMusic()
        {
            const float bpm = 128f;
            float beatSec = 60f / bpm;
            float totalSec = beatSec * 32f;
            int count = (int)(SampleRate * totalSec);
            short[] pcm = new short[count];
            var rng = new Random(707);

            // 8-bar arcade bass progression (D minor synthwave)
            float[] bassProg = { 73.42f, 73.42f, 58.27f, 65.41f, 73.42f, 87.31f, 65.41f, 82.41f };
            // Catchy 16-step melody motif (Hz; 0 = rest)
            float[] leadNotes =
            {
                587.33f, 0f, 698.46f, 587.33f, 880.00f, 0f, 783.99f, 698.46f,
                523.25f, 0f, 587.33f, 698.46f, 659.25f, 0f, 523.25f, 440.00f
            };
            float[] arpScale = { 293.66f, 349.23f, 440.00f, 523.25f, 587.33f, 440.00f, 349.23f, 440.00f };

            double bassPh = 0.0, leadPh = 0.0, arpPh = 0.0;
            for (int i = 0; i < count; i++)
            {
                float sec = (float)i / SampleRate;
                float beatPos = sec / beatSec;
                int bar = Math.Min(7, (int)(beatPos / 4f));
                float inBeat = beatPos % 1f;
                float inEighth = (beatPos * 2f) % 1f;
                float inSixteenth = (beatPos * 4f) % 1f;
                int step16 = (int)(beatPos * 2f) % 16;
                int arpIdx = (int)(beatPos * 4f) % arpScale.Length;

                // 1. Punchy 4-on-the-floor kick
                float kick = inBeat < 0.14f
                    ? MathF.Sin(2f * MathF.PI * (128f - 82f * (inBeat / 0.14f)) * inBeat) * MathF.Exp(-inBeat * 22f) * 0.56f
                    : 0f;

                // 2. Crisp offbeat hi-hat & snare on beats 1 & 3
                float white = (float)rng.NextDouble() * 2f - 1f;
                float hat = (inEighth >= 0.5f && inEighth < 0.62f)
                    ? white * MathF.Exp(-(inEighth - 0.5f) * 38f) * 0.14f
                    : 0f;
                int beatInBar = (int)beatPos % 4;
                float snare = ((beatInBar == 1 || beatInBar == 3) && inBeat < 0.12f)
                    ? (white * 0.26f + MathF.Sin(2f * MathF.PI * 210f * inBeat) * 0.18f) * MathF.Exp(-inBeat * 20f)
                    : 0f;

                // 3. Driving 8th-note synthwave bassline (saw-like warm harmonics)
                float bassF = bassProg[bar] * (inEighth >= 0.5f ? 2.0f : 1.0f);
                bassPh += 2.0 * Math.PI * bassF / SampleRate;
                float bassWave = MathF.Sin((float)bassPh) * 0.65f + MathF.Sin((float)bassPh * 2f) * 0.25f + MathF.Sign(MathF.Sin((float)bassPh)) * 0.12f;
                float bassEnv = MathF.Min(1f, inEighth * 22f) * MathF.Exp(-inEighth * 3.8f);
                float bass = bassWave * bassEnv * 0.36f;

                // 4. Sparkling 16th-note background arpeggio
                float arpF = arpScale[arpIdx] * (bar >= 4 ? 1.0f : 0.5f);
                arpPh += 2.0 * Math.PI * arpF / SampleRate;
                float arpEnv = MathF.Min(1f, inSixteenth * 24f) * MathF.Exp(-inSixteenth * 6.5f);
                float arp = MathF.Sin((float)arpPh) * arpEnv * 0.16f;

                // 5. Arcade synth lead melody (plays on bars 2-3 and 6-7 for dynamic breathing!)
                float lead = 0f;
                if (bar == 2 || bar == 3 || bar == 6 || bar == 7)
                {
                    float lf = leadNotes[step16];
                    if (lf > 0f)
                    {
                        leadPh += 2.0 * Math.PI * lf / SampleRate;
                        float lEnv = MathF.Min(1f, inEighth * 20f) * MathF.Exp(-inEighth * 2.8f);
                        lead = (MathF.Sin((float)leadPh) * 0.6f + MathF.Sign(MathF.Sin((float)leadPh)) * 0.22f) * lEnv * 0.24f;
                    }
                }

                float mix = MathF.Tanh((kick + snare + hat + bass + arp + lead) * 1.1f) * 0.62f;
                pcm[i] = (short)(Math.Clamp(mix, -1f, 1f) * short.MaxValue);
            }
            return CreateWav(pcm, loop: true);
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
