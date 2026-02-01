using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

namespace Cutscene
{
    [RequireComponent(typeof(VideoPlayer))]
    public class VideoSceneLoader : MonoBehaviour
    {
        [Header("Scene Target")]
        [Tooltip("Nama scene yang akan dibuka setelah video selesai")]
        [SerializeField] private string targetSceneName;

        [Header("Transition")]
        [SerializeField] private Animator crossFade;
        [SerializeField] private float transitionDelay = 1f;

        private VideoPlayer videoPlayer;
        private bool hasLoaded = false;

        private void Awake()
        {
            videoPlayer = GetComponent<VideoPlayer>();

            videoPlayer.playOnAwake = false;
            videoPlayer.isLooping = false;

            videoPlayer.loopPointReached += OnVideoFinished;
        }

        private void Start()
        {
            if (string.IsNullOrEmpty(targetSceneName))
            {
                Debug.LogError(
                    "[VideoSceneLoader] Target Scene Name belum diisi.",
                    this
                );
                return;
            }

            videoPlayer.Play();
        }

        private void OnDestroy()
        {
            videoPlayer.loopPointReached -= OnVideoFinished;
        }

        private void OnVideoFinished(VideoPlayer vp)
        {
            if (hasLoaded)
                return;

            hasLoaded = true;
            StartCoroutine(LoadSceneRoutine());
        }

        private IEnumerator LoadSceneRoutine()
        {
            if (crossFade != null)
            {
                crossFade.SetTrigger("Start");
            }

            yield return new WaitForSeconds(transitionDelay);

            SceneManager.LoadScene(targetSceneName);
        }
    }
}
