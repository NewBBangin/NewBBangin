using UnityEngine;
using UnityEngine.Serialization;

public class GearGrinder : MonoBehaviour
{
    [SerializeField, FormerlySerializedAs("grindSound")] private AudioSource _grindSound;

    private void OnTriggerEnter(Collider other)
    {
        BreakableObject target = other.GetComponentInParent<BreakableObject>();
        if (!target || target.IsGrinding) return;

        target.Grind(transform, other.ClosestPoint(transform.position));
        if (ComboSystem.Instance != null)
            ComboSystem.Instance.ComboUp(target.gameObject);
    }
}
