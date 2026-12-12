using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace GGW.Warehouse.Editor
{
    // Layout files store placements. Unity builds their shared meshes in its
    // import cache so copies of the geometry do not need to live in Git.
    [Serializable]
    public class WarehouseLayout
    {
        [Serializable]
        public class Placement
        {
            public string meshGuid;
            public Matrix4x4 transform;
        }
        public Placement[] placements;
    }

    [ScriptedImporter(1, "ggwlayout")]
    public sealed class WarehouseLayoutImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext context)
        {
            var layout = JsonUtility.FromJson<WarehouseLayout>(File.ReadAllText(context.assetPath));
            var sources = new Dictionary<string, Mesh>();
            var instances = new CombineInstance[layout.placements.Length];
            long vertexCount = 0;
            for (int i = 0; i < instances.Length; i++)
            {
                var placement = layout.placements[i];
                if (!sources.TryGetValue(placement.meshGuid, out var mesh))
                {
                    var path = AssetDatabase.GUIDToAssetPath(placement.meshGuid);
                    context.DependsOnArtifact(path);
                    mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if (!mesh || mesh.subMeshCount != 1)
                        throw new InvalidDataException($"Expected a single-submesh warehouse mesh at {path}");
                    sources.Add(placement.meshGuid, mesh);
                }
                instances[i] = new CombineInstance { mesh = mesh, transform = placement.transform };
                vertexCount += mesh.vertexCount;
            }
            var combined = new Mesh { name = Path.GetFileNameWithoutExtension(context.assetPath) };
            if (vertexCount > 65535) combined.indexFormat = IndexFormat.UInt32;
            combined.CombineMeshes(instances, true, true);
            combined.RecalculateBounds();
            combined.UploadMeshData(true);
            context.AddObjectToAsset("mesh", combined);
            context.SetMainObject(combined);
        }
    }
}
