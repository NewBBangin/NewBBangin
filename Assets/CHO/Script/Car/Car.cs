using UnityEngine;

public class Car : MonoBehaviour
{
   private CarMovement _moveCompo;
   private CarInput _inputCompo;

   private void Awake()
   {
      _moveCompo = GetComponentInChildren<CarMovement>();
      _inputCompo = GetComponent<CarInput>();
   }

   private void Update()
   {
      if (_moveCompo == null || _inputCompo == null) return;
      _moveCompo.SetMove(_inputCompo.MoveDir);
   }
}
