using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Hyunwoo._3rdMerge
{
    public class GoToRunScene : MonoBehaviour
    {
        [SerializeField] private int sceneIndex;
        
        public void OnButtonClick()
        {
            SceneManager.LoadScene(sceneIndex);
        }

        private void Update()
        {
            if (Keyboard.current.qKey.wasPressedThisFrame)
            {
                OnButtonClick();
            }
        }
    }
}
