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
        if (currentSpeed > 70)
        {
            DistroyCollision(collision);
        }
        else
        {
            FlyCollision(collision);
        }
    }

    private void FlyCollision(Collision collision)
    {
        if (_breakable && _breakable.IsGrinding) return;
        
        if (!collision.gameObject.CompareTag("Car")) return;

        Vector3 direction = transform.position - collision.transform.position;

        direction.y += 0.5f;
        
        _rb.AddForce(direction.normalized * force, ForceMode.Impulse);
    }

    private void DistroyCollision(Collision collision)
    {
        if (_breakable && _breakable.IsGrinding) return;
        
        if (!collision.gameObject.CompareTag("Car")) return;
        
        //연출쪽 코드나 함수 넣기
        
        Destroy(collision.gameObject);
    }
}
