using UnityEngine;
using ColorFusion.Core;

namespace ColorFusion.Services
{
    /// <summary>
    /// Procedural audio synthesizer for Color Fusion SFX and ambient background music.
    /// </summary>
    public class AudioService : MonoBehaviour
    {
        public static AudioService Instance { get; private set; }

        private const string SoundKey = "CF_SoundEnabled";
        private const string MusicKey = "CF_MusicEnabled";

        public bool IsSoundEnabled { get; private set; } = true;
        public bool IsMusicEnabled { get; private set; } = true;

        private const int SfxPoolSize = 4;
        private AudioSource[] _sfxPool;
        private int _sfxPoolIndex;
        private AudioSource _bgmSource;

        private AudioClip _bgmLoopClip;
        private AudioClip _slideClip;
        private AudioClip _mergeSecondaryClip;
        private AudioClip _mergeRadiantClip;
        private AudioClip _mergeMasterClip;
        private AudioClip _supernovaClip;
        private AudioClip _bleachClip;
        private AudioClip _gameOverClip;
        private AudioClip _buttonClickClip;
        private AudioClip _invalidSwipeClip;
        private AudioClip _undoClip;
        private AudioClip _victoryClip;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                IsSoundEnabled = PlayerPrefs.GetInt(SoundKey, 1) == 1;
                IsMusicEnabled = PlayerPrefs.GetInt(MusicKey, 1) == 1;

                _sfxPool = new AudioSource[SfxPoolSize];
                for (int i = 0; i < SfxPoolSize; i++)
                {
                    var src = gameObject.AddComponent<AudioSource>();
                    src.playOnAwake = false;
                    _sfxPool[i] = src;
                }

                _bgmSource = gameObject.AddComponent<AudioSource>();
                _bgmSource.loop = true;
                _bgmSource.playOnAwake = false;
                _bgmSource.volume = 0.20f;

                GenerateClips();
                UpdateBgmPlayback();
            }
            else if (Instance != this)
            {
                Destroy(this);
                return;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (_bgmSource == null) return;
            if (pauseStatus)
            {
                if (_bgmSource.isPlaying) _bgmSource.Pause();
            }
            else
            {
                UpdateBgmPlayback();
            }
        }

        public void SetSoundEnabled(bool enabled)
        {
            IsSoundEnabled = enabled;
            PlayerPrefs.SetInt(SoundKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        private bool _pausedForAd;

        public void SetMusicEnabled(bool enabled)
        {
            IsMusicEnabled = enabled;
            PlayerPrefs.SetInt(MusicKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
            UpdateBgmPlayback();
        }

        public void SetMusicPausedForAd(bool paused)
        {
            _pausedForAd = paused;
            UpdateBgmPlayback();
        }

        private void UpdateBgmPlayback()
        {
            if (_bgmSource == null || _bgmLoopClip == null) return;
            if (IsMusicEnabled && !_pausedForAd)
            {
                if (_bgmSource.clip != _bgmLoopClip) _bgmSource.clip = _bgmLoopClip;
                if (!_bgmSource.isPlaying) _bgmSource.Play();
            }
            else
            {
                if (_bgmSource.isPlaying) _bgmSource.Pause();
            }
        }

        private void PlaySfx(AudioClip clip, float volume, float pitch = 1.0f)
        {
            if (!IsSoundEnabled || clip == null || _sfxPool == null || _sfxPool.Length == 0) return;
            AudioSource src = _sfxPool[_sfxPoolIndex];
            _sfxPoolIndex = (_sfxPoolIndex + 1) % _sfxPool.Length;
            if (src == null) return;
            src.pitch = pitch;
            src.PlayOneShot(clip, volume);
        }

        public void PlaySlide() => PlaySfx(_slideClip, 0.30f, 1.0f);

        public void PlayButtonClick() => PlaySfx(_buttonClickClip, 0.35f, 1.0f);

        public void PlayInvalidSwipe() => PlaySfx(_invalidSwipeClip, 0.40f, 1.0f);

        public void PlayUndo() => PlaySfx(_undoClip, 0.45f, 1.0f);

        public void PlayVictory() => PlaySfx(_victoryClip, 0.75f, 1.0f);

        public void PlayMerge(ColorTier tier, int comboMultiplier = 1)
        {
            if (!IsSoundEnabled) return;
            AudioClip clip = _mergeSecondaryClip;
            if (tier == ColorTier.Radiant) clip = _mergeRadiantClip;
            else if (tier == ColorTier.Master) clip = _mergeMasterClip;
            else if (tier == ColorTier.Supernova) clip = _supernovaClip;

            float pitch = Mathf.Clamp(1.0f + (comboMultiplier - 1) * 0.08f, 1.0f, 1.35f);
            PlaySfx(clip, 0.68f, pitch);
        }

        public void PlaySupernova() => PlaySfx(_supernovaClip, 0.85f, 1.0f);

        public void PlayCombo() => PlaySfx(_mergeRadiantClip, 0.78f, 1.15f);

        public void PlayLowMoveTick() => PlaySfx(_buttonClickClip, 0.45f, 1.45f);

        public void PlayShuffle() => PlaySfx(_slideClip, 0.55f, 1.18f);

        public void PlayBoosterUse() => PlaySfx(_bleachClip, 0.65f, 1.05f);

        public void PlayBleach() => PlaySfx(_bleachClip, 0.65f, UnityEngine.Random.Range(0.96f, 1.04f));

        public void PlayGameOver() => PlaySfx(_gameOverClip, 0.68f, 1.0f);

        private void GenerateClips()
        {
            _bgmLoopClip = CreateAmbientLoopClip();
            _slideClip = CreateHarmonicToneClip("SFX_Slide", 240f, 320f, 0.055f, 0.18f, 0.15f);
            _buttonClickClip = CreateHarmonicToneClip("SFX_Click", 640f, 520f, 0.025f, 0.22f, 0.20f);
            _invalidSwipeClip = CreateHarmonicToneClip("SFX_Invalid", 150f, 110f, 0.09f, 0.30f, 0.35f);
            _undoClip = CreateHarmonicToneClip("SFX_Undo", 587.33f, 392.00f, 0.11f, 0.32f, 0.25f);
            _mergeSecondaryClip = CreateHarmonicToneClip("SFX_Merge2", 523.25f, 659.25f, 0.14f, 0.42f, 0.25f);
            _mergeRadiantClip = CreateHarmonicToneClip("SFX_Merge3", 659.25f, 880f, 0.18f, 0.48f, 0.28f);
            _mergeMasterClip = CreateHarmonicToneClip("SFX_Merge4", 880f, 1174.66f, 0.24f, 0.52f, 0.30f);
            _supernovaClip = CreateChordClip("SFX_Supernova", new[] { 261.63f, 523.25f, 659.25f, 1046.5f }, 0.45f, 0.58f);
            _victoryClip = CreateArpeggioClip("SFX_Victory", new[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.42f, 0.55f);
            _bleachClip = CreateHarmonicToneClip("SFX_Bleach", 880f, 410f, 0.12f, 0.36f, 0.20f);
            _gameOverClip = CreateHarmonicToneClip("SFX_GameOver", 392f, 185f, 0.40f, 0.42f, 0.25f);
        }

        private static AudioClip CreateAmbientLoopClip()
        {
            int sampleRate = 22050;
            float totalDuration = 8.0f;
            int totalSamples = Mathf.RoundToInt(sampleRate * totalDuration);
            float[] samples = new float[totalSamples];

            // 4 warm ambient chords (2s each): Cmaj7 -> Fmaj7 -> Am7 -> G6
            float[][] chords =
            {
                new[] { 130.81f, 196.00f, 246.94f, 329.63f },
                new[] { 174.61f, 220.00f, 261.63f, 329.63f },
                new[] { 110.00f, 196.00f, 261.63f, 329.63f },
                new[] { 196.00f, 246.94f, 293.66f, 329.63f }
            };

            int chordSamples = totalSamples / 4;
            int loopFadeSamples = Mathf.RoundToInt(sampleRate * 0.06f);
            for (int i = 0; i < totalSamples; i++)
            {
                int chordIdx = Mathf.Min(3, i / chordSamples);
                float localT = (i % chordSamples) / (float)chordSamples;
                // Smooth crossfade envelope per chord
                float env = Mathf.Sin(localT * Mathf.PI);
                env = Mathf.Lerp(0.35f, 1.0f, env);

                float tSec = i / (float)sampleRate;
                float sum = 0f;
                float[] freqs = chords[chordIdx];
                for (int f = 0; f < freqs.Length; f++)
                {
                    sum += Mathf.Sin(2f * Mathf.PI * freqs[f] * tSec);
                }

                // Subtle gentle arpeggio shimmer
                float shimmerFreq = freqs[i / (sampleRate / 2) % freqs.Length] * 2f;
                float shimmerT = (i % (sampleRate / 2)) / (float)(sampleRate / 2);
                float shimmer = Mathf.Sin(2f * Mathf.PI * shimmerFreq * tSec) * Mathf.Exp(-shimmerT * 4f) * 0.16f;

                float sample = ((sum / freqs.Length) * 0.22f * env) + shimmer;

                // Smooth zero-crossing fade at loop boundaries to prevent clicks
                if (i < loopFadeSamples)
                    sample *= i / (float)loopFadeSamples;
                else if (i > totalSamples - loopFadeSamples)
                    sample *= (totalSamples - i) / (float)loopFadeSamples;

                samples[i] = sample;
            }

            var clip = AudioClip.Create("BGM_AmbientLoop", totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateHarmonicToneClip(string name, float startFreq, float endFreq, float duration, float volume, float harmonicMix)
        {
            int sampleRate = 44100;
            int sampleCount = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] samples = new float[sampleCount];

            float phase = 0f;
            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleCount;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += 2f * Mathf.PI * freq / sampleRate;
                float attack = Mathf.Clamp01(t / 0.08f);
                float decay = Mathf.Pow(1f - t, 1.4f);
                float envelope = attack * decay;
                float wave = Mathf.Sin(phase) + harmonicMix * Mathf.Sin(phase * 2f);
                samples[i] = (wave / (1f + harmonicMix)) * envelope * volume;
            }

            var clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateArpeggioClip(string name, float[] notes, float duration, float volume)
        {
            int sampleRate = 44100;
            int sampleCount = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] samples = new float[sampleCount];
            int noteSamples = Mathf.Max(1, sampleCount / notes.Length);

            for (int i = 0; i < sampleCount; i++)
            {
                int noteIdx = Mathf.Min(notes.Length - 1, i / noteSamples);
                float localT = (i % noteSamples) / (float)noteSamples;
                float env = Mathf.Clamp01(localT / 0.1f) * Mathf.Pow(1f - localT, 1.3f);
                float tSec = i / (float)sampleRate;
                float freq = notes[noteIdx];
                float wave = Mathf.Sin(2f * Mathf.PI * freq * tSec) + 0.25f * Mathf.Sin(4f * Mathf.PI * freq * tSec);
                samples[i] = (wave / 1.25f) * env * volume;
            }

            var clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateChordClip(string name, float[] freqs, float duration, float volume)
        {
            int sampleRate = 44100;
            int sampleCount = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleCount;
                float envelope = Mathf.Pow(1f - t, 1.5f);
                float sum = 0f;
                for (int f = 0; f < freqs.Length; f++)
                {
                    sum += Mathf.Sin(2f * Mathf.PI * freqs[f] * (i / (float)sampleRate));
                }
                samples[i] = (sum / freqs.Length) * envelope * volume;
            }

            var clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
