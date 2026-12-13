using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
using Object = UnityEngine.Object;

internal sealed class DriveResultView
{
    public const float Duration = 4.25f;
    private const string Folder = "KSMDriveResults/";

    private readonly RectTransform _canvas;
    private readonly RawImage _capture;
    private readonly RawImage _dim;
    private readonly RawImage _nextGraphic;
    private readonly Button _next;
    private readonly DriveResultBoard _board;
    private GameObject _previousSelection;
    private GameObject _fallbackEvents;
    private RenderTexture _snapshot;

    public bool CanContinue => _next.interactable;

    internal DriveResultView(Transform owner, Font modeFont, UnityAction onNext)
    {
        _canvas = CreateRect(owner, "Drive Results", 0, 0);
        _canvas.gameObject.SetActive(false);

        Canvas canvas = _canvas.gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32760;

        CanvasScaler scaler = _canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        _canvas.gameObject.AddComponent<GraphicRaycaster>();

        _capture = Fullscreen("Run Background", null);
        _capture.enabled = false;
        _dim = Fullscreen("Dim", Load("Dim"));
        _dim.raycastTarget = true;

        RectTransform stage = CreateRect(_canvas, "Stage", 1280, 720);
        stage.anchorMin = stage.anchorMax = new Vector2(0.5f, 0.5f);
        _board = new DriveResultBoard(stage, modeFont);

        _nextGraphic = Picture(stage, "Next", Load("Next"), 164, 58, 0, 624);
        _nextGraphic.raycastTarget = true;
        _next = _nextGraphic.gameObject.AddComponent<Button>();
        _next.targetGraphic = _nextGraphic;
        _next.transition = Selectable.Transition.None;
        _next.onClick.AddListener(onNext);
        _next.interactable = false;
    }

    internal static Texture2D Load(string name)
    {
        Texture2D texture = Resources.Load<Texture2D>(Folder + name);
        if (texture == null) throw new InvalidOperationException("정산 UI 리소스를 찾을 수 없습니다. " + Folder + name);
        return texture;
    }

    internal static RectTransform CreateRect(Transform parent, string name, float width, float height)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.layer = 5;
        RectTransform rect = (RectTransform)obj.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = Vector2.zero;
        return rect;
    }

    internal static RawImage Picture(Transform parent, string name, Texture texture,
        float width, float height, float x, float y)
    {
        RectTransform rect = CreateRect(parent, name, width, height);
        rect.anchoredPosition = new Vector2(x, -y);
        RawImage image = rect.gameObject.AddComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false;
        return image;
    }

    private RawImage Fullscreen(string name, Texture texture)
    {
        RawImage image = Picture(_canvas, name, texture, 0, 0, 0, 0);
        RectTransform rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return image;
    }

    internal void SetRecords(float time, float distance, float speed, int destroyed, int earnings, string mode)
    {
        _board.SetRecords(time, distance, speed, destroyed, earnings, mode);
    }

    internal void CaptureBackground()
    {
        RenderTexture frame = null;
        RenderTexture previous = RenderTexture.active;
        try
        {
            int width = Screen.width;
            int height = Screen.height;
            frame = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            ScreenCapture.CaptureScreenshotIntoRenderTexture(frame);
            _snapshot = RenderTexture.GetTemporary(Mathf.Max(1, width / 5), Mathf.Max(1, height / 5), 0, RenderTextureFormat.ARGB32);
            _snapshot.filterMode = FilterMode.Bilinear;
            _snapshot.wrapMode = TextureWrapMode.Clamp;
            Graphics.Blit(frame, _snapshot);
            _capture.texture = _snapshot;
            _capture.enabled = true;
        }
        catch (Exception e)
        {
            ReleaseBackground();
            Debug.LogWarning("정산 배경을 어둡게만 표시합니다. " + e.Message);
        }
        finally
        {
            RenderTexture.active = previous;
            if (frame != null) RenderTexture.ReleaseTemporary(frame);
        }
    }

    internal void Open()
    {
        _next.interactable = false;
        _nextGraphic.gameObject.SetActive(false);
        _canvas.gameObject.SetActive(true);

        if (EventSystem.current == null && !Application.isBatchMode)
        {
            if (_fallbackEvents == null)
            {
                _fallbackEvents = new GameObject("Result EventSystem");
                _fallbackEvents.transform.SetParent(_canvas.parent, false);
                _fallbackEvents.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
                _fallbackEvents.AddComponent<InputSystemUIInputModule>();
#else
                _fallbackEvents.AddComponent<StandaloneInputModule>();
#endif
            }
            _fallbackEvents.SetActive(true);
        }

        if (EventSystem.current != null)
        {
            _previousSelection = EventSystem.current.currentSelectedGameObject;
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    internal void Animate(float time)
    {
        float fade = 1f - Mathf.Pow(1f - Mathf.Clamp01(time / 0.34f), 3f);
        _dim.color = new Color(1f, 1f, 1f, fade);

        if (_capture.enabled)
        {
            _capture.color = _dim.color;
            float amount = 0.125f * fade;
            _capture.uvRect = new Rect(amount, 0.01f * fade, 1f - amount * 2f, 1f - amount * 2f);
        }

        _board.Animate(time, _canvas.rect.height);
        if (time < 3.93f) return;

        _nextGraphic.gameObject.SetActive(true);
        float p = Mathf.Clamp01((time - 3.93f) / 0.28f);
        _nextGraphic.color = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, p));
        _nextGraphic.rectTransform.anchoredPosition = new Vector2(0f, -624f - 13f * Mathf.Pow(1f - p, 3f));
    }

    internal void EnableNext()
    {
        _next.interactable = true;
        _next.transition = Selectable.Transition.ColorTint;
        if (EventSystem.current != null) _next.Select();
    }

    internal void LockNext()
    {
        _next.interactable = false;
    }

    internal void Hide()
    {
        if (_canvas != null)
        {
            _next.transition = Selectable.Transition.None;
            _next.interactable = false;
            _canvas.gameObject.SetActive(false);
        }

        if (EventSystem.current != null && _previousSelection != null && _previousSelection.activeInHierarchy)
        {
            EventSystem.current.SetSelectedGameObject(_previousSelection);
        }
        _previousSelection = null;

        if (_fallbackEvents != null) _fallbackEvents.SetActive(false);
        ReleaseBackground();
    }

    private void ReleaseBackground()
    {
        if (_capture != null)
        {
            _capture.enabled = false;
            _capture.texture = null;
        }
        if (_snapshot == null) return;
        RenderTexture.ReleaseTemporary(_snapshot);
        _snapshot = null;
    }

    internal void Dispose()
    {
        ReleaseBackground();
        _board.Dispose();
        if (_canvas != null) Object.Destroy(_canvas.gameObject);
        if (_fallbackEvents != null) Object.Destroy(_fallbackEvents);
    }
}
