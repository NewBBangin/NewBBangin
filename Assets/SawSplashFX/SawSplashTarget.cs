using UnityEngine;

namespace SawSplashFX
{
    /// <summary>Add to a zombie's common parent to opt in all of its colliders.</summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Saw Splash/Saw Splash Target")]
    public sealed class SawSplashTarget : MonoBehaviour
    {
        private float nextSplash;

        private void OnEnable() => nextSplash = float.NegativeInfinity;

        // A compound collider can send several enter callbacks during one contact.
        internal bool TryBeginSplash()
        {
            if (!isActiveAndEnabled || Time.time < nextSplash) return false;
            nextSplash = Time.time + .09f;
            return true;
        }
    }
}

