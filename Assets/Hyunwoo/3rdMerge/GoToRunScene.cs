using System;
using Hyunwoo._7thMerge;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

namespace Hyunwoo._3rdMerge
{
    public class GoToRunScene : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("sceneIndex")] private int _sceneIndex;

        public void OnButtonClick()
        {
            SafeSceneLoad.Load(_sceneIndex);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.qKey.wasPressedThisFrame)
            {
                OnButtonClick();
            }
        }
    }
}
