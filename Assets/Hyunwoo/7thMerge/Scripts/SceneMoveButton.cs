using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Hyunwoo._7thMerge
{
    // 버튼을 누르면 지정한 씬으로 이동
    // 같은 이름의 씬(CarScene_Foreign, KSMScene)이 빌드 세팅에 여러 개 있어서 이름 대신 전체 경로로 불러옴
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
            Time.timeScale = 1f; // 게이지 소진 화면에서 멈춰둔 시간을 다음 씬에 넘기지 않음
            SceneManager.LoadScene(scenePath);
        }
    }
}
