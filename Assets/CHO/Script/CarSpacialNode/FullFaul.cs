using KSM._00.Scripts;
using UnityEngine;

namespace CHO.Script.CarSpacialNode
{
    // 만땅이요: 콤보가 40에 닿으면 연료(게이지)를 꽉 채움. 콤보가 끊겼다가 다시 40을 찍으면 또 채움
    public class FullFaul : MonoBehaviour
    {
        [SerializeField] private int _needCombo = 40;

        private GaugeSystem _gauge;
        private bool _filled; // 이번 콤보에서 이미 채웠는지

        private void Start()
        {
            _gauge = FindAnyObjectByType<GaugeSystem>(); // 시작할 때 한 번만 찾기
            bool bought = VehicleStats.Instance != null && VehicleStats.Instance.FullTankUnlocked;
            if (_gauge == null || !bought) enabled = false; // 노드 안 샀으면 끔
        }

        private void Update()
        {
            if (ComboSystem.Instance == null) return;
            int combo = ComboSystem.Instance.ComboCount;

            if (combo < _needCombo)
            {
                _filled = false; // 콤보가 끊기면(0으로 돌아가면) 다음에 또 채울 수 있게
                return;
            }

            if (_filled) return; // 40 넘은 상태에서 매 프레임 채우지 않게

            _gauge.GaugeRecover(int.MaxValue); // GaugeRecover가 최대치(100)에서 잘라줌 → 만땅
            _filled = true;
        }
    }
}