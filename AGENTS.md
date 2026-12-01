# GRC auto — 인수인계 문서 (AGENTS.md)

> 작성일 2026-11-15. 폴더의 코드·프로젝트 파일·기존 문서와 실제 게임 설치 폴더(Steam `.acf`, `UnityPlayer.dll`, `MelonLoader.dll`)를 읽어 정리했다.
> 이 문서 작성 시점에 인게임 재검증은 하지 않았다. **"실측"** 표시는 디스크에서 직접 읽은 값, **"미확인"**은 다음 세션에서 확인할 항목이다.

## 0. 프로젝트 개요

- **무엇인가:** GUNVOLT RECORDS Cychronicle 오토플레이 모드. 플레이 씬에서 `setIsAutoPlay`를 켜고, 오토 결과가 기록/베스트/클리어 저장으로 이어지지 않게 결과·저장 훅을 차단.
- **종류:** 게임 모드
- **최근 수정일(파일 기준):** 2026-11-05
- **git 원격:** `H:\local-repos\GRC`
- **최근 커밋:**
  - `37a39f9 Add GitHub Sponsors funding configuration`
  - `8b59d22 Add Korean project README`
  - `f5522d9 Initial import`
- **먼저 읽을 기존 문서:**
  - [GRC 커스텀 리드미\BGM_BGA_관리_시스템.md](GRC%20커스텀%20리드미/BGM_BGA_관리_시스템.md)
  - [GRC 커스텀 리드미\BMS_파싱_및_변환_로직_가이드.md](GRC%20커스텀%20리드미/BMS_파싱_및_변환_로직_가이드.md)
  - [GRC 커스텀 리드미\README.md](GRC%20커스텀%20리드미/README.md)
  - [GRC 커스텀 리드미\게임_아키텍처_개요.md](GRC%20커스텀%20리드미/게임_아키텍처_개요.md)
  - [GRC 커스텀 리드미\게임_종료_로직.md](GRC%20커스텀%20리드미/게임_종료_로직.md)
  - [GRC 커스텀 리드미\게임_종료_시간_조정_가이드.md](GRC%20커스텀%20리드미/게임_종료_시간_조정_가이드.md)
  - [GRC 커스텀 리드미\게임_코드_분석.md](GRC%20커스텀%20리드미/게임_코드_분석.md)
  - [GRC 커스텀 리드미\게임_클래스_구조.md](GRC%20커스텀%20리드미/게임_클래스_구조.md)
  - [GRC 커스텀 리드미\게임_플로우_및_메서드.md](GRC%20커스텀%20리드미/게임_플로우_및_메서드.md)
  - [GRC 커스텀 리드미\코드_리뷰_및_비유.md](GRC%20커스텀%20리드미/코드_리뷰_및_비유.md)
  - [GRC 커스텀 리드미\홀드_노트_처리_가이드.md](GRC%20커스텀%20리드미/홀드_노트_처리_가이드.md)
  - [GRC 판정 조작모드\ANALYSIS.md](GRC%20판정%20조작모드/ANALYSIS.md)

## 1. 게임 버전 및 고정 여부

| 게임 | 설치 경로 | AppID | Steam Build ID (실측) | AutoUpdateBehavior | .acf 읽기 전용 |
| --- | --- | --- | --- | --- | --- |
| GUNVOLT RECORDS Cychronicle | `H:\steam\steamapps\common\GUNVOLT RECORDS Cychronicle` | 2585040 | **13530823** | 0 | 아니오 |

- **고정 여부:** 고정 안 됨 — `AutoUpdateBehavior`가 `0`(항상 자동 업데이트)이고 `.acf`가 읽기 전용이 아니면 스팀이 게임을 업데이트할 수 있다. 업데이트되면 위 Build ID와 달라지므로 먼저 Build ID를 비교할 것.
- **DepotDownloader 다운그레이드:** 이 폴더에서 다운그레이드 기록은 찾지 못했다(**미확인**). 버전을 고정하려면 DepotDownloader로 위 Build ID의 매니페스트를 받아 두고, `.acf`를 읽기 전용으로 바꿔 업데이트를 막는다.

## 2. 런타임 백엔드 및 디컴파일 경로

- **GUNVOLT RECORDS Cychronicle:** Unity / **Mono** / Unity `2021.3.31f1` / x64 (실측)
  - 설치된 MelonLoader: `0.7.3.0 (net6)` (실측)
  - 참조 어셈블리: `H:\steam\steamapps\common\GUNVOLT RECORDS Cychronicle\GUNVOLT_RECORDS_Cychronicle_Data\Managed\`
- 모드/앱 프로젝트 `GRC auto\GRC auto.csproj` 타깃 프레임워크: `v4.7.2` (구형 csproj)
- 디컴파일본은 이 폴더에 없다. Mono는 `ilspycmd`로 `<Game>_Data/Managed/Assembly-CSharp.dll`을, Il2Cpp는 `MelonLoader/Il2CppAssemblies/`를 SignatureDumper로 덤프해서 본다.

## 3. 설계 의도와 우회 사유 (Rationale)

코드 주석과 기존 문서에서 작성자가 남긴 의도·주의 문장을 그대로 옮겼다(파일:줄).

- `GRC 커스텀 리드미\BGM_BGA_관리_시스템.md:193` — 핵심 메서드**: 실제 프리뷰 BGM이 변경되는 시점
- `GRC 커스텀 리드미\BGM_BGA_관리_시스템.md:254` — 핵심 메서드**: 커스텀 차트 감지 및 아트워크/BGM 로드에 사용
- `GRC 커스텀 리드미\BGM_BGA_관리_시스템.md:332` — [게임 클래스 구조](게임_클래스_구조.md): 핵심 클래스 및 데이터 구조 상세 설명
- `GRC 커스텀 리드미\BMS_파싱_및_변환_로직_가이드.md:50` — NoteDirection 열거형
- `GRC 커스텀 리드미\BMS_파싱_및_변환_로직_가이드.md:125` — 게임 노트 변환 (BmsNoteConverter)
- `GRC 커스텀 리드미\BMS_파싱_및_변환_로직_가이드.md:135` — 각 노트를 `NoteCreateData`로 변환
- `GRC 커스텀 리드미\BMS_파싱_및_변환_로직_가이드.md:140` — `HoldNoteProcessor.ProcessHoldEndNotes()` 호출
- `GRC 커스텀 리드미\BMS_파싱_및_변환_로직_가이드.md:144` — `FairyNoteProcessor.ProcessFairyEndNotes()` 호출
- `GRC auto\AutoPlay\AutoPlayHook.cs:141` — 혹시 시그니처가 다른 경우를 대비한 fallback:
- `GRC auto\AutoPlay\AutoPlayMod.cs:130` — 폴백(옵션): ActiveScene을 직접 읽어서 동기화
- `GRC auto\AutoPlay\AutoPlayMod.cs:152` — 폴백(옵션): ActiveScene을 직접 읽어서 씬 변경을 감지/기록
- `GRC auto\AutoPlay\AutoPlayMod.cs:171` — Fallback: Harmony 후킹이 안 돼도 락이 켜져 있으면 주기적으로 AutoPlay를 강제 유지
- `GRC auto\AutoPlay\AutoPlayRuntime.cs:135` — hookEnabled와 무관하게 "사용자가 락을 켰는지"만 확인 (fallback 강제 유지용)

## 4. 핵심 훅 시그니처와 주입 파이프라인

- **Melon 특성:**
  - `"INTI CREATES", "GUNVOLT RECORDS Cychronicle"`
  - `typeof(GRC_auto.AutoPlay.AutoPlayMod), "GRC AutoPlay", "0.1.0", "GRC-auto"`
- **Harmony 대상(소스에서 수집):**
  - `Manual: AutoPlayHooknameof(SetIsAutoPlayBool_Prefix), BindingFlags.NonPublic | BindingFlags.Static)`
  - `Manual: AutoPlayHooknameof(SetIsAutoPlayNoArgs_Prefix), BindingFlags.NonPublic | BindingFlags.Static)`
  - `Manual: AutoPlayRecordBlockHooknameof(RequestSave_Prefix), BindingFlags.NonPublic | BindingFlags.Static)`
  - `Manual: AutoPlayRecordBlockHooknameof(ResultAnim_Prefix), BindingFlags.NonPublic | BindingFlags.Static)`
  - `Manual: AutoPlayRecordBlockHooknameof(ResultInitialize_Postfix), BindingFlags.NonPublic | BindingFlags.Static)`
  - `Manual: AutoPlayRecordBlockHooknameof(ResultInitialize_Prefix), BindingFlags.NonPublic | BindingFlags.Static)`
- **주요 소스 파일(큰 순):**
  - `GRC auto\AutoPlay\AutoPlayMod.cs`
  - `GRC auto\AutoPlay\AutoPlayRecordBlockHook.cs`
  - `GRC auto\AutoPlay\AutoPlayHook.cs`
  - `GRC auto\AutoPlay\AutoPlayRuntime.cs`
  - `GRC auto\AutoPlay\UnityReflection.cs`
  - `GRC auto\AutoPlay\AutoPlayController.cs`
  - `GRC auto\Properties\AssemblyInfo.cs`
  - `GRC auto\Class1.cs`

## 5. 시도했다가 실패한 것들 (Dead Ends)

코드 주석과 기존 문서에서 실패·크래시·금지 관련 문장을 그대로 옮겼다(파일:줄). 같은 방법을 다시 시도하기 전에 해당 위치를 읽을 것.

- `GRC 커스텀 리드미\BGM_BGA_관리_시스템.md:115` — 실패 시: 모든 AudioSource 검색하여 최적의 소스 선택 (이름, 재생 상태, 클립 존재 여부로 점수화)
- `GRC 커스텀 리드미\BGM_BGA_관리_시스템.md:235` — DontDestroyOnLoad**: 씬 전환 시에도 유지 (플레이 씬 진입 시 수동 정리)
- `GRC 커스텀 리드미\BGM_BGA_관리_시스템.md:236` — 루프 재생**: 무한 반복 재생
- `GRC 커스텀 리드미\BMS_파싱_및_변환_로직_가이드.md:387` — BPM 파싱 실패: 기본값 120 BPM 사용
- `GRC 커스텀 리드미\BMS_파싱_및_변환_로직_가이드.md:390` — 노트 변환 실패: 해당 노트 건너뛰고 계속 진행
- `GRC 커스텀 리드미\BMS_파싱_및_변환_로직_가이드.md:391` — 끝 노트 매칭 실패: 경고 로그 출력
- `GRC 커스텀 리드미\BMS_파싱_및_변환_로직_가이드.md:392` — Reflection 실패: 기본값 사용 또는 건너뛰기
- `GRC 커스텀 리드미\BMS_파싱_및_변환_로직_가이드.md:396` — 에러 발생 시 상세 스택 트레이스
- `GRC auto\AutoPlay\AutoPlayMod.cs:140` — 초기화 시점에 타입이 아직 없어서 후킹이 실패했을 수 있으니, 씬 진입 후에도 재시도
- `GRC auto\AutoPlay\AutoPlayMod.cs:168` — 후킹이 초기화 때 실패했으면 주기적으로 재시도 (로그 스팸 방지)
- `GRC auto\AutoPlay\AutoPlayMod.cs:283` — 가능한 경우 메서드로 우선 적용, 실패하면 필드 강제
- `GRC auto\AutoPlay\AutoPlayMod.cs:381` — 상태 확인 시점에는(사용자 요청) 후킹 설치도 강제로 재시도하고, 실패 원인을 로그로 남깁니다.

## 6. 빌드 명령 및 배포 경로

- 솔루션: `GRC auto.sln`
- `GRC auto\GRC auto.csproj` (구형 csproj → Visual Studio MSBuild 필요):
  ```powershell
  msbuild "GRC auto\GRC auto.csproj" /p:Configuration=Release
  ```
- 빌드/배포 스크립트: `build_mod.bat`
- 배포는 스크립트가 처리한다: `build_mod.bat` (내용에 Mods 경로 복사 포함)
- 배포 위치: `H:\steam\steamapps\common\GUNVOLT RECORDS Cychronicle\Mods\`

## 7. 다음 작업자에게

- 작업 전 1절의 Build ID와 현재 설치본 `.acf`의 `buildid`를 비교한다. 다르면 훅 대상 시그니처부터 다시 확인한다.
- 인게임 동작을 확인하면 3·5절의 **미확인** 항목을 실제 내용으로 바꾼다.

## GitHub 릴리스 배포 규칙

- **GitHub 릴리스에 배포할 때는 빌드된 `.dll` 파일 자체를 릴리스 에셋으로 올린다.** zip으로 묶어 올리지 않는다.
- 여러 DLL이 필요하면 각 `.dll`을 개별 에셋으로 첨부한다. (2026-12-01 사용자 지시)
