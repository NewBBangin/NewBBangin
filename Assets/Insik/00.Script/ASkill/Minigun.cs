using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Minigun : MonoBehaviour
{
    [SerializeField] private GameObject bullets;
    [SerializeField, Min(0)] private float minigunDelay = 10f;
    [SerializeField, Min(0)] private float shootdelay = 0.75f;
    private bool _nowcanShoot = true;
    private readonly Stack<GameObject> bulletPool = new();

    private void Awake()
    {
        for(int i = 0; i < 36; ++i)
        {
            var bullet = Instantiate(bullets);
            bulletPool.Push(bullet);
            bullet.SetActive(false);
        }
    }

    private void OnEnable()
    {
        StartCoroutine(MinigunTime());
    }

    private void Update()
    {
        if(_nowcanShoot)
        {
            Shoot();
            StartCoroutine(ShootDelay());
        }
    }

    private void Shoot()
    {
            GameObject bullet;            
            if (bulletPool.Count > 0)
            {
                bullet = bulletPool.Pop();
            }
            else
            {
                bullet = Instantiate(bullets);
            }

            bullet.transform.position = transform.position;
            bullet.transform.rotation = transform.rotation;
            bullet.SetActive(true);
            StartCoroutine(Wait(bullet));
        

    }
    private void OnDisable()
    {
        _nowcanShoot = true;
    }

    IEnumerator MinigunTime()
    {
        yield break;
        
        gameObject.SetActive(true);
        yield return new WaitForSeconds(minigunDelay);
        gameObject.SetActive(false);
    }

    IEnumerator Wait(GameObject bullet)
    {
        yield return new WaitForSeconds(2f);
        bullet.SetActive(false);
        bulletPool.Push(bullet);
    }

    IEnumerator ShootDelay()
    {
        _nowcanShoot = !_nowcanShoot;
        yield return new WaitForSeconds(shootdelay / FireRateUpgrade());
        _nowcanShoot = !_nowcanShoot;
    }

    // 미니건 발사속도 노드 (CarStats 기본값 대비 배율. 업그레이드가 없으면 1 → shootdelay 그대로)
    private static float FireRateUpgrade()
    {
        CarStats stats = CarStats.Current;
        return stats != null ? Mathf.Max(0.01f, stats.GetMultiplier(CarStat.MinigunFireRate)) : 1f;
    }
    
}