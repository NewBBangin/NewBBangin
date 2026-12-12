using UnityEngine;

namespace TruckFlashFX
{
    /// <summary>One visual pulse per animation event or game event.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class TruckFlash : MonoBehaviour
    {
        [SerializeField] private ParticleSystem flash;

        private void Reset() => flash = GetComponent<ParticleSystem>();

        /// <summary>Restarts the single bursts without clearing surviving sparks or smoke.</summary>
        [ContextMenu("Preview pulse (Play Mode)")]
        public void Pulse()
        {
            if (!Application.isPlaying || !isActiveAndEnabled) return;
            flash.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            flash.Play(true);
        }

        private void OnDisable()
        {
            if (flash != null && Application.isPlaying)
                flash.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
