using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace Sub5Hell.Core
{
    /// <summary>
    /// Named audio clip definition used by AudioManager.
    /// </summary>
    [System.Serializable]
    public sealed class NamedAudioClip
    {
        public string name;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
    }

    /// <summary>
    /// Attach to a persistent empty GameObject named "AudioManager".
    /// Provides pooled SFX playback and music crossfades.
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Mixer")]
        [SerializeField] private AudioMixerGroup masterGroup;
        [SerializeField] private AudioMixerGroup sfxGroup;
        [SerializeField] private AudioMixerGroup musicGroup;

        [Header("Music")]
        [SerializeField] private AudioClip backgroundMusic;
        [SerializeField] private AudioClip bossMusic;
        [SerializeField] private float musicVolume = 0.7f;

        [Header("Ambient")]
        [SerializeField] private AudioClip dripLoop;
        [SerializeField] private float dripVolume = 0.35f;
        [SerializeField] private float lowPassCutoff = 900f;

        [Header("SFX")]
        [SerializeField] private NamedAudioClip[] clips;
        [SerializeField] private int poolSize = 10;

        private readonly Dictionary<string, NamedAudioClip> clipLookup = new();
        private readonly List<AudioSource> sfxPool = new();
        private AudioSource musicA;
        private AudioSource musicB;
        private AudioSource ambientSource;
        private bool musicAActive = true;
        private Coroutine crossfadeRoutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            BuildLookup();
            BuildSources();
        }

        private void Start()
        {
            PlayMusic();
            PlayAmbient();
        }

        /// <summary>
        /// Plays a named SFX clip through the pooled AudioSource list.
        /// </summary>
        public void Play(string clipName)
        {
            if (string.IsNullOrWhiteSpace(clipName) || !clipLookup.TryGetValue(clipName, out NamedAudioClip named) || named.clip == null)
            {
                return;
            }

            AudioSource source = GetAvailableSource();
            source.outputAudioMixerGroup = sfxGroup ?? masterGroup;
            source.PlayOneShot(named.clip, named.volume);
        }

        /// <summary>
        /// Starts or resumes background music.
        /// </summary>
        public void PlayMusic()
        {
            CrossfadeTo(backgroundMusic, 0.5f);
        }

        /// <summary>
        /// Crossfades into boss music over two seconds.
        /// </summary>
        public void PlayBossMusic()
        {
            CrossfadeTo(bossMusic, 2f);
        }

        /// <summary>
        /// Stops all currently playing SFX sources.
        /// </summary>
        public void StopAllSfx()
        {
            foreach (AudioSource source in sfxPool)
            {
                source.Stop();
            }
        }

        private void BuildLookup()
        {
            clipLookup.Clear();
            foreach (NamedAudioClip named in clips)
            {
                if (named != null && !string.IsNullOrWhiteSpace(named.name))
                {
                    clipLookup[named.name] = named;
                }
            }
        }

        private void BuildSources()
        {
            musicA = CreateSource("Music A", true, musicGroup ?? masterGroup);
            musicB = CreateSource("Music B", true, musicGroup ?? masterGroup);
            ambientSource = CreateSource("Ambient Drip", true, sfxGroup ?? masterGroup);
            AudioLowPassFilter lowPass = ambientSource.gameObject.AddComponent<AudioLowPassFilter>();
            lowPass.cutoffFrequency = lowPassCutoff;

            for (int i = 0; i < poolSize; i++)
            {
                sfxPool.Add(CreateSource($"SFX {i:00}", false, sfxGroup ?? masterGroup));
            }
        }

        private AudioSource CreateSource(string objectName, bool loop, AudioMixerGroup group)
        {
            GameObject child = new(objectName);
            child.transform.SetParent(transform);
            AudioSource source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.outputAudioMixerGroup = group;
            return source;
        }

        private AudioSource GetAvailableSource()
        {
            foreach (AudioSource source in sfxPool)
            {
                if (!source.isPlaying)
                {
                    return source;
                }
            }

            return sfxPool[0];
        }

        private void PlayAmbient()
        {
            if (dripLoop == null)
            {
                return;
            }

            ambientSource.clip = dripLoop;
            ambientSource.volume = dripVolume;
            ambientSource.Play();
        }

        private void CrossfadeTo(AudioClip targetClip, float duration)
        {
            if (targetClip == null)
            {
                return;
            }

            if (crossfadeRoutine != null)
            {
                StopCoroutine(crossfadeRoutine);
            }

            crossfadeRoutine = StartCoroutine(CrossfadeRoutine(targetClip, duration));
        }

        private IEnumerator CrossfadeRoutine(AudioClip targetClip, float duration)
        {
            AudioSource from = musicAActive ? musicA : musicB;
            AudioSource to = musicAActive ? musicB : musicA;

            if (from.clip == targetClip && from.isPlaying)
            {
                yield break;
            }

            to.clip = targetClip;
            to.volume = 0f;
            to.loop = true;
            to.Play();

            float startVolume = from.isPlaying ? from.volume : 0f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = duration <= 0f ? 1f : elapsed / duration;
                from.volume = Mathf.Lerp(startVolume, 0f, t);
                to.volume = Mathf.Lerp(0f, musicVolume, t);
                yield return null;
            }

            from.Stop();
            from.volume = 0f;
            to.volume = musicVolume;
            musicAActive = !musicAActive;
        }
    }
}
