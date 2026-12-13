using System.Reflection;
using TruckFlashFX;
using UnityEngine;

namespace Hyunwoo.MinigunTurret
{
    /// <summary>
    /// Minigun.cs(Insik)를 고치지 않고, 한 발 쏠 때마다 총구 섬광(TruckFlash)을 재생합니다.
    /// Minigun은 발사 직후 private 필드 _nowcanShoot를 true에서 false로 바꾸므로,
    /// 그 전환을 LateUpdate에서 감지해 Pulse()를 호출합니다.
    /// Minigun과 같은 GameObject(MiniGun)에 붙입니다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Minigun))]
    public class MinigunFlashRelay : MonoBehaviour
    {
        private static readonly FieldInfo ReadyField =
            typeof(Minigun).GetField("_nowcanShoot", BindingFlags.Instance | BindingFlags.NonPublic);

        [Tooltip("발사마다 재생할 효과. 꺼져 있는 효과는 건너뜁니다.")]
        [SerializeField] private TruckFlash[] flashes;

        /// <summary>한 발 쏠 때마다 (발사음 등이 받아서 씀, Hyunwoo/Sound/SkillSounds)</summary>
        public event System.Action Fired;

        private Minigun _minigun;
        private bool _wasReady;

        private void Awake()
        {
            _minigun = GetComponent<Minigun>();
            if (ReadyField == null || ReadyField.FieldType != typeof(bool))
            {
                Debug.LogWarning("MinigunFlashRelay: Minigun._nowcanShoot 필드를 찾지 못해 섬광을 끕니다. Minigun.cs가 바뀌었는지 확인하세요.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (ReadyField != null) _wasReady = (bool)ReadyField.GetValue(_minigun);
        }

        private void LateUpdate()
        {
            bool ready = (bool)ReadyField.GetValue(_minigun);
            if (_wasReady && !ready)
            {
                foreach (var flash in flashes)
                    if (flash != null) flash.Pulse();
                Fired?.Invoke();
            }
            _wasReady = ready;
        }
    }
}
