# 환경 · 버전 · 빌드 · 배포 가이드

> 작성일: 2026-11-15. 폴더의 코드·프로젝트 파일·기존 문서와 실제 게임 설치 폴더(Steam `.acf`, `UnityPlayer.dll`, `MelonLoader.dll`)를 읽어 정리했다.
> 작성 시점에 인게임 재검증은 하지 않았다. **"실측"** 표시는 디스크에서 직접 읽은 값, **"미확인"**은 다음 세션에서 확인할 항목이다.

## 프로젝트 개요

- **무엇인가:** GUNVOLT RECORDS Cychronicle 오토플레이 모드. 플레이 씬에서 `setIsAutoPlay`를 켜고, 오토 결과가 기록/베스트/클리어 저장으로 이어지지 않게 결과·저장 훅을 차단.
- **종류:** 게임 모드
- **최근 수정일(파일 기준):** 2026-11-05
- **git 원격:** `H:\local-repos\GRC`
- **최근 커밋:**
  - `37a39f9 Add GitHub Sponsors funding configuration`
  - `8b59d22 Add Korean project README`
  - `f5522d9 Initial import`

## 먼저 읽을 기존 문서

- [GRC 커스텀 리드미\BGM_BGA_관리_시스템.md](../../GRC%20커스텀%20리드미/BGM_BGA_관리_시스템.md)
- [GRC 커스텀 리드미\BMS_파싱_및_변환_로직_가이드.md](../../GRC%20커스텀%20리드미/BMS_파싱_및_변환_로직_가이드.md)
- [GRC 커스텀 리드미\README.md](../../GRC%20커스텀%20리드미/README.md)
- [GRC 커스텀 리드미\게임_아키텍처_개요.md](../../GRC%20커스텀%20리드미/게임_아키텍처_개요.md)
- [GRC 커스텀 리드미\게임_종료_로직.md](../../GRC%20커스텀%20리드미/게임_종료_로직.md)
- [GRC 커스텀 리드미\게임_종료_시간_조정_가이드.md](../../GRC%20커스텀%20리드미/게임_종료_시간_조정_가이드.md)
- [GRC 커스텀 리드미\게임_코드_분석.md](../../GRC%20커스텀%20리드미/게임_코드_분석.md)
- [GRC 커스텀 리드미\게임_클래스_구조.md](../../GRC%20커스텀%20리드미/게임_클래스_구조.md)
- [GRC 커스텀 리드미\게임_플로우_및_메서드.md](../../GRC%20커스텀%20리드미/게임_플로우_및_메서드.md)
- [GRC 커스텀 리드미\코드_리뷰_및_비유.md](../../GRC%20커스텀%20리드미/코드_리뷰_및_비유.md)
- [GRC 커스텀 리드미\홀드_노트_처리_가이드.md](../../GRC%20커스텀%20리드미/홀드_노트_처리_가이드.md)
- [GRC 판정 조작모드\ANALYSIS.md](../../GRC%20판정%20조작모드/ANALYSIS.md)

## 게임 버전 및 고정 여부

| 게임 | 설치 경로 | AppID | Steam Build ID (실측) | AutoUpdateBehavior | .acf 읽기 전용 |
| --- | --- | --- | --- | --- | --- |
| GUNVOLT RECORDS Cychronicle | `H:\steam\steamapps\common\GUNVOLT RECORDS Cychronicle` | 2585040 | **13530823** | 0 | 아니오 |

- **고정 여부:** 고정 안 됨 — `AutoUpdateBehavior`가 `0`(항상 자동 업데이트)이고 `.acf`가 읽기 전용이 아니면 스팀이 게임을 업데이트할 수 있다. 업데이트되면 위 Build ID와 달라지므로 먼저 Build ID를 비교할 것.
- **DepotDownloader 다운그레이드:** 이 폴더에서 다운그레이드 기록은 찾지 못했다(**미확인**). 버전을 고정하려면 DepotDownloader로 위 Build ID의 매니페스트를 받아 두고, `.acf`를 읽기 전용으로 바꿔 업데이트를 막는다.

## 런타임 백엔드 및 디컴파일 경로

- **GUNVOLT RECORDS Cychronicle:** Unity / **Mono** / Unity `2021.3.31f1` / x64 (실측)
  - 설치된 MelonLoader: `0.7.3.0 (net6)` (실측)
  - 참조 어셈블리: `H:\steam\steamapps\common\GUNVOLT RECORDS Cychronicle\GUNVOLT_RECORDS_Cychronicle_Data\Managed\`
- 모드/앱 프로젝트 `GRC auto\GRC auto.csproj` 타깃 프레임워크: `v4.7.2` (구형 csproj)
- 디컴파일본은 이 폴더에 없다. Mono는 `ilspycmd`로 `<Game>_Data/Managed/Assembly-CSharp.dll`을, Il2Cpp는 `MelonLoader/Il2CppAssemblies/`를 SignatureDumper로 덤프해서 본다.

## 빌드 명령 및 배포 경로

- 솔루션: `GRC auto.sln`
- `GRC auto\GRC auto.csproj` (구형 csproj → Visual Studio MSBuild 필요):
  ```powershell
  msbuild "GRC auto\GRC auto.csproj" /p:Configuration=Release
  ```
- 빌드/배포 스크립트: `build_mod.bat`
- 배포는 스크립트가 처리한다: `build_mod.bat` (내용에 Mods 경로 복사 포함)
- 배포 위치: `H:\steam\steamapps\common\GUNVOLT RECORDS Cychronicle\Mods\`

## GitHub 릴리스 배포 규칙

- **GitHub 릴리스에 배포할 때는 빌드된 `.dll` 파일 자체를 릴리스 에셋으로 올린다.** zip으로 묶어 올리지 않는다.
- 여러 DLL이 필요하면 각 `.dll`을 개별 에셋으로 첨부한다. (2026-12-01 사용자 지시)

## 다음 작업자 체크리스트

- 작업 전 위 게임 버전 표의 Build ID(`13530823`)와 현재 설치본 `.acf`의 `buildid`를 비교한다. 다르면 훅 대상 시그니처부터 다시 확인한다.
- 인게임 동작을 확인하면 [architecture-and-rationale.md](architecture-and-rationale.md) 및 [dead-ends.md](dead-ends.md) 관련 **미확인** 항목을 실제 내용으로 바꾼다.
