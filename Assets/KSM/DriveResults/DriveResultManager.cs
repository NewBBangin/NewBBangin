using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class DriveResultManager : MonoBehaviour
{
    private static DriveResultManager _instance;
    private DriveResultView _view;
    private Action _next;
    private Scene _owner;
    private float _previousScale;
    private bool _pausedHere;

    [SerializeField] private bool pauseGame = true;
    [SerializeField] private bool blurBackground = true;
    [SerializeField, Range(0.25f, 3f)] private float animationSpeed = 1f;
    [SerializeField] private Font modeFont;

    public bool IsShowing { get; private set; }

    public static DriveResultManager Instance
    {
        get
        {
            if (_instance == null)
            {
                GameObject root = new GameObject(nameof(DriveResultManager));
                _instance = root.AddComponent<DriveResultManager>();
            }

            return _instance;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetInstance()
    {
        _instance = null;
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(this);
            return;
        }

        _instance = this;
        if (transform.parent != null) transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
    }

    public void ShowResult(float driveTime, float driveDistance, float maxSpeed,
        int destroyedCount, int earnedMoney, string mode)
    {
        ShowResult(driveTime, driveDistance, maxSpeed, destroyedCount, earnedMoney, mode, null);
    }

    public void ShowResult(float driveTime, float driveDistance, float maxSpeed,
        int destroyedCount, int earnedMoney, string mode, Action onNext)
    {
        if (IsShowing || !isActiveAndEnabled || _instance != this) return;

        if (_view == null)
        {
            _view = new DriveResultView(transform, modeFont, Next);
        }

        _view.SetRecords(driveTime, driveDistance, maxSpeed, destroyedCount, earnedMoney, mode);
        _owner = SceneManager.GetActiveScene();
        _next = onNext;
        _previousScale = Time.timeScale;
        _pausedHere = pauseGame && _previousScale != 0f;
        IsShowing = true;
        SceneManager.sceneUnloaded += OnSceneUnloaded;

        if (_pausedHere) Time.timeScale = 0f;
        StartCoroutine(PlayResult());
    }

    private IEnumerator PlayResult()
    {
        if (blurBackground && !Application.isBatchMode && Screen.width > 0 && Screen.height > 0)
        {
            yield return new WaitForEndOfFrame();
            _view.CaptureBackground();
        }

        _view.Open();
        float elapsed = 0f;

        while (elapsed < DriveResultView.Duration)
        {
            _view.Animate(elapsed);
            yield return null;
            elapsed += Time.unscaledDeltaTime * Mathf.Max(0.25f, animationSpeed);
        }

        _view.Animate(DriveResultView.Duration);
        _view.EnableNext();
    }

    private void Next()
    {
        if (!IsShowing || !_view.CanContinue) return;
        Action next = _next;
        _next = null;
        if (next == null)
        {
            Close();
            return;
        }

        // 씬 이동 콜백이면 로딩되는 동안 멈춘 게임 화면이 보이지 않도록 정산표를 띄워 둔 채 실행
        // (호출 씬이 언로드되면 OnSceneUnloaded에서 닫히고, 씬이 그대로면 잠시 뒤 닫힘)
        _view.LockNext();
        next.Invoke();
        if (IsShowing) StartCoroutine(CloseIfSceneStays());
    }

    private IEnumerator CloseIfSceneStays()
    {
        yield return null;
        yield return null;
        Close();
    }

    public void Close()
    {
        if (!IsShowing) return;

        IsShowing = false;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        StopAllCoroutines();
        _next = null;

        if (_pausedHere && Time.timeScale == 0f) Time.timeScale = _previousScale;
        _pausedHere = false;
        _view.Hide();
    }

    private void OnSceneUnloaded(Scene scene)
    {
        if (scene == _owner) Close();
    }

    private void OnDisable()
    {
        Close();
    }

    private void OnDestroy()
    {
        if (_instance != this) return;
        Close();
        _view?.Dispose();
        _instance = null;
    }
}
