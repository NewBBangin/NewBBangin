using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 설정창 전부: ESC로 열고 닫기 / 전체화면 체크박스 / 해상도 ◀ ▶
// Canvas처럼 항상 켜져 있는 오브젝트에 붙이기 (SettingPanal 자기 자신에 붙이면 ESC로 다시 못 엶)
// 버튼·토글의 OnClick / On Value Changed는 비워두기 (코드에서 연결함)
// ※ 에디터에선 전체화면·해상도가 실제로 안 바뀜 → 빌드해서 확인 (에디터는 Console 로그로 확인)
public class SettingUI : MonoBehaviour
{
    [Header("설정창")]
    [SerializeField] private GameObject SettingPanal;

    [Header("전체화면 체크박스")]
    [SerializeField] private Toggle fullScreenToggle;

    [Header("해상도  ◀ 1920 * 1080 ▶")]
    [SerializeField] private TMP_Text resolutionText;     // 가운데 글자
    [SerializeField] private Button resolutionPrevButton; // 왼쪽 ◀
    [SerializeField] private Button resolutionNextButton; // 오른쪽 ▶

    private readonly Vector2Int[] resolutions =
    {
        new Vector2Int(1280, 720),
        new Vector2Int(1600, 900),
        new Vector2Int(1920, 1080),
        new Vector2Int(2560, 1440),
    };

    private int resolutionIndex = 2; // 기본 1920 * 1080

    private void Start()
    {
        SettingPanal.SetActive(false);

        // 전체화면: 체크 표시를 지금 화면 상태에 맞추고(이벤트는 안 부름), 누르면 SetFullScreen
        fullScreenToggle.SetIsOnWithoutNotify(Screen.fullScreen);
        fullScreenToggle.onValueChanged.AddListener(SetFullScreen);

        // 해상도: 지금 화면 크기랑 같은 게 목록에 있으면 그걸로 시작
        for (int i = 0; i < resolutions.Length; i++)
            if (resolutions[i].x == Screen.width && resolutions[i].y == Screen.height)
                resolutionIndex = i;

        resolutionPrevButton.onClick.AddListener(PrevResolution);
        resolutionNextButton.onClick.AddListener(NextResolution);
        UpdateResolutionText();
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            SettingTogle();
    }

    private void OnDestroy()
    {
        // 설정창 열어둔 채로 씬이 넘어가도 다음 씬이 멈춰있지 않게
        Time.timeScale = 1f;
    }

    public void SettingTogle()
    {
        bool open = !SettingPanal.activeSelf;
        SettingPanal.SetActive(open);
        Time.timeScale = open ? 0f : 1f;
    }

    private void SetFullScreen(bool on)
    {
        // 모니터만 한 해상도로 창모드 하면 창이 화면을 꽉 채워서 안 바뀐 것처럼 보임
        // → 그럴 땐 제일 작은 해상도로
        Vector2Int r = resolutions[resolutionIndex];
        if (!on && (r.x >= Display.main.systemWidth || r.y >= Display.main.systemHeight))
            resolutionIndex = 0;

        ApplyResolution(on ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
    }

    #region  해상도
    
    private void PrevResolution()
    {
        resolutionIndex--;
        if (resolutionIndex < 0) resolutionIndex = resolutions.Length - 1; // 맨 앞에서 누르면 맨 뒤로
        ApplyResolution(Screen.fullScreenMode); // 전체화면/창모드는 그대로
    }

    private void NextResolution()
    {
        resolutionIndex++;
        if (resolutionIndex >= resolutions.Length) resolutionIndex = 0;     // 맨 뒤에서 누르면 맨 앞으로
        ApplyResolution(Screen.fullScreenMode);
    }

    private void ApplyResolution(FullScreenMode mode)
    {
        Vector2Int r = resolutions[resolutionIndex];
        Screen.SetResolution(r.x, r.y, mode);
        UpdateResolutionText();
        Debug.Log($"[SettingUI] {mode} / {r.x} x {r.y}");
    }

    private void UpdateResolutionText()
    {
        Vector2Int r = resolutions[resolutionIndex];
        resolutionText.text = $"{r.x} * {r.y}";
    }
    #endregion
}
