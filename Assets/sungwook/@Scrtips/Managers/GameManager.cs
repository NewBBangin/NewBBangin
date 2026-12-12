using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
[RequireComponent(typeof(MapStateController))]
public sealed class GameManager : Singleton<GameManager>
{
    [SerializeField] private MapStateController mapStateController;

    private ChunkManager boundMap;

    public MapStateController MapStateController => mapStateController;

    private void OnEnable()
    {
        if (Instance != this)
        {
            enabled = false;
            return;
        }

        if (mapStateController == null) mapStateController = GetComponent<MapStateController>();
        mapStateController.Setup();
        SceneManager.sceneLoaded += OnSceneLoaded;
        BindMap();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (boundMap == null) BindMap();
    }

    private void BindMap()
    {
        boundMap = ChunkManager.Instance;
        boundMap.StageChanged += mapStateController.ChangeState;
        mapStateController.ChangeState(boundMap.CurrentStage);
    }

    private void LateUpdate()
    {
        mapStateController.Updated();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (boundMap != null) boundMap.StageChanged -= mapStateController.ChangeState;
        if (mapStateController != null) mapStateController.ChangeState(null);
        boundMap = null;
    }
}
