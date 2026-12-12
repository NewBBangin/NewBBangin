using UnityEditor;
using UnityEngine;

// Car 루트의 CarStats 인스펙터에
//  ① 업그레이드 되는 값 (기본값 → 최종값)
//  ② 지금 붙어 있는 보너스 목록 (플레이 중)
//  ③ 튜닝 에셋의 모든 값 (여기서 바로 수정 → 에셋에 저장됨)
// 을 한 번에 보여줌
[CustomEditor(typeof(CarStats))]
public class CarStatsEditor : Editor
{
    private static bool showTuning = true;
    private Editor tuningEditor;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        CarStats stats = (CarStats)target;

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("업그레이드 되는 값  (기본값 → 최종값)", EditorStyles.boldLabel);
        using (new EditorGUI.DisabledScope(true))
        {
            foreach (CarStat stat in System.Enum.GetValues(typeof(CarStat)))
            {
                EditorGUILayout.TextField(stat.ToString(), $"{stats.GetBase(stat):0.##}  →  {stats.Get(stat):0.##}");
            }
        }

        if (Application.isPlaying)
        {
            EditorGUILayout.HelpBox(stats.Vehicle != null
                ? "업그레이드 값: VehicleStats(노드 업그레이드)에서 받아오는 중"
                : "씬에 VehicleStats가 없어서 튜닝 에셋 기본값을 사용 중", MessageType.None);
        }

        if (Application.isPlaying && stats.Bonuses.Count > 0)
        {
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("코드에서 넣은 보너스", EditorStyles.boldLabel);
            foreach (CarStatBonus b in stats.Bonuses)
            {
                string time = b.expireAt > 0f ? $"  ({Mathf.Max(0f, b.expireAt - Time.time):0.0}초 남음)" : "";
                EditorGUILayout.LabelField($"{b.source}", $"{b.stat}  +{b.add:0.##}  +{b.percent:0.##}%{time}");
            }
        }

        CarTuning tuning = stats.Tuning;
        if (tuning == null) return;

        EditorGUILayout.Space(8);
        showTuning = EditorGUILayout.Foldout(showTuning, $"튜닝 값  ({tuning.name})  — 여기서 바꾸면 에셋에 바로 저장됨", true, EditorStyles.foldoutHeader);
        if (!showTuning) return;

        CreateCachedEditor(tuning, null, ref tuningEditor);
        EditorGUI.indentLevel++;
        tuningEditor.OnInspectorGUI();
        EditorGUI.indentLevel--;
    }

    public override bool RequiresConstantRepaint() => Application.isPlaying;

    private void OnDisable()
    {
        if (tuningEditor != null) DestroyImmediate(tuningEditor);
    }
}
