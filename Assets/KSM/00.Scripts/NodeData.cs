using System.Collections.Generic;
using UnityEngine;
public class NodeData
{
    public NodeBranch branch;
    public UpgradeTarget target;
    public UpgradeMethod method;
    public float value;
    public string id;
    public string name;
    public int price;
    public string effect;
    public string[] directions;
    public int row;
    public int col;
    public List<string> children = new();  
    public List<string> parents = new();    
}

public enum NodeBranch
{
    None,
    Start,
    Speed,
    Special,
    Currency,
    Booster,
    Fuel
}

public enum UpgradeTarget
{
    None,
    MaxSpeed,
    SawOpen,SawOpen1,SawOpen2,SawOpen3,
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
    Minigun,
}

public enum UpgradeMethod
{
    Add,
    Multiply,
    Unlock,
    AddPercent
}


