using System;
using Hyunwoo._7thMerge;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hyunwoo._3rdMerge
{
    public class GoToRunScene : MonoBehaviour
    {
        [SerializeField] private int sceneIndex;

        // 빌드 세팅에 없는 번호면 에러 대신 경고만 남기고 이동하지 않음 (SafeSceneLoad)
        public void OnButtonClick()
        {
            SafeSceneLoad.Load(sceneIndex);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current; // 키보드가 없으면 null
            if (keyboard != null && keyboard.qKey.wasPressedThisFrame)
            {
                OnButtonClick();
            }
        }
    }
}
