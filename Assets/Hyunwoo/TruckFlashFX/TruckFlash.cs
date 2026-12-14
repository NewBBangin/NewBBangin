using UnityEngine;
using UnityEngine.Serialization;

namespace TruckFlashFX
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class TruckFlash : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("flash")] private ParticleSystem _flash;

        private void Reset() => _flash = GetComponent<ParticleSystem>();

        [ContextMenu("Preview pulse (Play Mode)")]
        public void Pulse()
        {
            if (!Application.isPlaying || !isActiveAndEnabled) return;
            _flash.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            _flash.Play(true);
        }

        private void OnDisable()
        {
            if (_flash != null && Application.isPlaying)
                _flash.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
