using UnityEngine;
using UnityEngine.Serialization;

[RequireComponent(typeof(Rigidbody))]
public class ObjectPush : MonoBehaviour
{
    [SerializeField, FormerlySerializedAs("force")] private float _force;
    private Rigidbody _rb;
    private BreakableObject _breakable;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _breakable = GetComponent<BreakableObject>();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (_breakable && _breakable.IsGrinding) return;

        if (!collision.gameObject.CompareTag("Car")) return;

        Vector3 direction = transform.position - collision.transform.position;

        direction.y += 0.5f;

        _rb.AddForce(direction.normalized * _force, ForceMode.Impulse);
    }
}
