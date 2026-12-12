using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(MapStateController))]
public sealed class GameManager : Singleton<GameManager>
{
    [SerializeField]
    private MapStateController mapStateController;

    private void OnEnable()
    {
        if (Instance != this)
        {
            enabled = false;
            return;
        }

        if (mapStateController == null)
            mapStateController = GetComponent<MapStateController>();

        mapStateController.Setup();
        mapStateController.Updated();
    }

    private void LateUpdate()
    {
        mapStateController.Updated();
    }

    private void OnDisable()
    {
        if (mapStateController != null)
            mapStateController.ChangeState(null);
    }
}
