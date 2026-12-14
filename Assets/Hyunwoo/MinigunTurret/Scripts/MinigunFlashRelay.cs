using System.Reflection;
using TruckFlashFX;
using UnityEngine;
using UnityEngine.Serialization;

namespace Hyunwoo.MinigunTurret
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Minigun))]
    public class MinigunFlashRelay : MonoBehaviour
    {
        private static readonly FieldInfo _readyField =
            typeof(Minigun).GetField("_nowcanShoot", BindingFlags.Instance | BindingFlags.NonPublic);

        [Tooltip("발사마다 재생할 효과. 꺼져 있는 효과는 건너뜁니다.")]
        [SerializeField, FormerlySerializedAs("flashes")] private TruckFlash[] _flashes;

        public event System.Action Fired;

        private Minigun _minigun;
        private bool _wasReady;

        private void Awake()
        {
            _minigun = GetComponent<Minigun>();
            if (_readyField == null || _readyField.FieldType != typeof(bool))
            {
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (_readyField != null) _wasReady = (bool)_readyField.GetValue(_minigun);
        }

        private void LateUpdate()
        {
            bool ready = (bool)_readyField.GetValue(_minigun);
            if (_wasReady && !ready)
            {
                foreach (var flash in _flashes)
                    if (flash != null) flash.Pulse();
                Fired?.Invoke();
            }
            _wasReady = ready;
        }
    }
}
