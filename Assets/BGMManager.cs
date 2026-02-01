using UnityEngine;
using System.Collections;
using System.Collections.Generic;

namespace AudioSystem
{
    public enum BGMState
    {
        Idle,
        Enemy
    }

    [RequireComponent(typeof(AudioSource))]
    public class BGMManager : MonoBehaviour
    {
        // =====================================================
        // SERIALIZED CONFIG (INSPECTOR)
        // =====================================================

        [Header("Scene BGM")]
        [SerializeField] private AudioClip idleBGM;
        [SerializeField] private AudioClip enemyBGM;

        [Header("Volume")]
        [SerializeField, Range(0f, 1f)]
        private float baseVolume = 0.6f;

        [SerializeField]
        private float fadeInDuration = 1.0f;

        [SerializeField]
        private float fadeOutDuration = 0.8f;

        [Header("BGM Ducking")]
        [SerializeField, Range(0f, 1f)]
        private float duckMultiplier = 0.35f;

        // =====================================================
        // RUNTIME STATE
        // =====================================================

        private AudioSource audioSource;
        private Coroutine fadeRoutine;
        private BGMState currentState = BGMState.Idle;

        private readonly HashSet<int> activeAggro = new HashSet<int>();
        private int activeSFXCount = 0;

        // =====================================================
        // UNITY LIFECYCLE
        // =====================================================

        private void Awake()
        {
            audioSource = GetComponent<AudioSource>();
            audioSource.loop = true;
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            audioSource.volume = 0f;
        }

        private void Start()
        {
            PlayBGM(idleBGM);
        }

        private void OnDestroy()
        {
            if (fadeRoutine != null)
                StopCoroutine(fadeRoutine);

            audioSource.Stop();
        }

        // =====================================================
        // BGM CONTROL
        // =====================================================

        private void PlayBGM(AudioClip clip)
        {
            if (clip == null)
                return;

            if (fadeRoutine != null)
                StopCoroutine(fadeRoutine);

            fadeRoutine = StartCoroutine(
                TransitionToClip(clip)
            );
        }

        private IEnumerator TransitionToClip(AudioClip newClip)
        {
            yield return FadeOut();

            audioSource.Stop();
            audioSource.clip = newClip;
            audioSource.time = 0f;
            audioSource.Play();

            yield return FadeIn();
        }

        private IEnumerator FadeOut()
        {
            float start = audioSource.volume;
            float t = 0f;

            while (t < fadeOutDuration)
            {
                t += Time.deltaTime;
                audioSource.volume = Mathf.Lerp(
                    start,
                    0f,
                    t / fadeOutDuration
                );
                yield return null;
            }

            audioSource.volume = 0f;
        }

        private IEnumerator FadeIn()
        {
            float t = 0f;

            while (t < fadeInDuration)
            {
                t += Time.deltaTime;
                audioSource.volume = Mathf.Lerp(
                    0f,
                    baseVolume,
                    t / fadeInDuration
                );
                yield return null;
            }

            audioSource.volume = baseVolume;
        }

        // =====================================================
        // AGGRO API
        // =====================================================

        public void AggroEnter(MonoBehaviour source)
        {
            if (source == null) return;

            if (activeAggro.Add(source.GetInstanceID()))
                RefreshState();
        }

        public void AggroExit(MonoBehaviour source)
        {
            if (source == null) return;

            if (activeAggro.Remove(source.GetInstanceID()))
                RefreshState();
        }

        private void RefreshState()
        {
            SetState(
                activeAggro.Count > 0
                    ? BGMState.Enemy
                    : BGMState.Idle
            );
        }

        private void SetState(BGMState newState)
        {
            if (currentState == newState)
                return;

            currentState = newState;

            PlayBGM(
                newState == BGMState.Enemy
                    ? enemyBGM
                    : idleBGM
            );
        }

        // =====================================================
        // SFX DUCKING
        // =====================================================

        public void NotifySFXStart()
        {
            activeSFXCount++;
            ApplyDucking();
        }

        public void NotifySFXEnd()
        {
            activeSFXCount = Mathf.Max(0, activeSFXCount - 1);
            ApplyDucking();
        }

        private void ApplyDucking()
        {
            if (!audioSource.isPlaying)
                return;

            audioSource.volume =
                activeSFXCount > 0
                    ? baseVolume * duckMultiplier
                    : baseVolume;
        }
    }
}
