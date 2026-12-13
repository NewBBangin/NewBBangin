using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Hyunwoo._7thMerge
{
    // 씬 이동을 "화면을 검게 덮기 → 비동기 로딩 → 다시 밝게" 순서로 처리
    // SceneManager.LoadScene(동기)은 누른 다음 프레임에 이전 씬 정리(GC·안 쓰는 에셋 해제),
    // 새 씬 Awake/Start(청크 풀 생성, 장애물 생성 등)를 한 프레임에 몰아서 해서
    // 버튼이 눌린 화면 그대로 1초 가까이 멈춰 보였음 → 먼저 화면을 덮어 바로 반응하고, 무거운 작업은 그 뒤에 함
    public class SceneFader : MonoBehaviour
    {
        private const float FadeOutTime = 0.12f;
        private const float FadeInTime = 0.25f;
        private const int CoverFramesAfterLoad = 2;  // 새 씬 Start로 멈추는 첫 프레임이 지날 때까지 덮어둠
        private const float MaxFadeStep = 1f / 30f;   // 멈췄던 프레임의 긴 deltaTime 때문에 페이드가 한 번에 건너뛰지 않게

        private static SceneFader current;

        private CanvasGroup group;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            current = null;
        }

        // scene: 전체 경로 또는 씬 이름. 빌드 세팅에 없는 씬이면 화면을 덮지 않고 경고만 남김 (SafeSceneLoad)
        public static void Load(string scene)
        {
            if (current != null) return; // 이미 넘어가는 중이면 무시 (버튼 연타 방지)
            if (!SafeSceneLoad.TryGetBuildIndex(scene, out int buildIndex)) return;

            var go = new GameObject(nameof(SceneFader));
            DontDestroyOnLoad(go);
            current = go.AddComponent<SceneFader>();
            current.StartCoroutine(current.Run(buildIndex));
        }

        private void Awake()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue; // 모든 UI 위에
            gameObject.AddComponent<GraphicRaycaster>(); // 넘어가는 동안 다른 버튼이 안 눌리게

            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;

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
            if (current == this) current = null;
        }

        private IEnumerator Run(int buildIndex)
        {
            yield return Fade(1f, FadeOutTime); // 게이지 소진 화면처럼 timeScale 0이어도 돌게 unscaled 시간 사용
            yield return null;                  // 완전히 검은 화면이 한 번 그려진 다음에 로딩 시작

            Time.timeScale = 1f; // 게이지 소진 화면에서 멈춰둔 시간을 다음 씬에 넘기지 않음
            ThreadPriority priority = Application.backgroundLoadingPriority;
            Application.backgroundLoadingPriority = ThreadPriority.High; // 화면을 덮어뒀으니 최대한 빨리 로딩

            AsyncOperation load = SceneManager.LoadSceneAsync(buildIndex);
            while (load != null && !load.isDone) yield return null;

            Application.backgroundLoadingPriority = priority;

            for (int i = 0; i < CoverFramesAfterLoad; i++) yield return null;
            yield return Fade(0f, FadeInTime);

            Destroy(gameObject);
        }

        private IEnumerator Fade(float target, float duration)
        {
            float from = group.alpha;
            for (float t = 0f; t < duration;)
            {
                t += Mathf.Min(Time.unscaledDeltaTime, MaxFadeStep);
                group.alpha = Mathf.Lerp(from, target, t / duration);
                yield return null;
            }

            group.alpha = target;
        }
    }
}
