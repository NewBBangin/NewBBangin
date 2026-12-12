using sungwook;

namespace MapOwnedState
{
    public class CityState : State
    {
        public override void Enter(StageDataSO stage)
        {
        }

        public override void Execute(StageDataSO stage)
        {
        }

        public override void Exit(StageDataSO stage)
        {
        }
    }

    public class DesertState : State
    {
        private CarMovement         vehicle;
        private float               previousGrip;

        public override void Enter(StageDataSO stage)
        {
            var player = ChunkManager.Instance.PlayerTransform;
            if (player == null) return;

            vehicle = player.GetComponentInChildren<CarMovement>();
            if (vehicle == null) return;

            previousGrip = vehicle.LateralGrip;
            vehicle.LateralGrip = previousGrip * stage.desertGrip;
        }

        public override void Execute(StageDataSO stage)
        {
        }

        public override void Exit(StageDataSO stage)
        {
            if (vehicle != null) vehicle.LateralGrip = previousGrip;
            vehicle = null;
        }
    }

    public class MarketState : State
    {
        public override void Enter(StageDataSO stage)
        {
        }

        public override void Execute(StageDataSO stage)
        {
        }

        public override void Exit(StageDataSO stage)
        {
        }
    }

    public class SubwayState : State
    {
        public override void Enter(StageDataSO stage)
        {
        }

        public override void Execute(StageDataSO stage)
        {
        }

        public override void Exit(StageDataSO stage)
        {
        }
    }
}