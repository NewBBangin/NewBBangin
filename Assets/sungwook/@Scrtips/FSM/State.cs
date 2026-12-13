using sungwook;

public abstract class State
{
    internal MapStateController Controller { get; set; }

    public virtual void Enter(StageDataSO stage)
    {
    }

    public virtual void Execute(StageDataSO stage)
    {
        StageDataSO nextStage = ChunkManager.Instance.CurrentStage;

        if (nextStage != stage)
            Controller.ChangeState(nextStage);
    }

    public virtual void Exit(StageDataSO stage)
    {
    }
}
