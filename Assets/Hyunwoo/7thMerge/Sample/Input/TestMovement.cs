using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class TestMovement : MonoBehaviour
{
    private Rigidbody2D _rb;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
    }

    public void Jump(InputAction.CallbackContext context)
    {
        if (!context.performed) return;
        
        Debug.Log($"점프 : {context}");
        _rb.AddForceY(5f, ForceMode2D.Impulse);
    }
}
