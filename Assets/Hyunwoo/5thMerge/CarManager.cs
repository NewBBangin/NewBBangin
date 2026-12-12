using System;
using System.Collections;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Hyunwoo._5thMerge
{
    public class CarManager : MonoBehaviour
    {
        public static CarManager Instance { get; private set; }

        [SerializeField] private Transform carTrm;

        private bool _isPlaying;

        private float _beforeValue;
        private float _afterValue;
        
        [field:SerializeField] public float Distance { get; private set; }
        
        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            _isPlaying = true;
            CalcCarMove().Forget();
        }

        private async UniTaskVoid CalcCarMove()
        {
            _beforeValue = carTrm.position.z;

            while (_isPlaying)
            {
                await UniTask.Delay(100, cancellationToken: destroyCancellationToken);

                _afterValue = carTrm.position.z;
                
                Distance += _afterValue - _beforeValue;
                _beforeValue = _afterValue;
            }
        }
    }
}
