[한국어](../GRC%20커스텀%20리드미/README.md) · [English](../GRC%20커스텀%20리드미-en/README.md) · [日本語](../GRC%20커스텀%20리드미-ja/README.md) · [简体中文](../GRC%20커스텀%20리드미-zh-CN/README.md)

> このドキュメントは韓国語版の翻訳です。

# GUNVOLT RECORDS Cychronicle - BMS カスタム譜面 MOD

GUNVOLT RECORDS Cychronicle ゲーム向けの MelonLoader ベースカスタム MOD です。BMS ファイルをパースしてカスタム譜面を注入し、BGA/BGM を差し替える機能を提供します。

## 主な機能

### 1. BMS ファイルパースおよびカスタム譜面注入
- `hwa` フォルダにある BMS ファイル（`*.bms`、`*.bme`、`*.bml`）を自動スキャン
- BMS ファイルをパースしてゲームの `NoteCreateData` 形式に変換
- ゲームの `cFairyModeNotesManager.mFairyNoteCreateDataArray` にパース済みノーツを注入してカスタム譜面としてプレイ可能
- 対応ノーツタイプ:
  - **通常ノーツ (`01`)**: Touch ノーツに変換
  - **ホールドノーツ (`02-19`)**: Hold ノーツに変換（`02`: ホールド開始、`19`: ホールド終端）
  - **フリックノーツ (`03-0A`)**: Flick ノーツに変換（8 方向フリック: `03`=左、`04`=左上、`05`=上、`06`=右上、`07`=右、`08`=右下、`09`=下、`0A`=左下）
  - **フェアリーノーツ (`11-18`)**: Fairy ノーツに変換（8 方向フェアリー、`1A-1B` とペアになってフェアリーノーツを生成）

### 2. BGA/BGM 差し替えおよび同期
- `hwa` フォルダの動画ファイル（`*.mp4`）を自動的に BGA として差し替え
- `hwa` フォルダのオーディオファイル（`*.mp3`、`*.wav`、`*.ogg`）を自動的に BGM として差し替え
- **BGA**: Unity `VideoPlayer` を使用してストリーミング再生
- **BGM**: ゲームの `cBGMBeatManager` を通じて `setClip` メソッドで注入
- プレイシーン（`FairyModeScene`、`PlayMovieScene`）でのみ注入を試行
- **BGA/BGM 同期**: `BgaBgmSyncManager` を通じて BGA と BGM を自動同期
  - BGA 再生開始時に BGM 時刻に合わせて即時同期
  - 0.1 秒ごとに同期状態を監視して再同期（0.1 秒以上の差が生じた場合）
  - `cBGMBeatManager.getCurrentSample()` または `getAudioSorceCurrentTime()` で BGM 時刻を取得
  - 複数 `VideoPlayer` 対応（有効なすべての `VideoPlayer` を同期）

### 2-1. プレビュー BGM 注入（楽曲選択画面）
- 楽曲選択画面でカスタム譜面選択時にプレビュー BGM を自動再生
- **実装クラス**: `AudioClipPatch`、`CustomBgmPlayer`、`GameFlowHooks`
- **主要メソッド**:
  - `cMusicSelectSceneUIUpdater.noticeChangedMusic()` フック（`AudioClipPatch.NoticeChangedMusicPostfix`）
  - `cMusicSelectSceneSelectingMusicUI.coOpen()` フック（`GameFlowHooks.CoOpenPrefix`）
- **動作方式**:
  - カスタム譜面選択時（`noticeChangedMusic` または `coOpen` 呼び出し）:
    - `CustomBgmPlayer.InjectCustomBgm()` で新しい `AudioSource` を作成しカスタム BGM を注入
    - `PreviewAudioManager.StopPreviewAndAmbient()` で元のプレビュー／環境音を停止
    - カスタム BGM 再生開始（ループ再生）
    - `CustomAssetManager.LoadCustomArtwork()` でカスタムアートワークを読み込み
    - `ArtworkUpdater.UpdateArtwork()` でアートワークを更新
  - 通常曲選択時:
    - `CustomBgmPlayer.CleanupAndRestore()` でカスタム BGM を整理し元のプレビューを復元
- **`CustomBgmPlayer` の特徴**:
  - 独立した `GameObject` と `AudioSource` を作成（`CustomPreviewBGM`）
  - `DontDestroyOnLoad` によりシーン遷移時も維持
  - ループ再生に対応
  - プレイシーン進入時に自動整理
- **`coOpen` フック**:
  - `cMusicSelectSceneSelectingMusicUI.coOpen()` メソッドをフックしてカスタム譜面を検出
  - `mCurrentDispData.mMusicSelectData.musicID` を通じて現在選択中の楽曲の `MusicID` を確認
  - カスタム譜面の場合は自動的にアートワークと BGM を読み込み
  - `coClose()` メソッドもフックして閉じる動作を監視

### 3. ノーツデータダンプ（デバッグモード）
- **デバッグモード**: MelonPreferences 設定ファイルで制御可能
  - 設定ファイル場所: `UserData/MelonPreferences.cfg`
  - 設定項目: `[GUNVOLT_RECORDS_Cychronicle]` セクションの `DebugMode = true` または `false`（デフォルト: `false`）
  - ゲーム実行中に設定を変更した場合は再起動が必要
- デバッグモードが有効な場合のみ JSON ファイルを生成
- ノーツ生成前後のノーツ配列を JSON ファイルとしてダンプ
- 元のゲーム譜面と BMS 譜面をそれぞれ別ファイルとして保存
- ファイル保存先: ゲームインストールフォルダ内の `note` フォルダ
- ファイル形式:
  - `original_BeforeCreateAllNote_*.json` - 元のゲーム譜面（BMS 注入前）
  - `bms_BeforeCreateAllNote_*.json` - BMS 譜面（BMS 注入後、`createAllNote` 前）
  - `bms_AfterCreateAllNote_*.json` - BMS 譜面（`createAllNote` 後）
- **ホールド／フェアリーノーツのデバッグ**: `connectNodeDataArray` フィールドを再帰的にシリアライズしてノーツ連結構造を確認可能
- **JSON 形式**: インデント整形により可読性を向上
- デバッグおよび解析用途

## プロジェクト構成および主要クラス詳細

### `Core/`
- **`SceneDetector.cs`**: MOD エントリポイント
  - `OnInitializeMelon()`: MOD 初期化
    - `MusicInjector.Initialize()`: 楽曲リスト注入システム初期化（Harmony パッチ）
    - MelonPreferences でデバッグモード設定を確認
    - `hwa` フォルダ作成
    - `AlbumManager.ScanAlbums()`: アルバムフォルダスキャンおよびファイルマッピング
    - `GameTypeLoader.Initialize()`: ゲーム型ロード
    - `BmsParser.ParseBmsFile()`: BMS ファイルパース（アルバム別）
    - `NoteArrayHooks.Initialize()`: Harmony フック設定
    - `BgmInjector.Initialize()`: BGM フック設定
    - `BgmBgaInjector.Initialize()`: BGA/BGM ファイル検索（アルバム別）
    - `HarmonyHookManager.Initialize()`: BGA 終了メソッド監視
- **`AlbumManager.cs`**: アルバム別ファイル管理
  - `ScanAlbums()`: `hwa` フォルダ内のすべてのサブフォルダをアルバムとしてスキャン
  - `SelectAlbum()`: アルバム選択（フォルダパスまたは楽曲情報から）
  - `SelectAlbumByMusicID()`: `MusicID` でアルバム選択
  - `GetCurrentBmsFile()`: 現在選択中のアルバムの BMS ファイルを返す
  - `GetCurrentImageFile()`: 現在選択中のアルバムの画像ファイルを返す
  - `GetCurrentBgmFile()`: 現在選択中のアルバムの BGM ファイルを返す
  - `GetCurrentBgaFile()`: 現在選択中のアルバムの BGA ファイルを返す
  - `GetCurrentSongInfo()`: 現在選択中のアルバムの楽曲情報を返す
  - `IsCustomChartMusicID()`: `MusicID` がカスタム譜面か確認
  - アルバムごとに BMS、画像、BGA、BGM ファイルを管理し、複数カスタム譜面に対応
  - `OnSceneWasLoaded()`: シーンロード処理
    - `FairyModeScene`/`PlayMovieScene`: BGA/BGM 注入開始、ゲーム終了時間調整
    - `RythmGameResultScene`: BGM 注入停止
- **`HarmonyHookManager.cs`**: Harmony フック管理
  - `SearchBgaEndMethods()`: BGA 終了関連メソッドの広範囲検索およびフック
  - `SearchPauseStopMethods()`: 停止／一時停止ボタン関連メソッドの検索およびフック
- **`GameTypeInspector.cs`**: ゲーム型探索およびフィールド確認
- **`AssemblySearcher.cs`**: アセンブリからノーツ関連データを探索
- **`ReflectionHelper.cs`**: リフレクションヘルパーメソッド
  - `FindMethod()`: 型とメソッドを検索するヘルパーメソッド
  - `FindType()`: 型を検索するヘルパーメソッド
- **`PlaySceneArtworkInjector.cs`**: プレイシーンでのカスタムアートワーク注入
  - `StartArtworkInjection()`: アートワーク注入コルーチン開始（重複防止）
  - `TryInjectArtworkImmediately()`: アートワーク即時適用試行（パフォーマンス最適化）
  - `Image` キャッシュによるパフォーマンス最適化
- **`SceneHandler.cs`**: シーン別処理ロジック
  - `HandleFairyModeScene()`: `FairyModeScene` 処理
  - `HandlePlayMovieScene()`: `PlayMovieScene` 処理
  - `StopPreviewBGMOnPlayScene()`: プレイシーン進入時のプレビュー BGM 停止
- **`AssetLoader.cs`**: アセット読み込みユーティリティ

### `Parsers/`
- **`BmsParser.cs`**: BMS ファイルパーサー
  - `ParseBmsFile()`: BMS ファイルパース
    - BPM 情報抽出 (`#BPM`、`#BPMXX`)
    - ノーツデータパース（チャンネル 11–16、18）
    - `HoldNoteProcessor.MatchHoldNotes()`: ホールドノーツマッチング
    - `FairyNoteProcessor.MatchFairyNotes()`: フェアリーノーツマッチング
    - `CalculateTime()`: tick を秒に変換（BPM 変化考慮）
  - `GetNoteType()`: BMS 値を `NoteType` に変換
  - `GetFlickDirection()`/`GetFairyDirection()`: BMS 値を `NoteDirection` に変換

### `Converters/`
- **`BmsNoteConverter.cs`**: BMS ノーツをゲームノーツに変換
  - `ConvertBmsNotesToNoteCreateData()`: BMS ノーツを `NoteCreateData` 配列に変換
    - キャッシュ初期化 (`NoteCreateDataBuilder.ClearCache()`)
    - 時間順にソート
    - ホールド／フェアリー終端ノーツ分離（メイン配列には追加しない）
    - `NoteCreateDataBuilder.CreateNoteCreateData()`: `NoteCreateData` 生成
    - `HoldNoteProcessor.ProcessHoldEndNotes()`: ホールド終端ノーツ連結
    - `FairyNoteProcessor.ProcessFairyEndNotes()`: フェアリー終端ノーツ連結
    - `SetLastNoteFlag()`: 最終ノーツ検索および `isLast` 設定

### `Builders/`
- **`NoteCreateDataBuilder.cs`**: `NoteCreateData` 生成およびフィールド設定
  - `CreateNoteCreateData()`: `BmsNote` を `NoteCreateData` に変換
    - `perfectSample`: `Time * 48000`（サンプル変換）
    - `directionIndex`: ノーツタイプに応じて自動設定
      - ホールド: `EnumValueHelper.GetDirectionIndexFromLane()`（レーンベース）
      - フリック／フェアリー: `EnumValueHelper.GetDirectionIndex()`（方向ベース）
    - `turnDireciton`: フェアリーノーツ用（`directionIndex` から `LEFT`/`RIGHT` を抽出）
  - `GetBmsNoteFromNoteCreateData()`: Time ベース Dictionary キャッシュによる O(1) 検索
  - `ClearCache()`: キャッシュ初期化
- **`NoteConstructorHelper.cs`**: `NoteCreateData` コンストラクタヘルパー
- **`NoteFieldInitializer.cs`**: `NoteCreateData` フィールド初期化

### `Loaders/`
- **`GameTypeLoader.cs`**: ゲーム型ロードおよび初期化
  - `Initialize()`: ゲーム型ロード
  - `FindNoteCreateDataType()`: `NoteCreateData` 型検索（直接検索 → 全体検索 → `createNote` メソッド／フィールドから抽出）
  - `FindEnumTypes()`: すべての Enum 型を検索

### `Injectors/`
- **`BgmBgaInjector.cs`**: BGA/BGM 注入メインクラス
  - `Initialize()`: BGA/BGM ファイル検索（アルバム別、`AlbumManager` 使用）
  - `StartInjection()`: 注入開始（プレイシーンフラグ設定、コルーチン開始）
  - `InjectBgmBgaCoroutine()`: 定期チェック（2 秒ごと、BGA/BGM 注入試行）
- **`PatchApplier.cs`**: Harmony パッチ適用器
  - `Initialize()`: パッチ適用器初期化
  - `PatchCoverImageTypes()`: カバー画像関連型パッチ
  - `PatchAudioClipTypes()`: オーディオクリップ関連型パッチ
  - `PatchTextTypes()`: テキスト設定関連型パッチ
  - `PatchSelectingMusicUITypes()`: `cMusicSelectSceneSelectingMusicUI` 型パッチ
    - `coOpen()`、`coClose()` メソッドフック
  - `PatchFairyModeNotesManagerTypes()`: `cFairyModeNotesManager` 型パッチ
    - `setIsAutoPlay()` メソッドフック
- **`BgaInjector.cs`**: BGA 注入ロジック
  - `TryInjectBgaCoroutine()`: 有効なすべての `VideoPlayer` に BGA を設定
    - ファイルサイズ確認およびタイムアウト動的調整（100MB ごとに 1 秒追加、最大 60 秒）
    - `VideoPlayer.url` 設定、Prepare、Play
- **`BgmInjector.cs`**: BGM 注入メインクラス
  - `TryInjectBgmCoroutine()`: BGM 注入試行（最大 10 回）
    - `cBGMBeatManager` インスタンス検索（キャッシュ）
    - `BgmLoader.LoadAndInjectAudioClip()` で注入
  - `SetBgmLength()`/`GetBgmLength()`: BGM 長の保存／取得
- **`BgmLoader.cs`**: BGM ファイル読み込みおよび注入ロジック
  - `LoadAndInjectAudioClip()`: `UnityWebRequestMultimedia.GetAudioClip` で音声読み込み
    - ファイルサイズ確認およびタイムアウト動的調整（10MB ごとに 1 秒追加、最大 60 秒）
    - `setClip` 呼び出し、`VerifyInjection()` で注入検証、`RequestPlayAudio()` で再生開始
    - `BgmFinishTimeManager.SetFinishTime()` でゲーム終了時間設定
  - `TryInjectViaSorceField()`: `_sorce` フィールド直接アクセス試行（代替方法）
  - `VerifyInjection()`: `getAudioClip`、`AudioSource.clip` 確認
- **`BgmFinishTimeManager.cs`**: ゲーム終了時間調整
  - `SetFinishTime()`: BGM 長と最終ノーツ時間のうち大きい方に設定
  - `GetTargetFinishTime()`: 設定された目標終了時間を返す
- **`BgmGameEndMonitor.cs`**: ゲーム終了監視
  - `AdjustMusicDataForBgmLength()`: `mRythmGameMusicData` の 4 フィールド調整
    - `musicFadeOutEndSample`: BGM 長（サンプル）
    - `musicFadeOutStartSample`: BGM 長 - 1 秒（サンプル）
    - `screenFadeOutStartSample`: BGM 長 - 1.5 秒（サンプル）
    - `screenFadeOutEndSample`: BGM 長（サンプル）
  - `AdjustMusicDataOnSceneLoad()`: プレイシーン読み込み時に自動調整
  - `MonitorGameEndPrefix/Postfix()`: `coMonitorGameEnd` フック（現在はテストモードで実行許可）
- **`BgmMonitorCoroutine.cs`**: BGM 監視コルーチン
  - `StartBgmMonitorCoroutine()`: BGM 監視コルーチン開始
  - `MonitorBgmFinishCoroutine()`: 0.1 秒ごとに BGM 再生時間を確認
    - BGM 長到達時に `requestCommonRythmGameEnd()` を呼び出してリザルト画面へ遷移
- **`BgmInjectorHooks.cs`**: BGM Injector Harmony フック初期化
  - `Initialize()`: `cBGMBeatManager`、`cRythmGameManager` メソッドのフック設定
- **`BgmMethodCallHooks.cs`**: BGM メソッド呼び出しフック
  - `MethodCallPostfix/PostfixVoid()`: メソッド呼び出しフック（重要メソッドのみログ出力）
  - `HandleImportantMethodCall()`: `requestPlayAudio` 呼び出し時に注入 BGM を検出し監視コルーチン開始
  - `SetTimePrefix()`: `setTime` prefix フック（時間制限適用）
- **`BgaVideoHooks.cs`**: BGA/動画関連フック
  - `VideoPlayerStopPrefix()`: `VideoPlayer.Stop()` フック（コールスタック出力、120 秒付近で警告）
- **`BgmFormattingUtils.cs`**: フォーマットユーティリティ
- **`GameTypeSearcher.cs`**: ゲーム型探索
- **`BgaBgmSyncManager.cs`**: BGA/BGM 同期管理
  - `StartSync()`: BGA 再生開始時に BGM との同期開始
  - `SyncBgaToBgm()`: BGA を BGM 時刻に合わせて同期
  - `SyncCoroutine()`: 継続的な同期監視（0.1 秒ごとチェック）
  - `GetCurrentAudioSource()`: BGM オーディオソース検索（`cBGMBeatManager` 優先）
  - `GetBgmTimeFromManager()`: `cBGMBeatManager` から BGM 時刻取得

### `Processors/`
- **`HoldNoteProcessor.cs`**: ホールドノーツマッチングおよび処理
  - `MatchHoldNotes()`: BMS パース段階でホールド開始 (`02`) と終端 (`19`) をマッチング、`Duration` 計算
  - `ProcessHoldEndNotes()`: ホールド終端ノーツを `connectNodeDataArray` に追加
    - Dictionary 作成（`Lane + IsLeft + EndTime` をキーに使用、O(1) 検索）
    - 終端ノーツの `directionIndex` を `CENTER_MIDDLE` に設定
- **`FairyNoteProcessor.cs`**: フェアリーノーツマッチングおよび処理
  - `MatchFairyNotes()`: BMS パース段階でフェアリー開始 (`11-18`) と終端 (`1A-1B`) をマッチング、`Duration` 計算
  - `ProcessFairyEndNotes()`: フェアリー終端ノーツを `connectNodeDataArray` に追加
    - Dictionary 作成（`Lane + IsLeft + EndTime` をキーに使用、O(1) 検索）
    - 終端ノーツの `directionIndex` を `CENTER_TOP` に設定
    - 終端ノーツの `turnDireciton` を開始ノーツと同じにコピー
- **`NoteProcessorHelper.cs`**: ノーツプロセッサ共通ユーティリティ
  - `AddEndNoteToConnectNodeArray()`: 終端ノーツを `connectNodeDataArray` に追加
    - 終端ノーツを個別に `NoteCreateData` に変換（メイン配列には追加しない）
    - `directionIndex`、`noteSize` 設定
    - `copyTurnDirection` オプション（フェアリーノーツ用）

### `Hooks/`
- **`NoteArrayHooks.cs`**: ノーツ配列フックおよび注入
  - `Initialize()`: Harmony フック設定、`NoteArrayJsonDumper` 初期化
  - `UpdateBmsNotes()`: アルバム変更時に BMS ノーツ更新
  - `CreateAllNotePrefix()`: 元譜面ダンプ、BMS ノーツ注入、BMS 譜面ダンプ
  - `CreateAllNotePostfix()`: BMS 譜面ダンプ（`createAllNote` 後）
  - `LoadFairyNoteDatasJsonToArrayPrefix()`: BMS ノーツ注入
  - `InjectBmsNotes()`: BMS ノーツを `NoteCreateData` に変換して `mFairyNoteCreateDataArray` に注入
- **`GameFlowHooks.cs`**: ゲームフロー関連フック
  - `CoOpenPrefix()`: `cMusicSelectSceneSelectingMusicUI.coOpen()` フック
    - カスタム譜面検出およびアートワーク／BGM 読み込み
    - `mCurrentDispData.mMusicSelectData.musicID` で `MusicID` 確認
    - `UpdateCustomChartTitle()`: カスタム譜面検出およびアセット読み込みロジック
  - `CoClosePrefix()`: `cMusicSelectSceneSelectingMusicUI.coClose()` フック
    - 閉じる動作監視
  - `SetIsAutoPlayPrefix/Postfix()`: `cFairyModeNotesManager.setIsAutoPlay()` フック
    - オートプレイ設定監視（現在はログ出力のみ）

### `Patches/`
- **`AudioClipPatch.cs`**: 楽曲選択画面プレビュー BGM 注入
  - `NoticeChangedMusicPostfix()`: `noticeChangedMusic` フック
    - カスタム譜面選択時: `CustomBgmPlayer.InjectCustomBgm()` 呼び出し
    - 通常曲選択時: `CustomBgmPlayer.CleanupAndRestore()` 呼び出し
- **`CustomBgmPlayer.cs`**: カスタムプレビュー BGM 再生管理
  - `InjectCustomBgm()`: 新しい `AudioSource` 作成およびカスタム BGM 注入
  - `Cleanup()`: カスタム BGM 整理
  - `CleanupAndRestore()`: カスタム BGM 整理および元のプレビュー復元
- **`MusicInjector.cs`**: Harmony パッチ初期化
  - `Initialize()`: 楽曲リスト注入システム初期化
  - `PatchApplier` を通じて複数型パッチを適用
- **`ArtWorkPatch.cs`**: カスタムアートワークパッチ
  - 楽曲選択画面およびプレイシーンでカスタムアートワークを差し替え
- **`ArtworkUpdater.cs`**: アートワーク更新管理
- **`InitializeDatasPatch.cs`**: 楽曲リスト初期化パッチ
  - `Postfix()`: カスタム譜面を楽曲リストに追加
- **`MusicTitlePatch.cs`**: 楽曲タイトルパッチ
  - `GetMusicTitlePostfix()`: カスタム譜面タイトルを返す
- **`TextPatch.cs`**: テキストパッチ
  - プレイシーンでカスタム譜面タイトルを表示
- **`PreviewAudioManager.cs`**: プレビューオーディオ管理
  - `StopPreviewAndAmbient()`: 元のプレビュー／環境音停止
  - `RestoreMutedAudioSources()`: 元のプレビュー復元
- **`AudioSourceFinder.cs`**: オーディオソース検索ユーティリティ

### `Helpers/`
- **`NoteArrayJsonDumper.cs`**: ノーツ配列 JSON ダンプ
  - `Initialize()`: デバッグモード設定確認、`note` フォルダ作成
  - `DumpNoteArray()`: ノーツ配列を JSON としてダンプ（再帰的シリアライズ、`connectNodeDataArray` 含む）
  - `SerializeNoteCreateData()`: `NoteCreateData` 再帰的シリアライズ
  - `FormatJson()`: インデント整形 JSON 生成
- **`EnumValueHelper.cs`**: Enum 値取得および変換
  - `GetEnumValue()`: Enum 値取得（キャッシュ対応）
  - `GetNoteTypeId()`: `NoteType` を `NoteTypeId` Enum に変換
  - `GetDirectionIndex()`: `NoteDirection` を `NoteDirectionIndex` Enum に変換
  - `GetDirectionIndexFromLane()`: レーンに応じて `directionIndex` を自動設定（ホールドノーツ用）
  - `GetSubLaneType()`: `Lane` を `NoteSubLaneType` Enum に変換
- **`FieldAccessHelper.cs`**: フィールドアクセスおよびキャッシュ
  - `GetCachedField()`: フィールド情報キャッシュ（反復的な Reflection 呼び出し最小化）
  - `SetFieldValue()`: フィールド値設定（キャッシュ済みフィールド情報使用）
  - `GetFieldValue()`: フィールド値取得（キャッシュ済みフィールド情報使用）
- **`ErrorLogger.cs`**: 一貫したエラーログヘルパー
  - `LogException()`: 例外を標準形式でログ出力 (`Error` レベル)
    - コンテキスト情報、追加メッセージ、`InnerException` 自動処理
    - スタックトレース自動含有
  - `LogWarning()`: 致命的でないエラーを警告レベルでログ出力
    - 例外情報を警告としてログ出力（非致命的エラー用）

### その他クラス
- **`CustomAssetManager.cs`**: カスタムアートワークと BGM 管理
  - `LoadCustomArtwork()`: カスタムアートワーク読み込み（`1024x1024` 画像は 50% 縮小して `512x512` に変換）
  - `LoadCustomPreviewBGM()`: カスタムプレビュー BGM 読み込み
  - `IsCustomChart()`: `MusicID` や `MusicData` からカスタム譜面か確認
  - `GetCustomArtwork()`: 読み込まれたカスタムアートワーク `Sprite` を返す
  - `IsImageLoaded()`: 指定パスの画像がすでに読み込まれているか確認（パフォーマンス最適化）
- **`MusicInjector.cs`**: Harmony パッチ初期化および管理
  - `Initialize()`: 楽曲リスト注入システム初期化
  - `DelayedPatch()`: ゲームアセンブリロード待機後にパッチ適用

## 動作原理

### 全体フロー図
```text
1. ゲーム開始
   ↓
2. MOD 初期化 (SceneDetector.OnInitializeMelon)
   ├─ MusicInjector.Initialize() - 楽曲リスト注入システム初期化
   │  ├─ Harmony インスタンス作成
   │  ├─ PatchApplier.Initialize() - パッチ適用器初期化
   │  ├─ DelayedPatch() コルーチン開始 (ゲームアセンブリロード待機)
   │  └─ Harmony パッチ適用:
   │     ├─ initalizeDatas (楽曲リスト初期化) - InitializeDatasPatch
   │     ├─ noticeChangedMusic (楽曲選択変更) - AudioClipPatch
   │     ├─ getMusicTitle (楽曲タイトル取得) - MusicTitlePatch
   │     ├─ カバー画像関連型パッチ - PatchApplier.PatchCoverImageTypes()
   │     ├─ オーディオクリップ関連型パッチ - PatchApplier.PatchAudioClipTypes()
   │     └─ テキスト設定関連型パッチ - PatchApplier.PatchTextTypes()
   ├─ MelonPreferences でデバッグモード設定確認
   ├─ hwa フォルダ作成
   ├─ AlbumManager.ScanAlbums() - アルバムフォルダスキャン
   │  └─ hwa フォルダ内のすべてのサブフォルダをアルバムとして認識
   │  └─ 各アルバム別に BMS、画像、BGA、BGM ファイルをマッピング
   ├─ GameTypeLoader.Initialize() - ゲーム型ロード
   │  └─ Assembly-CSharp.dll から NoteCreateData、Enum 型を抽出
   ├─ BMS ファイルスキャンおよびパース (BmsParser.ParseBmsFile, アルバム別)
   │  ├─ BPM 情報抽出 (#BPM, #BPMXX)
   │  ├─ ノーツデータパース (チャンネル 11-16, 18)
   │  ├─ ホールドノーツマッチング (HoldNoteProcessor.MatchHoldNotes)
   │  ├─ フェアリーノーツマッチング (FairyNoteProcessor.MatchFairyNotes)
   │  └─ 時間計算 (tick → 秒変換, BPM 変化考慮)
   ├─ BmsNoteConverter.Initialize() - ゲーム型初期化
   ├─ NoteArrayHooks.Initialize() - Harmony フック設定
   │  └─ createAllNote, createNote, loadFairyNoteDatasJsonToArray フック
   ├─ BgmInjector.Initialize() - Harmony フック設定
   │  └─ BgmInjectorHooks.Initialize() - cBGMBeatManager メソッドフック
   ├─ BgmBgaInjector.Initialize() - BGA/BGM ファイル検索 (アルバム別)
   │  ├─ GameTypeSearcher.SearchGameTypes() - ゲーム型探索
   │  ├─ AlbumManager.GetCurrentBgaFile() - 現在のアルバムの BGA ファイル
   │  └─ AlbumManager.GetCurrentBgmFile() - 現在のアルバムの BGM ファイル
   └─ HarmonyHookManager.Initialize() - BGA 終了および一時停止メソッド監視
   ↓
3. 楽曲選択画面 (MusicSelectScene)
   ├─ initalizeDatas フック (InitializeDatasPatch.Postfix)
   │  └─ カスタム譜面を楽曲リストに追加
   ├─ noticeChangedMusic フック (AudioClipPatch.NoticeChangedMusicPostfix)
   │  ├─ カスタム譜面選択時:
   │  │  ├─ AlbumManager.SelectAlbumByMusicID() - アルバム選択
   │  │  ├─ CustomBgmPlayer.InjectCustomBgm() - カスタムプレビュー BGM 注入
   │  │  ├─ PreviewAudioManager.StopPreviewAndAmbient() - 元のプレビュー停止
   │  │  └─ ArtworkUpdater.UpdateArtwork() - カスタムアートワーク更新
   │  └─ 通常曲選択時:
   │     ├─ CustomBgmPlayer.CleanupAndRestore() - カスタム BGM 整理および元の状態復元
   │     └─ CustomAssetManager.SetCustomChartSelected(false)
   ├─ coOpen フック (GameFlowHooks.CoOpenPrefix)
   │  ├─ カスタム譜面検出 (mCurrentDispData.mMusicSelectData.musicID 確認)
   │  ├─ カスタム譜面選択時:
   │  │  ├─ AlbumManager.SelectAlbumByMusicID() - アルバム選択
   │  │  ├─ CustomBgmPlayer.InjectCustomBgm() - カスタムプレビュー BGM 注入
   │  │  ├─ PreviewAudioManager.StopPreviewAndAmbient() - 元のプレビュー停止
   │  │  ├─ CustomAssetManager.LoadCustomArtwork() - カスタムアートワーク読み込み
   │  │  └─ ArtworkUpdater.UpdateArtwork() - カスタムアートワーク更新
   │  └─ 通常曲選択時: 処理しない (早期終了)
   └─ coClose フック (GameFlowHooks.CoClosePrefix)
      └─ 閉じる動作監視 (ログのみ出力)
   ↓
4. プレイシーンロード (FairyModeScene, PlayMovieScene)
   ├─ CustomBgmPlayer.Cleanup() - カスタムプレビュー BGM 停止 (重複再生防止)
   ├─ ReloadCurrentAlbumAssets() - 現在のアルバムファイル再読み込み
   ├─ BgmBgaInjector.StartInjection(isPlayScene: true) 呼び出し
   └─ BgmGameEndMonitor.AdjustMusicDataOnSceneLoad() - 4 フィールド調整
   ↓
5. createAllNote フック (NoteArrayHooks.CreateAllNotePrefix)
   ├─ 元ノーツ配列バックアップ (JSON ダンプ, デバッグモード)
   ├─ BMS ノーツを NoteCreateData に変換 (BmsNoteConverter.ConvertBmsNotesToNoteCreateData)
   │  ├─ ホールド／フェアリー終端ノーツ分離
   │  ├─ メインノーツ配列に開始ノーツのみ追加
   │  ├─ HoldNoteProcessor.ProcessHoldEndNotes() - ホールド終端ノーツ連結
   │  └─ FairyNoteProcessor.ProcessFairyEndNotes() - フェアリー終端ノーツ連結
   └─ mFairyNoteCreateDataArray 差し替え
   ↓
6. createNote 呼び出し (ゲーム内部)
   └─ 変換されたノーツがゲーム内に生成される
   ↓
7. BGA/BGM 注入 (定期チェック, 2 秒ごと, BgmBgaInjector.InjectBgmBgaCoroutine)
   ├─ BGA 注入 (BgaInjector.TryInjectBgaCoroutine)
   │  ├─ VideoPlayer 検索 (有効なすべての VideoPlayer 対応)
   │  ├─ ファイルサイズ確認およびタイムアウト調整 (100MB ごとに 1 秒追加, 最大 60 秒)
   │  ├─ VideoPlayer.url 設定および Prepare
   │  ├─ VideoPlayer.Play() で再生開始
   │  └─ BgaBgmSyncManager.StartSync() で BGA/BGM 同期開始
   │     ├─ BGM オーディオソース検索 (cBGMBeatManager 優先)
   │     ├─ 即時同期 (SyncBgaToBgm)
   │     └─ 継続的な同期監視開始 (0.1 秒ごとチェック)
   └─ BGM 注入 (BgmInjector.TryInjectBgmCoroutine, プレイシーンのみ)
      ├─ cBGMBeatManager インスタンス検索 (キャッシュ)
      ├─ ファイルサイズ確認およびタイムアウト調整 (10MB ごとに 1 秒追加, 最大 60 秒)
      ├─ UnityWebRequestMultimedia.GetAudioClip() で読み込み
      ├─ BgmLoader.LoadAndInjectAudioClip() で注入
      │  ├─ UnityWebRequestMultimedia.GetAudioClip() で音声ファイル読み込み
      │  ├─ cBGMBeatManager.setClip() で注入
      │  ├─ 注入検証 (getAudioClip, AudioSource 確認)
      │  ├─ _sorce フィールド直接アクセス試行 (代替方法)
      │  └─ BgmFinishTimeManager.SetFinishTime() でゲーム終了時間設定
      ├─ cBGMBeatManager.requestPlayAudio() で再生開始
      ├─ BgmMethodCallHooks.HandleImportantMethodCall() で requestPlayAudio フック
      │  ├─ 注入された BGM 検出 (クリップ名確認)
      │  ├─ BgmFinishTimeManager.SetFinishTime() 再呼び出し (BGM 長再確認)
      │  └─ BgmMonitorCoroutine.StartBgmMonitorCoroutine() で BGM 監視開始
      └─ BgmGameEndMonitor.AdjustMusicDataForBgmLength() で 4 フィールド調整 (プレイシーン読み込み時または coMonitorGameEnd フック時)
         ├─ musicFadeOutEndSample: BGM 長 (サンプル)
         ├─ musicFadeOutStartSample: BGM 長 - 1 秒 (サンプル)
         ├─ screenFadeOutStartSample: BGM 長 - 1.5 秒 (サンプル)
         └─ screenFadeOutEndSample: BGM 長 (サンプル)
```

## 使用方法

### 1. ビルド
```bash
# Windows
build.bat        # Release ビルド
build_debug.bat  # Debug ビルド
```

ビルドされた DLL ファイルは `GUNVOLT RECORDS Cychronicle/bin/Debug/` または `bin/Release/` に生成されます。

### 2. インストール
1. MelonLoader が導入された GUNVOLT RECORDS Cychronicle ゲームフォルダへ移動
2. ビルドした DLL を `Mods` フォルダにコピー
3. ゲームを起動

### 3. BMS ファイルの配置

#### 単一アルバム（`hwa` フォルダを直接使用）
1. ゲームインストールフォルダに `hwa` フォルダを作成
2. BMS ファイル（`*.bms`、`*.bme`、`*.bml`）を `hwa` フォルダに配置
3. （任意）BGA 動画ファイル（`*.mp4`）を `hwa` フォルダに配置
4. （任意）BGM 音声ファイル（`*.mp3`、`*.wav`、`*.ogg`）を `hwa` フォルダに配置
5. （任意）楽曲情報ファイル（`*.txt`）を `hwa` フォルダに配置

#### 複数アルバム（サブフォルダを使用）
1. ゲームインストールフォルダに `hwa` フォルダを作成
2. 各カスタム譜面ごとに `hwa` フォルダ内に個別のフォルダを作成（例: `hwa/Album1/`、`hwa/Album2/`）
3. 各アルバムフォルダに該当譜面のファイルを配置:
   - BMS ファイル（`*.bms`、`*.bme`、`*.bml`）
   - （任意）BGA 動画ファイル（`*.mp4`）
   - （任意）BGM 音声ファイル（`*.mp3`、`*.wav`、`*.ogg`）
   - （任意）カバー画像（`*.jpg`、`*.png`、`*.jpeg`）
   - （任意）楽曲情報ファイル（`*.txt`）
4. `AlbumManager` が自動的にすべてのアルバムフォルダをスキャンして管理
5. 楽曲選択時、`MusicID` に応じて自動的に該当アルバムが選択される

## BMS ファイル形式

### 対応チャンネル
- **チャンネル `11-16`**: 通常レーン（ゲームレーンへマッピング）
- **チャンネル `18`**: 特殊レーン

### ノーツタイプ
- **`01`**: 通常ノーツ（Tap）
- **`02`**: ホールド開始（`Hold`） - `19` とペアになってホールドノーツを生成
- **`19`**: ホールド終端（`HoldEnd`） - `02` とペアになってホールドノーツの長さを計算
- **`03-0A`**: フリックノーツ（`Flick`） - 方向に応じた 8 方向フリック（`03`: 左、`04`: 左上、`05`: 上、`06`: 右上、`07`: 右、`08`: 右下、`09`: 下、`0A`: 左下）
- **`11-18`**: フェアリーノーツ（`Fairy`） - 方向に応じた 8 方向フェアリー（`11`: 左、`12`: 左上、`13`: 上、`14`: 右上、`15`: 右、`16`: 右下、`17`: 下、`18`: 左下）
- **`1A-1B`**: フェアリー終端ノーツ（`FairyEnd`） - フェアリーノーツの終端

### BPM ヘッダー形式
- `#BPM`: 基本 BPM 設定
- `#BPMXX`: 特定の measure で BPM 変更（`XX` は 16 進数 BPM インデックス）
- BPM 変化は `#XXXYY:ZZ` 形式で measure とともに指定

## 技術スタック

- **.NET Framework 4.7.2**: プロジェクトターゲットフレームワーク
- **MelonLoader**: Unity ゲーム MOD フレームワーク
- **Harmony**: ランタイムメソッドパッチライブラリ
- **Unity Engine**: ゲームエンジン（参照用）
  - `UnityEngine.CoreModule`
  - `UnityEngine.AudioModule`
  - `UnityEngine.VideoModule`
  - `UnityEngine.UnityWebRequestModule`
  - `UnityEngine.UnityWebRequestAudioModule`

## パフォーマンス最適化

プロジェクトは大容量 BMS ファイルと大量のノーツを処理するために複数の最適化手法を使用しています:

1. **フィールドアクセスキャッシュ** (`FieldAccessHelper`):
   - Reflection によるフィールドアクセスを `Dictionary` にキャッシュして反復呼び出しを最小化
   - `TryGetValue` を使用した O(1) フィールド検索
   - フィールド情報を 1 回だけ照会してパフォーマンス向上

2. **ノーツ検索最適化** (`NoteCreateDataBuilder`):
   - Time ベース Dictionary キャッシュ（`GetBmsNoteFromNoteCreateData` で O(1) 検索）
   - 参照比較 (`ReferenceEquals`) によるキャッシュ無効化精度の向上
   - Time を `0.001` 秒単位に丸めてキーとして使用（浮動小数点誤差を防止）
   - `ClearCache()` で変換開始時にキャッシュ初期化

3. **ホールド／フェアリーノーツマッチング最適化** (`HoldNoteProcessor`、`FairyNoteProcessor`):
   - Dictionary ベースの高速検索（`Lane + IsLeft + EndTime` をキーに使用）
   - 線形探索の代わりに O(1) 検索で性能向上
   - キャッシュ初期化のための事前呼び出しで最適化

4. **BGA/BGM 注入最適化** (`BgmBgaInjector`、`BgaInjector`、`BgmInjector`、`BgmLoader`):
   - インスタンスキャッシュ（再検索を最小化）
   - 大容量ファイル対応（動的タイムアウト調整）
   - 機能別クラス分離による可読性および保守性向上
   - Harmony フック時に毎フレーム呼ばれるメソッドを除外して性能最適化
   - BGM 読み込み・注入ロジック分離 (`BgmLoader`) による再利用性向上
   - ゲーム終了時間管理の分離 (`BgmFinishTimeManager`) による責務分離

5. **ノーツ変換最適化** (`BmsNoteConverter`):
   - 1 回のみソート（時間順にソートして処理）
   - ホールド／フェアリー終端ノーツの分離処理でメイン配列サイズを最小化
   - キャッシュ初期化 (`NoteCreateDataBuilder.ClearCache()`) でメモリ効率向上

6. **Enum 値キャッシュ** (`EnumValueHelper`):
   - Enum 値パース結果を `Dictionary` にキャッシュ
   - `Type.FullName + valueName` をキーに使用して O(1) 検索

7. **Reflection フィールド情報キャッシュ** (`BgmGameEndMonitor`):
   - `mRythmGameMusicData` フィールド情報をキャッシュして反復 Reflection 呼び出しを最小化
   - 最後に調整した値をキャッシュして不要な `SetValue` を防止

## コード品質の改善

### 重複コードの除去
1. **シーン処理ロジックの統合** (`SceneDetector.cs`):
   - `HandleFairyModeScene()` と `HandlePlayMovieScene()` の重複ロジックを共通メソッド `HandlePlayScene()` に統合
   - コード行数 約 50 行 → 30 行へ削減

2. **終端ノーツチェックロジックの統合** (`BmsNoteConverter.cs`):
   - ホールドとフェアリーの終端ノーツチェックロジックを共通メソッド `CheckMissingEndNotes()` に統合
   - コード行数 約 100 行 → 50 行へ削減

3. **Prefix メソッド統合** (`NoteArrayHooks.cs`):
   - `CreateAllNotePrefix()` と `LoadFairyNoteDatasJsonToArrayPrefix()` の重複ロジックを共通メソッド `TryInjectBmsNotes()` に統合
   - エラー処理の一貫性向上（スタックトレース自動含有）

4. **コンストラクタ検索ロジックのリファクタリング** (`NoteCreateDataBuilder.cs`):
   - 反復的なコンストラクタ試行ロジックを `TryFindConstructor()` メソッドに統合
   - コンストラクタシグネチャを配列定義して走査方式へ改善
   - コード行数 約 200 行 → 80 行へ削減

### エラー処理の一貫性改善
1. **`ErrorLogger` ヘルパークラス追加** (`Helpers/ErrorLogger.cs`):
   - すべての `catch` ブロックで一貫したエラーログパターンを使用
   - `LogException()`: 例外を標準形式でログ出力 (`Error` レベル)
   - `LogWarning()`: 致命的でないエラーを警告レベルでログ出力
   - `InnerException` 自動処理
   - コンテキスト情報およびスタックトレース自動含有

2. **標準化されたエラー処理**:
   - 約 27 個の `catch` ブロックを `ErrorLogger` 使用に統一
   - エラーメッセージ形式の一貫性確保
   - 保守性向上（エラーログロジックを一箇所に集約）

## 注意事項

1. **ゲームバージョン互換性**: ゲームアップデート時に一部機能が動作しなくなる場合があります。
2. **BMS ファイル形式**: 標準 BMS 形式に準拠したファイルのみ対応します。
3. **パフォーマンス**: 大容量 BMS ファイルや多数のノーツがある場合、パフォーマンス低下が発生することがあります。（最適化適用により改善済み）
4. **フェアリーノーツ**: フェアリーノーツはホールドノーツと同様の方式で処理され、`turnDireciton` フィールドを通じて回転方向が設定されます。
5. **大容量ファイル**: BGA/BGM ファイルが非常に大きい場合（500MB 以上）、読み込み時間が長くなることがあります。
6. **メモリ使用量**: 大容量オーディオファイル（WAV、200MB 以上）はメモリ使用量が高くなる場合があります。OGG/MP3 の使用を推奨します。

## 既知の制限事項

- **BGM 注入**: プレイシーンでのみ試行され、最大 10 回までリトライします。
- **フェアリーノーツ**: フェアリーノーツはホールドノーツと同様の方法で処理され、`turnDireciton` フィールドを通じて回転方向が設定されます。
- **リスタート時の注入**: ゲームをリスタートすると BGM/BGA/BMS ノーツが自動的に再注入されます。
- **BMS ファイル**: 現在選択されているアルバムの最初の BMS ファイルのみパースされます。複数ファイルがある場合は最初のファイルが使用されます。
- **アルバム管理**: `AlbumManager` が自動的にアルバムをスキャン・管理しますが、楽曲選択時には `MusicID` に従って自動でアルバムが選択される必要があります。
- **BPM 変化**: 複雑な BPM 変化がある場合は精度が低下する可能性があります。現在の実装は基本 BPM と簡単な BPM 変化のみサポートします。
- **デバッグモード**: JSON ダンプはデバッグモード有効時のみ生成され、大規模譜面ではファイルサイズが非常に大きくなる場合があります。`UserData/MelonPreferences.cfg` で `DebugMode = true` に設定する必要があります。
- **ゲーム終了時間調整**: 注入された BGM 長と最終ノーツ時間のうち大きい方の値でゲーム終了時間が設定されます。`BgmFinishTimeManager` がこれを管理し、`BgmInjectorHooks.SetTimePrefix()` が `cBGMBeatManager.setTime()` メソッドを Prefix フックして時間制限を適用します。
- **BMS 作成時の注意事項**:
  - **フェアリー終端ノーツの配置必須**: フェアリーノーツ (`11-18`) を使用する場合、必ずフェアリー終端ノーツ (`1A-1B`) を配置してください。配置しない場合 **BMS ノーツ注入が拒否されます**。ログに `"BMS 파일을 다시 확인해보세요!"` メッセージが出力されます。
  - **ホールド終端ノーツの配置必須**: ホールドノーツ (`02`) を使用する場合、必ずホールド終端ノーツ (`19`) を配置してください。配置しない場合 **BMS ノーツ注入が拒否されます**。ログに `"BMS 파일을 다시 확인해보세요!"` メッセージが出力されます。
- **Harmony フック**:
  - `BgmInjectorHooks` は `cBGMBeatManager` と `cRythmGameManager` の主要メソッドをフックしてデバッグおよび監視を行います。毎フレーム呼ばれるメソッドは除外されておりパフォーマンスへの影響を最小化しています。`requestPlayAudio` 呼び出し時に注入 BGM を自動検出してゲーム終了時間を調整し、ゲーム終了／クリア関連メソッドを自動探索してフックします。
  - `BgaVideoHooks` は `VideoPlayer` をフックして BGA 状態を監視します。
  - `HarmonyHookManager` は BGA 終了関連メソッドと停止／一時停止ボタン関連メソッドを広範囲に検索してフックします。
- **BGM 読み込みおよび注入**:
  - `BgmLoader.LoadAndInjectAudioClip()`: BGM ファイル読み込み、`setClip` 呼び出し、注入検証を担当
  - `BgmLoader.TryInjectViaSorceField()`: `_sorce` フィールド直接アクセスなどの代替注入方法を試行
  - `BgmLoader.VerifyInjection()`: 注入後の `getAudioClip()`、`AudioSource.clip` 確認
  - `BgmLoader.RequestPlayAudio()`: `requestPlayAudio()` メソッド呼び出し
  - `BgmLoader.GetAudioType()`: ファイル拡張子に応じて `AudioType` を返す（`MPEG`、`WAV`、`OGGVORBIS`）

## 詳細ドキュメント

### ガイドドキュメント
- **[ホールドノーツ処理ガイド](홀드_노트_처리_가이드.md)**: ホールドノーツのマッチングおよび処理ロジックの詳細説明
- **[ゲーム終了時間調整ガイド](게임_종료_시간_조정_가이드.md)**: 4 フィールド調整およびゲーム終了時間管理の詳細説明
- **[BMS パースおよび変換ロジックガイド](BMS_파싱_및_변환_로직_가이드.md)**: BMS ファイルパースおよびゲームノーツ変換ロジックの詳細説明
- **[オートプレイ結果ブロックガイド](../GRC%20판정%20조작모드-ja/오토플레이_결과_차단_가이드.md)**: オートプレイ結果の保存／ベスト／クリア記録ブロックおよびリザルト画面ハイスコア表示処理の説明

### ゲームコード分析ドキュメント
- **[ゲームアーキテクチャ概要](게임_아키텍처_개요.md)**: ゲームアーキテクチャおよび名前空間構造
- **[ゲームクラス構造](게임_클래스_구조.md)**: コアクラスおよびデータ構造の詳細説明
- **[ゲームフローとメソッド](게임_플로우_및_메서드.md)**: ゲームフローおよびメソッド動作の詳細説明
- **[BGM/BGA 管理システム](BGM_BGA_관리_시스템.md)**: BGM/BGA 管理システムの詳細説明
- **[ゲーム終了ロジック](게임_종료_로직.md)**: ゲーム終了ロジックおよび MOD 相互作用の詳細説明

### その他ドキュメント
- **[コードレビュー](코드_리뷰_및_비유.md)**: システム全体の比喩および設計原則の説明

## ライセンス

このプロジェクトは個人使用および学習目的で作成されました。
