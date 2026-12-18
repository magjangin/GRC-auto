[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> This is a translation of the Korean README.

# GRC AutoPlay

A MelonLoader mod for GUNVOLT RECORDS Cychronicle.

It aims to turn on the game's internal AutoPlay value automatically in play scenes, and to block results produced under AutoPlay from being saved as records, best scores or clears.

## Features

- Enables AutoPlay automatically when entering a play scene
- Disables AutoPlay automatically when leaving a play scene
- Keeps the AutoPlay value by hooking `setIsAutoPlay`
- Blocks saving of AutoPlay records by hooking result and save code
- Supports settings via MelonPreferences
- Works through runtime reflection without referencing UnityEngine directly

## Project structure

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

## Requirements

- GUNVOLT RECORDS Cychronicle
- A game folder with MelonLoader installed
- Visual Studio or MSBuild
- A .NET Framework 4.7.2 build environment

## Build preparation

You need to put `MelonLoader.dll` into the `GRC auto/lib/` folder before you can build.

Example location:

```text
<game folder>/MelonLoader/net472/MelonLoader.dll
```

`MelonLoader.dll` is not included in the repository. Use the DLL from your own installed game/mod environment.

## Build

Default Debug build:

```bat
build_mod.bat
```

Release build:

```bat
build_mod.bat Release
```

To specify the game installation path directly, pass it as the second argument.

```bat
build_mod.bat Release "H:\steam\steamapps\common\GUNVOLT RECORDS Cychronicle"
```

When the build succeeds, the generated `GRC auto.dll` is copied to the game's `Mods` folder.

## Settings

Settings are created in MelonLoader's `UserData/MelonPreferences.cfg`.

Section name:

```ini
[GRC_AutoPlay]
```

Main settings:

```ini
AutoEnableInAllowedScenes = true
AutoDisableOutsideAllowedScenes = true
AutoDesiredValue = true
EnableManualToggleKeys = false
BlockRecordsForAutoPlay = true
OnlyInPlayScenes = true
SceneNameKeywordsCsv = FairyMode,PlayMovie,Play
```

To use manual key controls, change `EnableManualToggleKeys` to `true`.

Default keys:

- `F7`: print a status log
- `F8`: toggle AutoPlay
- `F9`: turn AutoPlay on
- `F10`: turn AutoPlay off

## Notes

- This mod handles the game's internal implementation through reflection and hooking, so it may stop working after a game update.
- AutoPlay record blocking is a safety measure, but it is not guaranteed to cover every version and every result-saving path.
- Build outputs (`bin`, `obj`) and local DLLs (`MelonLoader.dll`) are not uploaded to the public repository.

## Reference documentation

- [`GRC 판정 조작모드-en/`](GRC%20판정%20조작모드-en/ANALYSIS.md) (judgment manipulation mod docs): analysis documents on AutoPlay result blocking
- [`GRC 커스텀 리드미-en/`](GRC%20커스텀%20리드미-en/README.md) (custom README docs): separate custom chart/BMS analysis documents
