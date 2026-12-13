using UnityEngine;

// 홈 화면 배경: 자식(도로 청크)들을 뒤(-Z)로 계속 밀고,
// 맨 뒤로 빠진 조각은 맨 앞으로 다시 붙여서 끝없이 달리는 것처럼 보이게 함.
// 트럭은 제자리에 있고 세상이 움직이는 방식.
public class HomeWorldScroller : MonoBehaviour
{
    [Tooltip("배경이 흘러가는 속도 (m/s). 0이면 멈춤")]
    [SerializeField] private float speed = 16f;
    [Tooltip("조각 하나의 길이. 시티 청크는 60")]
    [SerializeField] private float segmentLength = 60f;

    private float frontZ;     // 시작할 때 맨 앞 조각 위치
    private float loopLength; // 조각 전체 길이 (한 바퀴)

    private void Start()
    {
        int count = transform.childCount;
        if (count == 0 || segmentLength <= 0f)
        {
            enabled = false;
            return;
        }

        frontZ = float.MinValue;
        for (int i = 0; i < count; i++)
            frontZ = Mathf.Max(frontZ, transform.GetChild(i).localPosition.z);

        loopLength = count * segmentLength;
    }

    private void Update()
    {
        float move = speed * Time.deltaTime;
        if (move <= 0f) return;

        float backLimit = frontZ - loopLength;

        for (int i = 0; i < transform.childCount; i++)
        {
            Transform piece = transform.GetChild(i);
            Vector3 p = piece.localPosition;
            p.z -= move;

            // 맨 뒤(안개 너머)로 빠지면 맨 앞(카메라 뒤)으로 순간이동
            while (p.z <= backLimit)
                p.z += loopLength;

            piece.localPosition = p;
        }
    }
}
