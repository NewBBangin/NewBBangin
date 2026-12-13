using UnityEngine;

// 홈 화면 카메라: 손으로 들고 찍는 것처럼 아주 살짝 흔들림.
// 씬에 배치한 위치/각도를 기준으로 흔들기만 함.
public class HomeCameraSway : MonoBehaviour
{
    [Tooltip("위치 흔들림 (m). 0이면 끔")]
    [SerializeField] private float moveAmount = 0.04f;
    [Tooltip("각도 흔들림 (도). 0이면 끔")]
    [SerializeField] private float turnAmount = 0.35f;
    [Tooltip("흔들리는 빠르기")]
    [SerializeField] private float swaySpeed = 0.6f;

    private Vector3 basePos;
    private Quaternion baseRot;

    private void Start()
    {
        basePos = transform.localPosition;
        baseRot = transform.localRotation;
    }

    private void LateUpdate()
    {
        float t = Time.time * swaySpeed;

        Vector3 move = new Vector3(Noise(t, 0f), Noise(t, 10f), 0f) * moveAmount;
        Vector3 turn = new Vector3(Noise(t, 20f), Noise(t, 30f), Noise(t, 40f) * 0.5f) * turnAmount;

        transform.localPosition = basePos + baseRot * move;
        transform.localRotation = baseRot * Quaternion.Euler(turn);
    }

    private static float Noise(float t, float seed)
    {
        return (Mathf.PerlinNoise(t, seed) - 0.5f) * 2f;
    }
}
