[한국어](../GRC%20커스텀%20리드미/README.md) · [English](../GRC%20커스텀%20리드미-en/README.md) · [日本語](../GRC%20커스텀%20리드미-ja/README.md) · [简体中文](../GRC%20커스텀%20리드미-zh-CN/README.md)

> This is a translation of the Korean document.

# GUNVOLT RECORDS Cychronicle - BMS Custom Chart Mod

A MelonLoader-based custom mod for GUNVOLT RECORDS Cychronicle. It parses BMS files to inject custom charts and provides BGA/BGM replacement features.

## Key Features

### 1. BMS File Parsing & Custom Chart Injection
- Automatically scans BMS files (`*.bms`, `*.bme`, `*.bml`) in the `hwa` folder
- Parses BMS files and converts them into the game's `NoteCreateData` format
- Injects parsed notes into the game's `cFairyModeNotesManager.mFairyNoteCreateDataArray` to play custom charts
- Supported note types:
  - **Normal Note (`01`)**: Converted to Touch note
  - **Hold Note (`02-19`)**: Converted to Hold note (`02`: Hold start, `19`: Hold end)
  - **Flick Note (`03-0A`)**: Converted to Flick note (8-direction flick: `03`=Left, `04`=Left-Up, `05`=Up, `06`=Right-Up, `07`=Right, `08`=Right-Down, `09`=Down, `0A`=Left-Down)
  - **Fairy Note (`11-18`)**: Converted to Fairy note (8-direction Fairy, paired with `1A-1B` to form Fairy notes)

### 2. BGA/BGM Replacement & Synchronization
- Automatically replaces BGA with video files (`*.mp4`) in the `hwa` folder
- Automatically replaces BGM with audio files (`*.mp3`, `*.wav`, `*.ogg`) in the `hwa` folder
- **BGA**: Streamed using Unity's `VideoPlayer`
- **BGM**: Injected via `setClip` through the game's `cBGMBeatManager`
- Attempts injection only in play scenes (`FairyModeScene`, `PlayMovieScene`)
- **BGA/BGM synchronization**: Automatically syncs BGA and BGM via `BgaBgmSyncManager`
  - Syncs immediately to BGM time when BGA starts playing
  - Monitors sync state every 0.1s and re-syncs (when drift exceeds 0.1s)
  - Reads BGM time via `cBGMBeatManager.getCurrentSample()` or `getAudioSorceCurrentTime()`
  - Supports multiple `VideoPlayer`s (syncs all active `VideoPlayer`s)

### 2-1. Preview BGM Injection (Song Select Screen)
- Automatically plays preview BGM when selecting a custom chart on the song select screen
- **Implementing classes**: `AudioClipPatch`, `CustomBgmPlayer`, `GameFlowHooks`
- **Core methods**:
  - Hooks `cMusicSelectSceneUIUpdater.noticeChangedMusic()` (`AudioClipPatch.NoticeChangedMusicPostfix`)
  - Hooks `cMusicSelectSceneSelectingMusicUI.coOpen()` (`GameFlowHooks.CoOpenPrefix`)
- **How it works**:
  - When a custom chart is selected (`noticeChangedMusic` or `coOpen` called):
    - `CustomBgmPlayer.InjectCustomBgm()` creates a new `AudioSource` and injects custom BGM
    - `PreviewAudioManager.StopPreviewAndAmbient()` stops original preview/ambient audio
    - Starts looping custom BGM playback
    - `CustomAssetManager.LoadCustomArtwork()` loads custom artwork
    - `ArtworkUpdater.UpdateArtwork()` updates artwork
  - When a standard song is selected:
    - `CustomBgmPlayer.CleanupAndRestore()` cleans up custom BGM and restores original preview audio
- **`CustomBgmPlayer` characteristics**:
  - Creates an independent `GameObject` and `AudioSource` (`CustomPreviewBGM`)
  - Persists across scene transitions via `DontDestroyOnLoad`
  - Supports loop playback
  - Automatically cleaned up upon entering the play scene
- **`coOpen` hooking**:
  - Hooks `cMusicSelectSceneSelectingMusicUI.coOpen()` to detect custom charts
  - Checks the selected song's `MusicID` via `mCurrentDispData.mMusicSelectData.musicID`
  - Automatically loads artwork and BGM if it is a custom chart
  - Also hooks `coClose()` to monitor closing behavior

### 3. Note Data Dumping (Debug Mode)
- **Debug mode**: Configurable via MelonPreferences config file
  - Config location: `UserData/MelonPreferences.cfg`
  - Setting: `DebugMode = true` or `false` under `[GUNVOLT_RECORDS_Cychronicle]` (default: `false`)
  - Restart required if changed while the game is running
- Generates JSON files only when debug mode is enabled
- Dumps note arrays before and after note creation to JSON files
- Saves original game charts and BMS charts as separate files
- Output folder: `note` folder inside the game installation directory
- File formats:
  - `original_BeforeCreateAllNote_*.json` - Original game chart (before BMS injection)
  - `bms_BeforeCreateAllNote_*.json` - BMS chart (after BMS injection, before `createAllNote`)
  - `bms_AfterCreateAllNote_*.json` - BMS chart (after `createAllNote`)
- **Hold/Fairy note debugging**: Recursively serializes `connectNodeDataArray` so linked note structures can be inspected
- **JSON formatting**: Indented for readability
- Intended for debugging and analysis

## Project Structure & Key Classes

### `Core/`
- **`SceneDetector.cs`**: Mod entry point
  - `OnInitializeMelon()`: Mod initialization
    - `MusicInjector.Initialize()`: Initializes song list injection system (Harmony patches)
    - Checks debug mode setting via MelonPreferences
    - Creates `hwa` folder
    - `AlbumManager.ScanAlbums()`: Scans album folders and maps files
    - `GameTypeLoader.Initialize()`: Loads game types
    - `BmsParser.ParseBmsFile()`: Parses BMS files (per album)
    - `NoteArrayHooks.Initialize()`: Sets up Harmony hooks
    - `BgmInjector.Initialize()`: Sets up BGM hooks
    - `BgmBgaInjector.Initialize()`: Discovers BGA/BGM files (per album)
    - `HarmonyHookManager.Initialize()`: Monitors BGA-end methods
- **`AlbumManager.cs`**: Per-album file management
  - `ScanAlbums()`: Scans all subfolders in `hwa` as albums
  - `SelectAlbum()`: Selects an album (by folder path or song info)
  - `SelectAlbumByMusicID()`: Selects an album by `MusicID`
  - `GetCurrentBmsFile()`: Returns current album's BMS file
  - `GetCurrentImageFile()`: Returns current album's image file
  - `GetCurrentBgmFile()`: Returns current album's BGM file
  - `GetCurrentBgaFile()`: Returns current album's BGA file
  - `GetCurrentSongInfo()`: Returns current album's song info
  - `IsCustomChartMusicID()`: Checks whether a `MusicID` belongs to a custom chart
  - Supports multiple custom charts by managing BMS, image, BGA, and BGM files per album
  - `OnSceneWasLoaded()`: Scene load handler
    - `FairyModeScene`/`PlayMovieScene`: Starts BGA/BGM injection and adjusts game end time
    - `RythmGameResultScene`: Stops BGM injection
- **`HarmonyHookManager.cs`**: Harmony hook management
  - `SearchBgaEndMethods()`: Broadly searches and hooks BGA-end methods
  - `SearchPauseStopMethods()`: Searches and hooks pause/stop button methods
- **`GameTypeInspector.cs`**: Game type discovery and field inspection
- **`AssemblySearcher.cs`**: Searches note-related data in assemblies
- **`ReflectionHelper.cs`**: Reflection helper methods
  - `FindMethod()`: Helper to locate types and methods
  - `FindType()`: Helper to locate types
- **`PlaySceneArtworkInjector.cs`**: Injects custom artwork in the play scene
  - `StartArtworkInjection()`: Starts artwork injection coroutine (prevents duplicates)
  - `TryInjectArtworkImmediately()`: Attempts immediate artwork injection (performance optimization)
  - Performance optimization via `Image` caching
- **`SceneHandler.cs`**: Per-scene handling logic
  - `HandleFairyModeScene()`: Handles `FairyModeScene`
  - `HandlePlayMovieScene()`: Handles `PlayMovieScene`
  - `StopPreviewBGMOnPlayScene()`: Stops preview BGM on entering play scene
- **`AssetLoader.cs`**: Asset loading utilities

### `Parsers/`
- **`BmsParser.cs`**: BMS file parser
  - `ParseBmsFile()`: Parses BMS file
    - Extracts BPM info (`#BPM`, `#BPMXX`)
    - Parses note data (channels 11–16, 18)
    - `HoldNoteProcessor.MatchHoldNotes()`: Matches Hold notes
    - `FairyNoteProcessor.MatchFairyNotes()`: Matches Fairy notes
    - `CalculateTime()`: Converts ticks to seconds (accounting for BPM changes)
  - `GetNoteType()`: Converts BMS values to `NoteType`
  - `GetFlickDirection()`/`GetFairyDirection()`: Converts BMS values to `NoteDirection`

### `Converters/`
- **`BmsNoteConverter.cs`**: Converts BMS notes to game notes
  - `ConvertBmsNotesToNoteCreateData()`: Converts BMS notes to `NoteCreateData[]`
    - Clears cache (`NoteCreateDataBuilder.ClearCache()`)
    - Sorts chronologically
    - Separates Hold/Fairy end notes (excluded from main array)
    - `NoteCreateDataBuilder.CreateNoteCreateData()`: Creates `NoteCreateData`
    - `HoldNoteProcessor.ProcessHoldEndNotes()`: Links Hold end notes
    - `FairyNoteProcessor.ProcessFairyEndNotes()`: Links Fairy end notes
    - `SetLastNoteFlag()`: Finds the final note and sets `isLast`

### `Builders/`
- **`NoteCreateDataBuilder.cs`**: Creates `NoteCreateData` and sets fields
  - `CreateNoteCreateData()`: Converts `BmsNote` to `NoteCreateData`
    - `perfectSample`: `Time * 48000` (sample conversion)
    - `directionIndex`: Automatically set by note type
      - Hold: `EnumValueHelper.GetDirectionIndexFromLane()` (lane-based)
      - Flick/Fairy: `EnumValueHelper.GetDirectionIndex()` (direction-based)
    - `turnDireciton`: For Fairy notes (extracts `LEFT`/`RIGHT` from `directionIndex`)
  - `GetBmsNoteFromNoteCreateData()`: O(1) lookup via time-based Dictionary caching
  - `ClearCache()`: Clears cache
- **`NoteConstructorHelper.cs`**: `NoteCreateData` constructor helper
- **`NoteFieldInitializer.cs`**: `NoteCreateData` field initializer

### `Loaders/`
- **`GameTypeLoader.cs`**: Game type loading and initialization
  - `Initialize()`: Loads game types
  - `FindNoteCreateDataType()`: Finds `NoteCreateData` type (direct search → full scan → extract from `createNote` method/fields)
  - `FindEnumTypes()`: Finds all Enum types

### `Injectors/`
- **`BgmBgaInjector.cs`**: Main class for BGA/BGM injection
  - `Initialize()`: Searches BGA/BGM files (per album, using `AlbumManager`)
  - `StartInjection()`: Begins injection (sets play scene flag, starts coroutine)
  - `InjectBgmBgaCoroutine()`: Periodic check (every 2s, attempts BGA/BGM injection)
- **`PatchApplier.cs`**: Harmony patch applier
  - `Initialize()`: Initializes patch applier
  - `PatchCoverImageTypes()`: Patches cover image types
  - `PatchAudioClipTypes()`: Patches audio clip types
  - `PatchTextTypes()`: Patches text setting types
  - `PatchSelectingMusicUITypes()`: Patches `cMusicSelectSceneSelectingMusicUI`
    - Hooks `coOpen()`, `coClose()`
  - `PatchFairyModeNotesManagerTypes()`: Patches `cFairyModeNotesManager`
    - Hooks `setIsAutoPlay()`
- **`BgaInjector.cs`**: BGA injection logic
  - `TryInjectBgaCoroutine()`: Sets BGA on all active `VideoPlayer`s
    - Checks file size and dynamically adjusts timeout (+1s per 100MB, max 60s)
    - Sets `VideoPlayer.url`, `Prepare`, `Play`
- **`BgmInjector.cs`**: Main class for BGM injection
  - `TryInjectBgmCoroutine()`: Attempts BGM injection (up to 10 retries)
    - Finds `cBGMBeatManager` instance (cached)
    - Injects via `BgmLoader.LoadAndInjectAudioClip()`
  - `SetBgmLength()`/`GetBgmLength()`: Stores/retrieves BGM length
- **`BgmLoader.cs`**: BGM file loading and injection logic
  - `LoadAndInjectAudioClip()`: Loads audio via `UnityWebRequestMultimedia.GetAudioClip`
    - Checks file size and dynamically adjusts timeout (+1s per 10MB, max 60s)
    - Calls `setClip`, verifies via `VerifyInjection()`, starts playback via `RequestPlayAudio()`
    - Sets game end time via `BgmFinishTimeManager.SetFinishTime()`
  - `TryInjectViaSorceField()`: Fallback attempting direct access to `_sorce` field
  - `VerifyInjection()`: Checks `getAudioClip` and `AudioSource.clip`
- **`BgmFinishTimeManager.cs`**: Game end time management
  - `SetFinishTime()`: Sets finish time to `max(BGM length, last note time)`
  - `GetTargetFinishTime()`: Returns configured target finish time
- **`BgmGameEndMonitor.cs`**: Game end monitoring
  - `AdjustMusicDataForBgmLength()`: Adjusts 4 fields of `mRythmGameMusicData`
    - `musicFadeOutEndSample`: BGM length (samples)
    - `musicFadeOutStartSample`: BGM length - 1s (samples)
    - `screenFadeOutStartSample`: BGM length - 1.5s (samples)
    - `screenFadeOutEndSample`: BGM length (samples)
  - `AdjustMusicDataOnSceneLoad()`: Automatically adjusts on play scene load
  - `MonitorGameEndPrefix/Postfix()`: Hooks `coMonitorGameEnd` (currently allowed in test mode)
- **`BgmMonitorCoroutine.cs`**: BGM monitoring coroutine
  - `StartBgmMonitorCoroutine()`: Starts BGM monitoring coroutine
  - `MonitorBgmFinishCoroutine()`: Checks BGM playback time every 0.1s
    - Calls `requestCommonRythmGameEnd()` to transition to result screen when BGM ends
- **`BgmInjectorHooks.cs`**: BGM Injector Harmony hook initialization
  - `Initialize()`: Sets up hooks on `cBGMBeatManager` and `cRythmGameManager`
- **`BgmMethodCallHooks.cs`**: BGM method call hooking
  - `MethodCallPostfix/PostfixVoid()`: Hooks method calls (logs only important methods)
  - `HandleImportantMethodCall()`: Detects injected BGM on `requestPlayAudio` and starts monitoring coroutine
  - `SetTimePrefix()`: Hooks `setTime` prefix (enforces time limit)
- **`BgaVideoHooks.cs`**: BGA/video hooks
  - `VideoPlayerStopPrefix()`: Hooks `VideoPlayer.Stop()` (prints call stack, warns near 120s)
- **`BgmFormattingUtils.cs`**: Formatting utilities
- **`GameTypeSearcher.cs`**: Game type discovery
- **`BgaBgmSyncManager.cs`**: BGA/BGM synchronization management
  - `StartSync()`: Starts syncing with BGM when BGA begins playing
  - `SyncBgaToBgm()`: Syncs BGA to BGM time
  - `SyncCoroutine()`: Continuous sync monitoring (checks every 0.1s)
  - `GetCurrentAudioSource()`: Finds BGM audio source (prioritizes `cBGMBeatManager`)
  - `GetBgmTimeFromManager()`: Reads BGM time from `cBGMBeatManager`

### `Processors/`
- **`HoldNoteProcessor.cs`**: Hold note matching & processing
  - `MatchHoldNotes()`: Matches Hold start (`02`) and end (`19`) during BMS parsing, computes `Duration`
  - `ProcessHoldEndNotes()`: Appends Hold end notes to `connectNodeDataArray`
    - Builds Dictionary (keyed by `Lane + IsLeft + EndTime`, O(1) lookup)
    - Sets end note `directionIndex` to `CENTER_MIDDLE`
- **`FairyNoteProcessor.cs`**: Fairy note matching & processing
  - `MatchFairyNotes()`: Matches Fairy start (`11-18`) and end (`1A-1B`) during BMS parsing, computes `Duration`
  - `ProcessFairyEndNotes()`: Appends Fairy end notes to `connectNodeDataArray`
    - Builds Dictionary (keyed by `Lane + IsLeft + EndTime`, O(1) lookup)
    - Sets end note `directionIndex` to `CENTER_TOP`
    - Copies `turnDireciton` from start note to end note
- **`NoteProcessorHelper.cs`**: Shared note processor utilities
  - `AddEndNoteToConnectNodeArray()`: Appends end note to `connectNodeDataArray`
    - Converts end note separately to `NoteCreateData` (not added to main array)
    - Sets `directionIndex` and `noteSize`
    - `copyTurnDirection` option (for Fairy notes)

### `Hooks/`
- **`NoteArrayHooks.cs`**: Note array hooking & injection
  - `Initialize()`: Sets up Harmony hooks, initializes `NoteArrayJsonDumper`
  - `UpdateBmsNotes()`: Updates BMS notes when album changes
  - `CreateAllNotePrefix()`: Dumps original chart, injects BMS notes, dumps BMS chart
  - `CreateAllNotePostfix()`: Dumps BMS chart (after `createAllNote`)
  - `LoadFairyNoteDatasJsonToArrayPrefix()`: Injects BMS notes
  - `InjectBmsNotes()`: Converts BMS notes to `NoteCreateData` and injects into `mFairyNoteCreateDataArray`
- **`GameFlowHooks.cs`**: Game flow hooks
  - `CoOpenPrefix()`: Hooks `cMusicSelectSceneSelectingMusicUI.coOpen()`
    - Detects custom charts and loads artwork/BGM
    - Checks `MusicID` via `mCurrentDispData.mMusicSelectData.musicID`
    - `UpdateCustomChartTitle()`: Custom chart detection and asset loading logic
  - `CoClosePrefix()`: Hooks `cMusicSelectSceneSelectingMusicUI.coClose()`
    - Monitors close behavior
  - `SetIsAutoPlayPrefix/Postfix()`: Hooks `cFairyModeNotesManager.setIsAutoPlay()`
    - Monitors AutoPlay setting (currently logs only)

### `Patches/`
- **`AudioClipPatch.cs`**: Preview BGM injection on song select screen
  - `NoticeChangedMusicPostfix()`: Hooks `noticeChangedMusic`
    - Custom chart selected: calls `CustomBgmPlayer.InjectCustomBgm()`
    - Standard song selected: calls `CustomBgmPlayer.CleanupAndRestore()`
- **`CustomBgmPlayer.cs`**: Custom preview BGM playback management
  - `InjectCustomBgm()`: Creates new `AudioSource` and injects custom BGM
  - `Cleanup()`: Cleans up custom BGM
  - `CleanupAndRestore()`: Cleans up custom BGM and restores original preview
- **`MusicInjector.cs`**: Harmony patch initialization
  - `Initialize()`: Initializes song list injection system
  - Applies patches across multiple types via `PatchApplier`
- **`ArtWorkPatch.cs`**: Custom artwork patch
  - Replaces custom artwork in song select screen and play scene
- **`ArtworkUpdater.cs`**: Artwork update management
- **`InitializeDatasPatch.cs`**: Song list initialization patch
  - `Postfix()`: Adds custom charts to song list
- **`MusicTitlePatch.cs`**: Song title patch
  - `GetMusicTitlePostfix()`: Returns custom chart title
- **`TextPatch.cs`**: Text patch
  - Displays custom chart title in play scene
- **`PreviewAudioManager.cs`**: Preview audio management
  - `StopPreviewAndAmbient()`: Stops original preview/ambient audio
  - `RestoreMutedAudioSources()`: Restores original preview audio
- **`AudioSourceFinder.cs`**: Utility to locate audio sources

### `Helpers/`
- **`NoteArrayJsonDumper.cs`**: Note array JSON dumper
  - `Initialize()`: Checks debug mode setting, creates `note` folder
  - `DumpNoteArray()`: Dumps note array to JSON (recursive serialization including `connectNodeDataArray`)
  - `SerializeNoteCreateData()`: Recursively serializes `NoteCreateData`
  - `FormatJson()`: Outputs indented JSON
- **`EnumValueHelper.cs`**: Enum value retrieval and conversion
  - `GetEnumValue()`: Retrieves Enum values (with caching)
  - `GetNoteTypeId()`: Converts `NoteType` to `NoteTypeId` Enum
  - `GetDirectionIndex()`: Converts `NoteDirection` to `NoteDirectionIndex` Enum
  - `GetDirectionIndexFromLane()`: Auto-sets `directionIndex` by lane (for Hold notes)
  - `GetSubLaneType()`: Converts `Lane` to `NoteSubLaneType` Enum
- **`FieldAccessHelper.cs`**: Field access and caching
  - `GetCachedField()`: Caches `FieldInfo` (minimizes repeated Reflection calls)
  - `SetFieldValue()`: Sets field value (using cached `FieldInfo`)
  - `GetFieldValue()`: Reads field value (using cached `FieldInfo`)
- **`ErrorLogger.cs`**: Consistent error logging helper
  - `LogException()`: Logs exceptions in standard format (`Error` level)
    - Automatically handles context info, extra messages, and `InnerException`
    - Automatically includes stack trace
  - `LogWarning()`: Logs non-fatal errors at `Warning` level
    - Logs exception details as warnings (for non-fatal errors)

### Other Classes
- **`CustomAssetManager.cs`**: Custom artwork and BGM management
  - `LoadCustomArtwork()`: Loads custom artwork (`1024x1024` scaled down 50% to `512x512`)
  - `LoadCustomPreviewBGM()`: Loads custom preview BGM
  - `IsCustomChart()`: Checks whether a chart is custom from `MusicID` or `MusicData`
  - `GetCustomArtwork()`: Returns loaded custom artwork `Sprite`
  - `IsImageLoaded()`: Checks if image at given path is already loaded (performance optimization)
- **`MusicInjector.cs`**: Harmony patch initialization and management
  - `Initialize()`: Initializes song list injection system
  - `DelayedPatch()`: Applies patches after waiting for game assembly load

## How It Works

### Overall Flow Diagram
```text
1. Game Starts
   ↓
2. Mod Initialization (SceneDetector.OnInitializeMelon)
   ├─ MusicInjector.Initialize() - Initialize song list injection system
   │  ├─ Create Harmony instance
   │  ├─ PatchApplier.Initialize() - Initialize patch applier
   │  ├─ Start DelayedPatch() coroutine (wait for game assembly load)
   │  └─ Apply Harmony patches:
   │     ├─ initalizeDatas (song list init) - InitializeDatasPatch
   │     ├─ noticeChangedMusic (song selection change) - AudioClipPatch
   │     ├─ getMusicTitle (get song title) - MusicTitlePatch
   │     ├─ Patch cover image types - PatchApplier.PatchCoverImageTypes()
   │     ├─ Patch audio clip types - PatchApplier.PatchAudioClipTypes()
   │     └─ Patch text setting types - PatchApplier.PatchTextTypes()
   ├─ Check DebugMode setting via MelonPreferences
   ├─ Create hwa folder
   ├─ AlbumManager.ScanAlbums() - Scan album folders
   │  └─ Recognize all subfolders in hwa as albums
   │  └─ Map BMS, image, BGA, and BGM files per album
   ├─ GameTypeLoader.Initialize() - Load game types
   │  └─ Extract NoteCreateData and Enum types from Assembly-CSharp.dll
   ├─ Scan and parse BMS files (BmsParser.ParseBmsFile, per album)
   │  ├─ Extract BPM info (#BPM, #BPMXX)
   │  ├─ Parse note data (channels 11-16, 18)
   │  ├─ Match Hold notes (HoldNoteProcessor.MatchHoldNotes)
   │  ├─ Match Fairy notes (FairyNoteProcessor.MatchFairyNotes)
   │  └─ Calculate timing (ticks → seconds, accounting for BPM changes)
   ├─ BmsNoteConverter.Initialize() - Initialize game types
   ├─ NoteArrayHooks.Initialize() - Set up Harmony hooks
   │  └─ Hook createAllNote, createNote, loadFairyNoteDatasJsonToArray
   ├─ BgmInjector.Initialize() - Set up Harmony hooks
   │  └─ BgmInjectorHooks.Initialize() - Hook cBGMBeatManager methods
   ├─ BgmBgaInjector.Initialize() - Search BGA/BGM files (per album)
   │  ├─ GameTypeSearcher.SearchGameTypes() - Discover game types
   │  ├─ AlbumManager.GetCurrentBgaFile() - Current album's BGA file
   │  └─ AlbumManager.GetCurrentBgmFile() - Current album's BGM file
   └─ HarmonyHookManager.Initialize() - Monitor BGA end and pause methods
   ↓
3. Song Select Screen (MusicSelectScene)
   ├─ Hook initalizeDatas (InitializeDatasPatch.Postfix)
   │  └─ Add custom charts to song list
   ├─ Hook noticeChangedMusic (AudioClipPatch.NoticeChangedMusicPostfix)
   │  ├─ When custom chart selected:
   │  │  ├─ AlbumManager.SelectAlbumByMusicID() - Select album
   │  │  ├─ CustomBgmPlayer.InjectCustomBgm() - Inject custom preview BGM
   │  │  ├─ PreviewAudioManager.StopPreviewAndAmbient() - Stop original preview
   │  │  └─ ArtworkUpdater.UpdateArtwork() - Update custom artwork
   │  └─ When standard song selected:
   │     ├─ CustomBgmPlayer.CleanupAndRestore() - Clean up custom BGM & restore original
   │     └─ CustomAssetManager.SetCustomChartSelected(false)
   ├─ Hook coOpen (GameFlowHooks.CoOpenPrefix)
   │  ├─ Detect custom chart (check mCurrentDispData.mMusicSelectData.musicID)
   │  ├─ When custom chart selected:
   │  │  ├─ AlbumManager.SelectAlbumByMusicID() - Select album
   │  │  ├─ CustomBgmPlayer.InjectCustomBgm() - Inject custom preview BGM
   │  │  ├─ PreviewAudioManager.StopPreviewAndAmbient() - Stop original preview
   │  │  ├─ CustomAssetManager.LoadCustomArtwork() - Load custom artwork
   │  │  └─ ArtworkUpdater.UpdateArtwork() - Update custom artwork
   │  └─ When standard song selected: do nothing (early return)
   └─ Hook coClose (GameFlowHooks.CoClosePrefix)
      └─ Monitor close behavior (log only)
   ↓
4. Play Scene Load (FairyModeScene, PlayMovieScene)
   ├─ CustomBgmPlayer.Cleanup() - Stop custom preview BGM (prevent duplicate playback)
   ├─ ReloadCurrentAlbumAssets() - Reload current album files
   ├─ Call BgmBgaInjector.StartInjection(isPlayScene: true)
   └─ BgmGameEndMonitor.AdjustMusicDataOnSceneLoad() - Adjust 4 fields
   ↓
5. Hook createAllNote (NoteArrayHooks.CreateAllNotePrefix)
   ├─ Back up original note array (JSON dump, debug mode)
   ├─ Convert BMS notes to NoteCreateData (BmsNoteConverter.ConvertBmsNotesToNoteCreateData)
   │  ├─ Separate Hold/Fairy end notes
   │  ├─ Add only start notes to main note array
   │  ├─ HoldNoteProcessor.ProcessHoldEndNotes() - Link Hold end notes
   │  └─ FairyNoteProcessor.ProcessFairyEndNotes() - Link Fairy end notes
   └─ Replace mFairyNoteCreateDataArray
   ↓
6. createNote Called (In-Game)
   └─ Converted notes are spawned in-game
   ↓
7. BGA/BGM Injection (Periodic check every 2s, BgmBgaInjector.InjectBgmBgaCoroutine)
   ├─ BGA Injection (BgaInjector.TryInjectBgaCoroutine)
   │  ├─ Find VideoPlayers (supports all active VideoPlayers)
   │  ├─ Check file size and adjust timeout (+1s per 100MB, max 60s)
   │  ├─ Set VideoPlayer.url and Prepare
   │  ├─ Start playback with VideoPlayer.Play()
   │  └─ Start BGA/BGM sync via BgaBgmSyncManager.StartSync()
   │     ├─ Find BGM audio source (cBGMBeatManager preferred)
   │     ├─ Immediate sync (SyncBgaToBgm)
   │     └─ Start continuous sync monitoring (checks every 0.1s)
   └─ BGM Injection (BgmInjector.TryInjectBgmCoroutine, play scenes only)
      ├─ Find cBGMBeatManager instance (cached)
      ├─ Check file size and adjust timeout (+1s per 10MB, max 60s)
      ├─ Load via UnityWebRequestMultimedia.GetAudioClip()
      ├─ Inject via BgmLoader.LoadAndInjectAudioClip()
      │  ├─ Load audio file with UnityWebRequestMultimedia.GetAudioClip()
      │  ├─ Inject via cBGMBeatManager.setClip()
      │  ├─ Verify injection (check getAudioClip, AudioSource)
      │  ├─ Fallback: direct access to _sorce field
      │  └─ Set game end time via BgmFinishTimeManager.SetFinishTime()
      ├─ Start playback with cBGMBeatManager.requestPlayAudio()
      ├─ Hook requestPlayAudio in BgmMethodCallHooks.HandleImportantMethodCall()
      │  ├─ Detect injected BGM (verify clip name)
      │  ├─ Re-call BgmFinishTimeManager.SetFinishTime() (re-verify BGM length)
      │  └─ Start BGM monitoring via BgmMonitorCoroutine.StartBgmMonitorCoroutine()
      └─ Adjust 4 fields via BgmGameEndMonitor.AdjustMusicDataForBgmLength() (on play scene load or coMonitorGameEnd hook)
         ├─ musicFadeOutEndSample: BGM length (samples)
         ├─ musicFadeOutStartSample: BGM length - 1s (samples)
         ├─ screenFadeOutStartSample: BGM length - 1.5s (samples)
         └─ screenFadeOutEndSample: BGM length (samples)
```

## Usage

### 1. Build
```bash
# Windows
build.bat        # Release build
build_debug.bat  # Debug build
```

The built DLL is generated in `GUNVOLT RECORDS Cychronicle/bin/Debug/` or `bin/Release/`.

### 2. Installation
1. Go to the GUNVOLT RECORDS Cychronicle game folder where MelonLoader is installed
2. Copy the built DLL into the `Mods` folder
3. Launch the game

### 3. Placing BMS Files

#### Single Album (using `hwa` folder directly)
1. Create a `hwa` folder inside the game installation directory
2. Place BMS files (`*.bms`, `*.bme`, `*.bml`) into `hwa`
3. (Optional) Place BGA video file (`*.mp4`) into `hwa`
4. (Optional) Place BGM audio file (`*.mp3`, `*.wav`, `*.ogg`) into `hwa`
5. (Optional) Place song info file (`*.txt`) into `hwa`

#### Multiple Albums (using subfolders)
1. Create a `hwa` folder inside the game installation directory
2. Create a separate subfolder inside `hwa` for each custom chart (e.g., `hwa/Album1/`, `hwa/Album2/`)
3. Place that chart's files inside each album folder:
   - BMS file (`*.bms`, `*.bme`, `*.bml`)
   - (Optional) BGA video file (`*.mp4`)
   - (Optional) BGM audio file (`*.mp3`, `*.wav`, `*.ogg`)
   - (Optional) Cover image (`*.jpg`, `*.png`, `*.jpeg`)
   - (Optional) Song info file (`*.txt`)
4. `AlbumManager` automatically scans and manages all album folders
5. When selecting a song, the corresponding album is automatically selected by `MusicID`

## BMS File Format

### Supported Channels
- **Channels `11-16`**: Normal lanes (mapped to game lanes)
- **Channel `18`**: Special lane

### Note Types
- **`01`**: Normal note (Tap)
- **`02`**: Hold start (`Hold`) — paired with `19` to form a Hold note
- **`19`**: Hold end (`HoldEnd`) — paired with `02` to calculate Hold note length
- **`03-0A`**: Flick note (`Flick`) — 8-direction flick by value (`03`: Left, `04`: Left-Up, `05`: Up, `06`: Right-Up, `07`: Right, `08`: Right-Down, `09`: Down, `0A`: Left-Down)
- **`11-18`**: Fairy note (`Fairy`) — 8-direction Fairy by value (`11`: Left, `12`: Left-Up, `13`: Up, `14`: Right-Up, `15`: Right, `16`: Right-Down, `17`: Down, `18`: Left-Down)
- **`1A-1B`**: Fairy end note (`FairyEnd`) — end of a Fairy note

### BPM Header Format
- `#BPM`: Sets base BPM
- `#BPMXX`: Changes BPM at a specific measure (`XX` is hex BPM index)
- BPM changes are specified with measures in `#XXXYY:ZZ` format

## Tech Stack

- **.NET Framework 4.7.2**: Project target framework
- **MelonLoader**: Unity game modding framework
- **Harmony**: Runtime method patching library
- **Unity Engine**: Game engine (for references)
  - `UnityEngine.CoreModule`
  - `UnityEngine.AudioModule`
  - `UnityEngine.VideoModule`
  - `UnityEngine.UnityWebRequestModule`
  - `UnityEngine.UnityWebRequestAudioModule`

## Performance Optimizations

The project uses several optimization techniques to handle large BMS files and high note counts:

1. **Field Access Caching** (`FieldAccessHelper`):
   - Caches Reflection field lookups in a `Dictionary` to minimize repeated calls
   - O(1) field lookup using `TryGetValue`
   - Queries `FieldInfo` only once

2. **Note Lookup Optimization** (`NoteCreateDataBuilder`):
   - Time-based Dictionary caching (O(1) lookup in `GetBmsNoteFromNoteCreateData`)
   - Improved cache invalidation accuracy using reference comparison (`ReferenceEquals`)
   - Rounds `Time` to `0.001` seconds for keys (prevents floating-point mismatch)
   - Clears cache at conversion start via `ClearCache()`

3. **Hold/Fairy Note Matching Optimization** (`HoldNoteProcessor`, `FairyNoteProcessor`):
   - Fast Dictionary-based lookup (keyed by `Lane + IsLeft + EndTime`)
   - Replaces linear scan with O(1) lookup
   - Pre-warms cache with an initial lookup

4. **BGA/BGM Injection Optimization** (`BgmBgaInjector`, `BgaInjector`, `BgmInjector`, `BgmLoader`):
   - Instance caching (minimizes repeated searches)
   - Large file support (dynamic timeout scaling)
   - Splits responsibilities into dedicated classes for readability and maintainability
   - Excludes per-frame methods from Harmony hooks
   - Separates BGM loading and injection logic (`BgmLoader`) for reusability
   - Separates game end time management (`BgmFinishTimeManager`)

5. **Note Conversion Optimization** (`BmsNoteConverter`):
   - Sorts only once (chronologically)
   - Separates Hold/Fairy end notes to minimize main array size
   - Improves memory efficiency by clearing cache (`NoteCreateDataBuilder.ClearCache()`)

6. **Enum Value Caching** (`EnumValueHelper`):
   - Caches parsed Enum values in a `Dictionary`
   - O(1) lookup keyed by `Type.FullName + valueName`

7. **Reflection Field Caching** (`BgmGameEndMonitor`):
   - Caches `mRythmGameMusicData` `FieldInfo` to minimize repeated Reflection calls
   - Caches last adjusted values to avoid redundant `SetValue` calls

## Code Quality Improvements

### Duplicate Code Removal
1. **Unified scene handling logic** (`SceneDetector.cs`):
   - Merged duplicate logic in `HandleFairyModeScene()` and `HandlePlayMovieScene()` into `HandlePlayScene()`
   - Reduced ~50 lines to ~30 lines

2. **Unified end-note checking logic** (`BmsNoteConverter.cs`):
   - Merged Hold and Fairy end-note checks into `CheckMissingEndNotes()`
   - Reduced ~100 lines to ~50 lines

3. **Unified Prefix methods** (`NoteArrayHooks.cs`):
   - Merged duplicate logic in `CreateAllNotePrefix()` and `LoadFairyNoteDatasJsonToArrayPrefix()` into `TryInjectBmsNotes()`
   - Improved error handling consistency (includes stack traces automatically)

4. **Refactored constructor discovery logic** (`NoteCreateDataBuilder.cs`):
   - Consolidated repetitive constructor attempts into `TryFindConstructor()`
   - Defined constructor signatures in an array and iterated cleanly
   - Reduced ~200 lines to ~80 lines

### Error Handling Consistency
1. **Added `ErrorLogger` helper class** (`Helpers/ErrorLogger.cs`):
   - Uses a consistent error logging pattern across all `catch` blocks
   - `LogException()`: Logs exceptions in standard format (`Error` level)
   - `LogWarning()`: Logs non-fatal errors at `Warning` level
   - Automatic `InnerException` handling
   - Automatically includes context info and stack trace

2. **Standardized error handling**:
   - Unified ~27 `catch` blocks to use `ErrorLogger`
   - Standardized error message formatting
   - Improved maintainability (centralized error logging logic)

## Notes & Caveats

1. **Game version compatibility**: Some features may stop working after game updates.
2. **BMS file format**: Only files following the standard BMS format are supported.
3. **Performance**: Large BMS files or very dense charts may impact performance (mitigated by optimizations).
4. **Fairy notes**: Processed similarly to Hold notes, with rotation direction set via `turnDireciton`.
5. **Large files**: Very large BGA/BGM files (500 MB+) may increase loading times.
6. **Memory usage**: Large uncompressed audio files (WAV, 200 MB+) can consume substantial memory; OGG/MP3 is recommended.

## Known Limitations

- **BGM injection**: Attempted only in play scenes, with up to 10 retries.
- **Fairy notes**: Processed the same way as Hold notes, with rotation direction set via `turnDireciton`.
- **Injection on restart**: Restarting the song automatically re-injects BGM/BGA/BMS notes.
- **BMS files**: Only the first BMS file in the selected album is parsed if multiple files exist.
- **Album management**: `AlbumManager` scans and manages albums automatically, selecting the album matching the chosen `MusicID`.
- **BPM changes**: Complex BPM changes may reduce timing accuracy; the current implementation supports base BPM and simple BPM changes.
- **Debug mode**: JSON dumps are created only when debug mode is enabled (`DebugMode = true` in `UserData/MelonPreferences.cfg`), and files can be large for dense charts.
- **Game end time adjustment**: End time is set to the greater of the injected BGM length and the last note timing. `BgmFinishTimeManager` manages this, and `BgmInjectorHooks.SetTimePrefix()` hooks `cBGMBeatManager.setTime()` as a prefix to enforce the time cap.
- **BMS authoring caveats**:
  - **Fairy end notes are mandatory**: When using Fairy notes (`11-18`), you must place Fairy end notes (`1A-1B`). Otherwise **BMS note injection is rejected** and `"BMS 파일을 다시 확인해보세요!"` is logged.
  - **Hold end notes are mandatory**: When using Hold notes (`02`), you must place Hold end notes (`19`). Otherwise **BMS note injection is rejected** and `"BMS 파일을 다시 확인해보세요!"` is logged.
- **Harmony hooking**:
  - `BgmInjectorHooks` hooks key methods on `cBGMBeatManager` and `cRythmGameManager` for debugging and monitoring while excluding per-frame methods to minimize overhead. On `requestPlayAudio`, it detects injected BGM to adjust game end time and automatically hooks game-end/clear methods.
  - `BgaVideoHooks` hooks `VideoPlayer` to monitor BGA state.
  - `HarmonyHookManager` broadly searches and hooks BGA-end and pause/stop button methods.
- **BGM loading and injection**:
  - `BgmLoader.LoadAndInjectAudioClip()`: Handles loading BGM files, calling `setClip`, and verifying injection.
  - `BgmLoader.TryInjectViaSorceField()`: Attempts fallback injection by directly accessing the `_sorce` field.
  - `BgmLoader.VerifyInjection()`: Verifies `getAudioClip()` and `AudioSource.clip` after injection.
  - `BgmLoader.RequestPlayAudio()`: Calls `requestPlayAudio()`.
  - `BgmLoader.GetAudioType()`: Returns `AudioType` (`MPEG`, `WAV`, `OGGVORBIS`) based on file extension.

## Detailed Documentation

### Guides
- **[Hold Note Processing Guide](홀드_노트_처리_가이드.md)**: Detailed explanation of Hold note matching and processing logic
- **[Game End Time Adjustment Guide](게임_종료_시간_조정_가이드.md)**: Detailed explanation of adjusting the 4 fields and managing game end time
- **[BMS Parsing and Conversion Logic Guide](BMS_파싱_및_변환_로직_가이드.md)**: Detailed explanation of BMS file parsing and game note conversion logic
- **[AutoPlay Result Blocking Guide](../GRC%20판정%20조작모드-en/오토플레이_결과_차단_가이드.md)**: Explanation of blocking AutoPlay result saving/best/clear records and handling result screen high score display

### Game Code Analysis Documents
- **[Game Architecture Overview](게임_아키텍처_개요.md)**: Game architecture and namespace structure
- **[Game Class Structure](게임_클래스_구조.md)**: Detailed explanation of core classes and data structures
- **[Game Flow and Methods](게임_플로우_및_메서드.md)**: Detailed explanation of game flow and method behavior
- **[BGM/BGA Management System](BGM_BGA_관리_시스템.md)**: Detailed explanation of the BGM/BGA management system
- **[Game End Logic](게임_종료_로직.md)**: Detailed explanation of game-end logic and mod interactions

### Other Documents
- **[Code Review and Analogies](코드_리뷰_및_비유.md)**: Overall system analogies and design principles

## License

This project was created for personal use and learning purposes.
