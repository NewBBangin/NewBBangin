using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Serialization;

namespace Hyunwoo._7thMerge
{
    [RequireComponent(typeof(Button))]
    public class SceneMoveButton : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("scenePath")] private string _scenePath;

        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(Move);
        }

        public void Move()
        {
            SceneFader.Load(_scenePath);
        }
    }
}
