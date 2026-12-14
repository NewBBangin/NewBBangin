using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

[RequireComponent(typeof(Rigidbody))]
public class BreakableObject : MonoBehaviour
{
    [Header("Components")]
    [SerializeField, FormerlySerializedAs("brokenPrefab")] private GameObject _brokenPrefab;
    [SerializeField, FormerlySerializedAs("impactEffect")] private ParticleSystem _impactEffect;
    [SerializeField] public ParticleSystem brokenEffect;

    [Header("Settings")]
    [SerializeField, FormerlySerializedAs("launchSpeed")] private float _launchSpeed = 9f;
    [SerializeField, FormerlySerializedAs("grindTime")] private float _grindTime = 0.18f;
    [SerializeField, FormerlySerializedAs("pieceForce")] private float _pieceForce = 8f;
    [SerializeField, FormerlySerializedAs("pieceLifetime")] private float _pieceLifetime = 2.5f;

    public bool IsGrinding { get; private set; }
    private Rigidbody _rb;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
    }

    public void Grind(Transform gear, Vector3 hitPoint)
    {
        if (IsGrinding) return;

        IsGrinding = true;

        Vector3 direction = CalculateBounceDirection(gear);

        Rotation();
        TakeEffect(hitPoint, direction);

        StartCoroutine(GrindRoutine(direction));
    }

    private IEnumerator GrindRoutine(Vector3 direction)
    {
        yield return new WaitForSeconds(_grindTime * Random.Range(0.7f, 1.4f));

        Vector3 velocity = _rb.linearVelocity;
        foreach (Collider col in GetComponentsInChildren<Collider>())
            col.enabled = false;

        GameObject pieces = MakePieceParent();

        foreach (Rigidbody piece in pieces.GetComponentsInChildren<Rigidbody>())
        {
            PieceSet(piece);

            Vector3 scatter = SetScatter(piece, direction);
            Flying(piece, velocity, scatter);

            Destroy(piece.gameObject, _pieceLifetime * Random.Range(0.65f, 1f));
        }

        Destroy(pieces);
        Destroy(gameObject);
    }

    private Vector3 CalculateBounceDirection(Transform gear)
    {
        Vector3 direction = _rb.worldCenterOfMass - gear.position;
        direction.y = 0f;
        direction = (direction.normalized
                     + gear.root.forward * 0.35f
                     + Vector3.up * Random.Range(0.5f, 0.9f)
                     + Random.insideUnitSphere * 0.2f).normalized;

        _rb.AddForce(direction * _launchSpeed * Random.Range(0.8f, 1.25f), ForceMode.VelocityChange);

        return direction;
    }

    private void Rotation()
    {
        _rb.maxAngularVelocity = 20f;
        _rb.AddTorque(Random.onUnitSphere * Random.Range(8f, 16f), ForceMode.VelocityChange);
    }

    public void TakeEffect(Vector3 hitPoint, Vector3 direction)
    {
        ParticleSystem effect = Instantiate(_impactEffect, hitPoint, Quaternion.LookRotation(direction));
        effect.Play();
        Destroy(effect.gameObject, 1.2f);
    }

    private GameObject MakePieceParent()
    {
        GameObject pieces = Instantiate(_brokenPrefab, transform.position, transform.rotation);
        pieces.transform.localScale = transform.lossyScale;

        return pieces;
    }

    private void PieceSet(Rigidbody piece)
    {
        piece.transform.SetParent(null, true);

        piece.transform.localScale = Vector3.Scale(piece.transform.localScale,
            new Vector3(Random.Range(0.6f, 1f), Random.Range(0.6f, 1f), Random.Range(0.6f, 1f)));
    }

    private Vector3 SetScatter(Rigidbody piece, Vector3 direction)
    {
        Vector3 scatter = (piece.position - transform.position).normalized
                          + direction * 0.5f + Vector3.up * 0.25f
                          + Random.insideUnitSphere * 0.7f;

        return scatter;
    }

    private void Flying(Rigidbody piece, Vector3 velocity, Vector3 scatter)
    {
        piece.linearVelocity = velocity * 0.7f;
        piece.AddForce(scatter.normalized * (_pieceForce * Random.Range(0.6f, 1.6f)), ForceMode.VelocityChange);

        piece.maxAngularVelocity = 25f;
        piece.angularVelocity = _rb.angularVelocity * 0.5f
                                + Random.onUnitSphere * Random.Range(6f, 18f);
    }
}
