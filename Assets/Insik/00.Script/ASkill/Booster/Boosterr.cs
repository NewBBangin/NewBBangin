using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class Boosterr : MonoBehaviour
{
   // [SerializeField] private GameObject _boosterFire;
    [SerializeField, Min(0)] private float _booster;
    [SerializeField] private float _boosterMax;
    [SerializeField] private CarMovement _car;

    bool _canBoost = true;
    float count = 0;
    


    private void Update()
    {

        if(Keyboard.current.shiftKey.isPressed && _canBoost)
        {
            if(_booster <= 0)
            {
                _booster = 0;
                StartCoroutine(Wait());
                return;
            }

         //   _boosterFire.SetActive(true);
            _car.UpSpeed(0.5f);
            count += 0.5f;
            _booster -= 0.5f;

        }
        if(Keyboard.current.shiftKey.wasReleasedThisFrame || !_canBoost)
        {
            _car.DownSpeed(count);
            count = 0;
        }

        _booster += 0.1f;
        if(_booster >= _boosterMax)
        {
            _booster = _boosterMax;
        }
    }

    IEnumerator Wait()
    {
        _canBoost = false;
        yield return new WaitForSeconds(5f);
        _canBoost = true;
    }
}
