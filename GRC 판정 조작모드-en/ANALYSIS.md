[한국어](../GRC%20판정%20조작모드/ANALYSIS.md) · [English](../GRC%20판정%20조작모드-en/ANALYSIS.md) · [日本語](../GRC%20판정%20조작모드-ja/ANALYSIS.md) · [简体中文](../GRC%20판정%20조작모드-zh-CN/ANALYSIS.md)

> This is a translation of the Korean document.

# GRC judge Analysis Document

This document provides a **code-level detailed analysis** of the internal workings of the `GRC judge` mod.

## 1) Mod Overview

- **Platform / Loader**: MelonLoader
- **Patching Framework**: Harmony
- **Target Game**: `INTI CREATES / GUNVOLT RECORDS Cychronicle`
- **Core Objectives**
  - Hook the game's "judgment handling" path to observe judgment data (collect statistics)
  - When needed, force judgment results to a specific value (default: `Perfect`)

## 2) Entry Point and Initialization Flow

### 2.1 MelonLoader Entry

- Assembly attributes:
  - `MelonInfo` and `MelonGame` are declared in `Properties/AssemblyInfo.cs` so the loader matches the mod to the game.

### 2.2 Initialization: `GRCJudgeMod.OnInitializeMelon()`

What initialization performs:

- Creates MelonPreferences configuration
  - Category: `GRCJudge`
  - Entry: `debugmod` (`bool`)
- Creates Harmony instance: `"GRC.judge"`
- Starts a **coroutine waiting for the game assembly (`Assembly-CSharp`) to load**
- **Automatically enables judgment manipulation**
  - Calls `ForceAllPerfect()` → internally calls `JudgeHooks.SetJudgeManipulation(true, JudgeGrade.Perfect)`

Key takeaway:

- This mod does not merely "observe"—at initialization time, **substitution (forcing `Perfect`) is turned on by default**.

## 3) Hooking (Patch) Points

### 3.1 Target Assembly

- Searches `AppDomain.CurrentDomain.GetAssemblies()` for the assembly named `Assembly-CSharp`.

### 3.2 Target Type / Method

- Type: `IntiCreates.cNotecWorkBase`
- Method: `onJudgeMent` (instance, searches both `public` and `non-public`)

Patching setup:

- Prefix: `JudgeHooks.OnJudgeMentPrefix`
- Postfix: `JudgeHooks.OnJudgeMentPostfix`

Design intent:

- `onJudgeMent` is very likely at the center of note judgment processing,
- Assuming `OnJudgeParam` (or a similar struct/class) is passed as an argument, it manipulates and observes that parameter.

## 4) Judgment Manipulation (Force Perfect) Mechanism

### 4.1 Manipulation Switches

- Static state inside `JudgeHooks`:
  - `enableJudgeManipulation` (`bool`)
  - `forcedJudgeGrade` (`JudgeGrade?`)

Configuration API:

- `JudgeHooks.SetJudgeManipulation(bool enable, JudgeGrade? forcedGrade = null)`

### 4.2 Exclusion from Manipulation: Skipping `num` Judgments

Judgment manipulation is not applied to every judgment.

- If `IsNumJudgment(onJudgeParam, onJudgeParamType)` returns `true`, manipulation and monitoring are skipped.
- The implementation inspects candidate fields/properties on `OnJudgeParam` to check whether the string contains `NUM`:
  - `noteType`, `noteTypeId`, `type` variants (including casing/underscore variations)

Meaning (inferred):

- Certain cases such as "number notes / number judgments" appear to be processed under a different system from normal judgments and are excluded as exceptions.

### 4.3 Prefix Manipulation: `OnJudgeMentPrefix`

Strategy:

1. Finds an argument in `__args` that looks like `OnJudgeParam`.
   - Condition: `Name == "OnJudgeParam"`, `FullName` contains `"OnJudgeParam"`, or `Name` contains both `"Judge"` and `"Param"`
2. Returns immediately if it is a `num` judgment
3. Broadly searches fields/properties inside `OnJudgeParam` that represent the "judgment type/result" and injects the forced judgment value.

Candidate names (fields/properties):

- `judgeType`, `type`, `result`, `judge`, `grade`, `judgeGrade`, `judgeResult`, and similar variations

Injection method:

- If the target is an **Enum**:
  - Finds and assigns an enum value matching (exact or substring) the forced grade string (e.g., `PERFECT`)
  - Broadens matching to patterns like `JUDGE_PERFECT`, `TYPE_PERFECT`, `E_PERFECT`, etc.
- If the target is an **int**:
  - Injects via internal integer mapping:
    - `Perfect=0`, `Great=1`, `Good=2`, `Miss=3`

Meaning:

- Because the game's internal judgment enum/integer representation may not match the project's `JudgeGrade` verbatim,
  - It attempts forced judgment with a three-layer defense: "name matching" + "partial matching" + "integer mapping".

### 4.4 Postfix Manipulation: `OnJudgeMentPostfix`

Postfix also does two things:

- **(A) Fallback re-manipulation**: In case Prefix failed, scans all enum fields on `OnJudgeParam` again for an enum value similar to `PERFECT` (or the forced grade) and sets it
- **(B) Monitoring**: Extracts the judgment grade from `OnJudgeParam.judgeType` and accumulates it into statistics

## 5) Judgment Monitoring (Statistics Accumulation) Structure

### 5.1 Data Model

- `JudgeGrade` (`Perfect/Great/Good/Miss`)
- `JudgeResult`
  - `Grade`
  - `TimeDifference` (difference in samples, absolute value)
  - `IsEarly` (whether hit early)
- `JudgeStatistics`
  - `Dictionary<JudgeGrade, int> counts`
  - `AddJudge`, `GetCount`, `GetTotalCount`
  - `GetAccuracy()` = `(Perfect + Great) / Total * 100`

### 5.2 Accumulation Flow

- `GRCJudgeMod` holds a static `JudgeStatistics`
  - Accessed via `GRCJudgeMod.GetStatistics()`
- When `JudgeHooks.OnJudgeMentPostfix` parses a judgment:
  - Creates `new JudgeResult(...)`
  - Calls `GRCJudgeMod.GetStatistics().AddJudge(result)`

Timing / early info in current code:

- `OnJudgeMentPostfix` scans field names inside `OnJudgeParam`:
  - Uses fields with `time/diff/delta` keywords as `timeDifference` candidates
  - Uses fields with `early/before` keywords as `isEarly` candidates
- However, since field names/types can vary across game builds, this is a "best-effort" extraction.

## 6) AutoPlay Control (Reflection)

### 6.1 Instance Lookup

- At scene initialization (`OnSceneWasInitialized`):
  - If the scene name contains `FairyMode`, `PlayMovie`, or `Play`:
  - Resolves `IntiCreates.cFairyModeNotesManager`
  - Calls `UnityEngine.Object.FindObjectOfType<T>()` via reflection to find the instance

### 6.2 Control / Inspection

- Enable/disable:
  - Looks up and calls `setIsAutoPlay(bool)` via reflection
- Read state:
  - Reads the `mIsCurrentAutoPlay` field via reflection

Current limitation:

- Although the API exists, **no hotkey/command/UI calling it is implemented in the current project**.

## 7) Observations on Logging / Debug Mode

- Although the `debugmod` setting exists:
  - `JudgeHooks.OnJudgeMentPostfix` gates some logs with `DebugMod`.
- By contrast, `JudgeHooks.JudgePostfix` always logs judgments via `MelonLogger.Msg(...)`.

Interpretation:

- This may be a leftover inconsistency from migrating from generic hooks (`JudgePrefix/JudgePostfix`) to `onJudgeMent`-specific hooks (`OnJudgeMentPrefix/OnJudgeMentPostfix`).
- In fact, `GRCJudgeMod` currently only patches `OnJudgeMentPrefix/OnJudgeMentPostfix` and does not use `JudgePrefix/JudgePostfix`.

## 8) Potential Breakage Points (Risks)

- **Type/method renaming**: If `IntiCreates.cNotecWorkBase.onJudgeMent` is renamed or its signature changes, hooking will fail
- **`OnJudgeParam` structure changes**:
  - If `judgeType` is removed or renamed, extraction fails
  - If enum member names differ completely from `PERFECT`, name matching fails
- **Integer mapping mismatch**:
  - If `Perfect=0` etc. differs from the game's mapping, incorrect substitution can occur
- **Performance / excessive logging**:
  - Judgments occur very frequently, so excessive logging can cause frame drops or huge log files

## 9) Improvement Suggestions (Future Ideas)

- **Provide toggle controls**
  - Connect toggling forced Perfect on/off, selecting the forced grade (`Perfect/Great/Good/Miss`), and toggling AutoPlay to hotkeys or console commands
- **Unify logging policy**
  - Gate all judgment logs behind `debugmod` or apply rate-limiting
- **Stabilize judgment extraction**
  - Discover and cache `OnJudgeParam`'s actual field names once instead of scanning every time
  - Separate per-game-version mapping tables (type names / field names / enum names) for easier maintenance
- **Control replacement scope**
  - Make it configurable to exclude specific note types or situations (such as hold-note ticks) in addition to `num`

## 10) Reference File Map

- Mod entry / initialization: `GRC judge/GRCJudgeMod.cs`
- Hooking / manipulation / parsing logic: `GRC judge/JudgeHooks.cs`
- Data models: `GRC judge/JudgeGrade.cs`, `GRC judge/JudgeResult.cs`, `GRC judge/JudgeStatistics.cs`
- MelonLoader assembly attributes: `GRC judge/Properties/AssemblyInfo.cs`
