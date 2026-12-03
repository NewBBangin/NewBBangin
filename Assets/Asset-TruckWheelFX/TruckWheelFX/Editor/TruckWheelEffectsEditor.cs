using UnityEditor;
using UnityEngine;

namespace TruckWheelFX.Editor
{
    [CustomEditor(typeof(TruckWheelEffects))]
    public sealed class TruckWheelEffectsEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("WheelCollider가 없으면 Scene 뷰의 초록색 접지점을 타이어 맨 아래로 옮기세요. 바닥에는 Collider가 있어야 합니다. Heading의 파란 Z축은 트럭 앞 방향입니다.", MessageType.Info);
            EditorGUILayout.HelpBox("Play 모드에서 미리보기 버튼으로 연결을 확인할 수 있습니다. 실제 주행 때는 자동으로 작동합니다. Feel 연결은 선택 사항입니다.", MessageType.None);
            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                var effect = (TruckWheelEffects)target;
                if (GUILayout.Button("Preview rolling / 주행 (3초)")) effect.PreviewRolling();
                if (GUILayout.Button("Preview sliding / 급회전 (3초)")) effect.PreviewSliding();
                if (GUILayout.Button("Stop preview / 미리보기 종료")) effect.StopPreview();
            }
        }

        private void OnSceneGUI()
        {
            serializedObject.Update();
            SerializedProperty wheels = serializedObject.FindProperty("wheels");
            for (int i = 0; i < wheels.arraySize; i++)
            {
                SerializedProperty wheel = wheels.GetArrayElementAtIndex(i);
                Transform anchor = wheel.FindPropertyRelative("contactAnchor").objectReferenceValue as Transform;
                if (anchor == null) continue;
                Handles.color = new Color(0.3f, 1f, 0.65f);
                Handles.Label(anchor.position + Vector3.up * 0.12f, anchor.name);
                if (Application.isPlaying || wheel.FindPropertyRelative("wheelCollider").objectReferenceValue != null) continue;
                EditorGUI.BeginChangeCheck();
                Vector3 position = Handles.PositionHandle(anchor.position, Quaternion.identity);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(anchor, "Move tire contact point");
                    anchor.position = position;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(anchor);
                }
            }
        }
    }
}
