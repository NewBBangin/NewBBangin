using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace Hyunwoo.Sound.Editor
{
    // Tools > Sound (사운드) > Apply Sounds to 7thMerge
    //  ① Clips 폴더 오디오 임포트 설정 (BGM = 스트리밍, 나머지 = 메모리에 풀어둠)
    //  ② SoundBank.asset을 만들고 빈 칸에 클립·기본 볼륨을 채움 (이미 채운 칸은 그대로 → 인스펙터에서 조절한 값 유지)
    //  ③ 7thMerge 게임 씬 / 스킬트리 씬에 "Sound" 오브젝트와 사운드 컴포넌트를 붙임
    // 저장은 SoundBank와 그 두 씬만 (프로젝트 전체 SaveAssets는 안 부름)
    public static class SoundSetupBuilder
    {
        private const string Root      = "Assets/Hyunwoo/Sound";
        private const string ClipRoot  = Root + "/Clips";
        private const string BankPath  = Root + "/SoundBank.asset";
        private const string MixerPath = "Assets/AJH/Audio/Audio.mixer";
        private const string FontPath  = "Assets/Hyunwoo/HitFX/Fonts/BIG JOHN SDF.asset";
        private const string GameScene = "Assets/Hyunwoo/7thMerge/CarScene_Foreign.unity";
        private const string TreeScene = "Assets/Hyunwoo/7thMerge/KSMScene.unity";
        private const string SoundObjectName = "Sound";

        [MenuItem("Tools/Sound (사운드)/Apply Sounds to 7thMerge (사운드 넣기)", priority = 0)]
        public static void ApplyAllMenu()
        {
            string result = ApplyAll();
            Debug.Log(result);
        }

        [MenuItem("Tools/Sound (사운드)/Select SoundBank (볼륨 조절)", priority = 1)]
        public static void SelectBank()
        {
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<SoundBank>(BankPath);
            EditorGUIUtility.PingObject(Selection.activeObject);
        }

        [MenuItem("Tools/Sound (사운드)/Reset SoundBank to Defaults (기본값으로 되돌리기)", priority = 20)]
        public static void ResetMenu()
        {
            if (!EditorUtility.DisplayDialog("SoundBank 초기화",
                    "SoundBank의 클립·볼륨·피치를 전부 기본값으로 되돌립니다. 인스펙터에서 조절한 값은 사라집니다.", "되돌리기", "취소"))
                return;
            Debug.Log(ApplyAll(resetBank: true));
        }

        private static bool s_resetBank;

        public static string ApplyAll(bool resetBank = false)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "[Sound] 플레이 모드에서는 실행할 수 없습니다.";
            s_resetBank = resetBank;

            // 열려 있는 씬에 저장 안 한 변경이 있으면 물어봄 (취소하면 아무것도 안 함)
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return "[Sound] 취소했습니다.";

            int reimported = ConfigureImporters();
            SoundBank bank = BuildBank(out int filled);

            string[] openScenes = Enumerable.Range(0, SceneManager.sceneCount)
                .Select(i => SceneManager.GetSceneAt(i).path).Where(p => !string.IsNullOrEmpty(p)).ToArray();

            SetupScene(GameScene, bank, game: true);
            SetupScene(TreeScene, bank, game: false);

            // 원래 열려 있던 씬으로 돌아감
            if (openScenes.Length > 0)
            {
                EditorSceneManager.OpenScene(openScenes[0], OpenSceneMode.Single);
                for (int i = 1; i < openScenes.Length; i++) EditorSceneManager.OpenScene(openScenes[i], OpenSceneMode.Additive);
            }

            return $"[Sound] 완료: 임포트 설정 {reimported}개 변경, SoundBank 빈 칸 {filled}개 채움, 씬 2개에 Sound 오브젝트 설정";
        }

        #region ① 임포트 설정

        private static int ConfigureImporters()
        {
            int changed = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { ClipRoot }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is not AudioImporter importer) continue;

                bool music = path.Contains("/BGM/");
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                AudioClipLoadType loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                float quality = music ? 0.6f : 0.75f;

                bool dirty = settings.loadType != loadType
                             || settings.compressionFormat != AudioCompressionFormat.Vorbis
                             || !Mathf.Approximately(settings.quality, quality)
                             || importer.loadInBackground != music;
                if (!dirty) continue;

                settings.loadType = loadType;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = quality;
                importer.defaultSampleSettings = settings;
                importer.loadInBackground = music;
                importer.SaveAndReimport();
                changed++;
            }
            return changed;
        }

        #endregion

        #region ② SoundBank

        private static SoundBank BuildBank(out int filled)
        {
            SoundBank bank = AssetDatabase.LoadAssetAtPath<SoundBank>(BankPath);
            if (bank == null)
            {
                bank = ScriptableObject.CreateInstance<SoundBank>();
                AssetDatabase.CreateAsset(bank, BankPath);
            }

            filled = 0;
            AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (mixer != null)
            {
                if (bank.bgmGroup == null) { bank.bgmGroup = Group(mixer, "BGM"); filled++; }
                if (bank.sfxGroup == null) { bank.sfxGroup = Group(mixer, "SFX"); filled++; }
                if (bank.uiGroup == null)  { bank.uiGroup  = Group(mixer, "UI");  filled++; }
            }

            //                               볼륨  피치  ±피치  쿨타임  클립 (Clips 폴더 기준)
            filled += Fill(bank.titleBgm,    0.65f, 1f,  0f,    0f,     "BGM/BGM_Title.mp3");
            filled += Fill(bank.cityBgm,     0.9f, 1f,   0f,    0f,     "BGM/BGM_City.mp3");
            filled += Fill(bank.westernBgm,  1f, 1f,     0f,    0f,     "BGM/BGM_Western.mp3");
            filled += Fill(bank.marketBgm,   0.85f, 1f,  0f,    0f,     "BGM/BGM_Market_A.mp3", "BGM/BGM_Market_B.mp3");
            filled += Fill(bank.subwayBgm,   0.5f, 1f,   0f,    0f,     "BGM/BGM_Subway.mp3");

            filled += Fill(bank.engineLoop,  0.25f, 1f,  0f,    0f,     "Car/Car_Engine_Loop_A.mp3", "Car/Car_Engine_Loop_B.mp3", "Car/Car_Engine_Loop_C.mp3");
            filled += Fill(bank.windLoop,    0.35f, 1f,  0f,    0f,     "Car/Car_Wind_Loop.wav");
            filled += Fill(bank.tireSkidLoop, 0.4f, 1f,  0f,    0f,     "Car/Car_TireSkid_Loop.wav");
            filled += Fill(bank.sandSkidLoop, 0.45f, 1f, 0f,    0f,     "Car/Car_SandSkid_Loop.wav");
            filled += Fill(bank.accelerate,  0.6f, 1f,   0.05f, 0.5f,   "Car/Car_Accelerate.mp3");
            filled += Fill(bank.drift,       0.5f, 1f,   0.05f, 0.5f,   "Car/Car_Drift.mp3");
            filled += Fill(bank.horn,        0.8f, 1f,   0f,    0.35f,  "Car/Car_Horn.wav");
            filled += Fill(bank.selfDestruct, 0.9f, 1f,  0f,    1f,     "Car/Car_SelfDestruct.mp3");

            filled += Fill(bank.lightHit,    0.35f, 1.1f, 0.1f, 0.08f,  "Impact/Hit_ImpactBoom.mp3", "Impact/Hit_CarCrash.mp3");
            filled += Fill(bank.heavyHit,    0.7f, 0.9f, 0.1f,  0.15f,  "Impact/Hit_CarCrash.mp3");

            filled += Fill(bank.streetProps, 0.55f, 1f,  0.1f,  0.05f,  "Biome/Obs_StreetProps.wav");
            filled += Fill(bank.wreck,       0.6f, 1f,   0.1f,  0.08f,  "Biome/Obs_Wreck.wav");
            filled += Fill(bank.wood,        0.6f, 1f,   0.1f,  0.05f,  "Biome/Obs_Wood.wav");
            filled += Fill(bank.dryProps,    0.6f, 1f,   0.1f,  0.05f,  "Biome/Obs_DryProps.wav");
            filled += Fill(bank.wallBreak,   0.7f, 1f,   0.1f,  0.1f,   "Biome/Obs_WallBreak.wav");
            filled += Fill(bank.checkoutScanner, 0.6f, 1f, 0.03f, 0.08f, "Biome/Obs_CheckoutScanner.wav");
            filled += Fill(bank.fareGate,    0.6f, 1f,   0.05f, 0.2f,   "Biome/Obs_FareGate.wav");
            filled += Fill(bank.zombieScream, 0.6f, 1f,  0.12f, 0.1f,   "Biome/Zombie_Scream_A.mp3", "Biome/Zombie_Scream_B.mp3");
            filled += Fill(bank.zombieLanding, 0.55f, 1f, 0.1f, 0.06f,  "Biome/Zombie_Landing.wav");
            filled += Fill(bank.subwayEntry, 0.7f, 1f,   0f,    1f,     "Biome/Amb_SubwayEntry.wav");
            filled += Fill(bank.trainRideLoop, 0.3f, 1f, 0f,    0f,     "Biome/Amb_TrainRide_Loop.wav");

            if (Fill(bank.minigunShot, 0.22f, 1.5f, 0.1f, 0.06f, "Impact/Hit_CarCrash.mp3") > 0)
            {
                bank.minigunShot.maxLength = 0.22f; // 1.1초짜리 충돌음의 앞부분만 → 짧은 "탕"
                filled++;
            }
            filled += Fill(bank.boosterLoop, 0.55f, 1f,  0f,    0f,     "Skill/Skill_Booster_Loop.mp3");
            filled += Fill(bank.sawLoop,     0.35f, 1f,  0f,    0f,     "Skill/Skill_Saw_Loop.mp3");
            filled += Fill(bank.tntExplosion, 0.8f, 1f,  0.08f, 0.1f,   "Skill/Skill_TNT_Explosion.mp3");
            filled += Fill(bank.skillEquip,  0.8f, 1f,   0f,    0.1f,   "Skill/Skill_Equip.mp3");

            filled += Fill(bank.comboUp,     0.6f, 1f,   0f,    0.03f,  "UI/Combo_Up.mp3");
            filled += Fill(bank.pickup,      0.5f, 1.1f, 0.05f, 0.2f,   "UI/UI_GetItem.mp3");

            filled += Fill(bank.buttonClick, 1f, 1f,     0f,    0.05f,  "UI/UI_ButtonClick.mp3");
            filled += Fill(bank.buttonHover, 0.5f, 1f,   0f,    0.05f,  "UI/UI_ButtonHover.mp3");
            filled += Fill(bank.nodeClick,   0.6f, 1f,   0.03f, 0.03f,  "UI/UI_NodeClick.mp3");
            filled += Fill(bank.nodeUnlock,  0.7f, 1.25f, 0f,   0.1f,   "UI/UI_GetItem.mp3");
            filled += Fill(bank.buyFail,     0.7f, 1f,   0f,    0.1f,   "UI/UI_BuyFail.mp3");
            filled += Fill(bank.buySuccess,  0.8f, 1f,   0f,    0.05f,  "UI/UI_GetItem.mp3");
            filled += Fill(bank.countdown,   0.8f, 1f,   0f,    0f,     "UI/UI_Countdown.mp3");
            filled += Fill(bank.resultCount, 0.5f, 1f,   0f,    0f,     "UI/UI_ResultCount.mp3");

            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssetIfDirty(bank);
            return bank;
        }

        private static AudioMixerGroup Group(AudioMixer mixer, string name)
        {
            return mixer.FindMatchingGroups(name).FirstOrDefault(g => g.name == name);
        }

        // 클립이 비어 있는 칸만 채움 (초기화 메뉴면 전부 다시)
        private static int Fill(SoundCue cue, float volume, float pitch, float jitter, float cooldown, params string[] clipPaths)
        {
            if (cue.HasClip && !s_resetBank) return 0;

            var clips = new List<AudioClip>();
            foreach (string clipPath in clipPaths)
            {
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{ClipRoot}/{clipPath}");
                if (clip != null) clips.Add(clip);
                else Debug.LogWarning($"[Sound] 클립을 찾지 못했습니다: {ClipRoot}/{clipPath}");
            }
            if (clips.Count == 0) return 0;

            cue.clips = clips.ToArray();
            cue.volume = volume;
            cue.pitch = pitch;
            cue.pitchJitter = jitter;
            cue.cooldown = cooldown;
            cue.maxLength = 0f;
            return 1;
        }

        #endregion

        #region ③ 씬

        private static void SetupScene(string scenePath, SoundBank bank, bool game)
        {
            if (!File.Exists(scenePath))
            {
                Debug.LogWarning($"[Sound] 씬이 없습니다: {scenePath}");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            bank = AssetDatabase.LoadAssetAtPath<SoundBank>(BankPath); // 씬을 열면 메모리에서 내려갈 수 있어서 다시 불러옴
            GameObject sound = scene.GetRootGameObjects().FirstOrDefault(go => go.name == SoundObjectName)
                               ?? new GameObject(SoundObjectName);
            SceneManager.MoveGameObjectToScene(sound, scene);

            Set(Ensure<StageMusic>(sound), bank, ("followStage", game));
            Set(Ensure<UiSounds>(sound), bank);

            if (game)
            {
                Set(Ensure<CarSounds>(sound), bank);
                Set(Ensure<ImpactSounds>(sound), bank);
                Set(Ensure<SkillSounds>(sound), bank);
                Set(Ensure<RunSounds>(sound), bank, ("gauge", Object.FindAnyObjectByType<GaugeSystem>()));
                Set(Ensure<RunCountdown>(sound), bank, ("font", AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath)));
            }
            else
            {
                Set(Ensure<SkillTreeSounds>(sound), bank);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static T Ensure<T>(GameObject go) where T : Component
        {
            return go.TryGetComponent(out T component) ? component : go.AddComponent<T>();
        }

        private static void Set(Component component, SoundBank bank, params (string field, object value)[] extra)
        {
            var so = new SerializedObject(component);
            so.FindProperty("bank").objectReferenceValue = bank;
            foreach ((string field, object value) in extra)
            {
                SerializedProperty property = so.FindProperty(field);
                if (property == null) continue;
                if (value is bool b) property.boolValue = b;
                else property.objectReferenceValue = value as Object;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        #endregion
    }
}
