using KSM._00.Scripts;
using UnityEngine;

public class Lastsupert : MonoBehaviour
{
    [SerializeField] private float _duration = 3f;

    private CarMovement _car;
    private GaugeSystem _gauge;

    private void Start()
    {
        _car = CarMovement.instance;
        _gauge = FindAnyObjectByType<GaugeSystem>();
        bool bought = VehicleStats.Instance != null && VehicleStats.Instance.LastSpurtUnlocked;
        if (_car == null || _gauge == null || !bought) return; 

        _gauge.gameOverDelay = _duration; 
        _gauge.OnEmpty += Spurt;          
    }

    private void OnDestroy()
    {
        if (_gauge != null) _gauge.OnEmpty -= Spurt;
    }

    private void Spurt()
    {
        _car.LockSpeed(_car.TopSpeed); 
    }
}
