using sungwook;

public abstract class State
{
    public abstract void Enter(StageDataSO stage);
    public abstract void Execute(StageDataSO stage);
    public abstract void Exit(StageDataSO stage);
}
