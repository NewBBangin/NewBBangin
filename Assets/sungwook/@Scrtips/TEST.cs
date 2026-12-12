using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class TEST : MonoBehaviour
{
    private void LateUpdate()
    {
        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            SceneManager.LoadSceneAsync(0, LoadSceneMode.Single);
        }
    }
}
