using UnityEngine;
using UnityEngine.InputSystem;

namespace JellyBlockBlast.Core
{
    /// <summary>
    /// Lightweight zero-external-asset procedural synthesizer with a 4-channel round-robin SFX AudioSource pool
    /// (prevents pitch-bending simultaneous clips), WebGL/mobile autoplay unlock, and Fever BGM pitch scaling.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        private const int SampleRate = 22050;
        private const int SfxPoolSize = 4;

        private AudioSource[] _sfxPool;
        private int _sfxCursor;
        private AudioSource _bgmSource;

        private AudioClip _pickupClip;
        private AudioClip _placeClip;
        private AudioClip _lineClearClip;
        private AudioClip _jellyBurstClip;
        private AudioClip _feverActivateClip;
        private AudioClip _bombBoomClip;
        private AudioClip _lightningZapClip;
        private AudioClip _iceCrackClip;
        private AudioClip _gemCollectClip;
        private AudioClip _boosterClickClip;
        private AudioClip _purchasePopClip;
        private AudioClip _levelWinClip;
        private AudioClip _gameOverClip;
        private AudioClip _lofiBgmClip;

        private bool _sfxEnabled = true;
        private bool _musicEnabled = true;
        private bool _initialized;

        // C-major pentatonic pitch ratios for ascending combo feedback
        private readonly float[] _pentatonicRatios = new float[]
        {
            1.000f, // C
            1.122f, // D
            1.260f, // E
            1.498f, // G
            1.682f, // A
            2.000f  // C5
        };

        public bool IsInitialized => _initialized;
        public bool SfxEnabled => _sfxEnabled;
        public bool MusicEnabled => _musicEnabled;
        public int SfxChannelCount => _sfxPool != null ? _sfxPool.Length : 0;
        public float CurrentBgmPitch => _bgmSource != null ? _bgmSource.pitch : 1f;

        public void Initialize(bool sfxOn, bool musicOn)
        {
            if (!_initialized)
            {
                _sfxPool = new AudioSource[SfxPoolSize];
                for (int i = 0; i < SfxPoolSize; i++)
                {
                    AudioSource src = gameObject.AddComponent<AudioSource>();
                    src.playOnAwake = false;
                    src.spatialBlend = 0f;
                    src.loop = false;
                    _sfxPool[i] = src;
                }
                _sfxCursor = 0;

                _bgmSource = gameObject.AddComponent<AudioSource>();
                _bgmSource.playOnAwake = false;
                _bgmSource.loop = true;
                _bgmSource.spatialBlend = 0f;
                _bgmSource.volume = 0.22f;
                _bgmSource.pitch = 1.0f;

                SynthesizeAllClips();
                _bgmSource.clip = _lofiBgmClip;
                _initialized = true;
            }

            ApplySettings(sfxOn, musicOn);
        }

        public void ApplySettings(bool sfxOn, bool musicOn)
        {
            _sfxEnabled = sfxOn;
            _musicEnabled = musicOn;

            if (_bgmSource != null)
            {
                if (_musicEnabled)
                {
                    if (!_bgmSource.isPlaying && _bgmSource.clip != null)
                    {
                        _bgmSource.Play();
                    }
                }
                else if (_bgmSource.isPlaying)
                {
                    _bgmSource.Stop();
                }
            }
        }

        /// <summary>
        /// WebGL / Mobile autoplay unlock: starts BGM on the first user interaction if enabled and not yet playing.
        /// </summary>
        public void EnsureBgmUnlocked()
        {
            if (_initialized && _musicEnabled && _bgmSource != null && !_bgmSource.isPlaying && _bgmSource.clip != null)
            {
                _bgmSource.Play();
            }
        }

        private void Update()
        {
            if (!_initialized || !_musicEnabled || _bgmSource == null || _bgmSource.isPlaying || _bgmSource.clip == null)
            {
                return;
            }

            if (Pointer.current != null && Pointer.current.press.wasPressedThisFrame)
            {
                _bgmSource.Play();
            }
        }

        public void SetBgmPitch(float pitch)
        {
            if (_bgmSource != null)
            {
                _bgmSource.pitch = Mathf.Clamp(pitch, 0.75f, 1.35f);
            }
        }

        public void PlayPickup() => PlaySfx(_pickupClip, 0.55f, 1.0f);
        public void PlayPlace() => PlaySfx(_placeClip, 0.72f, Random.Range(0.96f, 1.05f));

        public void PlayLineClear(int comboLevel)
        {
            int idx = Mathf.Clamp(Mathf.Max(0, comboLevel - 1), 0, _pentatonicRatios.Length - 1);
            PlaySfx(_lineClearClip, 0.78f, _pentatonicRatios[idx]);
        }

        public void PlayJellyBurst() => PlaySfx(_jellyBurstClip, 0.85f, 1.0f);
        public void PlayFeverActivate() => PlaySfx(_feverActivateClip, 0.84f, 1.0f);
        public void PlayBombBoom() => PlaySfx(_bombBoomClip, 0.85f, 1.0f);
        public void PlayLightningZap() => PlaySfx(_lightningZapClip, 0.78f, 1.0f);
        public void PlayIceCrack(bool broken) => PlaySfx(_iceCrackClip, 0.72f, broken ? 1.24f : 0.94f);
        public void PlayGemCollect() => PlaySfx(_gemCollectClip, 0.75f, 1.0f);
        public void PlayBoosterClick() => PlaySfx(_boosterClickClip, 0.68f, 1.0f);
        public void PlayPurchaseOrDecorPop() => PlaySfx(_purchasePopClip, 0.80f, 1.0f);
        public void PlayLevelWin() => PlaySfx(_levelWinClip, 0.82f, 1.0f);
        public void PlayGameOver() => PlaySfx(_gameOverClip, 0.75f, 1.0f);

        private void PlaySfx(AudioClip clip, float volume, float pitch)
        {
            EnsureBgmUnlocked();
            if (!_initialized || !_sfxEnabled || clip == null || _sfxPool == null || _sfxPool.Length == 0)
            {
                return;
            }

            AudioSource channel = _sfxPool[_sfxCursor];
            _sfxCursor = (_sfxCursor + 1) % _sfxPool.Length;

            channel.Stop();
            channel.clip = clip;
            channel.pitch = pitch;
            channel.volume = volume;
            channel.Play();
        }

        private void SynthesizeAllClips()
        {
            _pickupClip = CreateSweepClip("SFX_Pickup", 0.075f, 340f, 540f, 0.45f);
            _placeClip = CreateJellyPopClip("SFX_Place", 0.11f, 220f, 380f, 0.65f);
            _lineClearClip = CreateArpeggioClip("SFX_LineClear", new[] { 523.25f, 659.25f, 783.99f }, 0.065f, 0.24f, 0.55f);
            _jellyBurstClip = CreateArpeggioClip("SFX_JellyBurst", new[] { 440f, 587.33f, 880f, 1174.66f }, 0.045f, 0.26f, 0.58f);
            _feverActivateClip = CreateArpeggioClip("SFX_FeverActivate", new[] { 523.25f, 659.25f, 783.99f, 1046.50f, 1318.51f, 1567.98f }, 0.055f, 0.34f, 0.58f);
            _bombBoomClip = CreateBombBoomClip("SFX_BombBoom", 0.34f);
            _lightningZapClip = CreateLightningZapClip("SFX_LightningZap", 0.28f);
            _iceCrackClip = CreateIceCrackClip("SFX_IceCrack", 0.14f);
            _gemCollectClip = CreateArpeggioClip("SFX_GemCollect", new[] { 880f, 1174.66f, 1567.98f }, 0.045f, 0.20f, 0.48f);
            _boosterClickClip = CreateSweepClip("SFX_BoosterClick", 0.09f, 440f, 680f, 0.50f);
            _purchasePopClip = CreateArpeggioClip("SFX_PurchasePop", new[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.055f, 0.28f, 0.55f);
            _levelWinClip = CreateArpeggioClip("SFX_LevelWin", new[] { 523.25f, 659.25f, 783.99f, 1046.50f, 1318.51f }, 0.085f, 0.45f, 0.58f);
            _gameOverClip = CreateArpeggioClip("SFX_GameOver", new[] { 440f, 392f, 349.23f, 293.66f }, 0.12f, 0.42f, 0.48f);
            _lofiBgmClip = CreateCozyLofiLoop("BGM_CozyLofi");
        }

        private static AudioClip CreateSweepClip(string name, float duration, float fStart, float fEnd, float amp)
        {
            int len = Mathf.Max(64, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[len];
            float phase = 0f;

            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float freq = Mathf.Lerp(fStart, fEnd, t * t);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = Mathf.Sin(t * Mathf.PI) * Mathf.Exp(-2.2f * t);
                data[i] = Mathf.Sin(phase) * env * amp;
            }

            return BuildClip(name, data);
        }

        private static AudioClip CreateJellyPopClip(string name, float duration, float fLow, float fHigh, float amp)
        {
            int len = Mathf.Max(64, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[len];
            float phase = 0f;

            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float freq = Mathf.Lerp(fLow, fHigh, Mathf.Min(1f, t * 3.5f)) * (1f - 0.15f * t);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = Mathf.Exp(-7.5f * t) * Mathf.Min(1f, t * 25f);
                data[i] = (Mathf.Sin(phase) * 0.78f + Mathf.Sin(phase * 2f) * 0.22f) * env * amp;
            }

            return BuildClip(name, data);
        }

        private static AudioClip CreateArpeggioClip(string name, float[] freqs, float stepDur, float tailDur, float amp)
        {
            float totalDur = freqs.Length * stepDur + tailDur;
            int len = Mathf.Max(64, Mathf.RoundToInt(SampleRate * totalDur));
            float[] data = new float[len];

            for (int n = 0; n < freqs.Length; n++)
            {
                int startSample = Mathf.RoundToInt(n * stepDur * SampleRate);
                float noteDur = stepDur + tailDur;
                int noteSamples = Mathf.RoundToInt(noteDur * SampleRate);
                float f = freqs[n];

                for (int i = 0; i < noteSamples && startSample + i < len; i++)
                {
                    float t = (float)i / SampleRate;
                    float env = Mathf.Exp(-7.5f * t) * Mathf.Min(1f, t * 90f);
                    float s = (Mathf.Sin(2f * Mathf.PI * f * t) * 0.75f
                             + Mathf.Sin(2f * Mathf.PI * f * 2f * t) * 0.20f
                             + Mathf.Sin(2f * Mathf.PI * f * 3f * t) * 0.05f) * env * amp;
                    data[startSample + i] = Mathf.Clamp(data[startSample + i] + s, -0.95f, 0.95f);
                }
            }

            return BuildClip(name, data);
        }

        private static AudioClip CreateBombBoomClip(string name, float duration)
        {
            int len = Mathf.Max(64, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[len];
            float phase = 0f;
            uint rng = 2463534242u;

            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float freq = Mathf.Lerp(155f, 38f, Mathf.Pow(t, 0.6f));
                phase += 2f * Mathf.PI * freq / SampleRate;

                rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
                float noise = ((rng & 0xFFFF) / 32768f) - 1f;

                float boomEnv = Mathf.Exp(-5.5f * t);
                float noiseEnv = Mathf.Exp(-9.5f * t);
                data[i] = Mathf.Clamp((Mathf.Sin(phase) * boomEnv * 0.78f + noise * noiseEnv * 0.38f), -0.95f, 0.95f);
            }

            return BuildClip(name, data);
        }

        private static AudioClip CreateLightningZapClip(string name, float duration)
        {
            int len = Mathf.Max(64, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[len];
            float phase = 0f;

            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float shimmer = Mathf.Sin(t * 75f) * 240f;
                float freq = Mathf.Lerp(1400f, 380f, t) + shimmer;
                phase += 2f * Mathf.PI * Mathf.Max(120f, freq) / SampleRate;
                float env = Mathf.Exp(-5.0f * t) * Mathf.Min(1f, t * 40f);
                float wave = Mathf.Sign(Mathf.Sin(phase)) * 0.25f + Mathf.Sin(phase) * 0.75f;
                data[i] = wave * env * 0.52f;
            }

            return BuildClip(name, data);
        }

        private static AudioClip CreateIceCrackClip(string name, float duration)
        {
            int len = Mathf.Max(64, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[len];
            uint rng = 987654321u;

            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
                float noise = ((rng & 0xFFFF) / 32768f) - 1f;
                float ping = Mathf.Sin(2f * Mathf.PI * 1950f * i / SampleRate) * 0.5f
                           + Mathf.Sin(2f * Mathf.PI * 2680f * i / SampleRate) * 0.35f;
                float env = Mathf.Exp(-14f * t);
                data[i] = Mathf.Clamp((ping * 0.65f + noise * 0.35f) * env * 0.62f, -0.95f, 0.95f);
            }

            return BuildClip(name, data);
        }

        private static AudioClip CreateCozyLofiLoop(string name)
        {
            const float loopSeconds = 8.0f;
            int len = Mathf.RoundToInt(SampleRate * loopSeconds);
            float[] data = new float[len];

            float[][] chords = new float[][]
            {
                new[] { 261.63f, 329.63f, 392.00f, 493.88f },
                new[] { 220.00f, 261.63f, 329.63f, 392.00f },
                new[] { 174.61f, 220.00f, 261.63f, 329.63f },
                new[] { 196.00f, 246.94f, 293.66f, 329.63f }
            };

            float[] melody = new float[]
            {
                523.25f, 659.25f, 587.33f, 493.88f,
                523.25f, 392.00f, 440.00f, 392.00f,
                523.25f, 659.25f, 783.99f, 659.25f,
                587.33f, 493.88f, 440.00f, 392.00f
            };

            for (int c = 0; c < 4; c++)
            {
                int start = Mathf.RoundToInt(c * 2.0f * SampleRate);
                int chordLen = Mathf.RoundToInt(2.0f * SampleRate);
                float[] notes = chords[c];

                for (int i = 0; i < chordLen && start + i < len; i++)
                {
                    float t = (float)i / SampleRate;
                    float fade = Mathf.Min(1f, t / 0.08f) * Mathf.Min(1f, (2.0f - t) / 0.14f);
                    float sum = 0f;
                    for (int n = 0; n < notes.Length; n++)
                    {
                        sum += Mathf.Sin(2f * Mathf.PI * notes[n] * t) * 0.085f;
                    }
                    data[start + i] += sum * fade;
                }
            }

            for (int m = 0; m < melody.Length; m++)
            {
                int start = Mathf.RoundToInt(m * 0.5f * SampleRate);
                int noteLen = Mathf.RoundToInt(0.48f * SampleRate);
                float freq = melody[m];
                for (int i = 0; i < noteLen && start + i < len; i++)
                {
                    float t = (float)i / SampleRate;
                    float env = Mathf.Exp(-6.5f * t) * Mathf.Min(1f, t * 70f);
                    data[start + i] += Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.14f;
                }
            }

            for (int i = 0; i < len; i++)
            {
                data[i] = Mathf.Clamp(data[i], -0.85f, 0.85f);
            }

            return BuildClip(name, data);
        }

        private static AudioClip BuildClip(string name, float[] samples)
        {
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
