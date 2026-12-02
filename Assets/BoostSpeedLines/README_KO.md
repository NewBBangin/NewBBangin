# 부스터 외곽 속도선 / Boost Speed Lines

중앙 시야는 비우고 외곽에만 하늘색 속도선이 지나가는 Unity ParticleSystem 이펙트입니다.
v2: 선 길이 약 1.6배, 두께 약 1.8배. 직선으로 좁아지는 뾰족한 끝과 선명한 중심부를 적용했습니다.
FOV를 바꿔도 화면의 외곽 위치를 유지합니다. FOV, 차량 속도, 사운드는 바꾸지 않습니다.

## 기존 버전에서 업데이트
1. 새 unitypackage를 같은 프로젝트에 다시 Import합니다. GUID를 유지해 기존 스크립트/셰이더를 갱신합니다.
2. Play 모드를 끄고, 카메라 아래 기존 BoostSpeedLines 오브젝트를 선택합니다.
3. Inspector의 Apply Larger / Sharper Look 버튼을 누르고 씬을 저장하세요.
   기존 씬/프리팹의 직렬화된 크기 값은 코드 기본값을 바꿔도 유지되므로 이 단계가 필요합니다.
   버튼은 길이/두께/불투명도만 바꾸며 Feel 연결, 카메라 참조, 색상 RGB, 강도, 중앙 보호 범위는 유지합니다.
   씬 인스턴스에서 누르면 그 인스턴스에 적용됩니다. 모든 인스턴스를 바꾸려면 Generated 프리팹을 열어 적용하세요.

## 설치 (둘 중 하나)
1. BoostSpeedLines.unitypackage를 Unity에서 열어 Import합니다.
   또는 ZIP의 Assets/BoostSpeedLines 폴더를 프로젝트 Assets 안으로 복사합니다.
2. 컴파일이 끝나면 Hierarchy에서 Camera 컴포넌트가 있는 실제 Main Camera를 선택합니다.
3. Tools > Boost Speed Lines > Attach to Selected Camera를 누릅니다.
4. 카메라 아래에 BoostSpeedLines가 생깁니다. 씬을 저장하세요.
5. Unity Play 모드에서 BoostSpeedLines를 선택하고 Inspector 아래
   Preview boost (3 seconds)를 누릅니다.

설치 메뉴는 Generated 폴더에 머티리얼, 메시, ParticleSystem 프리팹을 저장하고 카메라 참조를 연결합니다.
프리팹만 직접 드래그했다면 Target Camera를 직접 지정해야 합니다.
이펙트와 카메라 계층의 Scale은 (1, 1, 1)을 사용하세요.

## Feel에 연결
Feel 설치가 없어도 컴파일 및 테스트할 수 있습니다. Feel이 있다면:

### 지속 시간이 정해진 부스트 (예: 3초)
- 부스트용 MMF Player에 Events > Unity Events 피드백을 추가합니다.
- 그 피드백의 재생 이벤트(On Play)에 카메라 아래 BoostSpeedLines 오브젝트를 드래그합니다.
- BoostSpeedLinesEffect > PlayBoostForSeconds(float)를 선택하고 3을 입력합니다.
- FOV 피드백과 함께 시작하려면 MMF Player를 Parallel로 두세요.

### 취소/연장이 가능한 부스트
- 실제 부스트 시작 이벤트에 BoostSpeedLinesEffect.PlayBoost()를 연결합니다.
- 실제 부스트 종료 이벤트에 BoostSpeedLinesEffect.StopBoost()를 연결합니다.
- 매 프레임 호출할 필요는 없습니다. 종료 후 약 0.24초 동안 부드럽게 사라집니다.
- ParticleSystem을 직접 Play하거나 Feel Particles Play로 연결하지 마세요.
  화면 외곽 배치는 컨트롤러가 생성/갱신하므로 위의 메서드를 호출해야 합니다.

코드에서 연결할 때는 기존 부스트 컴포넌트에:
```csharp
using BoostSpeedLines;
// 클래스 내부, Inspector에 연결:
[SerializeField] private BoostSpeedLinesEffect speedLines;
// 실제 부스트 시작/종료 지점:
speedLines.PlayBoost();
speedLines.StopBoost();
```
위 두 호출은 각자의 시작/종료 함수에 나누어 넣습니다.

## 기본 느낌 및 조절
| Inspector 항목 | 기본값 | 조절 방법 |
|---|---:|---|
| Intensity | 0.65 | 약하게 0.45 / 조금 강하게 0.8 |
| Emission Rate | 52 | 실제 발생량은 Intensity가 곱해짐 |
| Clear Center | 0.70 | 중앙 가로/세로 70% 영역을 비움 |
| Line Length | 0.11 ~ 0.24 | 기존보다 약 1.6배 길게 |
| Line Width | 0.003 ~ 0.0055 | 1080p 기준 약 3.2 ~ 5.9 px |
| Lifetime | 0.22 ~ 0.38초 | 짧고 가볍게 스쳐 지나감 |
| Fade In / Out | 0.12 / 0.24초 | 등장과 종료의 부드러움 |

기본 동시 파티클은 대략 10개 안팎이며 최대 48개로 제한합니다.
좌우 쪽에 70%, 위아래에 30%를 분산하고 연속 섬광이나 화면 전체 발광은 사용하지 않습니다.
씬에 따라 너무 흐리면 Intensity를 먼저 0.75 정도로 올려보세요.
셰이더는 작은 선 영역에만 additive로 합성하고 중앙에 선을 만들지 않습니다.

## 호환 및 검증 범위
- 일반 3D 카메라 / Built-in 및 URP용 unlit 셰이더 구성. 외부 텍스처와 패키지 의존성이 없습니다.
- Unity 6.0 및 6.3의 실제 UnityEngine/UnityEditor 어셈블리로 C# 컴파일을 확인했습니다.
- 이 환경에서 Unity Licensing Client 연결 실패로 에디터 실행 및 GPU 셰이더 렌더링은 확인하지 못했습니다.
  Built-in/URP 실제 렌더링, HDRP, XR, 여러 카메라 구성은 사용 프로젝트에서 확인해야 합니다.
- preview.gif는 동작/강도를 설명하는 시뮬레이션입니다. Unity 캡처가 아닙니다.
- 픽셀 밝기, 안티앨리어싱, 후처리는 사용 프로젝트에서 다르게 보일 수 있습니다.
- 기본 Use Unscaled Time은 꺼져 있어서 일시정지/히트스톱 때 효과도 멈춥니다.
- 여러 카메라가 있다면 이 오브젝트를 별도 레이어에 두고 원하지 않는 카메라의 Culling Mask에서 제외하세요.
- 기존 FOV 스크립트/Feel 설정을 수정하지 않습니다.

## 문제 확인
- 아무것도 안 보임: Play 모드인지, Preview boost 버튼을 눌렀는지, Target Camera/Particles가 연결됐는지 확인합니다.
- 핑크색: 셰이더가 임포트되었는지, 현재 렌더 파이프라인과 셰이더 오류를 확인합니다.
- HUD까지 밝아짐: Screen Space Overlay Canvas는 일반적으로 카메라 효과 위에 그려집니다.
  Camera/World Space UI를 사용하면 렌더 순서에 따라 달라질 수 있습니다.
- 에디터 행동 검사: Tools > Boost Speed Lines > Run Behavioral Checks.
  유휴/종료/일정시간 종료, 9가지 FOV·화면 비율에서 중앙 보호와 파티클 수를 검사합니다.

## 참고 문서
- https://docs.unity3d.com/6000.0/Documentation/ScriptReference/ParticleSystem.SetParticles.html
- https://feel-docs.moremountains.com/list_mmfeedbacks.html

직접 만든 코드와 셰이더이며 카트라이더 리소스를 포함하지 않습니다.
프로젝트에서 자유롭게 수정해 사용하셔도 됩니다.
