using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using sungwook;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Hyunwoo.StageObstacles
{
    // Builds the themed road obstacles for CityStage (1), WesternStage (2), MarketStage (3) and SubwayStage (4),
    // their shard prefabs, ObstacleDataSO assets, and fills each stage's obstacle list.
    // Every obstacle: layer Target, Rigidbody, Collider, BreakableObject, KillObject.
    // Re-run Tools > Stage Obstacles > Build All after changing a recipe; never hand-edit the outputs.
    public static class StageObstacleBuilder
    {
        private const string Root      = "Assets/Hyunwoo/StageObstacles";
        private const string PrefabDir = Root + "/Prefabs";
        private const string BrokenDir = Root + "/Prefabs/Broken";
        private const string DataDir   = Root + "/Data";
        private const string MatDir    = Root + "/Materials";
        private const string DebrisDir = MatDir + "/Debris";

        private const string CityStagePath    = "Assets/sungwook/@Resources/Data/StageData/CityStage.asset";
        private const string WesternStagePath = "Assets/Hyunwoo/WesternMap/WesternStage.asset";
        private const string MarketStagePath  = "Assets/sungwook/@Resources/Data/StageData/MarketStage.asset";
        private const string SubwayStagePath  = "Assets/sungwook/@Resources/Data/StageData/SubwayStage.asset";

        private const string ShardMeshPath = "Assets/Hyunwoo/PushObjects/Prefabs/Shard.asset";
        private const string ImpactPath    = "Assets/Hyunwoo/PushObjects/Prefabs/GrindImpact.prefab";
        private const string FlyHitPath    = "Assets/CHO/Claud/FX/FX_FlyHit.prefab";
        private const string WesternUrpDir = "Assets/Hyunwoo/WesternMap/Materials";

        private const string CityPack = "Assets/Insik/01.Asset/ImportedAsset/PolygonCity/Prefabs/";
        private const string WestPack = "Assets/Insik/01.Asset/ImportedAsset/PolygonWestern/Prefabs/";
        private const string GenPack  = "Assets/Synty/PolygonGeneric/Prefabs/Props/";
        private const string WarePack = "Assets/WarehouseStockroom/Prefabs/";
        private const string SubPack  = "Assets/POLY-SurvivalSubway/Prefabs/";

        // Same feel as Hyunwoo/SO/Sungwook/RedCube.prefab
        private const float LaunchSpeed   = 12f;
        private const float GrindTime     = 0.02f;
        private const float PieceForce    = 12f;
        private const float PieceLifetime = 2.5f;
        private const float BaseKillForce = 20f;

        private const float MinColliderSide = 0.4f;
        private const float ShardCell       = 0.5f;
        private const float MaxShardSize    = 0.6f;
        private const int   MaxShards       = 24;

        // Models are built at real-world proportions. The in-game size is the prefab root's Scale
        // (set on the prefab itself, matched to each map's backdrop scale); rebuilding keeps it.
        // A prefab built for the first time starts at its map's backdrop scale.
        private static float DefaultScale(Stage stage) => stage switch
        {
            // x1.5 (subway x1.3, it has a ceiling) over each map's backdrop scale so obstacles read from the truck camera
            Stage.City    => 3.0f,  // PolygonCity placed at x2.03 in Map1
            Stage.Western => 2.25f,
            Stage.Market  => 2.7f,
            Stage.Subway  => 3.4f,  // SubwayMapBuilder places the subway pack at x2.6
            _             => 1f,
        };

        #region Recipes
        private enum Stage { City, Western, Market, Subway }
        private enum Shape { Box, Sphere }

        private sealed class Recipe
        {
            public string      Name;
            public Stage       Stage;
            public int         Weight = 1;   // how many times it is listed in the stage (spawn odds)
            public float       Mass   = 1f;
            public Shape       Shape  = Shape.Box;
            public Action<Kit> Build;
        }

        private static Recipe R(Stage stage, string name, int weight, float mass, Action<Kit> build, Shape shape = Shape.Box) =>
            new() { Stage = stage, Name = name, Weight = weight, Mass = mass, Build = build, Shape = shape };

        private static string C(string p) => CityPack + "Props/" + p + ".prefab";
        private static string W(string p) => WestPack + "Props/" + p + ".prefab";
        private static string U(string p) => SubPack + p + ".prefab";

        private static readonly Recipe[] Recipes =
        {
            // ── 1. City ─────────────────────────────────────────────
            R(Stage.City, "City_TrafficCones", 3, 1.0f, k =>
            {
                k.Prefab(C("SM_Prop_Cone_01"), new Vector3(-0.55f, 0, 0.25f), 0);
                k.Prefab(C("SM_Prop_Cone_01"), new Vector3(0.55f, 0, 0.3f), 20);
                k.Prefab(C("SM_Prop_Cone_01"), new Vector3(0f, 0, -0.4f), 40);
            }),
            R(Stage.City, "City_RoadWork", 2, 1.8f, k =>
            {
                k.Prefab(C("SM_Prop_Barrier_01"), Vector3.zero);
                k.Prefab(C("SM_Prop_Cone_01"), new Vector3(-1.0f, 0, -0.25f));
                k.Prefab(C("SM_Prop_Cone_01"), new Vector3(1.0f, 0, -0.2f), 30);
            }),
            R(Stage.City, "City_FireHydrant", 2, 1.2f, k => k.Prefab(C("SM_Prop_Hydrant_01"), Vector3.zero)),
            R(Stage.City, "City_Mailbox", 1, 1.3f, k => k.Prefab(C("SM_Prop_Mailbox_01"), Vector3.zero, 180)),
            R(Stage.City, "City_NewspaperBox", 1, 1.0f, k => k.Prefab(C("SM_Prop_Newspaper_02"), Vector3.zero, 180)),
            R(Stage.City, "City_TrashPile", 2, 1.2f, k =>
            {
                k.Prefab(C("SM_Prop_Trashbin_02"), new Vector3(-0.25f, 0, 0), 180);
                k.Prefab(C("SM_Prop_TrashBag_01"), new Vector3(0.6f, 0, -0.05f), 30);
                k.Prefab(C("SM_Prop_TrashBag_01"), new Vector3(0.3f, 0, -0.65f), -50, 0.85f);
            }),
            R(Stage.City, "City_Dumpster", 1, 2.8f, k => k.Prefab(C("SM_Prop_Skip_02"), Vector3.zero, 180)),
            R(Stage.City, "City_PhoneBooth", 1, 2.2f, k => k.Prefab(C("SM_Prop_Phones_01"), Vector3.zero, 180)),
            R(Stage.City, "City_HotdogStand", 1, 2.0f, k => k.Prefab(C("SM_Prop_HotdogStand_01"), Vector3.zero, 180)),
            R(Stage.City, "City_ParkBench", 1, 1.4f, k => k.Prefab(C("SM_Prop_ParkBench_01"), Vector3.zero, 180)),
            R(Stage.City, "City_PowerBox", 1, 2.0f, k => k.Prefab(C("SM_Prop_PowerBox_01"), Vector3.zero, 180)),
            R(Stage.City, "City_StopSign", 1, 0.9f, k => k.Prefab(C("SM_Prop_Sign_Stop_01"), Vector3.zero, 180)),
            // axis-aligned so the box collider stays tight
            R(Stage.City, "City_Taxi", 1, 3.0f, k => k.Prefab(CityPack + "Vehicles/SM_Veh_Car_Taxi_01.prefab", Vector3.zero, 180)),
            R(Stage.City, "City_PoliceCar", 1, 3.0f, k => k.Prefab(CityPack + "Vehicles/SM_Veh_Car_Police_01.prefab", Vector3.zero, 180)),
            R(Stage.City, "City_Van", 1, 3.2f, k => k.Prefab(CityPack + "Vehicles/SM_Veh_Car_Van_01.prefab", Vector3.zero, 180)),

            // ── 2. Western ──────────────────────────────────────────
            R(Stage.Western, "West_Barrel", 3, 1.2f, k => k.Prefab(W("SM_Prop_Barrel_01"), Vector3.zero)),
            R(Stage.Western, "West_BarrelStack", 1, 2.2f, k =>
            {
                Transform a = k.Prefab(W("SM_Prop_Barrel_01"), new Vector3(-0.47f, 0, 0), 0);
                k.Prefab(W("SM_Prop_Barrel_01"), new Vector3(0.47f, 0, 0.05f), 30);
                k.Prefab(W("SM_Prop_Barrel_01"), new Vector3(0f, k.Top(a), 0.02f), 70);
            }),
            R(Stage.Western, "West_CrateStack", 2, 1.8f, k =>
            {
                Transform a = k.Prefab(W("SM_Prop_Crate_01"), new Vector3(-0.43f, 0, 0), 5);
                k.Prefab(W("SM_Prop_Crate_01"), new Vector3(0.43f, 0, 0.05f), -8);
                k.Prefab(W("SM_Prop_Crate_01"), new Vector3(0f, k.Top(a), 0f), 25);
            }),
            R(Stage.Western, "West_HayBales", 2, 1.5f, k =>
            {
                Transform a = k.Prefab(W("SM_Prop_Hay_Bale_01"), Vector3.zero);
                k.Prefab(W("SM_Prop_Hay_Bale_01"), new Vector3(0.1f, k.Top(a), 0.05f), 12);
            }),
            R(Stage.Western, "West_WaterTrough", 1, 1.8f, k => k.Prefab(W("SM_Prop_WaterTrough_01"), Vector3.zero)),
            R(Stage.Western, "West_Cactus", 2, 1.2f, k => k.Prefab(WestPack + "Environments/SM_Env_Cactus_01.prefab", Vector3.zero, 90, 1.6f)), // saguaros are tall
            R(Stage.Western, "West_Tumbleweed", 2, 0.8f, k => k.Prefab(W("SM_Prop_Tumbleweed_01"), Vector3.zero, 0, 1.6f), Shape.Sphere),
            R(Stage.Western, "West_Coffin", 1, 1.5f, k => k.Prefab(W("SM_Prop_Coffin_01"), Vector3.zero, new Vector3(-90, 0, 0))),
            R(Stage.Western, "West_Piano", 1, 2.5f, k => k.Prefab(W("SM_Prop_Piano_01"), Vector3.zero, 180)),
            R(Stage.Western, "West_Safe", 1, 3.0f, k => k.Prefab(W("SM_Prop_Vault_01"), Vector3.zero, 180)),
            R(Stage.Western, "West_SignPost", 1, 1.0f, k => k.Prefab(W("SM_Prop_RoadSign_01"), Vector3.zero, 180)),
            R(Stage.Western, "West_WheelCrate", 1, 1.5f, k =>
            {
                k.Prefab(W("SM_Prop_Crate_01"), Vector3.zero);
                k.Prefab(W("SM_Prop_CartWheel_01"), new Vector3(0.56f, 0, 0), new Vector3(0, 0, 12));
                k.Prefab(W("SM_Prop_Sack_01"), new Vector3(-0.15f, 0, -0.6f), 20);
            }),
            R(Stage.Western, "West_VeggieStall", 1, 1.6f, k =>
            {
                // The stall top slopes ~11° down toward the road (measured: 0.84 m at the back, 0.71 m at the front edge of the boxes).
                k.Prefab(W("SM_Prop_Table_Vegetables_01"), Vector3.zero, 180, 1.1f);
                k.Prefab(W("SM_Prop_Vegetables_Box_01"), new Vector3(-0.42f, 0.7f, 0.05f), new Vector3(0, 90, -11), 1.1f);
                k.Prefab(W("SM_Prop_Vegetables_Box_03"), new Vector3(0.05f, 0.7f, 0.05f), new Vector3(0, 86, -11), 1.1f);
                k.Prefab(W("SM_Prop_Vegetables_Box_05"), new Vector3(0.5f, 0.7f, 0.05f), new Vector3(0, 93, -11), 1.1f);
            }),
            R(Stage.Western, "West_HitchingPost", 1, 1.2f, k => k.Prefab(W("SM_Prop_HitchingPost_01"), Vector3.zero, 0)),
            R(Stage.Western, "West_Cart", 1, 2.4f, k => k.Prefab(WestPack + "Vehicles/SM_Veh_Cart_01.prefab", Vector3.zero, 180)),
            R(Stage.Western, "West_Stagecoach", 1, 3.5f, k => k.Prefab(WestPack + "Vehicles/SM_Veh_Stagecoach_01.prefab", Vector3.zero, 180)),
            R(Stage.Western, "West_Outhouse", 1, 2.2f, k => k.Prefab(WestPack + "Buildings/SM_Bld_Outhouse_01.prefab", Vector3.zero, 180)),

            // ── 3. Market (furniture warehouse) ─────────────────────
            R(Stage.Market, "Mkt_FlatPacks", 3, 1.4f, k =>
            {
                float y = 0f;
                float[] yaw = { 0, 6, -4, 9, -2 };
                for (int i = 0; i < yaw.Length; i++)
                    y = k.Top(k.Prefab(WarePack + "Carton_Flat.prefab", new Vector3(0.03f * i, y, 0), yaw[i]));
            }),
            R(Stage.Market, "Mkt_CartonPallet", 2, 1.8f, k =>
            {
                float top = k.Top(k.Prefab(WarePack + "Pallet_1200.prefab", Vector3.zero));
                Transform a = k.Prefab(WarePack + "Carton_Cube.prefab", new Vector3(-0.3f, top, 0), 90);
                k.Prefab(WarePack + "Carton_Cube.prefab", new Vector3(0.32f, top, 0.02f), 92);
                k.Prefab(WarePack + "Carton_Cube.prefab", new Vector3(0f, k.Top(a), 0f), 105);
            }),
            R(Stage.Market, "Mkt_PalletJack", 2, 2.2f, k =>
            {
                k.Prefab(SubPack + "Exteriors/SM_Heavy-Duty_Trolley.prefab", Vector3.zero);
                float y = k.Top(k.Prefab(WarePack + "Pallet_1200.prefab", new Vector3(0, 0.02f, 0.45f), 90));
                float[] yaw = { 90, 93, 88, 95 };
                for (int i = 0; i < yaw.Length; i++)
                    y = k.Top(k.Prefab(WarePack + "Carton_Flat.prefab", new Vector3(0.02f * i, y, 0.4f), yaw[i]));
            }),
            R(Stage.Market, "Mkt_Sofa", 1, 1.8f, k => k.Prefab(C("SM_Prop_Couch_01"), Vector3.zero, 180)),
            R(Stage.Market, "Mkt_DiningSet", 1, 1.8f, k =>
            {
                k.Prefab(GenPack + "SM_Gen_Prop_Table_01.prefab", Vector3.zero);
                k.Prefab(GenPack + "SM_Gen_Prop_Chair_01.prefab", new Vector3(-0.5f, 0, -0.85f), 0);
                k.Prefab(GenPack + "SM_Gen_Prop_Chair_01.prefab", new Vector3(0.5f, 0, -0.8f), 8);
                k.Prefab(GenPack + "SM_Gen_Prop_Chair_01.prefab", new Vector3(0.1f, 0, 0.7f), 180);
            }),
            R(Stage.Market, "Mkt_PottedPlant", 2, 1.0f, k => k.Prefab(C("SM_Prop_PotPlant_02"), Vector3.zero, 0, 1.2f)),
            R(Stage.Market, "Mkt_ProductShelf", 1, 2.0f, k => k.Prefab(C("SM_Prop_ShopInterior_Shelf_01"), Vector3.zero, 180)),
            R(Stage.Market, "Mkt_ShoppingCart", 2, 1.0f, BuildShoppingCart),
            R(Stage.Market, "Mkt_FloorLamp", 1, 0.8f, BuildFloorLamp),
            R(Stage.Market, "Mkt_Bookcase", 1, 1.8f, BuildBookcase),
            R(Stage.Market, "Mkt_Bed", 1, 2.0f, BuildBed),
            R(Stage.Market, "Mkt_Armchair", 1, 1.2f, BuildArmchair),
            R(Stage.Market, "Mkt_Wardrobe", 1, 2.4f, BuildWardrobe),
            R(Stage.Market, "Mkt_Fridge", 1, 2.2f, BuildFridge),
            R(Stage.Market, "Mkt_BoxTower", 2, 2.0f, k =>
            {
                float y = 0f;
                float[] yaw = { 0, 8, -6, 12, -3 };
                for (int i = 0; i < yaw.Length; i++)
                    y = k.Top(k.Prefab(WarePack + "Carton_Cube.prefab", new Vector3(0.02f * (i % 2), y, 0), yaw[i]));
            }),

            // ── 4. Subway (abandoned metro, POLY Survival Subway) ───
            R(Stage.Subway, "Sub_WaterBarrier", 3, 1.6f, k => k.Prefab(U("Exteriors/SM_Bumb_Stop_01"), Vector3.zero, 180)),
            R(Stage.Subway, "Sub_ConcreteBarrier", 2, 2.6f, k => k.Prefab(U("Exteriors/SM_Bumb_Stop_03"), Vector3.zero, 180)),
            R(Stage.Subway, "Sub_BufferStop", 2, 3.0f, k => k.Prefab(U("Addons/SM_Dead_End_Stop_A"), Vector3.zero, 180)),
            R(Stage.Subway, "Sub_StripedBarrier", 2, 0.9f, k =>
            {
                k.Prefab(U("Exteriors/SM_Fence"), Vector3.zero, 180);
                k.Prefab(U("Props/SM_Cone"), new Vector3(-1.6f, 0, -0.2f), 0);
                k.Prefab(U("Props/SM_Cone"), new Vector3(1.4f, 0, -0.15f), 35);
            }),
            R(Stage.Subway, "Sub_Cones", 2, 0.8f, k =>
            {
                k.Prefab(U("Props/SM_Cone"), new Vector3(-0.5f, 0, 0.2f), 0);
                k.Prefab(U("Props/SM_Cone"), new Vector3(0.5f, 0, 0.25f), 25);
                k.Prefab(U("Props/SM_Cone"), new Vector3(0f, 0, -0.35f), 50);
            }),
            R(Stage.Subway, "Sub_TrashBins", 2, 1.2f, k =>
            {
                k.Prefab(U("Exteriors/SM_Trash_Can_04"), new Vector3(-0.3f, 0, 0), 180);
                k.Prefab(U("Exteriors/SM_Trash_Bag_02"), new Vector3(0.55f, 0, -0.1f), 30);
                k.Prefab(U("Exteriors/SM_Trash_Bag_05"), new Vector3(0.35f, 0, -0.65f), -40, 0.9f);
            }),
            R(Stage.Subway, "Sub_Barrels", 2, 1.5f, k =>
            {
                k.Prefab(U("Props/SM_Barrel_01"), new Vector3(-0.32f, 0, 0), 0);
                k.Prefab(U("Props/SM_Barrel_01"), new Vector3(0.32f, 0, 0.05f), 40);
                k.Prefab(U("Props/SM_Water_Barrel"), new Vector3(0f, 0, -0.55f), 15);
            }),
            R(Stage.Subway, "Sub_VendingMachine", 1, 2.5f, k => k.Prefab(U("Exteriors/SM_Vending_Machine_Soda"), Vector3.zero, 180)),
            R(Stage.Subway, "Sub_Turnstile", 1, 2.0f, k => k.Prefab(U("Exteriors/SM_Turnstile_Round_A"), Vector3.zero, 180)),
            R(Stage.Subway, "Sub_ElectricalBox", 1, 2.0f, k => k.Prefab(U("Exteriors/SM_Electrical_Panel_01"), Vector3.zero, 180)),
            R(Stage.Subway, "Sub_Bench", 1, 1.2f, k => k.Prefab(U("Interiors/SM_Bench"), Vector3.zero, 0)),
            R(Stage.Subway, "Sub_GarbagePile", 1, 1.0f, k =>
            {
                k.Prefab(U("Exteriors/SM_Garbage_Heaps_01"), Vector3.zero, 0);
                k.Prefab(U("Exteriors/SM_Trash_Bag_01"), new Vector3(-0.6f, 0.1f, 0.1f), 20);
                k.Prefab(U("Props/SM_Cardboard_Box_01"), new Vector3(0.7f, 0.1f, 0.2f), -15);
            }),
            R(Stage.Subway, "Sub_PropanePallet", 1, 1.8f, k =>
            {
                float top = k.Top(k.Prefab(U("Props/SM_Pallet"), Vector3.zero));
                k.Prefab(U("Props/SM_Propane_Barrel"), new Vector3(-0.5f, top, -0.3f), 0);
                k.Prefab(U("Props/SM_Propane_Barrel"), new Vector3(-0.15f, top, -0.3f), 40);
                k.Prefab(U("Props/SM_Propane_Barrel"), new Vector3(0.2f, top, -0.3f), 80);
                k.Prefab(U("Props/SM_Water_Barrel"), new Vector3(0.45f, top, 0.25f), 0);
                k.Prefab(U("Props/SM_Box_01"), new Vector3(-0.35f, top, 0.35f), 10);
            }),
            R(Stage.Subway, "Sub_Suitcases", 1, 0.9f, k =>
            {
                k.Prefab(U("Props/SM_Suitcase_01"), new Vector3(-0.35f, 0, 0), 10);
                k.Prefab(U("Props/SM_Suitcase_03"), new Vector3(0.15f, 0, 0.05f), -12);
                k.Prefab(U("Props/SM_Suitcase_02"), new Vector3(0.55f, 0, -0.1f), 25);
            }),
        };

        private static void BuildShoppingCart(Kit k)
        {
            foreach (float x in new[] { -0.22f, 0.22f })
            foreach (float z in new[] { -0.36f, 0.36f })
            {
                k.Cylinder("Rubber", new Vector3(x, 0.06f, z), 0.12f, 0.04f, new Vector3(0, 0, 90));
                k.Box("Steel", new Vector3(x, 0.31f, z * 0.92f), new Vector3(0.03f, 0.38f, 0.03f));
            }
            k.Box("Steel",     new Vector3(0, 0.15f, 0),     new Vector3(0.48f, 0.02f, 0.78f)); // lower tray
            k.Box("Steel",     new Vector3(0, 0.5f, 0.02f),  new Vector3(0.56f, 0.02f, 0.84f)); // basket floor
            k.Box("WireSteel", new Vector3(-0.28f, 0.72f, 0.02f), new Vector3(0.02f, 0.44f, 0.84f));
            k.Box("WireSteel", new Vector3(0.28f, 0.72f, 0.02f),  new Vector3(0.02f, 0.44f, 0.84f));
            k.Box("WireSteel", new Vector3(0, 0.72f, 0.44f),  new Vector3(0.58f, 0.44f, 0.02f));
            k.Box("WireSteel", new Vector3(0, 0.72f, -0.40f), new Vector3(0.58f, 0.44f, 0.02f));
            k.Box("DarkSteel", new Vector3(-0.29f, 0.95f, 0.02f), new Vector3(0.03f, 0.03f, 0.86f)); // rim
            k.Box("DarkSteel", new Vector3(0.29f, 0.95f, 0.02f),  new Vector3(0.03f, 0.03f, 0.86f));
            k.Box("DarkSteel", new Vector3(0, 0.95f, 0.45f),  new Vector3(0.61f, 0.03f, 0.03f));
            k.Box("DarkSteel", new Vector3(0, 0.95f, -0.41f), new Vector3(0.61f, 0.03f, 0.03f));
            k.Box("Steel", new Vector3(-0.26f, 0.98f, -0.47f), new Vector3(0.03f, 0.03f, 0.14f), new Vector3(-25, 0, 0));
            k.Box("Steel", new Vector3(0.26f, 0.98f, -0.47f),  new Vector3(0.03f, 0.03f, 0.14f), new Vector3(-25, 0, 0));
            k.Cylinder("Yellow", new Vector3(0, 1.01f, -0.53f), 0.045f, 0.6f, new Vector3(0, 0, 90)); // handle
        }

        private static void BuildFloorLamp(Kit k)
        {
            k.Cylinder("DarkSteel", new Vector3(0, 0.02f, 0), 0.38f, 0.04f);
            k.Cylinder("Steel", new Vector3(0, 0.78f, 0), 0.035f, 1.5f);
            k.Cylinder("Shade", new Vector3(0, 1.6f, 0), 0.5f, 0.38f);
            k.Cylinder("Birch", new Vector3(0, 1.405f, 0), 0.52f, 0.02f);
        }

        private static void BuildWardrobe(Kit k)
        {
            const float w = 1.2f, h = 2.1f, d = 0.6f;
            k.Box("White", new Vector3(0, h / 2, 0), new Vector3(w, h, d));
            k.Box("Birch", new Vector3(0, 0.04f, -0.01f), new Vector3(w + 0.02f, 0.08f, d + 0.02f));          // plinth
            k.Box("DarkSteel", new Vector3(0, h / 2 + 0.04f, -d / 2 - 0.003f), new Vector3(0.012f, h - 0.16f, 0.006f)); // door gap
            foreach (float x in new[] { -0.06f, 0.06f })
                k.Box("Steel", new Vector3(x, 1.05f, -d / 2 - 0.02f), new Vector3(0.02f, 0.3f, 0.03f));            // handles
        }

        private static void BuildFridge(Kit k)
        {
            const float w = 0.75f, h = 1.85f, d = 0.7f;
            k.Box("Steel", new Vector3(0, h / 2, 0), new Vector3(w, h, d));
            k.Box("DarkSteel", new Vector3(0, 1.2f, -d / 2 - 0.003f), new Vector3(w - 0.04f, 0.012f, 0.006f));      // freezer split
            k.Box("DarkSteel", new Vector3(w / 2 - 0.08f, 1.45f, -d / 2 - 0.02f), new Vector3(0.025f, 0.25f, 0.03f));
            k.Box("DarkSteel", new Vector3(w / 2 - 0.08f, 0.8f, -d / 2 - 0.02f), new Vector3(0.025f, 0.45f, 0.03f));
        }

        private static void BuildBookcase(Kit k)
        {
            const float w = 0.8f, h = 2.0f, d = 0.35f, t = 0.03f;
            k.Box("White", new Vector3(-w / 2 + t / 2, h / 2, 0), new Vector3(t, h, d));
            k.Box("White", new Vector3(w / 2 - t / 2, h / 2, 0), new Vector3(t, h, d));
            k.Box("White", new Vector3(0, h / 2, d / 2 - 0.005f), new Vector3(w, h, 0.01f));
            float[] shelves = { 0.06f, 0.5f, 0.95f, 1.4f, h - t / 2 };
            foreach (float y in shelves) k.Box("White", new Vector3(0, y, 0), new Vector3(w - 2 * t, t, d));

            string[] books = { "BookRed", "BookBlue", "BookGreen", "BookOrange", "White", "BookBlue" };
            var rng = new System.Random(7);
            for (int s = 0; s < shelves.Length - 1; s++)
            {
                float floor = shelves[s] + t / 2;
                float x = -w / 2 + t + 0.02f;
                if (s == 1)
                {   // storage boxes on one shelf
                    k.Box("Birch", new Vector3(x + 0.17f, floor + 0.14f, -0.02f), new Vector3(0.33f, 0.28f, 0.28f));
                    k.Box("Birch", new Vector3(x + 0.54f, floor + 0.14f, -0.02f), new Vector3(0.33f, 0.28f, 0.28f));
                    continue;
                }
                while (x < w / 2 - t - 0.1f)
                {
                    float bw = 0.04f + (float)rng.NextDouble() * 0.05f;
                    float bh = 0.22f + (float)rng.NextDouble() * 0.12f;
                    k.Box(books[rng.Next(books.Length)], new Vector3(x + bw / 2, floor + bh / 2, -0.03f), new Vector3(bw * 0.95f, bh, 0.22f));
                    x += bw;
                    if (rng.NextDouble() < 0.12) x += 0.08f;
                }
            }
        }

        private static void BuildBed(Kit k)
        {
            foreach (float x in new[] { -0.98f, 0.98f })
            foreach (float z in new[] { -0.68f, 0.68f })
                k.Box("Birch", new Vector3(x, 0.05f, z), new Vector3(0.07f, 0.1f, 0.07f));
            k.Box("Birch",     new Vector3(0, 0.2f, 0),        new Vector3(2.1f, 0.2f, 1.5f));
            k.Box("Mattress",  new Vector3(0.03f, 0.4f, 0),    new Vector3(2.0f, 0.2f, 1.42f));
            k.Box("Birch",     new Vector3(-1.07f, 0.55f, 0),  new Vector3(0.06f, 1.0f, 1.5f));
            k.Box("Mattress",  new Vector3(-0.8f, 0.55f, -0.33f), new Vector3(0.32f, 0.11f, 0.56f), new Vector3(0, 0, -10));
            k.Box("Mattress",  new Vector3(-0.8f, 0.55f, 0.33f),  new Vector3(0.32f, 0.11f, 0.56f), new Vector3(0, 0, -10));
            k.Box("Linen",     new Vector3(0.3f, 0.53f, 0),    new Vector3(1.36f, 0.07f, 1.48f));
            k.Box("FabricBlue", new Vector3(0.78f, 0.56f, 0),  new Vector3(0.36f, 0.08f, 1.5f));
        }

        private static void BuildArmchair(Kit k)
        {
            foreach (float x in new[] { -0.33f, 0.33f })
            foreach (float z in new[] { -0.33f, 0.33f })
                k.Cylinder("Birch", new Vector3(x, 0.075f, z), 0.045f, 0.15f);
            k.Box("FabricBlue",  new Vector3(0, 0.24f, 0),         new Vector3(0.82f, 0.18f, 0.8f));
            k.Box("FabricLight", new Vector3(0, 0.38f, -0.06f),    new Vector3(0.6f, 0.1f, 0.64f));
            k.Box("FabricBlue",  new Vector3(0, 0.62f, 0.31f),     new Vector3(0.82f, 0.6f, 0.17f), new Vector3(-8, 0, 0));
            k.Box("FabricBlue",  new Vector3(-0.35f, 0.46f, 0.01f), new Vector3(0.12f, 0.28f, 0.78f));
            k.Box("FabricBlue",  new Vector3(0.35f, 0.46f, 0.01f),  new Vector3(0.12f, 0.28f, 0.78f));
        }
        #endregion

        #region Paints (custom materials)
        private static readonly Dictionary<string, (Color color, float smooth, float metal, Color emission)> Paints = new()
        {
            ["Birch"]       = (new Color(0.86f, 0.74f, 0.55f), 0.25f, 0f, Color.black),
            ["White"]       = (new Color(0.93f, 0.93f, 0.9f), 0.3f, 0f, Color.black),
            ["Steel"]       = (new Color(0.66f, 0.68f, 0.71f), 0.55f, 0.6f, Color.black),
            ["WireSteel"]   = (new Color(0.74f, 0.76f, 0.79f), 0.5f, 0.5f, Color.black),
            ["DarkSteel"]   = (new Color(0.24f, 0.25f, 0.27f), 0.45f, 0.5f, Color.black),
            ["Rubber"]      = (new Color(0.08f, 0.08f, 0.09f), 0.1f, 0f, Color.black),
            ["Yellow"]      = (new Color(0.98f, 0.78f, 0.1f), 0.4f, 0f, Color.black),
            ["FabricBlue"]  = (new Color(0.2f, 0.34f, 0.58f), 0.05f, 0f, Color.black),
            ["FabricLight"] = (new Color(0.78f, 0.82f, 0.88f), 0.05f, 0f, Color.black),
            ["Mattress"]    = (new Color(0.95f, 0.95f, 0.97f), 0.1f, 0f, Color.black),
            ["Linen"]       = (new Color(0.72f, 0.8f, 0.9f), 0.05f, 0f, Color.black),
            ["Shade"]       = (new Color(0.98f, 0.93f, 0.8f), 0.1f, 0f, new Color(0.55f, 0.48f, 0.3f)),
            ["BookRed"]     = (new Color(0.75f, 0.2f, 0.17f), 0.2f, 0f, Color.black),
            ["BookBlue"]    = (new Color(0.2f, 0.36f, 0.62f), 0.2f, 0f, Color.black),
            ["BookGreen"]   = (new Color(0.3f, 0.55f, 0.35f), 0.2f, 0f, Color.black),
            ["BookOrange"]  = (new Color(0.95f, 0.55f, 0.15f), 0.2f, 0f, Color.black),
        };

        private static readonly Dictionary<string, Material> paintCache = new();

        private static Material Paint(string name)
        {
            if (paintCache.TryGetValue(name, out Material cached) && cached != null) return cached;
            if (!Paints.TryGetValue(name, out var p)) throw new ArgumentException("Unknown paint " + name);

            Material m = LitMaterial($"{MatDir}/OB_{name}.mat", p.color, p.smooth, p.metal);
            bool emissive = p.emission.maxColorComponent > 0f;
            bool changed  = SetColor(m, "_EmissionColor", p.emission);
            if (m.IsKeywordEnabled("_EMISSION") != emissive)
            {
                if (emissive) m.EnableKeyword("_EMISSION"); else m.DisableKeyword("_EMISSION");
                changed = true;
            }
            var gi = emissive ? MaterialGlobalIlluminationFlags.RealtimeEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            if (m.globalIlluminationFlags != gi) { m.globalIlluminationFlags = gi; changed = true; }
            if (changed) Touch(m); // rewrite only real changes
            return paintCache[name] = m;
        }

        private static Material LitMaterial(string path, Color color, float smooth, float metal)
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool changed = m == null;
            if (m == null)
            {
                m = new Material(lit);
                AssetDatabase.CreateAsset(m, path);
            }
            else if (m.shader != lit)
            {
                m.shader = lit;
                changed = true;
            }
            // Rewrite only real changes, so a rebuild leaves existing materials byte-identical.
            changed |= SetColor(m, "_BaseColor", color) | SetColor(m, "_Color", color);
            changed |= SetFloat(m, "_Smoothness", smooth) | SetFloat(m, "_Metallic", metal);
            if (changed) Touch(m);
            return m;
        }

        private static bool SetColor(Material m, string prop, Color value)
        {
            Color old = m.GetColor(prop);
            if (Mathf.Abs(old.r - value.r) < 1e-4f && Mathf.Abs(old.g - value.g) < 1e-4f &&
                Mathf.Abs(old.b - value.b) < 1e-4f && Mathf.Abs(old.a - value.a) < 1e-4f) return false;
            m.SetColor(prop, value);
            return true;
        }

        private static bool SetFloat(Material m, string prop, float value)
        {
            if (Mathf.Abs(m.GetFloat(prop) - value) < 1e-4f) return false;
            m.SetFloat(prop, value);
            return true;
        }
        #endregion

        #region Kit (model assembly)
        private sealed class Kit
        {
            private readonly Transform model;
            public Kit(Transform model) { this.model = model; }

            public Transform Prefab(string path, Vector3 pos, float yaw = 0f, float scale = 1f) =>
                Prefab(path, pos, new Vector3(0, yaw, 0), scale);

            // pos.y is where the part's lowest point lands, so parts can be stacked with Top().
            public Transform Prefab(string path, Vector3 pos, Vector3 euler, float scale = 1f)
            {
                GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (src == null) throw new FileNotFoundException("Obstacle part not found", path);

                Transform part = new GameObject(src.name).transform;
                part.SetParent(model, false);
                part.localPosition = pos;
                part.localRotation = Quaternion.Euler(euler);
                part.localScale    = Vector3.one * scale;
                CopyRenderers(src, part);

                if (TryBounds(part, model, out Bounds b)) part.localPosition += Vector3.up * (pos.y - b.min.y);
                return part;
            }

            public float Top(Transform part) => TryBounds(part, model, out Bounds b) ? b.max.y : 0f;

            public Transform Box(string paint, Vector3 center, Vector3 size, Vector3 euler = default) =>
                Primitive(PrimitiveType.Cube, paint, center, size, euler);

            // Unity's cylinder is 2 units tall, axis along local Y.
            public Transform Cylinder(string paint, Vector3 center, float diameter, float height, Vector3 euler = default) =>
                Primitive(PrimitiveType.Cylinder, paint, center, new Vector3(diameter, height * 0.5f, diameter), euler);

            private Transform Primitive(PrimitiveType type, string paint, Vector3 center, Vector3 scale, Vector3 euler)
            {
                GameObject go = GameObject.CreatePrimitive(type);
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.name = $"{type}_{paint}";
                go.transform.SetParent(model, false);
                go.transform.localPosition = center;
                go.transform.localRotation = Quaternion.Euler(euler);
                go.transform.localScale    = scale;
                go.GetComponent<MeshRenderer>().sharedMaterial = Paint(paint);
                return go.transform;
            }
        }

        // Copies only meshes + materials (no colliders, LODs or scripts) so the obstacle stays one clean rigid body.
        private static void CopyRenderers(GameObject src, Transform part)
        {
            HashSet<Renderer> lod0 = null;
            LODGroup lod = src.GetComponentInChildren<LODGroup>(true);
            if (lod != null && lod.GetLODs().Length > 0) lod0 = new HashSet<Renderer>(lod.GetLODs()[0].renderers);

            Matrix4x4 toRoot = src.transform.worldToLocalMatrix;
            foreach (MeshRenderer r in src.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!r.enabled || !IsActive(r.transform, src.transform)) continue;
                if (lod0 != null && !lod0.Contains(r)) continue;
                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;

                Matrix4x4 m = toRoot * r.transform.localToWorldMatrix;
                Transform child = new GameObject(r.name).transform;
                child.SetParent(part, false);
                child.localPosition = m.GetPosition();
                child.localRotation = m.rotation;
                child.localScale    = m.lossyScale;
                child.gameObject.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                child.gameObject.AddComponent<MeshRenderer>().sharedMaterials = r.sharedMaterials.Select(ResolveMaterial).ToArray();
            }
        }

        private static bool IsActive(Transform t, Transform root)
        {
            for (; t != null; t = t.parent)
            {
                if (!t.gameObject.activeSelf) return false;
                if (t == root) break;
            }
            return true;
        }

        // PolygonWestern parts use the same URP copies as the Western map chunks (see WesternMapBuilder).
        private static Material ResolveMaterial(Material m)
        {
            if (m == null) return null;
            string path = AssetDatabase.GetAssetPath(m);
            if (!path.Contains("/PolygonWestern/")) return m;
            Material urp = AssetDatabase.LoadAssetAtPath<Material>($"{WesternUrpDir}/URP_{m.name}.mat");
            return urp != null ? urp : m;
        }

        // Bounds of everything under `of`, expressed in `space`'s local coordinates.
        private static bool TryBounds(Transform of, Transform space, out Bounds bounds)
        {
            bounds = default;
            bool any = false;
            Matrix4x4 toSpace = space.worldToLocalMatrix;
            foreach (MeshFilter mf in of.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                Bounds mb = mf.sharedMesh.bounds;
                Matrix4x4 m = toSpace * mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 p = m.MultiplyPoint3x4(corner);
                    if (!any) { bounds = new Bounds(p, Vector3.zero); any = true; }
                    else bounds.Encapsulate(p);
                }
            }
            return any;
        }
        #endregion

        #region Build
        [MenuItem("Tools/Stage Obstacles/Build All", priority = 30)]
        public static void BuildAllMenu()
        {
            string report = BuildAll();
            Debug.Log("[StageObstacles] " + report);
        }

        // Rebuilds only the subway obstacles and SubwayStage's list, leaving the other stages' files untouched.
        [MenuItem("Tools/Stage Obstacles/Build Subway Only", priority = 31)]
        public static void BuildSubwayMenu()
        {
            string report = BuildSubway();
            Debug.Log("[StageObstacles] " + report);
        }

        public static string BuildAll() => Build((Stage[])Enum.GetValues(typeof(Stage)));

        public static string BuildSubway() => Build(new[] { Stage.Subway });

        private static string Build(IReadOnlyCollection<Stage> stages)
        {
            EnsureFolder(Root);
            EnsureFolder(PrefabDir);
            EnsureFolder(BrokenDir);
            EnsureFolder(DataDir);
            EnsureFolder(MatDir);
            EnsureFolder(DebrisDir);
            foreach (Stage s in stages) EnsureFolder($"{PrefabDir}/{s}");

            paintCache.Clear();
            pixelCache.Clear();
            touched.Clear();

            int targetLayer = LayerMask.NameToLayer("Target");
            if (targetLayer < 0) throw new InvalidOperationException("Layer 'Target' is missing in Tags and Layers.");

            Mesh shardMesh             = Load<Mesh>(ShardMeshPath);
            ParticleSystem impact      = Load<GameObject>(ImpactPath).GetComponent<ParticleSystem>();
            GameObject flyHit          = Load<GameObject>(FlyHitPath);

            var built = new Dictionary<Recipe, ObstacleDataSO>();
            Scene work = EditorSceneManager.NewPreviewScene();
            try
            {
                foreach (Recipe recipe in Recipes.Where(r => stages.Contains(r.Stage)))
                    built[recipe] = BuildObstacle(recipe, work, targetLayer, shardMesh, impact, flyHit);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(work);
            }

            if (stages.Contains(Stage.City))    AssignStage(CityStagePath, Stage.City, built);
            if (stages.Contains(Stage.Western)) AssignStage(WesternStagePath, Stage.Western, built);
            if (stages.Contains(Stage.Market))  AssignStage(MarketStagePath, Stage.Market, built);
            if (stages.Contains(Stage.Subway))  AssignStage(SubwayStagePath, Stage.Subway, built);

            // Save only what this builder wrote. A global SaveAssets() would also flush assets Unity
            // auto-fixed on load (e.g. GGW particle materials used by FX_FlyHit) into teammates' folders.
            foreach (Object asset in touched)
                if (asset != null) AssetDatabase.SaveAssetIfDirty(asset);
            touched.Clear();
            return $"Built {built.Count} obstacles ({string.Join(", ", stages.Select(s => $"{s} {Count(s)}"))}).";
        }

        private static readonly HashSet<Object> touched = new();

        private static void Touch(Object asset)
        {
            EditorUtility.SetDirty(asset);
            touched.Add(asset);
        }

        private static int Count(Stage s) => Recipes.Count(r => r.Stage == s);

        private static ObstacleDataSO BuildObstacle(Recipe recipe, Scene work, int targetLayer, Mesh shardMesh, ParticleSystem impact, GameObject flyHit)
        {
            GameObject root = new GameObject(recipe.Name);
            SceneManager.MoveGameObjectToScene(root, work);
            try
            {
                Transform model = new GameObject("Model").transform;
                model.SetParent(root.transform, false);
                recipe.Build(new Kit(model));

                // Pivot at the bottom centre: the spawner drops it from above the road.
                if (!TryBounds(model, root.transform, out Bounds b)) throw new InvalidOperationException(recipe.Name + " has no meshes");
                Vector3 shift = new Vector3(b.center.x, b.min.y, b.center.z);
                model.localPosition -= shift;
                b.center -= shift;

                List<(Color color, float weight)> palette = SamplePalette(model);
                GameObject broken = BuildBroken(recipe, work, b, palette, shardMesh);

                Rigidbody rb = root.AddComponent<Rigidbody>();
                rb.mass                   = recipe.Mass;
                rb.linearDamping          = 0f;
                rb.angularDamping         = 0.05f;
                rb.interpolation          = RigidbodyInterpolation.None;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

                if (recipe.Shape == Shape.Sphere)
                {
                    SphereCollider sphere = root.AddComponent<SphereCollider>();
                    sphere.center = b.center;
                    sphere.radius = Mathf.Max(MinColliderSide * 0.5f, (b.extents.x + b.extents.y + b.extents.z) / 3f);
                }
                else
                {
                    BoxCollider box = root.AddComponent<BoxCollider>();
                    box.center = b.center;
                    box.size   = Vector3.Max(b.size, Vector3.one * MinColliderSide);
                }

                // Same hit FX child as RedCube (BreakableObject.brokenEffect), silent until played.
                GameObject fx = (GameObject)PrefabUtility.InstantiatePrefab(flyHit, root.transform);
                fx.transform.localPosition = new Vector3(0f, b.center.y, -b.extents.z);
                fx.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                foreach (ParticleSystem ps in fx.GetComponentsInChildren<ParticleSystem>(true))
                {
                    ParticleSystem.MainModule main = ps.main;
                    main.playOnAwake = false;
                    // FX_FlyHit's root ships with Stop Action = Destroy: after its first burst the
                    // child GameObject destroys itself, and the next KillObject hit calls Play() on a
                    // destroyed ParticleSystem (MissingReferenceException). Keep it alive for replays.
                    main.stopAction = ParticleSystemStopAction.None;
                }
                ParticleSystem brokenEffect = fx.GetComponent<ParticleSystem>();
                if (brokenEffect == null) brokenEffect = fx.GetComponentInChildren<ParticleSystem>(true);

                BreakableObject breakable = root.AddComponent<BreakableObject>();
                var so = new SerializedObject(breakable);
                so.FindProperty("brokenPrefab").objectReferenceValue = broken;
                so.FindProperty("impactEffect").objectReferenceValue = impact;
                so.FindProperty("brokenEffect").objectReferenceValue = brokenEffect;
                so.FindProperty("launchSpeed").floatValue   = LaunchSpeed;
                so.FindProperty("grindTime").floatValue     = GrindTime;
                so.FindProperty("pieceForce").floatValue    = PieceForce;
                so.FindProperty("pieceLifetime").floatValue = PieceLifetime;
                so.ApplyModifiedPropertiesWithoutUndo();

                KillObject kill = root.AddComponent<KillObject>();
                var ko = new SerializedObject(kill);
                // Heavier props get a bigger push but still fly a little less than light ones.
                ko.FindProperty("force").floatValue = Mathf.Clamp(BaseKillForce * Mathf.Sqrt(recipe.Mass), 16f, 32f);
                ko.ApplyModifiedPropertiesWithoutUndo();

                // Spread obstacles out after spawning so the player has to steer to hit them.
                root.AddComponent<Hyunwoo.StageObstacles.ObstacleSpacing>();

                foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = targetLayer;

                string path = $"{PrefabDir}/{recipe.Stage}/{recipe.Name}.prefab";
                // Keep the Scale set on the existing prefab (BreakableObject scales the shards by it too).
                GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                root.transform.localScale = existing != null ? existing.transform.localScale : Vector3.one * DefaultScale(recipe.Stage);
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path, out bool ok);
                if (!ok || prefab == null) throw new InvalidOperationException("Could not save " + path);

                return SaveData(recipe.Name, prefab);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // Shards fill the obstacle's bounds, coloured like the obstacle (BreakableObject scales them by the obstacle's scale).
        private static GameObject BuildBroken(Recipe recipe, Scene work, Bounds b, List<(Color color, float weight)> palette, Mesh shardMesh)
        {
            Vector3Int n = new(Cells(b.size.x), Cells(b.size.y), Cells(b.size.z));
            while (n.x * n.y * n.z > MaxShards)
            {
                if (n.x >= n.y && n.x >= n.z) n.x--;
                else if (n.y >= n.z) n.y--;
                else n.z--;
            }

            Material[] mats = palette.Select(p => DebrisMaterial(p.color)).ToArray();
            float total = palette.Sum(p => p.weight);
            var rng = new System.Random(StableHash(recipe.Name));

            GameObject root = new GameObject(recipe.Name + "_Broken");
            SceneManager.MoveGameObjectToScene(root, work);
            try
            {
                Vector3 cell = new(b.size.x / n.x, b.size.y / n.y, b.size.z / n.z);
                Vector3 shard = Vector3.Min(Vector3.Max(cell * 0.82f, Vector3.one * 0.12f), Vector3.one * MaxShardSize);
                int index = 0;
                for (int x = 0; x < n.x; x++)
                for (int y = 0; y < n.y; y++)
                for (int z = 0; z < n.z; z++)
                {
                    GameObject piece = new GameObject($"Shard {++index:00}");
                    piece.transform.SetParent(root.transform, false);
                    piece.transform.localPosition = b.min + Vector3.Scale(cell, new Vector3(x + 0.5f, y + 0.5f, z + 0.5f));
                    piece.transform.localRotation = Quaternion.Euler(rng.Next(-15, 15), rng.Next(0, 90), rng.Next(-15, 15));
                    piece.transform.localScale    = shard;
                    piece.AddComponent<MeshFilter>().sharedMesh = shardMesh;
                    piece.AddComponent<MeshRenderer>().sharedMaterial = mats[PickWeighted(palette, total, rng)];
                    piece.AddComponent<BoxCollider>();
                    Rigidbody rb = piece.AddComponent<Rigidbody>();
                    rb.mass                   = 0.15f;
                    rb.linearDamping          = 0.08f;
                    rb.angularDamping         = 0.12f;
                    rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                }

                string path = $"{BrokenDir}/{recipe.Name}_Broken.prefab";
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path, out bool ok);
                if (!ok || prefab == null) throw new InvalidOperationException("Could not save " + path);
                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static int StableHash(string s)
        {
            unchecked
            {
                int h = (int)2166136261;
                foreach (char ch in s) h = (h ^ ch) * 16777619;
                return h;
            }
        }

        private static int Cells(float size) => Mathf.Clamp(Mathf.CeilToInt(size / ShardCell - 0.05f), 1, 4);

        private static int PickWeighted(List<(Color color, float weight)> palette, float total, System.Random rng)
        {
            double pick = rng.NextDouble() * total;
            for (int i = 0; i < palette.Count; i++)
            {
                pick -= palette[i].weight;
                if (pick <= 0) return i;
            }
            return palette.Count - 1;
        }

        private static Material DebrisMaterial(Color color)
        {
            Color q = new(Mathf.Round(color.r * 15f) / 15f, Mathf.Round(color.g * 15f) / 15f, Mathf.Round(color.b * 15f) / 15f, 1f);
            return LitMaterial($"{DebrisDir}/Debris_{ColorUtility.ToHtmlStringRGB(q)}.mat", q, 0.15f, 0f);
        }

        private static ObstacleDataSO SaveData(string name, GameObject prefab)
        {
            string path = $"{DataDir}/{name}.asset";
            ObstacleDataSO data = AssetDatabase.LoadAssetAtPath<ObstacleDataSO>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<ObstacleDataSO>();
                AssetDatabase.CreateAsset(data, path);
            }
            data.obstaclePrefab = prefab;
            Touch(data);
            return data;
        }

        // Entries other builders added (e.g. Hyunwoo/Zombies) are kept after this builder's own.
        private static void AssignStage(string stagePath, Stage stage, Dictionary<Recipe, ObstacleDataSO> built)
        {
            StageDataSO stageData = Load<StageDataSO>(stagePath);
            List<ObstacleDataSO> others = (stageData.obstacles ?? new List<ObstacleDataSO>())
                .Where(d => d != null && !AssetDatabase.GetAssetPath(d).StartsWith(DataDir + "/"))
                .ToList();
            stageData.obstacles = Recipes.Where(r => r.Stage == stage)
                                         .SelectMany(r => Enumerable.Repeat(built[r], r.Weight))
                                         .Concat(others)
                                         .ToList();
            Touch(stageData);
        }

        private static T Load<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new FileNotFoundException($"{typeof(T).Name} not found", path);
            return asset;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
        #endregion

        #region Debris palette (sampled from the obstacle's own textures)
        private static readonly Dictionary<Texture, (Color32[] px, int w, int h)> pixelCache = new();

        // Area-weighted colours of the model's surfaces, so shards look like pieces of the prop.
        private static List<(Color color, float weight)> SamplePalette(Transform model)
        {
            var bins = new Dictionary<int, Vector4>();
            foreach (MeshRenderer r in model.GetComponentsInChildren<MeshRenderer>())
            {
                MeshFilter mf = r.GetComponent<MeshFilter>();
                Mesh mesh = mf != null ? mf.sharedMesh : null;
                if (mesh == null) continue;
                Vector3[] v = mesh.vertices;
                Vector2[] uv = mesh.uv;
                Matrix4x4 m = r.transform.localToWorldMatrix;
                Material[] mats = r.sharedMaterials;

                for (int s = 0; s < mesh.subMeshCount && s < mats.Length; s++)
                {
                    Material mat = mats[s];
                    if (mat == null || mat.renderQueue >= 2500) continue; // skip glass / water
                    Texture tex = MainTexture(mat);
                    Color tint = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : mat.HasProperty("_Color") ? mat.color : Color.white;
                    int[] tris = mesh.GetTriangles(s);
                    for (int i = 0; i + 2 < tris.Length; i += 3)
                    {
                        Vector3 a = m.MultiplyPoint3x4(v[tris[i]]), b = m.MultiplyPoint3x4(v[tris[i + 1]]), c = m.MultiplyPoint3x4(v[tris[i + 2]]);
                        float area = Vector3.Cross(b - a, c - a).magnitude * 0.5f;
                        if (area <= 0f) continue;

                        Color col = tint;
                        if (tex != null && uv.Length == v.Length) col *= SampleTexture(tex, (uv[tris[i]] + uv[tris[i + 1]] + uv[tris[i + 2]]) / 3f);

                        int key = Mathf.RoundToInt(col.r * 5) * 36 + Mathf.RoundToInt(col.g * 5) * 6 + Mathf.RoundToInt(col.b * 5);
                        bins.TryGetValue(key, out Vector4 acc);
                        bins[key] = acc + new Vector4(col.r * area, col.g * area, col.b * area, area);
                    }
                }
            }

            var sorted = bins.Values.OrderByDescending(x => x.w).ToList();
            if (sorted.Count == 0) return new List<(Color, float)> { (Color.gray, 1f) };
            float total = sorted.Sum(x => x.w);
            var palette = sorted.Where(x => x.w >= total * 0.1f).Take(3)
                                .Select(x => (new Color(x.x / x.w, x.y / x.w, x.z / x.w, 1f), x.w)).ToList();
            if (palette.Count == 0) palette.Add((new Color(sorted[0].x / sorted[0].w, sorted[0].y / sorted[0].w, sorted[0].z / sorted[0].w, 1f), 1f));
            return palette;
        }

        private static Texture MainTexture(Material mat)
        {
            foreach (string prop in new[] { "_BaseMap", "_MainTex", "_Albedo_Map", "_Albedo" })
                if (mat.HasProperty(prop) && mat.GetTexture(prop) != null) return mat.GetTexture(prop);
            return mat.mainTexture;
        }

        private static Color SampleTexture(Texture tex, Vector2 uv)
        {
            if (!pixelCache.TryGetValue(tex, out var cache))
            {
                int w = Mathf.Min(tex.width, 1024), h = Mathf.Min(tex.height, 1024);
                RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(tex, rt);
                RenderTexture prev = RenderTexture.active;
                RenderTexture.active = rt;
                var read = new Texture2D(w, h, TextureFormat.RGBA32, false, false);
                read.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                read.Apply();
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                cache = (read.GetPixels32(), w, h);
                Object.DestroyImmediate(read);
                pixelCache[tex] = cache;
            }

            float u = uv.x - Mathf.Floor(uv.x), v = uv.y - Mathf.Floor(uv.y);
            int px = Mathf.Clamp((int)(u * cache.w), 0, cache.w - 1);
            int py = Mathf.Clamp((int)(v * cache.h), 0, cache.h - 1);
            return cache.px[py * cache.w + px];
        }
        #endregion
    }
}
