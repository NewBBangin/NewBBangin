using UnityEngine;
using UnityEngine.UI;

namespace Hyunwoo._7thMerge
{
    // 버튼을 누르면 지정한 씬으로 이동 (SceneFader: 바로 화면을 덮고 비동기 로딩)
    // scenePath는 전체 경로 또는 씬 이름. 빌드 세팅에 없으면 이동하지 않고 경고만 남김 (SafeSceneLoad)
    [RequireComponent(typeof(Button))]
    public class SceneMoveButton : MonoBehaviour
    {
        [SerializeField] private string scenePath;

        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(Move);
        }

        public void Move()
        {
            SceneFader.Load(scenePath);
        }
    }
}
