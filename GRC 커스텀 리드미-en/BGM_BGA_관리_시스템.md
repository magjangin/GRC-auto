[한국어](../GRC%20커스텀%20리드미/BGM_BGA_관리_시스템.md) · [English](../GRC%20커스텀%20리드미-en/BGM_BGA_관리_시스템.md) · [日本語](../GRC%20커스텀%20리드미-ja/BGM_BGA_관리_시스템.md) · [简体中文](../GRC%20커스텀%20리드미-zh-CN/BGM_BGA_관리_시스템.md)

> This is a translation of the Korean document.

# BGM/BGA Management System

This document explains the BGM/BGA management system of GUNVOLT RECORDS Cychronicle.

## `cBGMBeatManager` Class

The class responsible for managing BGM and beat tracking.

### Estimated Class Structure

```csharp
namespace IntiCreates
{
    public class cBGMBeatManager : MonoBehaviour
    {
        // Audio source
        private AudioSource _sorce;  // AudioSource (likely a typo in game code, or _source)
        
        // BGM-related fields
        private AudioClip currentClip;  // Currently playing BGM clip
        private float bgmLength;        // BGM length (seconds)
        
        // Methods
        public void setClip(AudioClip clip, bool autoPlay)  // Set BGM clip
        public void setClip(string clipPath, bool autoPlay) // Set BGM clip by path (overload)
        public void requestPlayAudio()  // Request audio playback
        public void requestLoadBGM()    // Request BGM load
        public void requestPause()      // Request pause
        public AudioClip getAudioClip() // Return current AudioClip
        public int getCurrentSample()   // Return current playback sample (48000 Hz)
        public bool isReadyPlay()       // Check whether ready to play
        public void setTime(float time) // Set playback time (time limit applied)
        public void setBPM(float bpm)   // Set BPM
        public void setSample(int sample) // Set sample position
    }
}
```

### Estimated Behavior of Key Methods

**`setClip(AudioClip clip, bool autoPlay)` method:**
```csharp
public void setClip(AudioClip clip, bool autoPlay)
{
    // 1. Store current clip
    currentClip = clip;
    
    // 2. Assign clip to AudioSource
    _sorce.clip = clip;
    
    // 3. Store BGM length
    if (clip != null)
    {
        bgmLength = clip.length;
    }
    
    // 4. Autoplay option
    if (autoPlay)
    {
        requestPlayAudio();
    }
}
```

**`requestPlayAudio()` method:**
```csharp
public void requestPlayAudio()
{
    // 1. Play AudioSource
    if (_sorce != null && _sorce.clip != null)
    {
        _sorce.Play();
    }
    
    // 2. Start beat matching (inferred)
    StartBeatMatching();
}
```

## `VideoPlayer` Integration

The game uses Unity's `VideoPlayer` component to play BGA (background animation).

### Estimated Structure

```csharp
// VideoPlayer usage in-game (estimated)
public class VideoManager : MonoBehaviour
{
    private VideoPlayer videoPlayer;  // Unity VideoPlayer component
    
    public void SetVideoURL(string url)
    {
        videoPlayer.url = url;
        videoPlayer.Prepare();
    }
    
    public void PlayVideo()
    {
        videoPlayer.Play();
    }
}
```

## BGA/BGM Synchronization System

The mod automatically synchronizes BGA and BGM via `BgaBgmSyncManager`.

### How Synchronization Works

**1. Start synchronization (`BgaBgmSyncManager.StartSync()`)**
- Called from `BgaInjector` when BGA playback starts
- Locates the BGM `AudioSource` (`GetCurrentAudioSource()`)
  - Priority: Find `AudioSource` inside `cBGMBeatManager`
  - Fallback: Search all `AudioSource` instances and pick the best match (scored by name, playing state, clip presence)
- Performs immediate sync (`SyncBgaToBgm()`)
- Starts continuous sync monitoring coroutine (`SyncCoroutine()`)

**2. Immediate synchronization (`SyncBgaToBgm()`)**
- Retrieves BGM time:
  - `AudioSource.time` (when playing)
  - `cBGMBeatManager.getCurrentSample()` → convert samples to seconds (at 48000 Hz)
  - `cBGMBeatManager.getAudioSorceCurrentTime()` (fallback)
- Syncs all `VideoPlayer` instances to BGM time:
  - `videoPlayer.time = bgmTime % videoPlayer.length` (modulo video length for looping)

**3. Continuous sync monitoring (`SyncCoroutine()`)**
- Checks sync state every 0.1 seconds
- Detects BGM playback start and syncs immediately
- Checks time drift between BGA and BGM:
  - Re-syncs if drift exceeds 0.1 seconds
  - Only re-syncs if more than 1 second has elapsed since the last sync (prevents excessive re-syncing)
- Supports multiple `VideoPlayer`s (syncs all active `VideoPlayer`s)

**4. Stop synchronization (`StopSync()`)**
- Stops coroutine
- Resets state (clears cached audio source and `VideoPlayer` array)

### Synchronization Algorithm

```csharp
// BGA time = BGM time % video length (loop handling)
float syncTime = (float)(bgmTime % videoPlayer.length);
videoPlayer.time = syncTime;

// Check drift (re-sync if difference > 0.1s)
float expectedVideoTime = (float)(bgmTime % videoPlayer.length);
float timeDiff = Mathf.Abs((float)(videoPlayer.time - expectedVideoTime));
if (timeDiff > 0.1f && Mathf.Abs(bgmTime - lastSyncTime) > 1f)
{
    SyncBgaToBgm(); // Re-sync
}
```

### Methods for Retrieving BGM Time

1. **`AudioSource.time`** (Priority 1)
   - Reads time directly while playing

2. **`cBGMBeatManager.getCurrentSample()`** (Priority 2)
   - Returns playback position in samples
   - Conversion: `time = sample / 48000f`

3. **`cBGMBeatManager.getAudioSorceCurrentTime()`** (Priority 3)
   - Returns playback time directly in seconds

### Sync Performance Optimizations

- **Prevent excessive re-syncing**: Re-syncs only if at least 1 second has passed since the last sync
- **Multi-`VideoPlayer` support**: Syncs all active `VideoPlayer`s at once
- **AudioSource caching**: Reuses the located `AudioSource` once found
- **Conditional syncing**: Syncs only playing and prepared `VideoPlayer`s

## `cMoviePlayerMoviePlaySceneManagerObject` Class

Class responsible for BGA control. (Timeline adjustment was removed — adjusting the 4 fields is sufficient.)

## `cMusicSelectSceneUIUpdater` Class (Song Select Screen)

Class responsible for updating the song select screen UI and managing preview BGM.

### Key Fields

- **`mCurrentUsingPreviewBGMClip`** (`AudioClip`): Currently used preview BGM clip
- **`mPreviewAudioSorce`** (`AudioSource`): AudioSource playing preview audio (typo in game: `"Sorce"` instead of `"Source"`)
- **`mCurrentPreviewMusicID`** (`MusicID`): ID of the song currently playing as preview
- **`mCurentMusicId`** (`MusicID`): ID of the currently selected song

### Key Methods

1. **`noticeChangedMusic(MusicID nextMusicID)`**
   - Notification method when song selection changes
   - **Core method**: Point where the actual preview BGM changes
   - Custom BGM injection succeeds here when a custom chart is selected

2. **`coChangePreviewBGM(MusicID loadMusicID, MusicID preMusicID)`** (`IEnumerator`)
   - Coroutine for changing preview BGM
   - Replaces preview BGM asynchronously

3. **`getPreviewAudioClipAddressablePath(MusicData musicData)`** (`String`)
   - Returns the Addressable path of the selected song's preview audio clip
   - Can return an empty path for normal/custom cases to block default preview BGM loading

4. **`requestFadeCurrentPlayingPreviewMusic(Boolean isFadeIn, Single fadeTime)`**
   - Requests fade-in/fade-out of the currently playing preview BGM

### Preview BGM Injection Mechanism

**Implementing classes:**
- `AudioClipPatch`: Hooks `noticeChangedMusic`
- `CustomBgmPlayer`: Manages custom BGM playback
- `PreviewAudioManager`: Controls original preview/ambient audio

**When a custom chart is selected:**
1. `noticeChangedMusic` called → `AudioClipPatch.NoticeChangedMusicPostfix()` runs
2. `AlbumManager.SelectAlbumByMusicID()` selects the album
3. `CustomBgmPlayer.InjectCustomBgm()` is called:
   - Creates a new `GameObject` (`CustomPreviewBGM`)
   - Adds and configures `AudioSource` (looping, highest priority)
   - Loads custom BGM via `UnityWebRequestMultimedia.GetAudioClip()`
   - Sets clip on `AudioSource` and starts playback
4. `PreviewAudioManager.StopPreviewAndAmbient()` stops original preview/ambient audio
5. `CustomAssetManager.SetCustomChartSelected(true)` sets state

**When a standard song is selected:**
1. `noticeChangedMusic` called → `AudioClipPatch.NoticeChangedMusicPostfix()` runs
2. `CustomBgmPlayer.CleanupAndRestore()` is called:
   - Cleans up custom BGM `AudioSource` and removes `GameObject`
   - `PreviewAudioManager.RestoreMutedAudioSources()` restores original preview audio
3. `CustomAssetManager.SetCustomChartSelected(false)` sets state

### `CustomBgmPlayer` Characteristics

- **Independent `AudioSource`**: Isolated from the game's original preview system
- **`DontDestroyOnLoad`**: Persists across scene transitions (manually cleaned up upon entering the play scene)
- **Loop playback**: Loops indefinitely
- **Automatic cleanup**: Automatically cleaned up by `SceneDetector` upon entering a play scene

## `cMusicSelectSceneSelectingMusicUI` Class (Song Select UI)

Class that manages the song selection UI, opening and closing the song selection panel.

### Key Fields

- **`mCurrentDispData`**: Currently displayed data
  - **`mMusicSelectData`**: Song selection data
    - **`musicID`** (`MusicID`): `MusicID` of the currently selected song
    - Other song info fields

### Key Methods

1. **`coOpen()`** (`IEnumerator`)
   - Coroutine to open the song selection panel
   - **Core method**: Used to detect custom charts and load artwork/BGM
   - Checks the selected song's `MusicID` via `mCurrentDispData.mMusicSelectData.musicID`
   - Automatically loads artwork and BGM if it is a custom chart
   - **Hook**: Hooked in `GameFlowHooks.CoOpenPrefix()` to detect custom charts and load assets

2. **`coClose()`** (`IEnumerator`)
   - Coroutine to close the song selection panel
   - **Hook**: Hooked in `GameFlowHooks.CoClosePrefix()` to monitor close behavior

### `coOpen` Hooking Mechanism

**Implementing classes:**
- `GameFlowHooks`: Hooks `coOpen`
- `PatchApplier`: Applies patches to `cMusicSelectSceneSelectingMusicUI`

**When a custom chart is selected (`coOpen` hook):**
1. `coOpen` called → `GameFlowHooks.CoOpenPrefix()` runs
2. Reads `MusicID` via `mCurrentDispData.mMusicSelectData.musicID`
3. Checks if it is a custom chart via `AlbumManager.IsCustomChartMusicID()`
4. If custom chart:
   - `AlbumManager.SelectAlbumByMusicID()` selects the album
   - `CustomBgmPlayer.InjectCustomBgm()` injects custom preview BGM
   - `PreviewAudioManager.StopPreviewAndAmbient()` stops original preview/ambient audio
   - `CustomAssetManager.LoadCustomArtwork()` loads custom artwork
   - `ArtworkUpdater.UpdateArtwork()` updates artwork
5. If standard song: does nothing (early exit)

**Difference between `noticeChangedMusic` and `coOpen`:**
- **`noticeChangedMusic`**: Method called when song selection changes (when preview BGM changes)
- **`coOpen`**: Coroutine called when opening the song selection panel (when UI opens)
- Since both detect custom charts and load assets, everything works properly regardless of which is called first

## Custom Artwork Injection System

The mod automatically injects custom artwork in both the song select screen and the play scene.

### `CustomAssetManager` Class

Central manager class for custom artwork and BGM.

**Key methods:**
- `LoadCustomArtwork(string imagePath)`: Loads custom artwork
  - Scales `1024x1024` images down by 50% to `512x512` (the game's original size)
  - Optimizes performance via image path caching
- `LoadCustomPreviewBGM(string audioPath)`: Loads custom preview BGM
- `IsCustomChart(object musicID, object musicData)`: Checks whether a song is a custom chart from `MusicID` or `MusicData`
- `GetCustomArtwork()`: Returns the loaded custom artwork `Sprite`
- `IsImageLoaded(string imagePath)`: Checks whether the image at the given path is already loaded

### `PlaySceneArtworkInjector` Class

Class that injects custom artwork in the play scene.

**Key features:**
- `StartArtworkInjection()`: Starts the artwork injection coroutine (prevents duplicates)
- `TryInjectArtworkImmediately()`: Attempts immediate artwork application (performance optimization)
- Performance optimization via `Image` caching
- Searches `Image` components in order: `GameObject.Find`, `Transform.Find`, `FindObjectsOfType`

### `SceneHandler` Class

Class responsible for per-scene handling logic.

**Key features:**
- `HandleFairyModeScene()`: Handles `FairyModeScene`
- `HandlePlayMovieScene()`: Handles `PlayMovieScene`
- `StopPreviewBGMOnPlayScene()`: Stops preview BGM when entering the play scene

### Artwork Injection Flow

1. **Song select screen**: Replaces custom artwork via `ArtWorkPatch`
2. **Play scene**: Injects custom artwork via `PlaySceneArtworkInjector`
   - Attempts immediate application (performance optimization)
   - Falls back to retrying via coroutine on failure

## Related Documents

- [Game Architecture Overview](게임_아키텍처_개요.md): Game architecture overview
- [Game Class Structure](게임_클래스_구조.md): Detailed description of core classes and data structures
- [Game Flow and Methods](게임_플로우_및_메서드.md): Detailed description of game flow and method behavior
- [Game End Logic](게임_종료_로직.md): Detailed description of game-end logic and mod interactions

---

**Note**: The contents of this document are estimates and may differ from the actual game code. For exact details, consult official documentation from the developer (INTI CREATES) or inspect directly using a decompiler.
