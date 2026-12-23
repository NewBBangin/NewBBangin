using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class Vibration : MonoBehaviour
{
    private Gamepad gamepad;

    private void Awake()
    {
        gamepad = Gamepad.current;
    }

    private void Update()
    {
        if (gamepad.aButton.wasPressedThisFrame)
        {
            gamepad.SetMotorSpeeds(0f, 0.5f);
        }

        if (gamepad.bButton.wasReleasedThisFrame)
        {
            gamepad.ResetHaptics();
        }
    }
}
