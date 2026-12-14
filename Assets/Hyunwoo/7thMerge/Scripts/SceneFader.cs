using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Hyunwoo._7thMerge
{
    public class SceneFader : MonoBehaviour
    {
        private const float FadeOutTime = 0.12f;
        private const float FadeInTime = 0.25f;
        private const int CoverFramesAfterLoad = 2;
        private const float MaxFadeStep = 1f / 30f;

        private static SceneFader _current;

        private CanvasGroup _group;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            _current = null;
        }

        public static void Load(string scene)
        {
            if (_current != null) return;
            if (!SafeSceneLoad.TryGetBuildIndex(scene, out int buildIndex)) return;

            var go = new GameObject(nameof(SceneFader));
            DontDestroyOnLoad(go);
            _current = go.AddComponent<SceneFader>();
            _current.StartCoroutine(_current.Run(buildIndex));
        }

        private void Awake()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            gameObject.AddComponent<GraphicRaycaster>();

            _group = gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;

            var black = new GameObject("Black", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)black.transform;
            rect.SetParent(transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            black.GetComponent<Image>().color = Color.black;
        }

        private void OnDestroy()
        {
            if (_current == this) _current = null;
        }

        private IEnumerator Run(int buildIndex)
        {
            yield return Fade(1f, FadeOutTime);
            yield return null;

            Time.timeScale = 1f;
            ThreadPriority priority = Application.backgroundLoadingPriority;
            Application.backgroundLoadingPriority = ThreadPriority.High;

            AsyncOperation load = SceneManager.LoadSceneAsync(buildIndex);
            while (load != null && !load.isDone) yield return null;

            Application.backgroundLoadingPriority = priority;

            for (int i = 0; i < CoverFramesAfterLoad; i++) yield return null;
            yield return Fade(0f, FadeInTime);

            Destroy(gameObject);
        }

        private IEnumerator Fade(float target, float duration)
        {
            float from = _group.alpha;
            for (float t = 0f; t < duration;)
            {
                t += Mathf.Min(Time.unscaledDeltaTime, MaxFadeStep);
                _group.alpha = Mathf.Lerp(from, target, t / duration);
                yield return null;
            }

            _group.alpha = target;
        }
    }
}
