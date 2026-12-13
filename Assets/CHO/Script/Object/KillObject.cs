using System.Collections;
using UnityEngine;

public class KillObject : MonoBehaviour
{
    [SerializeField] private float force;
    private Rigidbody _rb;
    private BreakableObject _breakable;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _breakable = GetComponent<BreakableObject>();
    }


    private void OnCollisionEnter(Collision collision)
    {
        float currentSpeed = CarMovement.instance.CurrentSpeed;
         // if (currentSpeed > 40)
         // {
         //     DistroyCollision(collision);
         // }
         // else
         // {
         //    FlyCollision(collision);
         // }
         FlyCollision(collision);
    }

    private void FlyCollision(Collision collision)
    {
        if (_breakable && _breakable.IsGrinding) return;
        
        if (!collision.gameObject.CompareTag("Car")) return;
        
        Vector3 direction = transform.position - collision.transform.position;

        direction.Normalize();
        direction *= 1.6f;
        direction.y = 1;
        
        _rb.AddForce(direction * force, ForceMode.Impulse);

        // 오브젝트당 1회 집계는 ComboSystem이 보장
        if (ComboSystem.Instance != null)
            ComboSystem.Instance.ComboUp(gameObject);

        _breakable.brokenEffect.Play();
        StartCoroutine(Fall());
    }

    private IEnumerator Fall()
    {
        yield return new WaitForSeconds(1f);

        _rb.linearVelocity += Vector3.down * force;
    }
    

    private void DistroyCollision(Collision collision)
    {
        if (_breakable && _breakable.IsGrinding) return;
        
        if (!collision.gameObject.CompareTag("Car")) return;
        
        //연출쪽 코드나 함수 넣기
        if (ComboSystem.Instance != null)
            ComboSystem.Instance.ComboUp(gameObject);

        Destroy(gameObject);
    }
}
