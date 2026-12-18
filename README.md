[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

# GRC AutoPlay

GUNVOLT RECORDS Cychronicle용 MelonLoader 모드입니다.

플레이 씬에서 게임 내부의 AutoPlay 값을 자동으로 켜고, AutoPlay 상태에서 만들어진 결과가 기록/베스트/클리어 저장으로 이어지지 않도록 차단하는 것을 목표로 합니다.

## 주요 기능

- 플레이 씬 진입 시 AutoPlay 자동 활성화
- 플레이 씬을 벗어나면 AutoPlay 자동 해제
- `setIsAutoPlay` 후킹을 통한 AutoPlay 값 유지
- 결과/세이브 관련 후킹을 통한 AutoPlay 기록 저장 차단
- MelonPreferences 기반 설정 지원
- UnityEngine 직접 참조 없이 런타임 리플렉션으로 동작

## 프로젝트 구조

```text
GRC auto/
├─ GRC auto.sln
├─ build_mod.bat
├─ GRC auto/
│  ├─ GRC auto.csproj
│  ├─ AutoPlay/
│  │  ├─ AutoPlayMod.cs
│  │  ├─ AutoPlayController.cs
│  │  ├─ AutoPlayHook.cs
│  │  ├─ AutoPlayRecordBlockHook.cs
│  │  ├─ AutoPlayRuntime.cs
│  │  └─ UnityReflection.cs
│  └─ lib/
│     └─ PLACE_MELONLOADER_DLL_HERE.txt
├─ GRC 커스텀 리드미/
└─ GRC 판정 조작모드/
```

## 준비물

- GUNVOLT RECORDS Cychronicle
- MelonLoader가 설치된 게임 폴더
- Visual Studio 또는 MSBuild
- .NET Framework 4.7.2 빌드 환경

## 빌드 준비

`GRC auto/lib/` 폴더에 `MelonLoader.dll`을 넣어야 빌드할 수 있습니다.

예시 위치:

```text
<게임폴더>/MelonLoader/net472/MelonLoader.dll
```

저장소에는 `MelonLoader.dll`을 포함하지 않습니다. 각자 설치된 게임/모드 환경의 DLL을 사용하세요.

## 빌드

기본 Debug 빌드:

```bat
build_mod.bat
```

Release 빌드:

```bat
build_mod.bat Release
```

게임 설치 경로를 직접 지정하려면 두 번째 인자로 넘길 수 있습니다.

```bat
build_mod.bat Release "H:\steam\steamapps\common\GUNVOLT RECORDS Cychronicle"
```

빌드가 성공하면 생성된 `GRC auto.dll`을 게임의 `Mods` 폴더로 복사합니다.

## 설정

설정은 MelonLoader의 `UserData/MelonPreferences.cfg`에 생성됩니다.

섹션 이름:

```ini
[GRC_AutoPlay]
```

주요 설정:

```ini
AutoEnableInAllowedScenes = true
AutoDisableOutsideAllowedScenes = true
AutoDesiredValue = true
EnableManualToggleKeys = false
BlockRecordsForAutoPlay = true
OnlyInPlayScenes = true
SceneNameKeywordsCsv = FairyMode,PlayMovie,Play
```

수동 키 조작을 사용하려면 `EnableManualToggleKeys`를 `true`로 바꿉니다.

기본 키:

- `F7`: 상태 로그 출력
- `F8`: AutoPlay 토글
- `F9`: AutoPlay 켜기
- `F10`: AutoPlay 끄기

## 주의

- 이 모드는 게임 내부 구현을 리플렉션과 후킹으로 다루므로, 게임 업데이트에 따라 동작하지 않을 수 있습니다.
- AutoPlay 기록 차단은 안전장치지만, 모든 버전과 모든 결과 저장 경로를 보장하지는 않습니다.
- 공개 저장소에는 빌드 산출물(`bin`, `obj`)과 로컬 DLL(`MelonLoader.dll`)을 올리지 않습니다.

## 참고 문서

- [`GRC 판정 조작모드/`](GRC%20판정%20조작모드/ANALYSIS.md): AutoPlay 결과 차단 관련 분석 문서
- [`GRC 커스텀 리드미/`](GRC%20커스텀%20리드미/README.md): 별도 커스텀 차트/BMS 분석 문서
