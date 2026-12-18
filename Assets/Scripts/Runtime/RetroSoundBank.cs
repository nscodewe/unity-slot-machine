using UnityEngine;

namespace SlotMachine.Runtime
{
    /// <summary>
    /// Procedural retro arcade sound synthesizer generating lightweight PCM AudioClips
    /// at runtime for WebGL-compatible audio feedback without external asset dependencies.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class RetroSoundBank : MonoBehaviour
    {
        private const int SampleRate = 22050;

        [SerializeField] private AudioSource _audioSource;

        private AudioClip _spinStartClip;
        private AudioClip _betClickClip;
        private AudioClip[] _reelStopClips;
        private AudioClip _winClip;
        private AudioClip _jackpotClip;

        public bool IsMuted { get; private set; }

        private void Awake()
        {
            if (_audioSource == null)
            {
                _audioSource = GetComponent<AudioSource>();
            }

            if (_audioSource != null)
            {
                _audioSource.playOnAwake = false;
                _audioSource.spatialBlend = 0f;
            }

            BuildClips();
        }

        private void OnDestroy()
        {
            DestroyClip(_spinStartClip);
            DestroyClip(_betClickClip);
            DestroyClip(_winClip);
            DestroyClip(_jackpotClip);

            if (_reelStopClips != null)
            {
                for (int i = 0; i < _reelStopClips.Length; i++)
                {
                    DestroyClip(_reelStopClips[i]);
                }
            }
        }

        public void SetMuted(bool muted)
        {
            IsMuted = muted;
            if (_audioSource != null)
            {
                _audioSource.mute = muted;
            }
        }

        public bool ToggleMute()
        {
            SetMuted(!IsMuted);
            return IsMuted;
        }

        public void PlaySpinStart() => PlayOneShot(_spinStartClip, 0.45f);
        public void PlayBetClick() => PlayOneShot(_betClickClip, 0.35f);

        public void PlayReelStop(int reelIndex)
        {
            if (_reelStopClips == null || _reelStopClips.Length == 0)
            {
                return;
            }

            int idx = Mathf.Clamp(reelIndex, 0, _reelStopClips.Length - 1);
            PlayOneShot(_reelStopClips[idx], 0.5f);
        }

        public void PlayWinJingle(bool isJackpot)
        {
            PlayOneShot(isJackpot ? _jackpotClip : _winClip, 0.55f);
        }

        private void PlayOneShot(AudioClip clip, float volume)
        {
            if (IsMuted || _audioSource == null || clip == null)
            {
                return;
            }

            _audioSource.PlayOneShot(clip, volume);
        }

        private void BuildClips()
        {
            _betClickClip = CreateToneSequence("Sfx_BetClick", new[] { 660f }, 0.045f, 0.3f);
            _spinStartClip = CreateToneSequence("Sfx_SpinStart", new[] { 330f, 440f, 587f }, 0.055f, 0.35f);
            _reelStopClips = new[]
            {
                CreateToneSequence("Sfx_Stop0", new[] { 220f, 165f }, 0.045f, 0.4f),
                CreateToneSequence("Sfx_Stop1", new[] { 247f, 185f }, 0.045f, 0.4f),
                CreateToneSequence("Sfx_Stop2", new[] { 294f, 220f }, 0.055f, 0.45f)
            };
            _winClip = CreateToneSequence("Sfx_Win", new[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.09f, 0.4f);
            _jackpotClip = CreateToneSequence("Sfx_Jackpot", new[] { 523.25f, 659.25f, 783.99f, 1046.50f, 783.99f, 1046.50f, 1318.51f }, 0.09f, 0.45f);
        }

        private static AudioClip CreateToneSequence(string clipName, float[] noteFrequencies, float noteSeconds, float amplitude)
        {
            int samplesPerNote = Mathf.Max(1, Mathf.RoundToInt(SampleRate * noteSeconds));
            int totalSamples = samplesPerNote * noteFrequencies.Length;
            float[] data = new float[totalSamples];

            for (int n = 0; n < noteFrequencies.Length; n++)
            {
                float freq = noteFrequencies[n];
                int offset = n * samplesPerNote;

                for (int i = 0; i < samplesPerNote; i++)
                {
                    float t = (float)i / samplesPerNote;
                    float envelope = (1f - t) * Mathf.Clamp01(t * 16f);
                    float wave = Mathf.Sin(2f * Mathf.PI * freq * i / SampleRate);
                    data[offset + i] = wave * envelope * amplitude;
                }
            }

            AudioClip clip = AudioClip.Create(clipName, totalSamples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static void DestroyClip(AudioClip clip)
        {
            if (clip != null)
            {
                Destroy(clip);
            }
        }
    }
}
