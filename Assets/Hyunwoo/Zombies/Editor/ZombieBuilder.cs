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

namespace Hyunwoo.Zombies
{
    // Builds zombie road targets for map 1 (CityStage) and map 2 (WesternStage) from the Synty POLYGON City Zombies
    // characters (Assets/Synty/PolygonCityZombies, untouched), and adds them to those stages' obstacle lists
    // (and to the *_Wide copies 7thMerge plays). Each zombie works like the other obstacles: layer Target, Rigidbody,
    // one collider, BreakableObject (shatters into Synty gib parts when ground), KillObject, ObstacleSpacing,
    // plus ZombieWalker (procedural shamble, flails when hit, blood FX).
    // Re-run Tools > Zombies > Build Zombies after changing the tables below; never hand-edit the outputs.
    public static class ZombieBuilder
    {
        private const string Root      = "Assets/Hyunwoo/Zombies";
        private const string PrefabDir = Root + "/Prefabs";
        private const string GibDir    = Root + "/Prefabs/Gibs";
        private const string DataDir   = Root + "/Data";
        private const string MatDir    = Root + "/Materials";

        private const string CityStagePath    = "Assets/sungwook/@Resources/Data/StageData/CityStage.asset";
        private const string WesternStagePath = "Assets/Hyunwoo/WesternMap/WesternStage.asset";
        private const string WideStageDir     = "Assets/Hyunwoo/StageTools/WideRoad/Stages"; // RoadWidener's copies

        private const string Pack     = "Assets/Synty/PolygonCityZombies/";
        private const string CharDir  = Pack + "Prefabs/Characters/SM_Chr_Zombie_";
        private const string SkinDir  = Pack + "Materials/Alts/";
        private const string GibModel = Pack + "Models/";

        private const string ShardMeshPath = "Assets/Hyunwoo/PushObjects/Prefabs/Shard.asset";
        private const string ImpactPath    = "Assets/Hyunwoo/PushObjects/Prefabs/GrindImpact.prefab";
        private const string FlyHitPath    = "Assets/CHO/Claud/FX/FX_FlyHit.prefab";
        private const string BloodDir      = "Assets/GGW/Epic Toon FX/Prefabs/Combat/Blood/Red/";
        private const string HitBloodPath   = BloodDir + "BloodExplosionRound.prefab";
        private const string GrindBloodPath = BloodDir + "BloodExplosion.prefab";

        // Same feel as the StageObstacleBuilder obstacles (RedCube values).
        private const float LaunchSpeed   = 12f;
        private const float GrindTime     = 0.02f;
        private const float PieceForce    = 12f;
        private const float PieceLifetime = 2.5f;
        private const float KillForce     = 20f;
        private const float Mass          = 1f;

        // Characters are real human size; the in-game size is the prefab root Scale, matched to each map's
        // obstacles (StageObstacleBuilder.DefaultScale: City 3.0, Western 2.25). Rebuilding keeps a hand-set Scale.
        private static float DefaultScale(Map map) => map == Map.City ? 3.0f : 2.25f;

        #region Tables
        private enum Map { City, Western }

        // Name, character (SM_Chr_Zombie_<character>.prefab), weight = how many times it is listed in the stage.
        private static readonly (Map map, string name, string character, int weight)[] Singles =
        {
            // ── 1. City ──
            (Map.City, "Zmb_City_Businessman",  "Businessman_Male_01",    1),
            (Map.City, "Zmb_City_OfficeLady",   "Business_Female_01",     1),
            (Map.City, "Zmb_City_Cop",          "Police_Male_01",         1),
            (Map.City, "Zmb_City_Firefighter",  "Firefighter_Male_01",    1),
            (Map.City, "Zmb_City_Roadworker",   "Roadworker_Male_01",     1),
            (Map.City, "Zmb_City_FastfoodGuy",  "FastfoodWorker_Male_01", 1),
            (Map.City, "Zmb_City_Hoodie",       "Hoodie_Male_01",         1),
            (Map.City, "Zmb_City_SchoolGirl",   "SchoolGirl_Female_01",   1),
            (Map.City, "Zmb_City_Tourist",      "Tourist_Male_01",        1),
            (Map.City, "Zmb_City_HotDogSuit",   "HotDogSuit_Male_01",     1),
            (Map.City, "Zmb_City_Paramedic",    "Paramedic_Female_01",    1),
            (Map.City, "Zmb_City_Jogger",       "SummerGirl_Female_01",   1),

            // ── 2. Western ──
            (Map.Western, "Zmb_West_Hobo",      "Hobo_Male_01",        1),
            (Map.Western, "Zmb_West_Grandpa",   "Grandpa_Male_01",     1),
            (Map.Western, "Zmb_West_Grandma",   "Grandma_Female_01",   1),
            (Map.Western, "Zmb_West_Prisoner",  "Prisoner_Male_01",    1),
            (Map.Western, "Zmb_West_Bride",     "Bride_Female_01",     1),
            (Map.Western, "Zmb_West_Biker",     "Biker_Male_01",       1),
            (Map.Western, "Zmb_West_LongJohns", "Underwear_Male_01",   1),
            (Map.Western, "Zmb_West_Soldier",   "Military_Male_01",    1),
            (Map.Western, "Zmb_West_Farmer",    "Father_Male_02",      1),
            (Map.Western, "Zmb_West_Housewife", "Mother_Female_02",    1),
            (Map.Western, "Zmb_West_Storekeep", "ShopKeeper_Male_01",  1),
            (Map.Western, "Zmb_West_Gangster",  "Gangster_Male_01",    1),
        };

        // A small pack walking together; every member is its own target (own combo, own gibs).
        private static readonly (Map map, string name, int weight, (string member, Vector3 pos)[] members)[] Hordes =
        {
            (Map.City, "Zmb_City_Horde", 1, new[]
            {
                ("Zmb_City_Businessman", new Vector3(-1.1f, 0f, 0.3f)),
                ("Zmb_City_SchoolGirl",  new Vector3(0.15f, 0f, -0.45f)),
                ("Zmb_City_Cop",         new Vector3(1.25f, 0f, 0.5f)),
                ("Zmb_City_Hoodie",      new Vector3(-0.1f, 0f, 1.4f)),
            }),
            (Map.Western, "Zmb_West_Horde", 1, new[]
            {
                ("Zmb_West_Hobo",     new Vector3(-1.1f, 0f, 0.2f)),
                ("Zmb_West_Bride",    new Vector3(0.2f, 0f, -0.5f)),
                ("Zmb_West_Grandpa",  new Vector3(1.2f, 0f, 0.4f)),
                ("Zmb_West_Prisoner", new Vector3(0f, 0f, 1.35f)),
            }),
        };
        #endregion

        [MenuItem("Tools/Zombies (좀비)/Build Zombies (좀비 만들기)", priority = 32)]
        public static void BuildMenu() => Debug.Log("[Zombies] " + Build());

        public static string Build()
        {
            EnsureFolder(Root);
            EnsureFolder(GibDir);
            EnsureFolder(DataDir);
            EnsureFolder(MatDir);
            foreach (Map m in Enum.GetValues(typeof(Map))) EnsureFolder($"{PrefabDir}/{m}");
            touched.Clear();

            int targetLayer = LayerMask.NameToLayer("Target");
            if (targetLayer < 0) throw new InvalidOperationException("Layer 'Target' is missing in Tags and Layers.");

            var ctx = new Ctx
            {
                TargetLayer = targetLayer,
                Skins       = Enumerable.Range(1, 4).SelectMany(i => new[] { "A", "B", "C" }.Select(v => Load<Material>($"{SkinDir}PolygonZombie_0{i}_{v}.mat"))).ToArray(),
                ShardMesh   = Load<Mesh>(ShardMeshPath),
                Impact      = Load<GameObject>(ImpactPath).GetComponent<ParticleSystem>(),
                FlyHit      = Load<GameObject>(FlyHitPath),
                HitBlood    = Load<GameObject>(HitBloodPath),
                GrindBlood  = Load<GameObject>(GrindBloodPath),
                Blood       = LitMaterial($"{MatDir}/ZMB_Blood.mat", new Color(0.42f, 0.03f, 0.03f), 0.55f),
                Flesh       = LitMaterial($"{MatDir}/ZMB_Flesh.mat", new Color(0.46f, 0.5f, 0.38f), 0.2f),
            };

            var data = new List<(Map map, ObstacleDataSO data, int weight)>();
            Scene work = EditorSceneManager.NewPreviewScene();
            try
            {
                foreach (var z in Singles)
                {
                    ctx.Gibs[z.name] = BuildGibs(z.name, z.character, work, ctx);
                    ctx.Characters[z.name] = z.character;
                    data.Add((z.map, SavePrefab(z.name, z.map, work, root => BuildZombie(root.transform, z.name, ctx, false)), z.weight));
                }
                foreach (var h in Hordes)
                {
                    data.Add((h.map, SavePrefab(h.name, h.map, work, root =>
                    {
                        foreach (var (member, pos) in h.members)
                        {
                            Transform m = new GameObject(member).transform;
                            m.SetParent(root.transform, false);
                            m.localPosition = pos;
                            BuildZombie(m, member, ctx, true);
                        }
                        // One spacing check for the whole pack.
                        root.AddComponent<Hyunwoo.StageObstacles.ObstacleSpacing>();
                        SetLayer(root, ctx.TargetLayer);
                    }), h.weight));
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(work);
            }

            AssignStage(CityStagePath, Map.City, data);
            AssignStage(WesternStagePath, Map.Western, data);

            // Save only what this builder wrote (a global SaveAssets() would also flush teammates' assets
            // Unity touched on load, e.g. GGW particle materials).
            foreach (Object asset in touched)
                if (asset != null) AssetDatabase.SaveAssetIfDirty(asset);
            touched.Clear();

            return $"Built {Singles.Length} zombies + {Hordes.Length} hordes " +
                   $"(City {data.Count(d => d.map == Map.City)}, Western {data.Count(d => d.map == Map.Western)} entries).";
        }

        private sealed class Ctx
        {
            public int TargetLayer;
            public Material[] Skins;
            public Mesh ShardMesh;
            public ParticleSystem Impact;
            public GameObject FlyHit, HitBlood, GrindBlood;
            public Material Blood, Flesh;
            public readonly Dictionary<string, GameObject> Gibs = new();
            public readonly Dictionary<string, string> Characters = new();
        }

        #region Zombie
        // Fills `root` (an empty GameObject at the zombie's feet, facing +Z) with model, physics and scripts.
        private static void BuildZombie(Transform root, string name, Ctx ctx, bool inHorde)
        {
            string character = ctx.Characters[name];
            GameObject src = Load<GameObject>(CharDir + character + ".prefab");

            // A plain copy of the Synty character: its skeleton + the one active body mesh (each Synty prefab
            // carries every zombie body, only one switched on). No Animator: ZombieWalker poses the bones.
            var model = (GameObject)PrefabUtility.InstantiatePrefab(src, root.gameObject.scene);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "Model";
            model.transform.SetParent(root, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale    = Vector3.one;
            Object.DestroyImmediate(model.GetComponent<Animator>());

            SkinnedMeshRenderer body = null;
            foreach (Transform child in model.transform.Cast<Transform>().ToList())
            {
                if (!child.TryGetComponent(out SkinnedMeshRenderer smr)) continue;
                if (body == null && child.gameObject.activeSelf) { body = smr; child.name = "Body"; }
                else Object.DestroyImmediate(child.gameObject);
            }
            if (body == null) throw new InvalidOperationException(character + " has no active body mesh");
            body.updateWhenOffscreen = false;

            Rigidbody rb = root.gameObject.AddComponent<Rigidbody>();
            rb.mass                   = Mass;
            rb.linearDamping          = 0f;
            rb.angularDamping         = 0.05f;
            rb.interpolation          = RigidbodyInterpolation.None;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            rb.constraints            = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ; // stays upright while walking

            CapsuleCollider capsule = root.gameObject.AddComponent<CapsuleCollider>();
            capsule.direction = 1;
            capsule.center    = new Vector3(0f, 0.92f, 0.04f);
            capsule.height    = 1.84f;
            capsule.radius    = 0.34f;

            // Same hit FX child as the other obstacles (BreakableObject.brokenEffect, played by KillObject).
            GameObject fx = (GameObject)PrefabUtility.InstantiatePrefab(ctx.FlyHit, root);
            fx.transform.localPosition = new Vector3(0f, 1.0f, 0.35f);
            fx.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            foreach (ParticleSystem ps in fx.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.MainModule main = ps.main;
                main.playOnAwake = false;
                main.stopAction  = ParticleSystemStopAction.None; // FX_FlyHit's root would destroy itself after one burst
            }
            ParticleSystem brokenEffect = fx.GetComponent<ParticleSystem>();
            if (brokenEffect == null) brokenEffect = fx.GetComponentInChildren<ParticleSystem>(true);

            BreakableObject breakable = root.gameObject.AddComponent<BreakableObject>();
            var so = new SerializedObject(breakable);
            so.FindProperty("brokenPrefab").objectReferenceValue = ctx.Gibs[name];
            so.FindProperty("impactEffect").objectReferenceValue = ctx.Impact;
            so.FindProperty("brokenEffect").objectReferenceValue = brokenEffect;
            so.FindProperty("launchSpeed").floatValue   = LaunchSpeed;
            so.FindProperty("grindTime").floatValue     = GrindTime;
            so.FindProperty("pieceForce").floatValue    = PieceForce;
            so.FindProperty("pieceLifetime").floatValue = PieceLifetime;
            so.ApplyModifiedPropertiesWithoutUndo();

            KillObject kill = root.gameObject.AddComponent<KillObject>();
            var ko = new SerializedObject(kill);
            ko.FindProperty("force").floatValue = KillForce;
            ko.ApplyModifiedPropertiesWithoutUndo();

            if (!inHorde) root.gameObject.AddComponent<Hyunwoo.StageObstacles.ObstacleSpacing>();

            ZombieWalker walker = root.gameObject.AddComponent<ZombieWalker>();
            var wo = new SerializedObject(walker);
            wo.FindProperty("body").objectReferenceValue  = body;
            wo.FindProperty("model").objectReferenceValue = model.transform;
            SerializedProperty skins = wo.FindProperty("skins");
            skins.arraySize = ctx.Skins.Length;
            for (int i = 0; i < ctx.Skins.Length; i++) skins.GetArrayElementAtIndex(i).objectReferenceValue = ctx.Skins[i];
            foreach (var (field, bone) in new[]
            {
                ("hips", "Hips"), ("spine1", "Spine_01"), ("spine2", "Spine_02"), ("spine3", "Spine_03"),
                ("neck", "Neck"), ("head", "Head"), ("jaw", "Jaw"),
                ("shoulderL", "Shoulder_L"), ("elbowL", "Elbow_L"), ("handL", "Hand_L"),
                ("shoulderR", "Shoulder_R"), ("elbowR", "Elbow_R"), ("handR", "Hand_R"),
                ("upperLegL", "UpperLeg_L"), ("lowerLegL", "LowerLeg_L"), ("ankleL", "Ankle_L"), ("ballL", "Ball_L"),
                ("upperLegR", "UpperLeg_R"), ("lowerLegR", "LowerLeg_R"), ("ankleR", "Ankle_R"), ("ballR", "Ball_R"),
            })
            {
                Transform t = Find(model.transform, bone);
                if (t == null) throw new InvalidOperationException($"{character}: bone {bone} not found");
                wo.FindProperty(field).objectReferenceValue = t;
            }
            wo.FindProperty("inHorde").boolValue = inHorde;
            wo.FindProperty("hitBlood").objectReferenceValue   = ctx.HitBlood;
            wo.FindProperty("grindBlood").objectReferenceValue = ctx.GrindBlood;
            wo.ApplyModifiedPropertiesWithoutUndo();

            SetLayer(root.gameObject, ctx.TargetLayer);
        }

        private static ObstacleDataSO SavePrefab(string name, Map map, Scene work, Action<GameObject> build)
        {
            GameObject root = new GameObject(name);
            SceneManager.MoveGameObjectToScene(root, work);
            try
            {
                build(root);
                string path = $"{PrefabDir}/{map}/{name}.prefab";
                GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                root.transform.localScale = existing != null ? existing.transform.localScale : Vector3.one * DefaultScale(map);
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path, out bool ok);
                if (!ok || prefab == null) throw new InvalidOperationException("Could not save " + path);
                return SaveData(name, prefab);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
        #endregion

        #region Gibs (BreakableObject.brokenPrefab)
        // Synty's gib parts laid out where the body parts are (character space, feet at 0, facing +Z),
        // plus torso chunks and blood clots. BreakableObject scales this by the zombie's Scale.
        private static GameObject BuildGibs(string name, string character, Scene work, Ctx ctx)
        {
            Material skin = SkinOf(character);
            bool female = character.Contains("Female");

            GameObject root = new GameObject(name + "_Gibs");
            SceneManager.MoveGameObjectToScene(root, work);
            try
            {
                Gib(root, female ? "SM_Gib_Head_Female_01" : "SM_Gib_Head_Male_01", new Vector3(0f, 1.62f, 0.02f), Vector3.zero, skin);
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 mirror = side < 0f ? new Vector3(0f, 180f, 0f) : Vector3.zero;
                    Gib(root, "SM_Gib_UpperArm_01", new Vector3(0.36f * side, 1.37f, -0.05f), mirror, skin);
                    Gib(root, "SM_Gib_LowerArm_01", new Vector3(0.66f * side, 1.36f, -0.04f), mirror, skin);
                    Gib(root, "SM_Gib_UpperLeg_01", new Vector3(0.11f * side, 0.64f, -0.02f), mirror, skin);
                    Gib(root, "SM_Gib_LowerLeg_01", new Vector3(0.11f * side, 0.25f, -0.02f), mirror, skin);
                }

                var rng = new System.Random(name.Aggregate(17, (h, c) => h * 31 + c));
                for (int i = 0; i < 6; i++)
                {
                    float y = 0.95f + 0.1f * i;
                    Clot(root, $"Torso {i + 1:00}", new Vector3((i % 2 == 0 ? -0.1f : 0.1f), y, (float)(rng.NextDouble() - 0.5) * 0.12f),
                          Vector3.one * 0.2f, i % 3 == 0 ? ctx.Flesh : ctx.Blood, rng, ctx.ShardMesh);
                }
                for (int i = 0; i < 4; i++)
                {
                    Vector3 p = new((float)(rng.NextDouble() - 0.5) * 0.5f, 0.9f + (float)rng.NextDouble() * 0.7f, (float)(rng.NextDouble() - 0.5) * 0.3f);
                    Clot(root, $"Blood {i + 1:00}", p, Vector3.one * 0.1f, ctx.Blood, rng, ctx.ShardMesh);
                }

                string path = $"{GibDir}/{name}_Gibs.prefab";
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path, out bool ok);
                if (!ok || prefab == null) throw new InvalidOperationException("Could not save " + path);
                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void Gib(GameObject root, string model, Vector3 pos, Vector3 euler, Material skin)
        {
            MeshFilter src = Load<GameObject>(GibModel + model + ".fbx").GetComponentInChildren<MeshFilter>();
            GameObject piece = new GameObject(model.Replace("SM_Gib_", "").Replace("_01", ""));
            piece.transform.SetParent(root.transform, false);
            piece.transform.localPosition = pos;
            piece.transform.localRotation = Quaternion.Euler(euler);
            piece.AddComponent<MeshFilter>().sharedMesh = src.sharedMesh;
            piece.AddComponent<MeshRenderer>().sharedMaterial = skin;
            BoxCollider box = piece.AddComponent<BoxCollider>();
            box.center = src.sharedMesh.bounds.center;
            box.size   = Vector3.Max(src.sharedMesh.bounds.size, Vector3.one * 0.06f);
            AddBody(piece, 0.2f);
        }

        private static void Clot(GameObject root, string name, Vector3 pos, Vector3 size, Material mat, System.Random rng, Mesh shard)
        {
            GameObject piece = new GameObject(name);
            piece.transform.SetParent(root.transform, false);
            piece.transform.localPosition = pos;
            piece.transform.localRotation = Quaternion.Euler(rng.Next(-30, 30), rng.Next(0, 90), rng.Next(-30, 30));
            piece.transform.localScale    = size;
            piece.AddComponent<MeshFilter>().sharedMesh = shard;
            piece.AddComponent<MeshRenderer>().sharedMaterial = mat;
            piece.AddComponent<BoxCollider>();
            AddBody(piece, 0.12f);
        }

        private static void AddBody(GameObject piece, float mass)
        {
            Rigidbody rb = piece.AddComponent<Rigidbody>();
            rb.mass                   = mass;
            rb.linearDamping          = 0.08f;
            rb.angularDamping         = 0.12f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        // The material the character's body mesh uses in its Synty prefab.
        private static Material SkinOf(string character)
        {
            GameObject src = Load<GameObject>(CharDir + character + ".prefab");
            SkinnedMeshRenderer body = src.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(s => s.gameObject.activeSelf);
            if (body == null || body.sharedMaterial == null) throw new InvalidOperationException(character + " has no body material");
            return body.sharedMaterial;
        }
        #endregion

        #region Assets
        // Replaces this builder's entries in the stage list, keeping everything else (StageObstacleBuilder's props),
        // then mirrors the list into the stage's *_Wide copy if RoadWidener made one (it copies obstacles from the original).
        private static void AssignStage(string stagePath, Map map, List<(Map map, ObstacleDataSO data, int weight)> entries)
        {
            StageDataSO stage = Load<StageDataSO>(stagePath);
            List<ObstacleDataSO> list = (stage.obstacles ?? new List<ObstacleDataSO>())
                .Where(d => d != null && !AssetDatabase.GetAssetPath(d).StartsWith(DataDir + "/"))
                .ToList();
            list.AddRange(entries.Where(e => e.map == map).SelectMany(e => Enumerable.Repeat(e.data, e.weight)));
            stage.obstacles = list;
            Touch(stage);

            StageDataSO wide = AssetDatabase.LoadAssetAtPath<StageDataSO>($"{WideStageDir}/{stage.name}_Wide.asset");
            if (wide != null)
            {
                wide.obstacles = new List<ObstacleDataSO>(list);
                Touch(wide);
            }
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

        private static Material LitMaterial(string path, Color color, float smoothness)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            if (m.GetColor("_BaseColor") != color || !Mathf.Approximately(m.GetFloat("_Smoothness"), smoothness))
            {
                m.SetColor("_BaseColor", color);
                m.SetColor("_Color", color);
                m.SetFloat("_Smoothness", smoothness);
                Touch(m);
            }
            return m;
        }

        private static readonly HashSet<Object> touched = new();

        private static void Touch(Object asset)
        {
            EditorUtility.SetDirty(asset);
            touched.Add(asset);
        }

        private static Transform Find(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        private static void SetLayer(GameObject root, int layer)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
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
    }
}
