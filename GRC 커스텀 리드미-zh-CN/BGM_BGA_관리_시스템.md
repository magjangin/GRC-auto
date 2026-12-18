[한국어](../GRC%20커스텀%20리드미/BGM_BGA_관리_시스템.md) · [English](../GRC%20커스텀%20리드미-en/BGM_BGA_관리_시스템.md) · [日本語](../GRC%20커스텀%20리드미-ja/BGM_BGA_관리_시스템.md) · [简体中文](../GRC%20커스텀%20리드미-zh-CN/BGM_BGA_관리_시스템.md)

> 本文档为韩语原版的翻译。

# BGM/BGA 管理系统

本文档说明 GUNVOLT RECORDS Cychronicle 游戏的 BGM/BGA 管理系统。

## `cBGMBeatManager` 类

负责 BGM 与节拍管理的类。

### 推测类结构

```csharp
namespace IntiCreates
{
    public class cBGMBeatManager : MonoBehaviour
    {
        // 音频源
        private AudioSource _sorce;  // 音频源 (推测为游戏源码拼写笔误，实际也可能是 _source)
        
        // BGM 相关字段
        private AudioClip currentClip;  // 当前播放中的 BGM 音频片段
        private float bgmLength;        // BGM 时长 (秒)
        
        // 方法
        public void setClip(AudioClip clip, bool autoPlay)  // 设置 BGM 音频片段
        public void setClip(string clipPath, bool autoPlay) // 通过路径设置 BGM 片段 (重载)
        public void requestPlayAudio()  // 请求播放音频
        public void requestLoadBGM()    // 请求加载 BGM
        public void requestPause()      // 请求暂停
        public AudioClip getAudioClip() // 返回当前 AudioClip
        public int getCurrentSample()   // 返回当前播放采样数 (按 48000Hz)
        public bool isReadyPlay()       // 检查是否准备就绪可播放
        public void setTime(float time) // 设置播放时间 (受时间限制影响)
        public void setBPM(float bpm)   // 设置 BPM
        public void setSample(int sample) // 设置采样位置
    }
}
```

### 主要方法行为推测

**`setClip(AudioClip clip, bool autoPlay)` 方法：**
```csharp
public void setClip(AudioClip clip, bool autoPlay)
{
    // 1. 保存当前片段
    currentClip = clip;
    
    // 2. 为 AudioSource 分配片段
    _sorce.clip = clip;
    
    // 3. 保存 BGM 时长
    if (clip != null)
    {
        bgmLength = clip.length;
    }
    
    // 4. 自动播放选项
    if (autoPlay)
    {
        requestPlayAudio();
    }
}
```

**`requestPlayAudio()` 方法：**
```csharp
public void requestPlayAudio()
{
    // 1. 播放 AudioSource
    if (_sorce != null && _sorce.clip != null)
    {
        _sorce.Play();
    }
    
    // 2. 开始节拍匹配 (推测)
    StartBeatMatching();
}
```

## VideoPlayer 集成

游戏使用 Unity 的 `VideoPlayer` 组件播放 BGA。

### 推测结构

```csharp
// 游戏内 VideoPlayer 使用方式 (推测)
public class VideoManager : MonoBehaviour
{
    private VideoPlayer videoPlayer;  // Unity VideoPlayer 组件
    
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

## BGA/BGM 同步系统

模组通过 `BgaBgmSyncManager` 自动同步 BGA 与 BGM。

### 同步工作原理

**1. 启动同步 (`BgaBgmSyncManager.StartSync()`)**
- 在 BGA 开始播放时由 `BgaInjector` 调用
- 查找 BGM 音频源 (`GetCurrentAudioSource()`)
  - 优先：从 `cBGMBeatManager` 中查找 `AudioSource`
  - 失败时：搜索全部 `AudioSource` 并按名称、播放状态、是否包含 clip 打分选出最优源
- 立即执行一次同步 (`SyncBgaToBgm()`)
- 启动持续同步监控协程 (`SyncCoroutine()`)

**2. 即时同步 (`SyncBgaToBgm()`)**
- 获取 BGM 时间：
  - `AudioSource.time`（正在播放时）
  - `cBGMBeatManager.getCurrentSample()` → 将采样转换为秒（按 48000Hz）
  - `cBGMBeatManager.getAudioSorceCurrentTime()`（备用方法）
- 将所有 `VideoPlayer` 同步到 BGM 时间：
  - `videoPlayer.time = bgmTime % videoPlayer.length`（按视频时长取模实现循环播放）

**3. 持续同步监控 (`SyncCoroutine()`)**
- 每 0.1 秒检查一次同步状态
- 检测到 BGM 开始播放后立即同步
- 检查 BGA 与 BGM 的时间差：
  - 差值超过 0.1 秒时重新同步
  - 仅在距离上次同步超过 1 秒时才重新同步（防止过度同步）
- 支持多个 `VideoPlayer`（同步所有已启用的 `VideoPlayer`）

**4. 停止同步 (`StopSync()`)**
- 停止协程
- 重置状态（清空音频源与 `VideoPlayer` 数组）

### 同步算法

```csharp
// BGA 时间 = BGM 时间 % 视频时长 (循环处理)
float syncTime = (float)(bgmTime % videoPlayer.length);
videoPlayer.time = syncTime;

// 检查时间差 (超过 0.1 秒时重新同步)
float expectedVideoTime = (float)(bgmTime % videoPlayer.length);
float timeDiff = Mathf.Abs((float)(videoPlayer.time - expectedVideoTime));
if (timeDiff > 0.1f && Mathf.Abs(bgmTime - lastSyncTime) > 1f)
{
    SyncBgaToBgm(); // 重新同步
}
```

### 获取 BGM 时间的方法

1. **`AudioSource.time`**（优先级 1）
   - 正在播放时直接读取时间

2. **`cBGMBeatManager.getCurrentSample()`**（优先级 2）
   - 以采样为单位返回时间
   - 换算：`time = sample / 48000f`

3. **`cBGMBeatManager.getAudioSorceCurrentTime()`**（优先级 3）
   - 直接以秒为单位返回时间

### 同步性能优化

- **防止过度同步**：仅在距离上次同步超过 1 秒时重新同步
- **多 `VideoPlayer` 支持**：一次性同步所有激活的 `VideoPlayer`
- **音频源缓存**：找到音频源后加以复用
- **条件同步**：仅同步处于播放且已准备就绪的 `VideoPlayer`

## `cMoviePlayerMoviePlaySceneManagerObject` 类

负责 BGA 控制的类。（已移除 Timeline 调整——仅调整 4 个字段即可满足需求）

## `cMusicSelectSceneUIUpdater` 类（选曲界面）

负责选曲界面 UI 更新与预览 BGM 管理的类。

### 主要字段

- **`mCurrentUsingPreviewBGMClip`** (`AudioClip`)：当前使用的预览 BGM 片段
- **`mPreviewAudioSorce`** (`AudioSource`)：播放预览音频的 `AudioSource`（原游戏拼写笔误：`"Sorce"` → `"Source"`）
- **`mCurrentPreviewMusicID`** (`MusicID`)：当前正在播放预览的曲目 ID
- **`mCurentMusicId`** (`MusicID`)：当前选中的曲目 ID

### 主要方法

1. **`noticeChangedMusic(MusicID nextMusicID)`**
   - 曲目选择变更通知方法
   - **核心方法**：实际切换预览 BGM 的时机
   - 选择自制谱面时，在此方法中成功注入 BGM

2. **`coChangePreviewBGM(MusicID loadMusicID, MusicID preMusicID)`** (`IEnumerator`)
   - 切换预览 BGM 的协程
   - 异步替换预览 BGM

3. **`getPreviewAudioClipAddressablePath(MusicData musicData)`** (`String`)
   - 返回选中曲目预览音频片段的 Addressable 路径
   - 常规曲目等情况下可通过返回空路径来阻止默认预览 BGM 加载

4. **`requestFadeCurrentPlayingPreviewMusic(Boolean isFadeIn, Single fadeTime)`**
   - 请求对当前播放的预览 BGM 执行淡入/淡出

### 预览 BGM 注入机制

**实现类：**
- `AudioClipPatch`：负责 Hook `noticeChangedMusic`
- `CustomBgmPlayer`：管理自定义 BGM 播放
- `PreviewAudioManager`：控制原版预览/环境音

**选择自制谱面时：**
1. 调用 `noticeChangedMusic` → 执行 `AudioClipPatch.NoticeChangedMusicPostfix()`
2. 通过 `AlbumManager.SelectAlbumByMusicID()` 选择专辑
3. 调用 `CustomBgmPlayer.InjectCustomBgm()`：
   - 创建新 `GameObject` (`CustomPreviewBGM`)
   - 添加并配置 `AudioSource` 组件（循环播放、最高优先级）
   - 通过 `UnityWebRequestMultimedia.GetAudioClip()` 加载自定义 BGM
   - 为 `AudioSource` 设置音频片段并开始播放
4. 通过 `PreviewAudioManager.StopPreviewAndAmbient()` 停止原版预览/环境音
5. 通过 `CustomAssetManager.SetCustomChartSelected(true)` 设置状态

**选择游戏自带曲目时：**
1. 调用 `noticeChangedMusic` → 执行 `AudioClipPatch.NoticeChangedMusicPostfix()`
2. 调用 `CustomBgmPlayer.CleanupAndRestore()`：
   - 清理自定义 BGM `AudioSource` 并销毁 `GameObject`
   - 通过 `PreviewAudioManager.RestoreMutedAudioSources()` 恢复原版预览音频
3. 通过 `CustomAssetManager.SetCustomChartSelected(false)` 设置状态

### `CustomBgmPlayer` 特点

- **独立的 `AudioSource`**：与游戏原版预览系统完全隔离
- **`DontDestroyOnLoad`**：场景切换时保持存在（进入游玩场景时手动清理）
- **循环播放**：无限循环播放
- **自动清理**：进入游玩场景时由 `SceneDetector` 自动清理

## `cMusicSelectSceneSelectingMusicUI` 类（选曲 UI）

管理选曲 UI 的类，负责打开和关闭选曲面板。

### 主要字段

- **`mCurrentDispData`**：当前显示中的数据
  - **`mMusicSelectData`**：选曲数据
    - **`musicID`** (`MusicID`)：当前选中曲目的 `MusicID`
    - 其他曲目信息字段

### 主要方法

1. **`coOpen()`** (`IEnumerator`)
   - 打开选曲窗口的协程
   - **核心方法**：用于检测自制谱面并加载插画/BGM
   - 通过 `mCurrentDispData.mMusicSelectData.musicID` 确认当前选中曲目的 `MusicID`
   - 若为自制谱面，则自动加载插画与 BGM
   - **Hook**：在 `GameFlowHooks.CoOpenPrefix()` 中 Hook 以检测自制谱面并加载资源

2. **`coClose()`** (`IEnumerator`)
   - 关闭选曲窗口的协程
   - **Hook**：在 `GameFlowHooks.CoClosePrefix()` 中 Hook 以监控关闭行为

### `coOpen` Hook 机制

**实现类：**
- `GameFlowHooks`：负责 Hook `coOpen`
- `PatchApplier`：对 `cMusicSelectSceneSelectingMusicUI` 类型应用补丁

**选择自制谱面时（`coOpen` Hook）：**
1. 调用 `coOpen` → 执行 `GameFlowHooks.CoOpenPrefix()`
2. 通过 `mCurrentDispData.mMusicSelectData.musicID` 确认 `MusicID`
3. 通过 `AlbumManager.IsCustomChartMusicID()` 检查是否为自制谱面
4. 若为自制谱面：
   - `AlbumManager.SelectAlbumByMusicID()` 选择专辑
   - `CustomBgmPlayer.InjectCustomBgm()` 注入自定义预览 BGM
   - `PreviewAudioManager.StopPreviewAndAmbient()` 停止原版预览/环境音
   - `CustomAssetManager.LoadCustomArtwork()` 加载自定义插画
   - `ArtworkUpdater.UpdateArtwork()` 更新插画
5. 若为自带曲目：不处理（提前退出）

**`noticeChangedMusic` 与 `coOpen` 的区别：**
- **`noticeChangedMusic`**：选曲变更时调用的方法（预览 BGM 切换时机）
- **`coOpen`**：打开选曲窗口时调用的协程（UI 显示时机）
- 两个方法都会执行自制谱面检测与资源加载，因此无论哪个先被调用都能正常工作

## 自定义插画注入系统

模组会在选曲界面与游玩场景中自动注入自定义插画。

### `CustomAssetManager` 类

统一管理自定义插画与 BGM 的中心管理类。

**主要方法：**
- `LoadCustomArtwork(string imagePath)`：加载自定义插画
  - `1024x1024` 图片缩小 50% 转为 `512x512`（游戏原版尺寸）
  - 通过图片路径缓存优化性能
- `LoadCustomPreviewBGM(string audioPath)`：加载自定义预览 BGM
- `IsCustomChart(object musicID, object musicData)`：根据 `MusicID` 或 `MusicData` 判断是否为自制谱面
- `GetCustomArtwork()`：返回已加载的自定义插画 `Sprite`
- `IsImageLoaded(string imagePath)`：检查指定路径的图片是否已加载

### `PlaySceneArtworkInjector` 类

在游玩场景中注入自定义插画的类。

**主要功能：**
- `StartArtworkInjection()`：启动插画注入协程（防止重复启动）
- `TryInjectArtworkImmediately()`：尝试立即应用插画（性能优化）
- 通过 `Image` 缓存优化性能
- 按 `GameObject.Find`、`Transform.Find`、`FindObjectsOfType` 顺序搜索 `Image`

### `SceneHandler` 类

负责按场景划分的处理逻辑的类。

**主要功能：**
- `HandleFairyModeScene()`：处理 `FairyModeScene`
- `HandlePlayMovieScene()`：处理 `PlayMovieScene`
- `StopPreviewBGMOnPlayScene()`：进入游玩场景时停止预览 BGM

### 插画注入流程

1. **选曲界面**：通过 `ArtWorkPatch` 替换自定义插画
2. **游玩场景**：通过 `PlaySceneArtworkInjector` 注入自定义插画
   - 尝试立即应用（性能优化）
   - 失败时通过协程重试

## 相关文档

- [游戏架构概述](게임_아키텍처_개요.md)：游戏架构概述
- [游戏类结构](게임_클래스_구조.md)：核心类与数据结构详细说明
- [游戏流程与方法](게임_플로우_및_메서드.md)：游戏流程与方法行为详细说明
- [游戏结束逻辑](게임_종료_로직.md)：游戏结束逻辑及模组交互详细说明

---

**参考**：本文档内容为推测结果，可能与实际游戏代码有所差异。如需准确信息，请参考游戏开发商（INTI CREATES）的官方文档或使用反编译器直接确认。
