using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ZeroDay
{
    /// <summary>Persistent black-fade scene loader.</summary>
    public class SceneTransitionManager : MonoBehaviour
    {
        public static SceneTransitionManager Instance { get; private set; }
        public bool IsLoading { get; private set; }

        const float FadeSeconds = 0.35f;
        CanvasGroup fade;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;

            Canvas canvas = UIFactory.CreateCanvas("Transition Canvas", 1000, transform);
            Image black = UIFactory.Panel(canvas.transform, "Black", Color.black);
            black.raycastTarget = false;
            fade = black.gameObject.AddComponent<CanvasGroup>();
            fade.alpha = 1f;
            fade.blocksRaycasts = false;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }
        void Start() { StartCoroutine(Fade(1f, 0f)); }

        public void LoadScene(string sceneName)
        {
            if (IsLoading) return;
            StartCoroutine(LoadRoutine(sceneName));
        }

        IEnumerator LoadRoutine(string sceneName)
        {
            IsLoading = true;
            fade.blocksRaycasts = true;
            yield return Fade(fade.alpha, 1f);

            Time.timeScale = 1f;
            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
            while (op != null && !op.isDone) yield return null;

            yield return Fade(1f, 0f);
            fade.blocksRaycasts = false;
            IsLoading = false;
        }

        IEnumerator Fade(float from, float to)
        {
            float t = 0f;
            while (t < FadeSeconds)
            {
                t += Time.unscaledDeltaTime;
                fade.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / FadeSeconds));
                yield return null;
            }
            fade.alpha = to;
        }
    }
}
