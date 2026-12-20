using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;

namespace ImmuneVector.Audio
{
    /// <summary>
    /// Procedural dark-field synthwave music & arcade SFX engine.
    /// Desktop/Android: plays cached 16-bit PCM AudioStreamWav natively via Godot AudioStreamPlayer.
    /// WebAssembly (itch.io browser): bridges identical PCM clips directly to hardware-thread Web Audio API
    /// (window.__ivWebAudio) so music and SFX play smoothly with zero crackles in single-threaded WASM!
    /// </summary>
    public partial class BioAudioEngine : Node
    {
        private static bool IsWeb => OperatingSystem.IsBrowser() || OS.HasFeature("web");

        public bool SfxMuted { get; set; }
        public bool MusicMuted
        {
            get => _musicMuted;
            set
            {
                _musicMuted = value;
                if (IsWeb)
                {
                    if (_musicMuted)
                        JavaScriptBridge.Eval("window.__ivWebAudio&&window.__ivWebAudio.stopMusic();");
                    return;
                }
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

        private string _webMusicId = string.Empty;
        private float _webMusicGain = 0.30f;
        private float _webMusicPitch = 1.0f;
        private float _webStateSyncTimer;

        private static readonly float[] HealingChordFreqs = { 392f, 523.25f, 659.25f };
        private static readonly float[] BioNodeArpFreqs = { 523.25f, 659.25f, 783.99f, 1046.5f };
        private static readonly float[] FeverArpFreqs = { 587.33f, 739.99f, 880f, 1174.66f, 1479.98f };
        private static readonly float[] StageClearArpFreqs = { 440f, 554.37f, 659.25f, 880f, 1108.73f };
        private static readonly float[] SpliceFanfareFreqs = { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f, 1567.98f };
        private static readonly float[] MythicArpFreqs = { 392f, 587.33f, 783.99f, 1174.66f, 1567.98f };
        private static readonly float[] TrophyChimeFreqs = { 659.25f, 987.77f, 1318.5f };
        private bool _suspended;

        public void SetSuspended(bool suspended)
        {
            if (_suspended == suspended) return;
            _suspended = suspended;
            if (IsWeb)
            {
                if (suspended)
                    JavaScriptBridge.Eval("window.__ivWebAudio&&window.__ivWebAudio.suspend();");
                else
                    JavaScriptBridge.Eval("window.__ivWebAudio&&window.__ivWebAudio.resume();");
                return;
            }
            if (_musicPlayer != null)
                _musicPlayer.StreamPaused = suspended;
        }

        public override void _Ready()
        {
            if (!IsWeb)
            {
                for (int i = 0; i < 14; i++)
                {
                    var p = new AudioStreamPlayer();
                    AddChild(p);
                    _pool.Add(p);
                }

                _musicPlayer = new AudioStreamPlayer { VolumeDb = -10f };
                AddChild(_musicPlayer);
            }

            BuildClips();
            _musicTitle = RegisterMusic("music_title", SynthTitleMusicPcm());
            _musicAction = RegisterMusic("music_action", SynthActionMusicPcm());
        }

        public void SetMusicState(bool inGameplay, bool paused, bool fever, bool enraged, bool splashActive, float stagePitch = 1.0f)
        {
            if (_suspended) return;

            if (IsWeb)
            {
                if (splashActive || _musicMuted)
                {
                    if (!string.IsNullOrEmpty(_webMusicId))
                    {
                        _webMusicId = string.Empty;
                        JavaScriptBridge.Eval("window.__ivWebAudio&&window.__ivWebAudio.stopMusic();");
                    }
                    return;
                }

                string desiredId = inGameplay ? "music_action" : "music_title";
                float targetGain = paused ? 0.14f : (inGameplay ? (fever ? 0.44f : 0.34f) : 0.28f);
                float targetPitch = !inGameplay ? 1.0f : stagePitch * (fever ? 1.07f : (enraged ? 1.04f : 1.0f));

                if (_webMusicId != desiredId)
                {
                    _webMusicId = desiredId;
                    _webMusicGain = targetGain;
                    _webMusicPitch = targetPitch;
                    string g = targetGain.ToString("F3", CultureInfo.InvariantCulture);
                    string p = targetPitch.ToString("F3", CultureInfo.InvariantCulture);
                    JavaScriptBridge.Eval($"window.__ivWebAudio&&window.__ivWebAudio.playMusic('{desiredId}',{g},{p});");
                }
                else
                {
                    _webStateSyncTimer += 0.016f;
                    if (_webStateSyncTimer >= 0.12f || MathF.Abs(targetGain - _webMusicGain) > 0.02f || MathF.Abs(targetPitch - _webMusicPitch) > 0.01f)
                    {
                        _webStateSyncTimer = 0f;
                        _webMusicGain = targetGain;
                        _webMusicPitch = targetPitch;
                        string g = targetGain.ToString("F3", CultureInfo.InvariantCulture);
                        string p = targetPitch.ToString("F3", CultureInfo.InvariantCulture);
                        JavaScriptBridge.Eval($"window.__ivWebAudio&&window.__ivWebAudio.setMusicState({g},{p},false);");
                    }
                }
                return;
            }

            if (_musicPlayer == null || _suspended) return;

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
            float targetP = !inGameplay ? 1.0f : stagePitch * (fever ? 1.07f : (enraged ? 1.04f : 1.0f));
            _musicPlayer.VolumeDb = Mathf.Lerp(_musicPlayer.VolumeDb, targetDb, 0.12f);
            _musicPlayer.PitchScale = Mathf.Lerp(_musicPlayer.PitchScale, targetP, 0.08f);
        }

        public void Play(string name, float volumeDb = -6f, float pitchScale = 1.0f)
        {
            if (SfxMuted || _suspended) return;

            if (IsWeb)
            {
                float gain = Math.Clamp(MathF.Pow(10f, volumeDb / 20f), 0.02f, 1.25f);
                string g = gain.ToString("F3", CultureInfo.InvariantCulture);
                string p = Math.Clamp(pitchScale, 0.5f, 2.2f).ToString("F3", CultureInfo.InvariantCulture);
                JavaScriptBridge.Eval($"window.__ivWebAudio&&window.__ivWebAudio.playSfx('{name}',{g},{p});");
                return;
            }

            if (!_clips.TryGetValue(name, out var clip) || _pool.Count == 0)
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
            RegisterClip("turn_snap", SynthTonePcm(0.032f, 880f, 1140f, 0.16f, wave: 0));
            RegisterClip("healing_cut", SynthChordPcm(0.24f, HealingChordFreqs, 0.34f));
            RegisterClip("cauterize_cut", SynthCauterizePcm(0.46f));
            RegisterClip("virus_excised", SynthTonePcm(0.11f, 520f, 1380f, 0.30f, wave: 0));
            RegisterClip("enzyme_collect", SynthTonePcm(0.085f, 880f, 1520f, 0.25f, wave: 0));
            RegisterClip("graze", SynthTonePcm(0.075f, 1480f, 2240f, 0.24f, wave: 1));
            RegisterClip("fever_start", SynthArpPcm(0.45f, FeverArpFreqs, 0.38f));
            RegisterClip("bionode_pickup", SynthArpPcm(0.32f, BioNodeArpFreqs, 0.34f));
            RegisterClip("life_up", SynthArpPcm(0.46f, FeverArpFreqs, 0.40f));
            RegisterClip("lysosome_bomb", SynthLysosomePcm(0.55f));
            RegisterClip("laser_shot", SynthTonePcm(0.075f, 1280f, 460f, 0.22f, wave: 1));
            RegisterClip("turret_fire", SynthTonePcm(0.085f, 980f, 380f, 0.20f, wave: 0));
            RegisterClip("boss_shot", SynthTonePcm(0.11f, 340f, 160f, 0.22f, wave: 2));
            RegisterClip("mitosis_split", SynthPulsePcm(0.24f, 320f, 580f, 0.26f));
            RegisterClip("clot_pulse", SynthTonePcm(0.22f, 260f, 620f, 0.32f, wave: 1));
            RegisterClip("shield_deflect", SynthTonePcm(0.14f, 720f, 340f, 0.32f, wave: 1));
            RegisterClip("regrowth_warn", SynthPulsePcm(0.30f, 210f, 275f, 0.28f));
            RegisterClip("fuse_ignite", SynthTonePcm(0.18f, 960f, 1480f, 0.26f, wave: 2));
            RegisterClip("trail_chase_start", SynthPulsePcm(0.24f, 760f, 1340f, 0.34f));
            RegisterClip("narrow_escape", SynthArpPcm(0.32f, TrophyChimeFreqs, 0.38f));
            RegisterClip("player_hit", SynthHitPcm(0.36f));
            RegisterClip("stage_clear", SynthArpPcm(0.62f, StageClearArpFreqs, 0.38f));
            RegisterClip("mutation_pick", SynthArpPcm(0.30f, BioNodeArpFreqs, 0.34f));
            RegisterClip("apex_splice", SynthArpPcm(0.68f, SpliceFanfareFreqs, 0.42f));
            RegisterClip("bio_reaction", SynthArpPcm(0.42f, FeverArpFreqs, 0.38f));
            RegisterClip("witch_time", SynthTonePcm(0.32f, 980f, 340f, 0.28f, wave: 0));
            RegisterClip("mythic_core", SynthArpPcm(0.64f, MythicArpFreqs, 0.40f));
            RegisterClip("twin_sever", SynthCauterizePcm(0.54f));
            RegisterClip("achievement_unlock", SynthArpPcm(0.36f, TrophyChimeFreqs, 0.36f));
            RegisterClip("heartbeat_pulse", SynthTonePcm(0.26f, 88f, 52f, 0.44f, wave: 0));
            RegisterClip("hazard_purified", SynthArpPcm(0.44f, BioNodeArpFreqs, 0.38f));
            RegisterClip("gimmick_shift", SynthTonePcm(0.28f, 240f, 520f, 0.28f, wave: 1));
            RegisterClip("wolf_howl", SynthWolfHowlPcm(1.28f));
            RegisterClip("nose_plop", SynthNosePlopPcm(1.15f));
        }

        private void RegisterClip(string id, short[] pcm)
        {
            if (IsWeb)
            {
                RegisterWebPcm(id, pcm);
                return;
            }
            _clips[id] = CreateWav(pcm, loop: false);
        }

        private AudioStreamWav RegisterMusic(string id, short[] pcm)
        {
            if (IsWeb)
            {
                RegisterWebPcm(id, pcm);
                return new AudioStreamWav();
            }
            return CreateWav(pcm, loop: true);
        }

        private static void RegisterWebPcm(string id, short[] pcm)
        {
            byte[] bytes = new byte[pcm.Length * 2];
            Buffer.BlockCopy(pcm, 0, bytes, 0, bytes.Length);
            string b64 = Convert.ToBase64String(bytes);
            JavaScriptBridge.Eval($"window.__ivWebAudio&&window.__ivWebAudio.register('{id}','{b64}',{SampleRate});");
        }

        private static AudioStreamWav CreateWav(short[] pcm, bool loop)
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

        private static short[] SynthTitleMusicPcm()
        {
            const float bpm = 100f;
            float beatSec = 60f / bpm;
            int count = (int)(SampleRate * beatSec * 16f);
            short[] pcm = new short[count];

            float[] bassRoots = { 73.42f, 58.27f, 87.31f, 65.41f };
            float[][] arpChords =
            {
                new[] { 293.66f, 349.23f, 440.00f, 523.25f },
                new[] { 233.08f, 293.66f, 349.23f, 440.00f },
                new[] { 261.63f, 349.23f, 440.00f, 523.25f },
                new[] { 261.63f, 329.63f, 392.00f, 523.25f }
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
                arpPh += 2.0 * Math.PI * arpChords[bar][eighthIdx] / SampleRate;

                float pad = MathF.Sin((float)bassPh) * 0.45f + MathF.Sin((float)padPh1) * 0.25f + MathF.Sin((float)padPh2) * 0.16f;
                float pulse = 0.72f + 0.28f * MathF.Sin(beatPos * MathF.PI * 2f);
                float arpEnv = MathF.Min(1f, subBeat * 24f) * MathF.Exp(-subBeat * 5.2f);
                float arp = (MathF.Sin((float)arpPh) * 0.75f + MathF.Sin((float)arpPh * 2f) * 0.25f) * arpEnv * 0.34f;

                float b2 = beatPos % 2f;
                float kick = b2 < 0.18f
                    ? MathF.Sin(2f * MathF.PI * (92f - 52f * (b2 / 0.18f)) * b2) * MathF.Exp(-b2 * 18f) * 0.36f
                    : 0f;

                float mix = MathF.Tanh((pad * pulse * 0.42f + arp + kick) * 1.05f) * 0.58f;
                pcm[i] = (short)(Math.Clamp(mix, -1f, 1f) * short.MaxValue);
            }
            return pcm;
        }

        private static short[] SynthActionMusicPcm()
        {
            const float bpm = 128f;
            float beatSec = 60f / bpm;
            int count = (int)(SampleRate * beatSec * 32f);
            short[] pcm = new short[count];
            var rng = new Random(707);

            float[] bassProg = { 73.42f, 73.42f, 58.27f, 65.41f, 73.42f, 87.31f, 65.41f, 82.41f };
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

                float kick = inBeat < 0.14f
                    ? MathF.Sin(2f * MathF.PI * (128f - 82f * (inBeat / 0.14f)) * inBeat) * MathF.Exp(-inBeat * 22f) * 0.56f
                    : 0f;

                float white = (float)rng.NextDouble() * 2f - 1f;
                float hat = (inEighth >= 0.5f && inEighth < 0.62f)
                    ? white * MathF.Exp(-(inEighth - 0.5f) * 38f) * 0.14f
                    : 0f;
                int beatInBar = (int)beatPos % 4;
                float snare = ((beatInBar == 1 || beatInBar == 3) && inBeat < 0.12f)
                    ? (white * 0.26f + MathF.Sin(2f * MathF.PI * 210f * inBeat) * 0.18f) * MathF.Exp(-inBeat * 20f)
                    : 0f;

                float bassF = bassProg[bar] * (inEighth >= 0.5f ? 2.0f : 1.0f);
                bassPh += 2.0 * Math.PI * bassF / SampleRate;
                float bassWave = MathF.Sin((float)bassPh) * 0.65f + MathF.Sin((float)bassPh * 2f) * 0.25f + MathF.Sign(MathF.Sin((float)bassPh)) * 0.12f;
                float bassEnv = MathF.Min(1f, inEighth * 22f) * MathF.Exp(-inEighth * 3.8f);
                float bass = bassWave * bassEnv * 0.36f;

                float arpF = arpScale[arpIdx] * (bar >= 4 ? 1.0f : 0.5f);
                arpPh += 2.0 * Math.PI * arpF / SampleRate;
                float arpEnv = MathF.Min(1f, inSixteenth * 24f) * MathF.Exp(-inSixteenth * 6.5f);
                float arp = MathF.Sin((float)arpPh) * arpEnv * 0.16f;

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
            return pcm;
        }

        private static short[] SynthTonePcm(float duration, float startHz, float endHz, float gain, int wave)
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
            return pcm;
        }

        private static short[] SynthChordPcm(float duration, float[] freqs, float gain)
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
            return pcm;
        }

        private static short[] SynthCauterizePcm(float duration)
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
            return pcm;
        }

        private static short[] SynthLysosomePcm(float duration)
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
            return pcm;
        }

        private static short[] SynthArpPcm(float duration, float[] notes, float gain)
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
            return pcm;
        }

        private static short[] SynthPulsePcm(float duration, float f1, float f2, float gain)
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
            return pcm;
        }

        private static short[] SynthHitPcm(float duration)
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
            return pcm;
        }

        private static short[] SynthWolfHowlPcm(float duration)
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
            return pcm;
        }

        private static short[] SynthNosePlopPcm(float duration)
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
            return pcm;
        }
    }
}
