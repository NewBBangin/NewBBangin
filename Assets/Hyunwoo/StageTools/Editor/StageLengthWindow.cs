using System.Collections.Generic;
using System.Linq;
using sungwook;
using UnityEditor;
using UnityEngine;

namespace Hyunwoo.StageTools
{
    /// <summary>
    /// Tools > Stage Length: one place to set how long each stage of the endless road lasts.
    /// A stage's length is its StageDataSO.chunkCount (how many chunks in a row before the next stage);
    /// this window edits that field for every stage in the open scene's MapManager and shows the
    /// resulting distance and drive time. Editing chunkCount on the stage asset's Inspector does the same.
    /// </summary>
    public class StageLengthWindow : EditorWindow
    {
        private const string TuningPath = "Assets/CHO/Claud/Car/Resources/CarTuning_Default.asset";
        private const int    MaxChunks  = 30;

        private Vector2 scroll;

        [MenuItem("Tools/Stage Length (맵 길이)", priority = 0)]
        public static void Open() => GetWindow<StageLengthWindow>("맵 길이").minSize = new Vector2(420, 220);

        private void OnFocus() => Repaint();
        private void OnHierarchyChange() => Repaint();

        private void OnGUI()
        {
            List<StageDataSO> stages = FindStages(out string source);
            EditorGUILayout.HelpBox(
                "각 맵(스테이지)이 청크 몇 개 동안 이어질지 정합니다. 청크 하나는 약 300m입니다.\n" +
                "값은 스테이지 에셋의 chunkCount에 바로 저장됩니다 (Inspector에서 바꿔도 같습니다).", MessageType.Info);
            EditorGUILayout.LabelField("대상", source, EditorStyles.miniLabel);

            ReadSpeeds(out float cruise, out float top);
            EditorGUILayout.LabelField($"주행 시간 기준: 순항 {cruise:F0} m/s, 최고 {top:F0} m/s (업그레이드 전)", EditorStyles.miniLabel);
            EditorGUILayout.Space();

            scroll = EditorGUILayout.BeginScrollView(scroll);
            float totalMetres = 0f;
            foreach (StageDataSO stage in stages)
            {
                float chunkLength = ChunkLength(stage);
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField(stage.name, GUILayout.Width(120));
                    EditorGUI.BeginChangeCheck();
                    int count = EditorGUILayout.IntSlider(Mathf.Max(1, stage.chunkCount), 1, MaxChunks);
                    if (EditorGUI.EndChangeCheck()) SetCount(stage, count);
                }

                float metres = Mathf.Max(1, stage.chunkCount) * chunkLength;
                totalMetres += metres;
                EditorGUILayout.LabelField(" ", chunkLength > 0f
                    ? $"≈ {metres:F0} m   (순항 {metres / cruise:F0}초 / 최고속 {metres / top:F0}초)"
                    : "청크 프리팹이 없어 길이를 잴 수 없습니다", EditorStyles.miniLabel);
            }
            EditorGUILayout.EndScrollView();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"한 바퀴: ≈ {totalMetres / 1000f:F1} km, 순항 {totalMetres / cruise / 60f:F1}분", EditorStyles.boldLabel);
        }

        private static void SetCount(StageDataSO stage, int count)
        {
            Undo.RecordObject(stage, "Change Stage Length");
            stage.chunkCount = count;
            EditorUtility.SetDirty(stage);
            AssetDatabase.SaveAssetIfDirty(stage);
        }

        // The stages the open scene actually plays, in order; otherwise every stage asset in the project.
        private static List<StageDataSO> FindStages(out string source)
        {
            MapManager map = FindAnyObjectByType<MapManager>();
            if (map != null && map.stages != null && map.stages.Any(s => s != null))
            {
                source = $"{map.gameObject.scene.name} 씬의 MapManager 순서";
                return map.stages.Where(s => s != null).Distinct().ToList();
            }

            source = "열린 씬에 MapManager가 없어 프로젝트의 모든 스테이지를 표시";
            return AssetDatabase.FindAssets("t:StageDataSO")
                .Select(g => AssetDatabase.LoadAssetAtPath<StageDataSO>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(s => s != null).OrderBy(s => s.name).ToList();
        }

        private static float ChunkLength(StageDataSO stage)
        {
            GameObject prefab = stage.chunkPrefabs?.FirstOrDefault(p => p != null);
            return prefab != null && Chunk.TryMeasurePrefab(prefab, out Bounds b) ? b.size.z : 0f;
        }

        private static void ReadSpeeds(out float cruise, out float top)
        {
            float min = 30f, max = 75f, ratio = 0.5f;
            var tuning = AssetDatabase.LoadAssetAtPath<ScriptableObject>(TuningPath);
            if (tuning != null)
            {
                var so = new SerializedObject(tuning);
                min   = so.FindProperty("movement.minSpeed")?.floatValue ?? min;
                max   = so.FindProperty("movement.maxSpeed")?.floatValue ?? max;
                ratio = so.FindProperty("movement.cruiseRatio")?.floatValue ?? ratio;
            }
            cruise = Mathf.Max(1f, Mathf.Lerp(min, max, ratio));
            top    = Mathf.Max(1f, max);
        }
    }
}
