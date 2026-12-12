using System.Collections.Generic;
using System.Linq;
using Hyunwoo.MinigunTurret;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hyunwoo.MinigunTurretTools
{
    /// <summary>
    /// Builds a roof-mounted six-barrel minigun in the BBANG burger-truck retro-toon style
    /// (truck materials, 12-sided flat-shaded parts) and swaps it in for the plain cube on the
    /// MiniGun object in CarScene_Foreign (5thMerge).
    ///
    /// The MiniGun object keeps its Minigun component and its aim rotation. Apply moves its pivot to
    /// the muzzle, so bullets leave the barrel tips, and levels the mount on the cargo roof.
    /// Menu: Tools > Minigun Turret
    /// </summary>
    public static class MinigunTurretBuilder
    {
        #region Paths
        private const string Root             = "Assets/Hyunwoo/MinigunTurret";
        private const string MeshDir          = Root + "/Meshes";
        private const string PrefabDir        = Root + "/Prefabs";
        private const string PrefabPath       = PrefabDir + "/MinigunTurret.prefab";
        private const string ForeignScenePath = "Assets/Hyunwoo/5thMerge/CarScene_Foreign.unity";
        private const string TruckMatDir      = "Assets/sungwook/@Resources/ForeignAssets/RetroToon/Generated/Truck";
        private const string RoofName         = "Beveled cream cargo body";
        private const string TurretName       = "MinigunTurret";
        #endregion

        #region Layout (metres)
        // Gun space: origin on the trunnion (elevation pivot) axis, +Z along the barrels, +Y up.
        private const float MuzzleDistance  = 2.5f;   // trunnion -> bullet spawn point, just past the barrel tips
        private const float MountHeight     = 1.01f;  // trunnion above the cargo roof (base plate sinks 1 cm into it)
        private const float MountForward    = 0.05f;  // trunnion ahead of the cargo box centre
        private const float DefaultAimPitch = 22.6f;  // prefab preview only; Apply levels the mount to the real aim
        private const float BarrelRing      = 0.155f; // barrel centres from the spin axis
        #endregion

        private static Mesh cyl;
        private static Mesh cube;
        private static Dictionary<string, Material> mats;

        [MenuItem("Tools/Minigun Turret/Build All", priority = 0)]
        public static void BuildAll()
        {
            if (BuildPrefab()) ApplyToForeignScene();
        }

        #region Prefab
        [MenuItem("Tools/Minigun Turret/1. Build Prefab", priority = 20)]
        public static bool BuildPrefab()
        {
            if (!LoadMaterials()) return false;
            EnsureFolder(Root);
            EnsureFolder(MeshDir);
            EnsureFolder(PrefabDir);

            cyl  = StoreMesh("MG_Cylinder12", Cylinder(12));
            cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            var receiver   = StoreMesh("MG_Receiver",      ChamferedBox(new Vector3(0.64f, 0.56f, 0.96f), 0.07f));
            var topPanel   = StoreMesh("MG_ReceiverPanel", ChamferedBox(new Vector3(0.50f, 0.05f, 0.80f), 0.02f));
            var ammoBox    = StoreMesh("MG_AmmoBox",       ChamferedBox(new Vector3(0.30f, 0.42f, 0.56f), 0.04f));
            var ammoLid    = StoreMesh("MG_AmmoLid",       ChamferedBox(new Vector3(0.32f, 0.05f, 0.58f), 0.015f));
            var yokeArm    = StoreMesh("MG_YokeArm",       ChamferedBox(new Vector3(0.08f, 0.66f, 0.30f), 0.025f));
            var yokeBase   = StoreMesh("MG_YokeBase",      ChamferedBox(new Vector3(0.96f, 0.10f, 0.34f), 0.03f));

            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject(TurretName);
                SceneManager.MoveGameObjectToScene(root, preview);

                // ---------- Gun: everything that elevates with the aim ----------
                var gun = Node(root.transform, "Gun", new Vector3(0f, 0f, -MuzzleDistance));

                var body = Node(gun, "Receiver");
                Part(body, "Mint receiver housing", receiver, "Mint", new Vector3(0f, 0.02f, -0.06f));
                Part(body, "Cream top panel", topPanel, "Cream", new Vector3(0f, 0.315f, -0.06f));
                foreach (var s in Sides)
                {
                    Box(body, "Cherry side stripe", "Cherry", new Vector3(s * 0.326f, -0.07f, -0.06f), new Vector3(0.02f, 0.12f, 0.80f));
                    Box(body, "Mustard pinstripe", "Mustard", new Vector3(s * 0.326f, 0.03f, -0.06f), new Vector3(0.02f, 0.03f, 0.80f));
                }
                CylZ(body, "Front bearing collar", "Ink", new Vector3(0f, 0f, 0.48f), 0.52f, 0.12f);
                Box(body, "Front sight", "Orange", new Vector3(0f, 0.31f, 0.48f), new Vector3(0.04f, 0.10f, 0.04f));
                CylY(body, "Carry handle post", "Ink", new Vector3(0f, 0.40f, -0.30f), 0.05f, 0.12f);
                CylY(body, "Carry handle post", "Ink", new Vector3(0f, 0.40f, 0.18f), 0.05f, 0.12f);
                CylZ(body, "Carry handle", "Ink", new Vector3(0f, 0.47f, -0.06f), 0.065f, 0.62f);

                var motor = Node(gun, "Drive motor");
                CylZ(motor, "Motor can", "Metal", new Vector3(0f, 0f, -0.72f), 0.40f, 0.36f);
                foreach (var z in new[] { -0.62f, -0.72f, -0.82f })
                    CylZ(motor, "Cooling fin", "Ink", new Vector3(0f, 0f, z), 0.46f, 0.035f);
                CylZ(motor, "Mustard end cap", "Mustard", new Vector3(0f, 0f, -0.93f), 0.30f, 0.06f);
                CylZ(motor, "Hub bolt", "Ink", new Vector3(0f, 0f, -0.975f), 0.10f, 0.03f);

                var grips = Node(gun, "Spade grips");
                foreach (var s in Sides)
                {
                    Box(grips, "Grip frame upper", "Ink", new Vector3(s * 0.24f, 0.14f, -0.79f), new Vector3(0.05f, 0.05f, 0.50f));
                    Box(grips, "Grip frame lower", "Ink", new Vector3(s * 0.24f, -0.14f, -0.79f), new Vector3(0.05f, 0.05f, 0.50f));
                    CylY(grips, "Rubber grip", "Rubber", new Vector3(s * 0.24f, 0f, -1.04f), 0.085f, 0.34f);
                }
                CylX(grips, "Butterfly trigger", "Orange", new Vector3(0f, 0.08f, -1.04f), 0.04f, 0.44f);

                var ammo = Node(gun, "Ammo feed");
                // Mustard box / cherry lid: reads apart from the cherry yoke from the side and the cream roof from above.
                Part(ammo, "Mustard ammo box", ammoBox, "Mustard", new Vector3(-0.70f, -0.06f, -0.14f));
                Part(ammo, "Cherry ammo lid", ammoLid, "Cherry", new Vector3(-0.70f, 0.17f, -0.14f));
                Box(ammo, "Ink box band", "Ink", new Vector3(-0.856f, -0.10f, -0.14f), new Vector3(0.02f, 0.05f, 0.46f));
                Box(ammo, "Box latch", "Metal", new Vector3(-0.858f, 0.10f, -0.14f), new Vector3(0.025f, 0.07f, 0.10f));
                Box(ammo, "Feed chute", "Metal", new Vector3(-0.44f, 0.235f, -0.14f), new Vector3(0.26f, 0.07f, 0.20f));
                foreach (var x in new[] { -0.50f, -0.44f, -0.38f })
                    CylZ(ammo, "Brass round", "Mustard", new Vector3(x, 0.29f, -0.14f), 0.05f, 0.17f);

                var barrels = Node(gun, "Barrels");
                barrels.gameObject.AddComponent<MinigunBarrelSpin>();
                CylZ(barrels, "Spindle", "Metal", new Vector3(0f, 0f, 1.47f), 0.12f, 1.86f);
                CylZ(barrels, "Rear barrel clamp", "Ink", new Vector3(0f, 0f, 0.60f), 0.46f, 0.08f);
                CylZ(barrels, "Mid barrel clamp", "Ink", new Vector3(0f, 0f, 1.40f), 0.46f, 0.07f);
                CylZ(barrels, "Cherry muzzle clamp", "Cherry", new Vector3(0f, 0f, 2.28f), 0.48f, 0.12f);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3f;
                    var xy = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * BarrelRing;
                    CylZ(barrels, "Barrel", "Metal", xy + new Vector3(0f, 0f, 1.505f), 0.10f, 1.89f);
                    CylZ(barrels, "Barrel bore", "Ink", xy + new Vector3(0f, 0f, 2.452f), 0.055f, 0.02f);
                }

                // ---------- Mount: stays level on the cargo roof ----------
                var mount = Node(root.transform, "Mount", new Vector3(0f, 0f, -MuzzleDistance));
                mount.localRotation = Quaternion.Euler(DefaultAimPitch, 0f, 0f);
                foreach (var s in Sides)
                {
                    Part(mount, "Cherry yoke arm", yokeArm, "Cherry", new Vector3(s * 0.42f, -0.33f, 0f));
                    CylX(mount, "Rounded arm top", "Cherry", new Vector3(s * 0.42f, 0f, 0f), 0.30f, 0.08f);
                    CylX(mount, "Trunnion pin", "Metal", new Vector3(s * 0.42f, 0f, 0f), 0.12f, 0.24f);
                    CylX(mount, "Trunnion cap", "Orange", new Vector3(s * 0.485f, 0f, 0f), 0.18f, 0.05f);
                }
                Part(mount, "Yoke cross bar", yokeBase, "Ink", new Vector3(0f, -0.71f, 0f));
                CylY(mount, "Mustard swivel ring", "Mustard", new Vector3(0f, -0.785f, 0f), 0.48f, 0.05f);
                CylY(mount, "Pedestal post", "Metal", new Vector3(0f, -0.87f, 0f), 0.26f, 0.12f);
                CylY(mount, "Turret ring", "Ink", new Vector3(0f, -0.955f, 0f), 0.72f, 0.05f);
                CylY(mount, "Roof base plate", "Metal", new Vector3(0f, -0.995f, 0f), 1.0f, 0.05f);
                for (int i = 0; i < 8; i++)
                {
                    float a = (i + 0.5f) * Mathf.PI / 4f;
                    CylY(mount, "Base bolt", "Mustard", new Vector3(Mathf.Cos(a) * 0.42f, -0.96f, Mathf.Sin(a) * 0.42f), 0.06f, 0.03f);
                }

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool ok);
                if (!ok)
                {
                    Debug.LogError($"[MinigunTurret] Could not save {PrefabPath}");
                    return false;
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[MinigunTurret] Prefab built: {PrefabPath}");
            return true;
        }

        private static readonly float[] Sides = { -1f, 1f };

        private static bool LoadMaterials()
        {
            var files = new Dictionary<string, string>
            {
                ["Mint"]    = "Mint_enamel",
                ["Cream"]   = "Warm_cream_body",
                ["Cherry"]  = "Cherry_delivery_stripe",
                ["Mustard"] = "Mustard_details",
                ["Metal"]   = "Muted_metal",
                ["Ink"]     = "Aubergine_ink",
                ["Orange"]  = "Toasted_orange",
                ["Rubber"]  = "Warm_charcoal_rubber",
            };
            mats = new Dictionary<string, Material>();
            foreach (var kv in files)
            {
                var path = $"{TruckMatDir}/{kv.Value}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null)
                {
                    Debug.LogError($"[MinigunTurret] Missing truck material: {path}");
                    return false;
                }
                mats[kv.Key] = m;
            }
            return true;
        }

        private static Transform Node(Transform parent, string name, Vector3 pos = default)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        private static Transform Part(Transform parent, string name, Mesh mesh, string mat, Vector3 pos,
                                      Vector3 euler = default, Vector3? scale = null)
        {
            var t = Node(parent, name, pos);
            t.localRotation = Quaternion.Euler(euler);
            t.localScale = scale ?? Vector3.one;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = mats[mat];
            return t;
        }

        private static void Box(Transform p, string name, string mat, Vector3 pos, Vector3 size) =>
            Part(p, name, cube, mat, pos, Vector3.zero, size);

        // MG_Cylinder12 is 1 m across and 1 m long on its local Y axis.
        private static void CylY(Transform p, string name, string mat, Vector3 pos, float diameter, float length) =>
            Part(p, name, cyl, mat, pos, Vector3.zero, new Vector3(diameter, length, diameter));

        private static void CylZ(Transform p, string name, string mat, Vector3 pos, float diameter, float length) =>
            Part(p, name, cyl, mat, pos, new Vector3(90f, 0f, 0f), new Vector3(diameter, length, diameter));

        private static void CylX(Transform p, string name, string mat, Vector3 pos, float diameter, float length) =>
            Part(p, name, cyl, mat, pos, new Vector3(0f, 0f, 90f), new Vector3(diameter, length, diameter));
        #endregion

        #region Scene
        [MenuItem("Tools/Minigun Turret/2. Apply To CarScene_Foreign (5thMerge)", priority = 21)]
        public static void ApplyToForeignScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[MinigunTurret] Exit Play Mode first.");
                return;
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                Debug.LogError($"[MinigunTurret] Build the prefab first: {PrefabPath}");
                return;
            }

            var scene = SceneManager.GetSceneByPath(ForeignScenePath);
            if (!scene.isLoaded)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                scene = EditorSceneManager.OpenScene(ForeignScenePath, OpenSceneMode.Single);
            }

            var minigun = scene.GetRootGameObjects()
                               .SelectMany(r => r.GetComponentsInChildren<Minigun>(true))
                               .FirstOrDefault();
            if (minigun == null)
            {
                Debug.LogError($"[MinigunTurret] No Minigun component in {ForeignScenePath}");
                return;
            }

            var gunT = minigun.transform;
            var car = gunT.parent;
            var roof = car != null
                ? car.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(m => m.name == RoofName && m.sharedMesh != null)
                : null;
            if (roof == null)
            {
                Debug.LogError($"[MinigunTurret] '{RoofName}' not found under {(car ? car.name : "the MiniGun parent")}");
                return;
            }

            // Roof top centre, in the space the MiniGun object lives in (the car).
            var rb = roof.sharedMesh.bounds;
            var roofTop = car.InverseTransformPoint(roof.transform.TransformPoint(new Vector3(rb.center.x, rb.max.y, rb.center.z)));
            var trunnion = roofTop + new Vector3(0f, MountHeight, MountForward);

            // Replace any earlier turret.
            foreach (var old in gunT.Cast<Transform>().Where(c => c.name == TurretName).ToList())
                Undo.DestroyObjectImmediate(old.gameObject);

            var turret = (GameObject)PrefabUtility.InstantiatePrefab(prefab, gunT);
            Undo.RegisterCreatedObjectUndo(turret, "Apply Minigun Turret");
            turret.transform.localPosition = Vector3.zero;
            turret.transform.localRotation = Quaternion.identity;
            turret.transform.localScale = Vector3.one;

            // Keep the aim, move the pivot (= bullet spawn point) to the muzzle, drop the box stretch.
            Undo.RecordObject(gunT, "Apply Minigun Turret");
            var aim = gunT.localRotation;
            gunT.localScale = Vector3.one;
            gunT.localPosition = trunnion + aim * new Vector3(0f, 0f, MuzzleDistance);
            PrefabUtility.RecordPrefabInstancePropertyModifications(gunT);

            var mount = turret.transform.Find("Mount");
            Undo.RecordObject(mount, "Apply Minigun Turret");
            mount.localRotation = Quaternion.Inverse(aim); // level with the car whatever the aim
            PrefabUtility.RecordPrefabInstancePropertyModifications(mount);

            // The cube stays on the source prefab (Insik's): hide it here and fit its collider to the
            // gun body. The collider stops 0.6 m short of the muzzle so a fresh bullet does not overlap it.
            if (gunT.TryGetComponent(out MeshRenderer cubeRenderer))
            {
                Undo.RecordObject(cubeRenderer, "Apply Minigun Turret");
                cubeRenderer.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(cubeRenderer);
            }
            if (gunT.TryGetComponent(out BoxCollider box))
            {
                Undo.RecordObject(box, "Apply Minigun Turret");
                const float back = MuzzleDistance + 1.06f, front = 0.6f;
                box.center = new Vector3(0f, 0.1f, -(back + front) * 0.5f);
                box.size = new Vector3(0.7f, 0.75f, back - front);
                PrefabUtility.RecordPrefabInstancePropertyModifications(box);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[MinigunTurret] Applied to {ForeignScenePath}: muzzle at {gunT.localPosition:F2} (car space)");
        }
        #endregion

        #region Meshes
        private sealed class MeshData
        {
            public readonly List<Vector3> V = new();
            public readonly List<Vector3> N = new();
            public readonly List<Vector2> UV = new();
            public readonly List<int> T = new();

            // Convex planar polygon around the origin-centred solid; flat shaded, wound to face outward.
            public void Poly(params Vector3[] p)
            {
                var c = Vector3.zero;
                foreach (var q in p) c += q;
                c /= p.Length;
                var n = Vector3.Cross(p[1] - p[0], p[2] - p[0]);
                if (n.sqrMagnitude < 1e-12f) return;
                if (Vector3.Dot(n, c) < 0f)
                {
                    System.Array.Reverse(p);
                    n = -n;
                }
                n.Normalize();

                int start = V.Count;
                var a = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
                foreach (var q in p)
                {
                    V.Add(q);
                    N.Add(n);
                    UV.Add(a.x >= a.y && a.x >= a.z ? new Vector2(q.z, q.y)
                         : a.y >= a.z               ? new Vector2(q.x, q.z)
                                                    : new Vector2(q.x, q.y));
                }
                for (int i = 1; i < p.Length - 1; i++)
                {
                    T.Add(start);
                    T.Add(start + i);
                    T.Add(start + i + 1);
                }
            }
        }

        // Unit cylinder: 1 m across, 1 m long on Y, flat-shaded sides like the truck's Cylinder12.
        private static MeshData Cylinder(int sides)
        {
            var d = new MeshData();
            var ring = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 2f / sides;
                ring[i] = new Vector3(Mathf.Cos(a) * 0.5f, 0f, Mathf.Sin(a) * 0.5f);
            }
            var up = Vector3.up * 0.5f;
            for (int i = 0; i < sides; i++)
            {
                var r0 = ring[i];
                var r1 = ring[(i + 1) % sides];
                d.Poly(r0 - up, r1 - up, r1 + up, r0 + up);
            }
            d.Poly(ring.Select(r => r + up).ToArray());
            d.Poly(ring.Select(r => r - up).ToArray());
            return d;
        }

        // Box with every edge bevelled: 6 faces, 12 edge strips, 8 corner triangles.
        private static MeshData ChamferedBox(Vector3 size, float bevel)
        {
            var d = new MeshData();
            var h = size * 0.5f;
            float b = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.95f);
            var hi = h - Vector3.one * b;

            Vector3 P(int axis, float v, int a1, float v1, int a2, float v2)
            {
                var r = Vector3.zero;
                r[axis] = v;
                r[a1] = v1;
                r[a2] = v2;
                return r;
            }

            for (int ax = 0; ax < 3; ax++)
            {
                int a1 = (ax + 1) % 3, a2 = (ax + 2) % 3;
                foreach (var s in Sides)
                {
                    d.Poly(P(ax, s * h[ax], a1, -hi[a1], a2, -hi[a2]),
                           P(ax, s * h[ax], a1,  hi[a1], a2, -hi[a2]),
                           P(ax, s * h[ax], a1,  hi[a1], a2,  hi[a2]),
                           P(ax, s * h[ax], a1, -hi[a1], a2,  hi[a2]));

                    // Edge strip between this face and the next axis' faces, running along the third axis.
                    foreach (var s1 in Sides)
                    {
                        d.Poly(P(ax, s * h[ax],  a1, s1 * hi[a1], a2, -hi[a2]),
                               P(ax, s * h[ax],  a1, s1 * hi[a1], a2,  hi[a2]),
                               P(ax, s * hi[ax], a1, s1 * h[a1],  a2,  hi[a2]),
                               P(ax, s * hi[ax], a1, s1 * h[a1],  a2, -hi[a2]));
                    }
                }
            }

            foreach (var sx in Sides)
            foreach (var sy in Sides)
            foreach (var sz in Sides)
            {
                d.Poly(new Vector3(sx * h.x,  sy * hi.y, sz * hi.z),
                       new Vector3(sx * hi.x, sy * h.y,  sz * hi.z),
                       new Vector3(sx * hi.x, sy * hi.y, sz * h.z));
            }
            return d;
        }

        // Writes into the existing asset when there is one, so references to it survive a rebuild.
        private static Mesh StoreMesh(string name, MeshData d)
        {
            var path = $"{MeshDir}/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh();
            else mesh.Clear();

            mesh.name = name;
            mesh.SetVertices(d.V);
            mesh.SetNormals(d.N);
            mesh.SetUVs(0, d.UV);
            mesh.SetTriangles(d.T, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();

            if (isNew) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }
        #endregion
    }
}
