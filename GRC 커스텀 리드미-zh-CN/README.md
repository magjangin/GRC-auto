[한국어](../GRC%20커스텀%20리드미/README.md) · [English](../GRC%20커스텀%20리드미-en/README.md) · [日本語](../GRC%20커스텀%20리드미-ja/README.md) · [简体中文](../GRC%20커스텀%20리드미-zh-CN/README.md)

> 本文档为韩语原版的翻译。

# GUNVOLT RECORDS Cychronicle - BMS 自制谱面模组

用于 GUNVOLT RECORDS Cychronicle 游戏的基于 MelonLoader 的自定义模组，提供解析 BMS 文件注入自制谱面以及替换 BGA/BGM 的功能。

## 主要功能

### 1. BMS 文件解析与自制谱面注入
- 自动扫描 `hwa` 文件夹中的 BMS 文件（`*.bms`、`*.bme`、`*.bml`）
- 解析 BMS 文件并转换为游戏的 `NoteCreateData` 格式
- 将解析后的音符注入游戏的 `cFairyModeNotesManager.mFairyNoteCreateDataArray`，从而游玩自制谱面
- 支持的音符类型：
  - **普通音符 (`01`)**：转换为 Touch 音符
  - **长按音符 (`02-19`)**：转换为 Hold 音符（`02`：长按开始，`19`：长按结束）
  - **滑键音符 (`03-0A`)**：转换为 Flick 音符（8 方向滑键：`03`=左、`04`=左上、`05`=上、`06`=右上、`07`=右、`08`=右下、`09`=下、`0A`=左下）
  - **精灵音符 (`11-18`)**：转换为 Fairy 音符（8 方向精灵，与 `1A-1B` 配对生成精灵音符）

### 2. BGA/BGM 替换与同步
- 自动将 `hwa` 文件夹中的视频文件（`*.mp4`）替换为 BGA
- 自动将 `hwa` 文件夹中的音频文件（`*.mp3`、`*.wav`、`*.ogg`）替换为 BGM
- **BGA**：使用 Unity `VideoPlayer` 以流式方式播放
- **BGM**：通过游戏的 `cBGMBeatManager` 调用 `setClip` 方法注入
- 仅在游玩场景（`FairyModeScene`、`PlayMovieScene`）中尝试注入
- **BGA/BGM 同步**：通过 `BgaBgmSyncManager` 自动同步 BGA 与 BGM
  - BGA 开始播放时立即按 BGM 时间同步
  - 每 0.1 秒监控同步状态并在偏差超过 0.1 秒时重新同步
  - 通过 `cBGMBeatManager.getCurrentSample()` 或 `getAudioSorceCurrentTime()` 获取 BGM 时间
  - 支持多个 `VideoPlayer`（同步所有已启用的 `VideoPlayer`）

### 2-1. 预览 BGM 注入（选曲界面）
- 在选曲界面选中自制谱面时自动播放预览 BGM
- **实现类**：`AudioClipPatch`、`CustomBgmPlayer`、`GameFlowHooks`
- **核心方法**：
  - Hook `cMusicSelectSceneUIUpdater.noticeChangedMusic()`（`AudioClipPatch.NoticeChangedMusicPostfix`）
  - Hook `cMusicSelectSceneSelectingMusicUI.coOpen()`（`GameFlowHooks.CoOpenPrefix`）
- **工作方式**：
  - 选中自制谱面时（调用 `noticeChangedMusic` 或 `coOpen`）：
    - 通过 `CustomBgmPlayer.InjectCustomBgm()` 创建新 `AudioSource` 并注入自定义 BGM
    - 通过 `PreviewAudioManager.StopPreviewAndAmbient()` 停止原版预览/环境音
    - 开始循环播放自定义 BGM
    - 通过 `CustomAssetManager.LoadCustomArtwork()` 加载自定义插画
    - 通过 `ArtworkUpdater.UpdateArtwork()` 更新插画
  - 选中自带曲目时：
    - 通过 `CustomBgmPlayer.CleanupAndRestore()` 清理自定义 BGM 并恢复原版预览
- **`CustomBgmPlayer` 特点**：
  - 创建独立的 `GameObject` 与 `AudioSource`（`CustomPreviewBGM`）
  - 使用 `DontDestroyOnLoad` 在场景切换时保持存在
  - 支持循环播放
  - 进入游玩场景时自动清理
- **`coOpen` Hook**：
  - Hook `cMusicSelectSceneSelectingMusicUI.coOpen()` 方法以检测自制谱面
  - 通过 `mCurrentDispData.mMusicSelectData.musicID` 获取当前选中曲目的 `MusicID`
  - 若为自制谱面则自动加载插画与 BGM
  - 一并 Hook `coClose()` 方法以监控关闭行为

### 3. 音符数据转储（调试模式）
- **调试模式**：可通过 MelonPreferences 配置文件控制
  - 配置文件路径：`UserData/MelonPreferences.cfg`
  - 配置项：`[GUNVOLT_RECORDS_Cychronicle]` 节中的 `DebugMode = true` 或 `false`（默认：`false`）
  - 游戏运行期间修改配置后需要重启生效
- 仅在启用调试模式时生成 JSON 文件
- 将音符生成前后的音符数组转储为 JSON 文件
- 将原版游戏谱面与 BMS 谱面分别保存为独立文件
- 文件保存路径：游戏安装目录下的 `note` 文件夹
- 文件格式：
  - `original_BeforeCreateAllNote_*.json` - 原版游戏谱面（BMS 注入前）
  - `bms_BeforeCreateAllNote_*.json` - BMS 谱面（BMS 注入后、`createAllNote` 前）
  - `bms_AfterCreateAllNote_*.json` - BMS 谱面（`createAllNote` 后）
- **长按/精灵音符调试**：递归序列化 `connectNodeDataArray` 字段以便查看音符连接结构
- **JSON 格式**：采用缩进格式化提升可读性
- 用于调试与分析

## 项目结构与主要类详解

### `Core/`
- **`SceneDetector.cs`**：模组入口点
  - `OnInitializeMelon()`：模组初始化
    - `MusicInjector.Initialize()`：初始化曲目列表注入系统（Harmony 补丁）
    - 通过 MelonPreferences 读取调试模式配置
    - 创建 `hwa` 文件夹
    - `AlbumManager.ScanAlbums()`：扫描专辑文件夹并映射文件
    - `GameTypeLoader.Initialize()`：加载游戏类型
    - `BmsParser.ParseBmsFile()`：解析 BMS 文件（按专辑）
    - `NoteArrayHooks.Initialize()`：配置 Harmony Hook
    - `BgmInjector.Initialize()`：配置 BGM Hook
    - `BgmBgaInjector.Initialize()`：搜索 BGA/BGM 文件（按专辑）
    - `HarmonyHookManager.Initialize()`：监控 BGA 结束方法
- **`AlbumManager.cs`**：按专辑管理文件
  - `ScanAlbums()`：将 `hwa` 文件夹内的所有子文件夹扫描为专辑
  - `SelectAlbum()`：选择专辑（按文件夹路径或曲目信息）
  - `SelectAlbumByMusicID()`：按 `MusicID` 选择专辑
  - `GetCurrentBmsFile()`：返回当前选中专辑的 BMS 文件
  - `GetCurrentImageFile()`：返回当前选中专辑的图片文件
  - `GetCurrentBgmFile()`：返回当前选中专辑的 BGM 文件
  - `GetCurrentBgaFile()`：返回当前选中专辑的 BGA 文件
  - `GetCurrentSongInfo()`：返回当前选中专辑的曲目信息
  - `IsCustomChartMusicID()`：判断 `MusicID` 是否为自制谱面
  - 按专辑分别管理 BMS、图片、BGA、BGM 文件以支持多首自制谱面
  - `OnSceneWasLoaded()`：场景加载处理
    - `FairyModeScene`/`PlayMovieScene`：启动 BGA/BGM 注入并调整游戏结束时间
    - `RythmGameResultScene`：停止 BGM 注入
- **`HarmonyHookManager.cs`**：Harmony Hook 管理
  - `SearchBgaEndMethods()`：广范围搜索并 Hook BGA 结束相关方法
  - `SearchPauseStopMethods()`：搜索并 Hook 停止/暂停按钮相关方法
- **`GameTypeInspector.cs`**：搜索游戏类型并检查字段
- **`AssemblySearcher.cs`**：在程序集中搜索音符相关数据
- **`ReflectionHelper.cs`**：反射辅助方法
  - `FindMethod()`：查找类型与方法的辅助方法
  - `FindType()`：查找类型的辅助方法
- **`PlaySceneArtworkInjector.cs`**：在游玩场景中注入自定义插画
  - `StartArtworkInjection()`：启动插画注入协程（防止重复）
  - `TryInjectArtworkImmediately()`：尝试立即应用插画（性能优化）
  - 通过 `Image` 缓存优化性能
- **`SceneHandler.cs`**：按场景划分的处理逻辑
  - `HandleFairyModeScene()`：处理 `FairyModeScene`
  - `HandlePlayMovieScene()`：处理 `PlayMovieScene`
  - `StopPreviewBGMOnPlayScene()`：进入游玩场景时停止预览 BGM
- **`AssetLoader.cs`**：资源加载工具

### `Parsers/`
- **`BmsParser.cs`**：BMS 文件解析器
  - `ParseBmsFile()`：解析 BMS 文件
    - 提取 BPM 信息 (`#BPM`、`#BPMXX`)
    - 解析音符数据（通道 11–16、18）
    - `HoldNoteProcessor.MatchHoldNotes()`：匹配长按音符
    - `FairyNoteProcessor.MatchFairyNotes()`：匹配精灵音符
    - `CalculateTime()`：将 tick 换算为秒（考虑 BPM 变化）
  - `GetNoteType()`：将 BMS 值转换为 `NoteType`
  - `GetFlickDirection()`/`GetFairyDirection()`：将 BMS 值转换为 `NoteDirection`

### `Converters/`
- **`BmsNoteConverter.cs`**：将 BMS 音符转换为游戏音符
  - `ConvertBmsNotesToNoteCreateData()`：将 BMS 音符转换为 `NoteCreateData` 数组
    - 重置缓存 (`NoteCreateDataBuilder.ClearCache()`)
    - 按时间顺序排序
    - 分离长按/精灵结束音符（不添加到主数组）
    - `NoteCreateDataBuilder.CreateNoteCreateData()`：创建 `NoteCreateData`
    - `HoldNoteProcessor.ProcessHoldEndNotes()`：连接长按结束音符
    - `FairyNoteProcessor.ProcessFairyEndNotes()`：连接精灵结束音符
    - `SetLastNoteFlag()`：查找末尾音符并设置 `isLast`

### `Builders/`
- **`NoteCreateDataBuilder.cs`**：创建 `NoteCreateData` 并设置字段
  - `CreateNoteCreateData()`：将 `BmsNote` 转换为 `NoteCreateData`
    - `perfectSample`：`Time * 48000`（采样换算）
    - `directionIndex`：按音符类型自动设置
      - 长按：`EnumValueHelper.GetDirectionIndexFromLane()`（基于轨道）
      - 滑键/精灵：`EnumValueHelper.GetDirectionIndex()`（基于方向）
    - `turnDireciton`：用于精灵音符（从 `directionIndex` 提取 `LEFT`/`RIGHT`）
  - `GetBmsNoteFromNoteCreateData()`：通过基于 Time 的 Dictionary 缓存实现 O(1) 查找
  - `ClearCache()`：重置缓存
- **`NoteConstructorHelper.cs`**：`NoteCreateData` 构造函数辅助类
- **`NoteFieldInitializer.cs`**：`NoteCreateData` 字段初始化器

### `Loaders/`
- **`GameTypeLoader.cs`**：游戏类型加载与初始化
  - `Initialize()`：加载游戏类型
  - `FindNoteCreateDataType()`：查找 `NoteCreateData` 类型（直接查找 → 全量搜索 → 从 `createNote` 方法/字段提取）
  - `FindEnumTypes()`：查找所有 Enum 类型

### `Injectors/`
- **`BgmBgaInjector.cs`**：BGA/BGM 注入主类
  - `Initialize()`：搜索 BGA/BGM 文件（按专辑，使用 `AlbumManager`）
  - `StartInjection()`：启动注入（设置游玩场景标志、启动协程）
  - `InjectBgmBgaCoroutine()`：定期检查（每 2 秒尝试注入 BGA/BGM）
- **`PatchApplier.cs`**：Harmony 补丁应用器
  - `Initialize()`：初始化补丁应用器
  - `PatchCoverImageTypes()`：对封面图片相关类型打补丁
  - `PatchAudioClipTypes()`：对音频片段相关类型打补丁
  - `PatchTextTypes()`：对文本设置相关类型打补丁
  - `PatchSelectingMusicUITypes()`：对 `cMusicSelectSceneSelectingMusicUI` 类型打补丁
    - Hook `coOpen()`、`coClose()` 方法
  - `PatchFairyModeNotesManagerTypes()`：对 `cFairyModeNotesManager` 类型打补丁
    - Hook `setIsAutoPlay()` 方法
- **`BgaInjector.cs`**：BGA 注入逻辑
  - `TryInjectBgaCoroutine()`：为所有启用的 `VideoPlayer` 设置 BGA
    - 检查文件大小并动态调整超时（每 100MB 增加 1 秒，上限 60 秒）
    - 设置 `VideoPlayer.url`、Prepare、Play
- **`BgmInjector.cs`**：BGM 注入主类
  - `TryInjectBgmCoroutine()`：尝试注入 BGM（最多 10 次）
    - 查找 `cBGMBeatManager` 实例（带缓存）
    - 通过 `BgmLoader.LoadAndInjectAudioClip()` 注入
  - `SetBgmLength()`/`GetBgmLength()`：保存/获取 BGM 时长
- **`BgmLoader.cs`**：BGM 文件加载与注入逻辑
  - `LoadAndInjectAudioClip()`：通过 `UnityWebRequestMultimedia.GetAudioClip` 加载音频
    - 检查文件大小并动态调整超时（每 10MB 增加 1 秒，上限 60 秒）
    - 调用 `setClip`、通过 `VerifyInjection()` 验证注入、通过 `RequestPlayAudio()` 开始播放
    - 通过 `BgmFinishTimeManager.SetFinishTime()` 设置游戏结束时间
  - `TryInjectViaSorceField()`：尝试直接访问 `_sorce` 字段（备用方法）
  - `VerifyInjection()`：检查 `getAudioClip`、`AudioSource.clip`
- **`BgmFinishTimeManager.cs`**：游戏结束时间调整
  - `SetFinishTime()`：取 BGM 时长与末尾音符时间中的较大值
  - `GetTargetFinishTime()`：返回已设置的目标结束时间
- **`BgmGameEndMonitor.cs`**：游戏结束监控
  - `AdjustMusicDataForBgmLength()`：调整 `mRythmGameMusicData` 的 4 个字段
    - `musicFadeOutEndSample`：BGM 时长（采样）
    - `musicFadeOutStartSample`：BGM 时长 - 1 秒（采样）
    - `screenFadeOutStartSample`：BGM 时长 - 1.5 秒（采样）
    - `screenFadeOutEndSample`：BGM 时长（采样）
  - `AdjustMusicDataOnSceneLoad()`：加载游玩场景时自动调整
  - `MonitorGameEndPrefix/Postfix()`：Hook `coMonitorGameEnd`（当前允许测试模式执行）
- **`BgmMonitorCoroutine.cs`**：BGM 监控协程
  - `StartBgmMonitorCoroutine()`：启动 BGM 监控协程
  - `MonitorBgmFinishCoroutine()`：每 0.1 秒检查一次 BGM 播放时间
    - 到达 BGM 时长时调用 `requestCommonRythmGameEnd()` 切换至结算界面
- **`BgmInjectorHooks.cs`**：BGM Injector Harmony Hook 初始化
  - `Initialize()`：配置 `cBGMBeatManager`、`cRythmGameManager` 方法 Hook
- **`BgmMethodCallHooks.cs`**：BGM 方法调用 Hook
  - `MethodCallPostfix/PostfixVoid()`：Hook 方法调用（仅记录重要方法）
  - `HandleImportantMethodCall()`：在调用 `requestPlayAudio` 时检测注入的 BGM 并启动监控协程
  - `SetTimePrefix()`：Hook `setTime` prefix（应用时间限制）
- **`BgaVideoHooks.cs`**：BGA/视频相关 Hook
  - `VideoPlayerStopPrefix()`：Hook `VideoPlayer.Stop()`（输出调用栈、120 秒附近输出警告）
- **`BgmFormattingUtils.cs`**：格式化工具
- **`GameTypeSearcher.cs`**：游戏类型搜索
- **`BgaBgmSyncManager.cs`**：BGA/BGM 同步管理
  - `StartSync()`：BGA 开始播放时启动与 BGM 的同步
  - `SyncBgaToBgm()`：将 BGA 同步到 BGM 时间
  - `SyncCoroutine()`：持续同步监控（每 0.1 秒检查一次）
  - `GetCurrentAudioSource()`：查找 BGM 音频源（优先 `cBGMBeatManager`）
  - `GetBgmTimeFromManager()`：从 `cBGMBeatManager` 获取 BGM 时间

### `Processors/`
- **`HoldNoteProcessor.cs`**：长按音符匹配与处理
  - `MatchHoldNotes()`：在 BMS 解析阶段匹配长按开始 (`02`) 与结束 (`19`)，计算 `Duration`
  - `ProcessHoldEndNotes()`：将长按结束音符添加到 `connectNodeDataArray`
    - 构建 Dictionary（以 `Lane + IsLeft + EndTime` 为键，O(1) 查找）
    - 将结束音符的 `directionIndex` 设为 `CENTER_MIDDLE`
- **`FairyNoteProcessor.cs`**：精灵音符匹配与处理
  - `MatchFairyNotes()`：在 BMS 解析阶段匹配精灵开始 (`11-18`) 与结束 (`1A-1B`)，计算 `Duration`
  - `ProcessFairyEndNotes()`：将精灵结束音符添加到 `connectNodeDataArray`
    - 构建 Dictionary（以 `Lane + IsLeft + EndTime` 为键，O(1) 查找）
    - 将结束音符的 `directionIndex` 设为 `CENTER_TOP`
    - 将起始音符的 `turnDireciton` 复制给结束音符
- **`NoteProcessorHelper.cs`**：音符处理器公共工具
  - `AddEndNoteToConnectNodeArray()`：向 `connectNodeDataArray` 添加结束音符
    - 将结束音符单独转换为 `NoteCreateData`（不添加到主数组）
    - 设置 `directionIndex`、`noteSize`
    - `copyTurnDirection` 选项（用于精灵音符）

### `Hooks/`
- **`NoteArrayHooks.cs`**：音符数组 Hook 与注入
  - `Initialize()`：配置 Harmony Hook，初始化 `NoteArrayJsonDumper`
  - `UpdateBmsNotes()`：切换专辑时更新 BMS 音符
  - `CreateAllNotePrefix()`：转储原版谱面、注入 BMS 音符、转储 BMS 谱面
  - `CreateAllNotePostfix()`：转储 BMS 谱面（`createAllNote` 之后）
  - `LoadFairyNoteDatasJsonToArrayPrefix()`：注入 BMS 音符
  - `InjectBmsNotes()`：将 BMS 音符转换为 `NoteCreateData` 并注入 `mFairyNoteCreateDataArray`
- **`GameFlowHooks.cs`**：游戏流程相关 Hook
  - `CoOpenPrefix()`：Hook `cMusicSelectSceneSelectingMusicUI.coOpen()`
    - 检测自制谱面并加载插画/BGM
    - 通过 `mCurrentDispData.mMusicSelectData.musicID` 确认 `MusicID`
    - `UpdateCustomChartTitle()`：自制谱面检测与资源加载逻辑
  - `CoClosePrefix()`：Hook `cMusicSelectSceneSelectingMusicUI.coClose()`
    - 监控关闭行为
  - `SetIsAutoPlayPrefix/Postfix()`：Hook `cFairyModeNotesManager.setIsAutoPlay()`
    - 监控自动演奏设置（当前仅输出日志）

### `Patches/`
- **`AudioClipPatch.cs`**：选曲界面预览 BGM 注入
  - `NoticeChangedMusicPostfix()`：Hook `noticeChangedMusic`
    - 选择自制谱面时：调用 `CustomBgmPlayer.InjectCustomBgm()`
    - 选择自带曲目时：调用 `CustomBgmPlayer.CleanupAndRestore()`
- **`CustomBgmPlayer.cs`**：自定义预览 BGM 播放管理
  - `InjectCustomBgm()`：创建新 `AudioSource` 并注入自定义 BGM
  - `Cleanup()`：清理自定义 BGM
  - `CleanupAndRestore()`：清理自定义 BGM 并恢复原版预览
- **`MusicInjector.cs`**：Harmony 补丁初始化
  - `Initialize()`：初始化曲目列表注入系统
  - 通过 `PatchApplier` 对多种类型应用补丁
- **`ArtWorkPatch.cs`**：自定义插画补丁
  - 在选曲界面与游玩场景替换自定义插画
- **`ArtworkUpdater.cs`**：插画更新管理
- **`InitializeDatasPatch.cs`**：曲目列表初始化补丁
  - `Postfix()`：将自制谱面添加到曲目列表
- **`MusicTitlePatch.cs`**：曲目标题补丁
  - `GetMusicTitlePostfix()`：返回自制谱面标题
- **`TextPatch.cs`**：文本补丁
  - 在游玩场景显示自制谱面标题
- **`PreviewAudioManager.cs`**：预览音频管理
  - `StopPreviewAndAmbient()`：停止原版预览/环境音
  - `RestoreMutedAudioSources()`：恢复原版预览
- **`AudioSourceFinder.cs`**：音频源查找工具

### `Helpers/`
- **`NoteArrayJsonDumper.cs`**：音符数组 JSON 转储
  - `Initialize()`：检查调试模式配置，创建 `note` 文件夹
  - `DumpNoteArray()`：将音符数组转储为 JSON（递归序列化，包含 `connectNodeDataArray`）
  - `SerializeNoteCreateData()`：递归序列化 `NoteCreateData`
  - `FormatJson()`：生成缩进格式 JSON
- **`EnumValueHelper.cs`**：Enum 值获取与转换
  - `GetEnumValue()`：获取 Enum 值（支持缓存）
  - `GetNoteTypeId()`：将 `NoteType` 转换为 `NoteTypeId` Enum
  - `GetDirectionIndex()`：将 `NoteDirection` 转换为 `NoteDirectionIndex` Enum
  - `GetDirectionIndexFromLane()`：按轨道自动设置 `directionIndex`（用于长按音符）
  - `GetSubLaneType()`：将 `Lane` 转换为 `NoteSubLaneType` Enum
- **`FieldAccessHelper.cs`**：字段访问与缓存
  - `GetCachedField()`：缓存字段信息（减少重复 Reflection 调用）
  - `SetFieldValue()`：设置字段值（使用缓存的字段信息）
  - `GetFieldValue()`：读取字段值（使用缓存的字段信息）
- **`ErrorLogger.cs`**：统一错误日志辅助类
  - `LogException()`：以标准格式记录异常（`Error` 级别）
    - 自动处理上下文信息、附加消息与 `InnerException`
    - 自动包含堆栈跟踪
  - `LogWarning()`：以警告级别记录非致命错误
    - 将异常信息记录为警告（用于非致命错误）

### 其他类
- **`CustomAssetManager.cs`**：管理自定义插画与 BGM
  - `LoadCustomArtwork()`：加载自定义插画（`1024x1024` 图片缩小 50% 转为 `512x512`）
  - `LoadCustomPreviewBGM()`：加载自定义预览 BGM
  - `IsCustomChart()`：根据 `MusicID` 或 `MusicData` 判断是否为自制谱面
  - `GetCustomArtwork()`：返回已加载的自定义插画 `Sprite`
  - `IsImageLoaded()`：检查指定路径的图片是否已加载（性能优化）
- **`MusicInjector.cs`**：Harmony 补丁初始化与管理
  - `Initialize()`：初始化曲目列表注入系统
  - `DelayedPatch()`：等待游戏程序集加载后应用补丁

## 工作原理

### 整体流程图
```text
1. 游戏启动
   ↓
2. 模组初始化 (SceneDetector.OnInitializeMelon)
   ├─ MusicInjector.Initialize() - 初始化曲目列表注入系统
   │  ├─ 创建 Harmony 实例
   │  ├─ PatchApplier.Initialize() - 初始化补丁应用器
   │  ├─ 启动 DelayedPatch() 协程 (等待游戏程序集加载)
   │  └─ 应用 Harmony 补丁:
   │     ├─ initalizeDatas (曲目列表初始化) - InitializeDatasPatch
   │     ├─ noticeChangedMusic (选曲变更) - AudioClipPatch
   │     ├─ getMusicTitle (获取曲目标题) - MusicTitlePatch
   │     ├─ 封面图片相关类型补丁 - PatchApplier.PatchCoverImageTypes()
   │     ├─ 音频片段相关类型补丁 - PatchApplier.PatchAudioClipTypes()
   │     └─ 文本设置相关类型补丁 - PatchApplier.PatchTextTypes()
   ├─ 通过 MelonPreferences 检查调试模式配置
   ├─ 创建 hwa 文件夹
   ├─ AlbumManager.ScanAlbums() - 扫描专辑文件夹
   │  └─ 将 hwa 文件夹内的所有子文件夹识别为专辑
   │  └─ 按专辑映射 BMS、图片、BGA、BGM 文件
   ├─ GameTypeLoader.Initialize() - 加载游戏类型
   │  └─ 从 Assembly-CSharp.dll 提取 NoteCreateData、Enum 类型
   ├─ 扫描并解析 BMS 文件 (BmsParser.ParseBmsFile, 按专辑)
   │  ├─ 提取 BPM 信息 (#BPM, #BPMXX)
   │  ├─ 解析音符数据 (通道 11-16, 18)
   │  ├─ 匹配长按音符 (HoldNoteProcessor.MatchHoldNotes)
   │  ├─ 匹配精灵音符 (FairyNoteProcessor.MatchFairyNotes)
   │  └─ 计算时间 (tick → 秒转换, 考虑 BPM 变化)
   ├─ BmsNoteConverter.Initialize() - 初始化游戏类型
   ├─ NoteArrayHooks.Initialize() - 配置 Harmony Hook
   │  └─ Hook createAllNote, createNote, loadFairyNoteDatasJsonToArray
   ├─ BgmInjector.Initialize() - 配置 Harmony Hook
   │  └─ BgmInjectorHooks.Initialize() - Hook cBGMBeatManager 方法
   ├─ BgmBgaInjector.Initialize() - 搜索 BGA/BGM 文件 (按专辑)
   │  ├─ GameTypeSearcher.SearchGameTypes() - 搜索游戏类型
   │  ├─ AlbumManager.GetCurrentBgaFile() - 当前专辑的 BGA 文件
   │  └─ AlbumManager.GetCurrentBgmFile() - 当前专辑的 BGM 文件
   └─ HarmonyHookManager.Initialize() - 监控 BGA 结束与暂停方法
   ↓
3. 选曲界面 (MusicSelectScene)
   ├─ Hook initalizeDatas (InitializeDatasPatch.Postfix)
   │  └─ 将自制谱面添加到曲目列表
   ├─ Hook noticeChangedMusic (AudioClipPatch.NoticeChangedMusicPostfix)
   │  ├─ 选择自制谱面时:
   │  │  ├─ AlbumManager.SelectAlbumByMusicID() - 选择专辑
   │  │  ├─ CustomBgmPlayer.InjectCustomBgm() - 注入自定义预览 BGM
   │  │  ├─ PreviewAudioManager.StopPreviewAndAmbient() - 停止原版预览
   │  │  └─ ArtworkUpdater.UpdateArtwork() - 更新自定义插画
   │  └─ 选择自带曲目时:
   │     ├─ CustomBgmPlayer.CleanupAndRestore() - 清理自定义 BGM 并恢复原版
   │     └─ CustomAssetManager.SetCustomChartSelected(false)
   ├─ Hook coOpen (GameFlowHooks.CoOpenPrefix)
   │  ├─ 检测自制谱面 (检查 mCurrentDispData.mMusicSelectData.musicID)
   │  ├─ 选择自制谱面时:
   │  │  ├─ AlbumManager.SelectAlbumByMusicID() - 选择专辑
   │  │  ├─ CustomBgmPlayer.InjectCustomBgm() - 注入自定义预览 BGM
   │  │  ├─ PreviewAudioManager.StopPreviewAndAmbient() - 停止原版预览
   │  │  ├─ CustomAssetManager.LoadCustomArtwork() - 加载自定义插画
   │  │  └─ ArtworkUpdater.UpdateArtwork() - 更新自定义插画
   │  └─ 选择自带曲目时: 不处理 (提前退出)
   └─ Hook coClose (GameFlowHooks.CoClosePrefix)
      └─ 监控关闭行为 (仅输出日志)
   ↓
4. 加载游玩场景 (FairyModeScene, PlayMovieScene)
   ├─ CustomBgmPlayer.Cleanup() - 停止自定义预览 BGM (防止重复播放)
   ├─ ReloadCurrentAlbumAssets() - 重新加载当前专辑文件
   ├─ 调用 BgmBgaInjector.StartInjection(isPlayScene: true)
   └─ BgmGameEndMonitor.AdjustMusicDataOnSceneLoad() - 调整 4 个字段
   ↓
5. Hook createAllNote (NoteArrayHooks.CreateAllNotePrefix)
   ├─ 备份原始音符数组 (JSON 转储, 调试模式)
   ├─ 将 BMS 音符转换为 NoteCreateData (BmsNoteConverter.ConvertBmsNotesToNoteCreateData)
   │  ├─ 分离长按/精灵结束音符
   │  ├─ 主音符数组中仅添加起始音符
   │  ├─ HoldNoteProcessor.ProcessHoldEndNotes() - 连接长按结束音符
   │  └─ FairyNoteProcessor.ProcessFairyEndNotes() - 连接精灵结束音符
   └─ 替换 mFairyNoteCreateDataArray
   ↓
6. 调用 createNote (游戏内部)
   └─ 在游戏中生成转换后的音符
   ↓
7. BGA/BGM 注入 (定期检查, 每 2 秒, BgmBgaInjector.InjectBgmBgaCoroutine)
   ├─ BGA 注入 (BgaInjector.TryInjectBgaCoroutine)
   │  ├─ 查找 VideoPlayer (支持所有已启用的 VideoPlayer)
   │  ├─ 检查文件大小并调整超时 (每 100MB 增加 1 秒, 上限 60 秒)
   │  ├─ 设置 VideoPlayer.url 并 Prepare
   │  ├─ 通过 VideoPlayer.Play() 开始播放
   │  └─ 通过 BgaBgmSyncManager.StartSync() 启动 BGA/BGM 同步
   │     ├─ 查找 BGM 音频源 (优先 cBGMBeatManager)
   │     ├─ 即时同步 (SyncBgaToBgm)
   │     └─ 启动持续同步监控 (每 0.1 秒检查)
   └─ BGM 注入 (BgmInjector.TryInjectBgmCoroutine, 仅限游玩场景)
      ├─ 查找 cBGMBeatManager 实例 (带缓存)
      ├─ 检查文件大小并调整超时 (每 10MB 增加 1 秒, 上限 60 秒)
      ├─ 通过 UnityWebRequestMultimedia.GetAudioClip() 加载
      ├─ 通过 BgmLoader.LoadAndInjectAudioClip() 注入
      │  ├─ 通过 UnityWebRequestMultimedia.GetAudioClip() 加载音频文件
      │  ├─ 通过 cBGMBeatManager.setClip() 注入
      │  ├─ 验证注入 (检查 getAudioClip, AudioSource)
      │  ├─ 尝试直接访问 _sorce 字段 (备用方法)
      │  └─ 通过 BgmFinishTimeManager.SetFinishTime() 设置游戏结束时间
      ├─ 通过 cBGMBeatManager.requestPlayAudio() 开始播放
      ├─ 在 BgmMethodCallHooks.HandleImportantMethodCall() 中 Hook requestPlayAudio
      │  ├─ 检测注入的 BGM (确认片段名称)
      │  ├─ 重新调用 BgmFinishTimeManager.SetFinishTime() (再次确认 BGM 时长)
      │  └─ 通过 BgmMonitorCoroutine.StartBgmMonitorCoroutine() 启动 BGM 监控
      └─ 通过 BgmGameEndMonitor.AdjustMusicDataForBgmLength() 调整 4 个字段 (游玩场景加载时或 Hook coMonitorGameEnd 时)
         ├─ musicFadeOutEndSample: BGM 时长 (采样)
         ├─ musicFadeOutStartSample: BGM 时长 - 1 秒 (采样)
         ├─ screenFadeOutStartSample: BGM 时长 - 1.5 秒 (采样)
         └─ screenFadeOutEndSample: BGM 时长 (采样)
```

## 使用方法

### 1. 构建
```bash
# Windows
build.bat        # Release 构建
build_debug.bat  # Debug 构建
```

构建生成的 DLL 文件位于 `GUNVOLT RECORDS Cychronicle/bin/Debug/` 或 `bin/Release/`。

### 2. 安装
1. 进入已安装 MelonLoader 的 GUNVOLT RECORDS Cychronicle 游戏目录
2. 将构建好的 DLL 复制到 `Mods` 文件夹
3. 启动游戏

### 3. 放置 BMS 文件

#### 单专辑（直接使用 `hwa` 文件夹）
1. 在游戏安装目录下创建 `hwa` 文件夹
2. 将 BMS 文件（`*.bms`、`*.bme`、`*.bml`）放入 `hwa` 文件夹
3. （可选）将 BGA 视频文件（`*.mp4`）放入 `hwa` 文件夹
4. （可选）将 BGM 音频文件（`*.mp3`、`*.wav`、`*.ogg`）放入 `hwa` 文件夹
5. （可选）将曲目信息文件（`*.txt`）放入 `hwa` 文件夹

#### 多专辑（使用子文件夹）
1. 在游戏安装目录下创建 `hwa` 文件夹
2. 为每首自制谱面在 `hwa` 文件夹内创建单独的子文件夹（例如：`hwa/Album1/`、`hwa/Album2/`）
3. 在每个专辑文件夹内放入对应谱面的文件：
   - BMS 文件（`*.bms`、`*.bme`、`*.bml`）
   - （可选）BGA 视频文件（`*.mp4`）
   - （可选）BGM 音频文件（`*.mp3`、`*.wav`、`*.ogg`）
   - （可选）封面图片（`*.jpg`、`*.png`、`*.jpeg`）
   - （可选）曲目信息文件（`*.txt`）
4. `AlbumManager` 会自动扫描并管理所有专辑文件夹
5. 选曲时根据 `MusicID` 自动选择对应专辑

## BMS 文件格式

### 支持的通道
- **通道 `11-16`**：普通轨道（映射到游戏轨道）
- **通道 `18`**：特殊轨道

### 音符类型
- **`01`**：普通音符（Tap）
- **`02`**：长按开始（`Hold`） - 与 `19` 配对生成长按音符
- **`19`**：长按结束（`HoldEnd`） - 与 `02` 配对计算长按音符长度
- **`03-0A`**：滑键音符（`Flick`） - 按方向区分 8 方向滑键（`03`：左、`04`：左上、`05`：上、`06`：右上、`07`：右、`08`：右下、`09`：下、`0A`：左下）
- **`11-18`**：精灵音符（`Fairy`） - 按方向区分 8 方向精灵（`11`：左、`12`：左上、`13`：上、`14`：右上、`15`：右、`16`：右下、`17`：下、`18`：左下）
- **`1A-1B`**：精灵结束音符（`FairyEnd`） - 精灵音符的结束

### BPM 头部格式
- `#BPM`：设置基础 BPM
- `#BPMXX`：在指定 measure 变更 BPM（`XX` 为十六进制 BPM 索引）
- BPM 变化以 `#XXXYY:ZZ` 格式随 measure 一同指定

## 技术栈

- **.NET Framework 4.7.2**：项目目标框架
- **MelonLoader**：Unity 游戏模组框架
- **Harmony**：运行时方法补丁库
- **Unity Engine**：游戏引擎（用于引用）
  - `UnityEngine.CoreModule`
  - `UnityEngine.AudioModule`
  - `UnityEngine.VideoModule`
  - `UnityEngine.UnityWebRequestModule`
  - `UnityEngine.UnityWebRequestAudioModule`

## 性能优化

项目为处理大体积 BMS 文件和大量音符采用了多项性能优化技术：

1. **字段访问缓存** (`FieldAccessHelper`)：
   - 使用 `Dictionary` 缓存通过 Reflection 进行的字段访问，减少重复调用
   - 使用 `TryGetValue` 实现 O(1) 字段查找
   - 仅查询一次字段信息以提高性能

2. **音符查找优化** (`NoteCreateDataBuilder`)：
   - 基于 Time 的 Dictionary 缓存（在 `GetBmsNoteFromNoteCreateData` 中实现 O(1) 查找）
   - 通过引用比较 (`ReferenceEquals`) 提高缓存失效准确性
   - 将 Time 四舍五入到 `0.001` 秒作为键（防止浮点误差）
   - 转换开始时调用 `ClearCache()` 重置缓存

3. **长按/精灵音符匹配优化** (`HoldNoteProcessor`、`FairyNoteProcessor`)：
   - 基于 Dictionary 的快速查找（以 `Lane + IsLeft + EndTime` 作为键）
   - 用 O(1) 查找替代线性搜索以提高性能
   - 通过预调用预热缓存

4. **BGA/BGM 注入优化** (`BgmBgaInjector`、`BgaInjector`、`BgmInjector`、`BgmLoader`)：
   - 实例缓存（减少重复搜索）
   - 大文件支持（动态超时调整）
   - 按功能拆分职责到独立类，提高代码可读性与可维护性
   - 在 Harmony Hook 中排除每帧调用的方法以优化性能
   - 将 BGM 加载与注入逻辑拆分至 `BgmLoader`，提高复用性
   - 将游戏结束时间管理拆分至 `BgmFinishTimeManager`，实现职责分离

5. **音符转换优化** (`BmsNoteConverter`)：
   - 仅排序一次（按时间顺序排序后处理）
   - 将长按/精灵结束音符分离处理，尽量减小主数组体积
   - 通过重置缓存 (`NoteCreateDataBuilder.ClearCache()`) 提高内存效率

6. **Enum 值缓存** (`EnumValueHelper`)：
   - 将 Enum 值解析结果缓存至 `Dictionary`
   - 以 `Type.FullName + valueName` 为键实现 O(1) 查找

7. **Reflection 字段信息缓存** (`BgmGameEndMonitor`)：
   - 缓存 `mRythmGameMusicData` 字段信息以减少重复 Reflection 调用
   - 缓存上次调整后的值以防止无意义的 `SetValue` 调用

## 代码质量改进

### 消除重复代码
1. **统一场景处理逻辑** (`SceneDetector.cs`)：
   - 将 `HandleFairyModeScene()` 与 `HandlePlayMovieScene()` 的重复逻辑整合到公共方法 `HandlePlayScene()`
   - 代码行数从约 50 行减少至 30 行

2. **统一结束音符检查逻辑** (`BmsNoteConverter.cs`)：
   - 将长按与精灵结束音符的检查逻辑整合到公共方法 `CheckMissingEndNotes()`
   - 代码行数从约 100 行减少至 50 行

3. **统一 Prefix 方法** (`NoteArrayHooks.cs`)：
   - 将 `CreateAllNotePrefix()` 与 `LoadFairyNoteDatasJsonToArrayPrefix()` 的重复逻辑整合到公共方法 `TryInjectBmsNotes()`
   - 提升异常处理一致性（自动包含堆栈跟踪）

4. **重构构造函数查找逻辑** (`NoteCreateDataBuilder.cs`)：
   - 将重复的构造函数尝试逻辑整合为 `TryFindConstructor()` 方法
   - 将构造函数签名定义为数组并以遍历方式改进
   - 代码行数从约 200 行减少至 80 行

### 提升错误处理一致性
1. **新增 `ErrorLogger` 辅助类** (`Helpers/ErrorLogger.cs`)：
   - 在所有 `catch` 块中使用统一的错误日志模式
   - `LogException()`：以标准格式记录异常（`Error` 级别）
   - `LogWarning()`：以警告级别记录非致命错误
   - 自动处理 `InnerException`
   - 自动包含上下文信息与堆栈跟踪

2. **标准化错误处理**：
   - 将约 27 个 `catch` 块统一改为使用 `ErrorLogger`
   - 确保错误消息格式一致
   - 提升可维护性（错误日志逻辑集中管理）

## 注意事项

1. **游戏版本兼容性**：游戏更新时部分功能可能无法正常工作。
2. **BMS 文件格式**：仅支持遵循标准 BMS 格式的文件。
3. **性能**：BMS 文件过大或音符过多时可能出现性能下降。（已通过优化改进）
4. **精灵音符**：精灵音符采用与长按音符相同的处理方式，并通过 `turnDireciton` 字段设置旋转方向。
5. **大体积文件**：BGA/BGM 文件非常大时（500MB 以上）加载时间可能会变长。
6. **内存占用**：大体积音频文件（WAV，200MB 以上）内存占用可能较高，建议使用 OGG/MP3。

## 已知限制

- **BGM 注入**：仅在游玩场景中尝试，最多重试 10 次。
- **精灵音符**：精灵音符采用与长按音符相同的方式处理，并通过 `turnDireciton` 字段设置旋转方向。
- **重开时注入**：重新开始游戏时会自动重新注入 BGM/BGA/BMS 音符。
- **BMS 文件**：仅解析当前选中专辑的第一个 BMS 文件；若有多个文件，将使用第一个文件。
- **专辑管理**：`AlbumManager` 会自动扫描并管理专辑，但选曲时需根据 `MusicID` 自动选择对应专辑。
- **BPM 变化**：存在复杂 BPM 变化时准确度可能下降；当前实现仅支持基础 BPM 与简单 BPM 变化。
- **调试模式**：仅在开启调试模式时生成 JSON 转储，高密度谱面的文件体积可能很大。需要在 `UserData/MelonPreferences.cfg` 中设置 `DebugMode = true`。
- **游戏结束时间调整**：取注入 BGM 时长与末尾音符时间中的较大值作为游戏结束时间。由 `BgmFinishTimeManager` 管理，并在 `BgmInjectorHooks.SetTimePrefix()` 中将 `cBGMBeatManager.setTime()` 作为 prefix Hook 以应用时间上限。
- **BMS 编写注意事项**：
  - **必须放置精灵结束音符**：使用精灵音符 (`11-18`) 时必须放置精灵结束音符 (`1A-1B`)，否则**将拒绝注入 BMS 音符**，日志会输出 `"BMS 파일을 다시 확인해보세요!"`。
  - **必须放置长按结束音符**：使用长按音符 (`02`) 时必须放置长按结束音符 (`19`)，否则**将拒绝注入 BMS 音符**，日志会输出 `"BMS 파일을 다시 확인해보세요!"`。
- **Harmony Hook**：
  - `BgmInjectorHooks` 会 Hook `cBGMBeatManager` 与 `cRythmGameManager` 的主要方法用于调试和监控，已排除每帧调用的方法以尽量减少性能影响。调用 `requestPlayAudio` 时会自动检测注入的 BGM 以调整游戏结束时间，并自动搜索并 Hook 游戏结束/通关相关方法。
  - `BgaVideoHooks` Hook `VideoPlayer` 以监控 BGA 状态。
  - `HarmonyHookManager` 会广范围搜索并 Hook BGA 结束及停止/暂停按钮相关方法。
- **BGM 加载与注入**：
  - `BgmLoader.LoadAndInjectAudioClip()`：负责加载 BGM 文件、调用 `setClip` 与验证注入。
  - `BgmLoader.TryInjectViaSorceField()`：尝试直接访问 `_sorce` 字段等备用注入方法。
  - `BgmLoader.VerifyInjection()`：注入后检查 `getAudioClip()`、`AudioSource.clip`。
  - `BgmLoader.RequestPlayAudio()`：调用 `requestPlayAudio()` 方法。
  - `BgmLoader.GetAudioType()`：根据文件扩展名返回 `AudioType`（`MPEG`、`WAV`、`OGGVORBIS`）。

## 详细文档

### 指南文档
- **[长按音符处理指南](홀드_노트_처리_가이드.md)**：长按音符匹配与处理逻辑详细说明
- **[游戏结束时间调整指南](게임_종료_시간_조정_가이드.md)**：4 个字段调整及游戏结束时间管理详细说明
- **[BMS 解析与转换逻辑指南](BMS_파싱_및_변환_로직_가이드.md)**：BMS 文件解析与游戏音符转换逻辑详细说明
- **[自动演奏结果拦截指南](../GRC%20판정%20조작모드-zh-CN/오토플레이_결과_차단_가이드.md)**：自动演奏成绩保存/最佳/通关记录拦截及结算界面最高分显示处理说明

### 游戏代码分析文档
- **[游戏架构概述](게임_아키텍처_개요.md)**：游戏架构与命名空间结构
- **[游戏类结构](게임_클래스_구조.md)**：核心类与数据结构详细说明
- **[游戏流程与方法](게임_플로우_및_메서드.md)**：游戏流程与方法行为详细说明
- **[BGM/BGA 管理系统](BGM_BGA_관리_시스템.md)**：BGM/BGA 管理系统详细说明
- **[游戏结束逻辑](게임_종료_로직.md)**：游戏结束逻辑及模组交互详细说明

### 其他文档
- **[代码评审](코드_리뷰_및_비유.md)**：整体系统类比与设计原则说明

## 许可证

本项目仅用于个人使用与学习目的。
