using UnityEngine;
using UnityEngine.Audio;

namespace Hyunwoo.Sound
{
    // 게임에 쓰는 소리 전부 (사운드 리스트 "찾은 사운드" 기준). 볼륨·피치는 여기 인스펙터에서 조절
    // Tools > Sound (사운드) 메뉴가 처음 한 번 만들고 클립을 채움. 다시 돌려도 이미 채운 칸은 안 건드림
    [CreateAssetMenu(fileName = "SoundBank", menuName = "SO/Hyunwoo/SoundBank")]
    public class SoundBank : ScriptableObject
    {
        [Header("믹서 그룹 (AJH/Audio/Audio.mixer. 비우면 믹서 없이 재생)")]
        public AudioMixerGroup bgmGroup;
        public AudioMixerGroup sfxGroup;
        public AudioMixerGroup uiGroup;

        [Header("01 BGM")]
        [Tooltip("타이틀 · 메인 메뉴 (스킬트리 씬)")]
        public SoundCue titleBgm = new();
        [Tooltip("BGM이 바뀔 때 크로스페이드 시간(초)")]
        [Min(0f)] public float bgmFade = 1.5f;

        [Header("08 환경음 (바이옴 BGM, 스테이지가 바뀌면 크로스페이드)")]
        [Tooltip("아포칼립스 도시")] public SoundCue cityBgm = new();
        [Tooltip("서부 사막")] public SoundCue westernBgm = new();
        [Tooltip("마트 실내 (여러 개면 들어갈 때마다 랜덤)")] public SoundCue marketBgm = new();
        [Tooltip("지하철역")] public SoundCue subwayBgm = new();

        [Header("02 자동차")]
        [Tooltip("엔진 루프. 첫 번째 클립만 씀 (다른 후보로 바꾸려면 순서를 바꿈). 속도에 따라 피치가 올라감")]
        public SoundCue engineLoop = new();
        [Tooltip("바람 · 속도감 루프. 속도에 따라 커짐")] public SoundCue windLoop = new();
        [Tooltip("타이어 스키드 루프. 좌우로 꺾을 때")] public SoundCue tireSkidLoop = new();
        [Tooltip("모래 위 미끄러짐 루프. 서부 스테이지에서 타이어 스키드 대신")] public SoundCue sandSkidLoop = new();
        [Tooltip("가속 · RPM 상승. W를 누를 때")] public SoundCue accelerate = new();
        [Tooltip("드리프트. 빠르게 반대로 꺾을 때")] public SoundCue drift = new();
        [Tooltip("클랙슨 빵빵. Space / 출발 신호")] public SoundCue horn = new();
        [Tooltip("자폭. 연료가 다 떨어져 런이 끝날 때")] public SoundCue selfDestruct = new();

        [Header("03 충돌 · 파괴 (차가 장애물에 부딪힐 때)")]
        public SoundCue lightHit = new();
        public SoundCue heavyHit = new();

        [Header("04 바이옴 장애물 (맞은 장애물 종류에 따라)")]
        [Tooltip("도시 소품")] public SoundCue streetProps = new();
        [Tooltip("버려진 차량")] public SoundCue wreck = new();
        [Tooltip("나무 울타리 · 술통")] public SoundCue wood = new();
        [Tooltip("건초 · 선인장")] public SoundCue dryProps = new();
        [Tooltip("건물 벽 뚫림 (콘크리트 벽·부스·건물형 장애물)")] public SoundCue wallBreak = new();
        [Tooltip("마트 방송 · 바코드 삑 (마트 물건을 칠 때)")] public SoundCue checkoutScanner = new();
        [Tooltip("개찰구")] public SoundCue fareGate = new();
        [Tooltip("좀비 비명 · 신음")] public SoundCue zombieScream = new();
        [Tooltip("좀비 날아감 · 착지 (날아간 좀비가 떨어질 때)")] public SoundCue zombieLanding = new();
        [Tooltip("지하철 진입 (지하철 스테이지에 들어갈 때)")] public SoundCue subwayEntry = new();
        [Tooltip("열차 내부 주행 루프 (지하철 스테이지 동안)")] public SoundCue trainRideLoop = new();

        [Header("05 특수 스킬")]
        [Tooltip("미니건 연사 (한 발마다)")] public SoundCue minigunShot = new();
        [Tooltip("부스터 지속 루프")] public SoundCue boosterLoop = new();
        [Tooltip("톱날 회전 루프")] public SoundCue sawLoop = new();
        [Tooltip("TNT 폭발")] public SoundCue tntExplosion = new();
        [Tooltip("스킬 장착 (스킬트리에서 톱날·TNT·미니건 같은 능력 노드를 샀을 때)")] public SoundCue skillEquip = new();

        [Header("06 게이지 · 콤보 · 재화")]
        [Tooltip("콤보 증가. 콤보가 오를수록 피치가 올라감")] public SoundCue comboUp = new();
        [Tooltip("고철 · 골드 획득 (게임 중 재화가 늘 때 / 길 위 아이템)")] public SoundCue pickup = new();

        [Header("07 UI")]
        public SoundCue buttonClick = new();
        public SoundCue buttonHover = new();
        public SoundCue nodeClick = new();
        [Tooltip("노드 해금 (다음 노드가 열릴 때)")] public SoundCue nodeUnlock = new();
        [Tooltip("구매 실패 (돈 부족 / 잠긴 노드)")] public SoundCue buyFail = new();
        [Tooltip("업그레이드 구매 성공")] public SoundCue buySuccess = new();
        [Tooltip("시작 카운트다운 (3·2·1·GO)")] public SoundCue countdown = new();
        [Tooltip("결과 숫자 집계 (정산표 숫자가 굴러갈 때)")] public SoundCue resultCount = new();
    }
}
