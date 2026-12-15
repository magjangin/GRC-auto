# GRC auto (AGENTS.md)

GUNVOLT RECORDS Cychronicle용 MelonLoader 오토플레이 모드(`v4.7.2` 구형 csproj, Harmony 수동 후킹).
플레이 씬에서 `setIsAutoPlay`를 켜고 오토 결과가 기록·베스트·클리어 저장으로 이어지지 않게 결과·저장 훅을 차단한다.
대상 게임은 Unity `2021.3.31f1` / Mono x64 (AppID `2585040`, Steam Build ID `13530823` 실측, MelonLoader `0.7.3.0 (net6)`), 2026-11-15 기준 인게임 재검증은 미실시 상태다.

## 핵심 불변 규칙 (Always-On Invariants)

1. **버전(Build ID) 선확인:** `AutoUpdateBehavior=0`이고 `.acf`가 읽기 전용이 아니므로 작업 전 `.acf`의 `buildid`가 `13530823`과 같은지 먼저 비교하고, 다르면 훅 시그니처부터 다시 점검한다.
2. **오토 결과 저장 차단:** `setIsAutoPlay` 활성화 시 `RequestSave`·`ResultAnim`·`ResultInitialize` 훅으로 기록·베스트·클리어 저장 경로를 반드시 차단한다.
3. **초기화 지연·시그니처 폴백 유지:** 초기화 시점에 타입이 없을 수 있으므로 씬 진입 후 및 주기적 후킹 재시도(로그 스팸 방지), 메서드 우선/필드 강제 폴백, 락 상태 강제 유지 루틴을 유지한다.
4. **디컴파일 경로 준수:** 폴더 내 디컴파일본은 없으며, Mono 분석은 `ilspycmd`로 `<Game>_Data\Managed\Assembly-CSharp.dll`을 확인한다.
5. **GitHub 릴리스 DLL 단일 첨부:** GitHub 릴리스 배포 시 zip으로 묶지 말고 빌드된 `.dll` 파일 자체를 개별 릴리스 에셋으로 업로드한다(2026-12-01 사용자 지시).
6. **인게임 미확인 항목 갱신:** 인게임 동작 검증 후 `docs/handover/`의 **미확인** 표시 항목을 실제 확인 결과로 갱신한다.

## 빌드 · 테스트 · 실행

- **솔루션 / 프로젝트:** `GRC auto.sln`, `GRC auto\GRC auto.csproj` (`v4.7.2` 구형 csproj → Visual Studio MSBuild 필요)
- **빌드 명령:** `msbuild "GRC auto\GRC auto.csproj" /p:Configuration=Release`
- **빌드 및 자동 배포:** `build_mod.bat` (내부에 `Mods\` 복사 포함)
- **배포 경로:** `H:\steam\steamapps\common\GUNVOLT RECORDS Cychronicle\Mods\`
- **참조 어셈블리:** `H:\steam\steamapps\common\GUNVOLT RECORDS Cychronicle\GUNVOLT_RECORDS_Cychronicle_Data\Managed\`

## 상세 문서 라우팅 (docs/handover/)

| 문서 | 다루는 내용 |
| --- | --- |
| [environment-and-build.md](docs/handover/environment-and-build.md) | 프로젝트 개요, 기존 문서 목록, AppID/Build ID, Mono·MelonLoader 환경, 빌드·릴리스 규칙 |
| [architecture-and-rationale.md](docs/handover/architecture-and-rationale.md) | 코드 주석 및 기존 문서 기반 설계 의도·폴백 우회 사유 13건 |
| [hooks-and-pipeline.md](docs/handover/hooks-and-pipeline.md) | MelonInfo 특성, 수동 Harmony 패치 대상 6건, 주요 C# 소스 파일 목록 |
| [dead-ends.md](docs/handover/dead-ends.md) | 실패·예외·재시도·강제 폴백 관련 주의 지점(Dead Ends) 12건 |
| [README.md](README.md) | 저장소 한국어 프로젝트 개요 |
| [GRC 커스텀 리드미/README.md](GRC%20커스텀%20리드미/README.md) | 게임 아키텍처·BMS 파싱·BGM/BGA·종료 로직 분석 문서 모음 |
| [GRC 판정 조작모드/ANALYSIS.md](GRC%20판정%20조작모드/ANALYSIS.md) | 판정 조작 모드 분석 문서 |
