using System.Collections.Generic;

public class NodeData
{
    public string id;
    public string name;
    public int price;
    public string effect;

    public NodeBranch branch;
    public UpgradeTarget target;
    public UpgradeMethod method;
    public float value;

    public string[] directions;
    public int row;
    public int col;
    public List<string> parents = new();
    public List<string> children = new();
}

public enum NodeBranch
{
    None,
    Start,
    Speed,
    Special,
    Currency,
    Booster,
    Fuel,
    Final // 종결 노드: 다른 노드를 전부 사야 트리 맨 위에 나타남
}

public enum UpgradeTarget
{
    None,
    MaxSpeed,
    SawOpen,
    SawOpen1,
    SawOpen2,
    SawOpen3,
    MaxHp,
    EnginAmount,
    Fortune,
    Acceleration,
    CollisionSpeedLoss,
    CurrencyGain,
    ComboCurrencyMultiplier,
    BoostGain,
    BoostSpeed,
    BoostDuration,
    FuelCapacity,
    FuelRecovery,
    FuelConsumption,
    TntDamage,
    SawSize,
    MinigunFireRate,
    SpeedBranch,
    CurrencyBranch,
    SpecialBranch,
    BoosterBranch,
    FuelBranch,
    Slingshot,
    Rampage20,
    Jackpot,
    Interest,
    Pickpocket,
    FullTank,
    LastSpurt,
    StrangeBooster,
    Overcharge,
    Tnt,
    Minigun
}

public enum UpgradeMethod
{
    Add,
    Multiply,
    Unlock,
    AddPercent
}
