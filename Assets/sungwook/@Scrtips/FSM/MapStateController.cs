using sungwook;

public enum Locations { City = 0, Desert, Market, Subway, End }

public class MapStateController : BaseStateController
{
    private State[]      states;

    public State         CurrentState    { get; private set; }
    public StageDataSO   CurrentStage    { get; private set; }
    public Locations     CurrentLocation => CurrentStage != null ? CurrentStage.location : Locations.End;

    public override void Setup()
    {
        if (states != null) return;

        states                            = new State[(int)Locations.End];
        states[(int)Locations.City]       = new MapOwnedState.CityState();
        states[(int)Locations.Desert]     = new MapOwnedState.DesertState();
        states[(int)Locations.Market]     = new MapOwnedState.MarketState();
        states[(int)Locations.Subway]     = new MapOwnedState.SubwayState();
    }

    public void ChangeState(StageDataSO stage)
    {
        if (CurrentStage == stage) return;

        CurrentState?.Exit(CurrentStage);
        CurrentStage = stage;
        CurrentState = CurrentLocation == Locations.End ? null : states[(int)CurrentLocation];
        CurrentState?.Enter(stage);
    }

    public override void Updated()
    {
        CurrentState?.Execute(CurrentStage);
    }
}