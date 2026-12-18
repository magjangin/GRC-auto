[한국어](../GRC%20커스텀%20리드미/BGM_BGA_관리_시스템.md) · [English](../GRC%20커스텀%20리드미-en/BGM_BGA_관리_시스템.md) · [日本語](../GRC%20커스텀%20리드미-ja/BGM_BGA_관리_시스템.md) · [简体中文](../GRC%20커스텀%20리드미-zh-CN/BGM_BGA_관리_시스템.md)

> このドキュメントは韓国語版の翻訳です。

# BGM/BGA 管理システム

このドキュメントは、GUNVOLT RECORDS Cychronicle の BGM/BGA 管理システムを説明します。

## `cBGMBeatManager` クラス

BGM およびビート管理を担当するクラスです。

### 推定クラス構造

```csharp
namespace IntiCreates
{
    public class cBGMBeatManager : MonoBehaviour
    {
        // オーディオソース
        private AudioSource _sorce;  // オーディオソース (ゲーム内のタイポと推定、実際は _source の可能性あり)
        
        // BGM 関連フィールド
        private AudioClip currentClip;  // 現在再生中の BGM クリップ
        private float bgmLength;        // BGM 長 (秒)
        
        // メソッド
        public void setClip(AudioClip clip, bool autoPlay)  // BGM クリップ設定
        public void setClip(string clipPath, bool autoPlay) // BGM クリップをパスで設定 (オーバーロード)
        public void requestPlayAudio()  // オーディオ再生リクエスト
        public void requestLoadBGM()    // BGM ロードリクエスト
        public void requestPause()      // 一時停止リクエスト
        public AudioClip getAudioClip() // 現在の AudioClip を返す
        public int getCurrentSample()   // 現在の再生サンプル数を返す (48000Hz 基準)
        public bool isReadyPlay()       // 再生準備完了の確認
        public void setTime(float time) // 再生時間設定 (時間制限適用)
        public void setBPM(float bpm)   // BPM 設定
        public void setSample(int sample) // サンプル数設定
    }
}
```

### 主要メソッド動作の推定

**`setClip(AudioClip clip, bool autoPlay)` メソッド:**
```csharp
public void setClip(AudioClip clip, bool autoPlay)
{
    // 1. 現在のクリップを保存
    currentClip = clip;
    
    // 2. AudioSource にクリップを割り当て
    _sorce.clip = clip;
    
    // 3. BGM 長を保存
    if (clip != null)
    {
        bgmLength = clip.length;
    }
    
    // 4. 自動再生オプション
    if (autoPlay)
    {
        requestPlayAudio();
    }
}
```

**`requestPlayAudio()` メソッド:**
```csharp
public void requestPlayAudio()
{
    // 1. AudioSource 再生
    if (_sorce != null && _sorce.clip != null)
    {
        _sorce.Play();
    }
    
    // 2. ビートマッチング開始 (推定)
    StartBeatMatching();
}
```

## VideoPlayer 統合

ゲームは Unity の `VideoPlayer` コンポーネントを使用して BGA を再生します。

### 推定構造

```csharp
// ゲーム内での VideoPlayer 使用方式 (推定)
public class VideoManager : MonoBehaviour
{
    private VideoPlayer videoPlayer;  // Unity VideoPlayer コンポーネント
    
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

## BGA/BGM 同期システム

MOD は `BgaBgmSyncManager` を通じて BGA と BGM を自動で同期します。

### 同期動作原理

**1. 同期開始 (`BgaBgmSyncManager.StartSync()`)**
- BGA 再生開始時に `BgaInjector` から呼び出される
- BGM オーディオソースを検索 (`GetCurrentAudioSource()`)
  - 優先: `cBGMBeatManager` から `AudioSource` を検索
  - 失敗時: すべての `AudioSource` を検索して最適なソースを選択（名前、再生状態、クリップ有無でスコア化）
- 即座に同期を実行 (`SyncBgaToBgm()`)
- 継続的な同期監視コルーチンを開始 (`SyncCoroutine()`)

**2. 即時同期 (`SyncBgaToBgm()`)**
- BGM 時刻を取得:
  - `AudioSource.time`（再生中の場合）
  - `cBGMBeatManager.getCurrentSample()` → サンプルを秒に変換（48000Hz 基準）
  - `cBGMBeatManager.getAudioSorceCurrentTime()`（代替方法）
- すべての `VideoPlayer` を BGM 時刻に合わせて同期:
  - `videoPlayer.time = bgmTime % videoPlayer.length`（動画の長さで剰余演算しループ処理）

**3. 継続的な同期監視 (`SyncCoroutine()`)**
- 0.1 秒ごとに同期状態を確認
- BGM 再生開始を検知して即座に同期
- BGA と BGM の時間差を確認:
  - 0.1 秒以上の差が生じた場合に再同期
  - 前回の同期から 1 秒以上経過した場合のみ再同期（過剰な同期を防止）
- 複数 `VideoPlayer` 対応（有効なすべての `VideoPlayer` を同期）

**4. 同期停止 (`StopSync()`)**
- コルーチンを停止
- 状態をリセット（オーディオソース、`VideoPlayer` 配列を初期化）

### 同期アルゴリズム

```csharp
// BGA 時刻 = BGM 時刻 % 動画長 (ループ処理)
float syncTime = (float)(bgmTime % videoPlayer.length);
videoPlayer.time = syncTime;

// 時間差を確認 (0.1 秒以上の差で再同期)
float expectedVideoTime = (float)(bgmTime % videoPlayer.length);
float timeDiff = Mathf.Abs((float)(videoPlayer.time - expectedVideoTime));
if (timeDiff > 0.1f && Mathf.Abs(bgmTime - lastSyncTime) > 1f)
{
    SyncBgaToBgm(); // 再同期
}
```

### BGM 時刻を取得する方法

1. **`AudioSource.time`**（優先度 1）
   - 再生中の場合、直接時刻を取得

2. **`cBGMBeatManager.getCurrentSample()`**（優先度 2）
   - サンプル単位で時刻を返却
   - 変換: `time = sample / 48000f`

3. **`cBGMBeatManager.getAudioSorceCurrentTime()`**（優先度 3）
   - 秒単位で直接時刻を返却

### 同期パフォーマンス最適化

- **過剰な同期の防止**: 前回同期から 1 秒以上経過した場合のみ再同期
- **複数 `VideoPlayer` 対応**: 有効なすべての `VideoPlayer` を一度に同期
- **オーディオソースキャッシュ**: 一度見つけたオーディオソースを再利用
- **条件付き同期**: 再生中かつ準備完了の `VideoPlayer` のみ同期

## `cMoviePlayerMoviePlaySceneManagerObject` クラス

BGA 制御を担当するクラスです。（Timeline 調整は削除済み — 4 フィールド調整のみで十分です）

## `cMusicSelectSceneUIUpdater` クラス（楽曲選択画面）

楽曲選択画面の UI 更新およびプレビュー BGM 管理を担当するクラスです。

### 主要フィールド

- **`mCurrentUsingPreviewBGMClip`** (`AudioClip`): 現在使用中のプレビュー BGM クリップ
- **`mPreviewAudioSorce`** (`AudioSource`): プレビュー音声を再生する `AudioSource`（タイポ: `"Sorce"` → `"Source"`）
- **`mCurrentPreviewMusicID`** (`MusicID`): 現在プレビュー再生中の楽曲 ID
- **`mCurentMusicId`** (`MusicID`): 現在選択中の楽曲 ID

### 主要メソッド

1. **`noticeChangedMusic(MusicID nextMusicID)`**
   - 楽曲選択変更通知メソッド
   - **コアメソッド**: 実際にプレビュー BGM が切り替わるタイミング
   - カスタム譜面選択時、このメソッドで BGM 注入に成功

2. **`coChangePreviewBGM(MusicID loadMusicID, MusicID preMusicID)`** (`IEnumerator`)
   - プレビュー BGM 変更コルーチン
   - 非同期でプレビュー BGM を差し替え

3. **`getPreviewAudioClipAddressablePath(MusicData musicData)`** (`String`)
   - 選択された楽曲のプレビュー音声クリップの Addressable パスを返却
   - 通常曲扱い等で空パスを返すことでプレビュー BGM ロードをブロック可能

4. **`requestFadeCurrentPlayingPreviewMusic(Boolean isFadeIn, Single fadeTime)`**
   - 現在再生中のプレビュー BGM のフェードイン／フェードアウトを要求

### プレビュー BGM 注入メカニズム

**実装クラス:**
- `AudioClipPatch`: `noticeChangedMusic` のフック担当
- `CustomBgmPlayer`: カスタム BGM 再生管理
- `PreviewAudioManager`: 元のプレビュー／環境音制御

**カスタム譜面選択時:**
1. `noticeChangedMusic` 呼び出し → `AudioClipPatch.NoticeChangedMusicPostfix()` 実行
2. `AlbumManager.SelectAlbumByMusicID()` でアルバム選択
3. `CustomBgmPlayer.InjectCustomBgm()` 呼び出し:
   - 新しい `GameObject` を作成 (`CustomPreviewBGM`)
   - `AudioSource` コンポーネント追加および設定（ループ再生、最優先再生）
   - `UnityWebRequestMultimedia.GetAudioClip()` でカスタム BGM を読み込み
   - `AudioSource` にクリップを設定し再生開始
4. `PreviewAudioManager.StopPreviewAndAmbient()` で元のプレビュー／環境音を停止
5. `CustomAssetManager.SetCustomChartSelected(true)` で状態を設定

**通常曲選択時:**
1. `noticeChangedMusic` 呼び出し → `AudioClipPatch.NoticeChangedMusicPostfix()` 実行
2. `CustomBgmPlayer.CleanupAndRestore()` 呼び出し:
   - カスタム BGM `AudioSource` の整理および `GameObject` 削除
   - `PreviewAudioManager.RestoreMutedAudioSources()` で元のプレビューを復元
3. `CustomAssetManager.SetCustomChartSelected(false)` で状態を設定

### `CustomBgmPlayer` の特徴

- **独立した `AudioSource`**: ゲームの元のプレビューシステムから分離
- **`DontDestroyOnLoad`**: シーン遷移時も維持（プレイシーン進入時に手動整理）
- **ループ再生**: 無限ループ再生
- **自動整理**: プレイシーン進入時に `SceneDetector` で自動整理

## `cMusicSelectSceneSelectingMusicUI` クラス（楽曲選択 UI）

楽曲選択 UI を管理するクラスです。楽曲選択ウィンドウの開閉機能を担当します。

### 主要フィールド

- **`mCurrentDispData`**: 現在表示中のデータ
  - **`mMusicSelectData`**: 楽曲選択データ
    - **`musicID`** (`MusicID`): 現在選択中の楽曲の `MusicID`
    - その他の楽曲情報フィールド

### 主要メソッド

1. **`coOpen()`** (`IEnumerator`)
   - 楽曲選択ウィンドウを開くコルーチン
   - **コアメソッド**: カスタム譜面検出およびアートワーク／BGM 読み込みに使用
   - `mCurrentDispData.mMusicSelectData.musicID` を通じて現在選択中の楽曲の `MusicID` を確認
   - カスタム譜面の場合は自動的にアートワークと BGM を読み込み
   - **フック**: `GameFlowHooks.CoOpenPrefix()` でフックしてカスタム譜面検出およびアセット読み込み

2. **`coClose()`** (`IEnumerator`)
   - 楽曲選択ウィンドウを閉じるコルーチン
   - **フック**: `GameFlowHooks.CoClosePrefix()` でフックして閉じる動作を監視

### `coOpen` フックメカニズム

**実装クラス:**
- `GameFlowHooks`: `coOpen` フック担当
- `PatchApplier`: `cMusicSelectSceneSelectingMusicUI` 型パッチ適用

**カスタム譜面選択時 (`coOpen` フック):**
1. `coOpen` 呼び出し → `GameFlowHooks.CoOpenPrefix()` 実行
2. `mCurrentDispData.mMusicSelectData.musicID` で `MusicID` を確認
3. `AlbumManager.IsCustomChartMusicID()` でカスタム譜面か確認
4. カスタム譜面の場合:
   - `AlbumManager.SelectAlbumByMusicID()` でアルバム選択
   - `CustomBgmPlayer.InjectCustomBgm()` でカスタムプレビュー BGM を注入
   - `PreviewAudioManager.StopPreviewAndAmbient()` で元のプレビュー／環境音を停止
   - `CustomAssetManager.LoadCustomArtwork()` でカスタムアートワークを読み込み
   - `ArtworkUpdater.UpdateArtwork()` でアートワークを更新
5. 通常曲の場合: 処理しない（早期終了）

**`noticeChangedMusic` と `coOpen` の違い:**
- **`noticeChangedMusic`**: 楽曲選択変更時に呼び出されるメソッド（プレビュー BGM 変更タイミング）
- **`coOpen`**: 楽曲選択ウィンドウを開くときに呼び出されるコルーチン（UI 表示タイミング）
- 両方のメソッドともカスタム譜面検出およびアセット読み込みを行うため、どちらが先に呼ばれても正常に動作

## カスタムアートワーク注入システム

MOD は楽曲選択画面とプレイシーンでカスタムアートワークを自動で注入します。

### `CustomAssetManager` クラス

カスタムアートワークと BGM を管理する中央管理クラスです。

**主要メソッド:**
- `LoadCustomArtwork(string imagePath)`: カスタムアートワーク読み込み
  - `1024x1024` 画像は 50% 縮小して `512x512` に変換（ゲーム元のサイズ）
  - 画像パスキャッシュによるパフォーマンス最適化
- `LoadCustomPreviewBGM(string audioPath)`: カスタムプレビュー BGM 読み込み
- `IsCustomChart(object musicID, object musicData)`: `MusicID` や `MusicData` からカスタム譜面か確認
- `GetCustomArtwork()`: 読み込まれたカスタムアートワーク `Sprite` を返却
- `IsImageLoaded(string imagePath)`: 指定パスの画像がすでに読み込まれているか確認

### `PlaySceneArtworkInjector` クラス

プレイシーンでカスタムアートワークを注入するクラスです。

**主な機能:**
- `StartArtworkInjection()`: アートワーク注入コルーチン開始（重複防止）
- `TryInjectArtworkImmediately()`: アートワーク即時適用を試行（パフォーマンス最適化）
- `Image` キャッシュによるパフォーマンス最適化
- `GameObject.Find`、`Transform.Find`、`FindObjectsOfType` の順で `Image` を検索

### `SceneHandler` クラス

シーン別の処理ロジックを担当するクラスです。

**主な機能:**
- `HandleFairyModeScene()`: `FairyModeScene` 処理
- `HandlePlayMovieScene()`: `PlayMovieScene` 処理
- `StopPreviewBGMOnPlayScene()`: プレイシーン進入時のプレビュー BGM 停止

### アートワーク注入フロー

1. **楽曲選択画面**: `ArtWorkPatch` を通じてカスタムアートワークを差し替え
2. **プレイシーン**: `PlaySceneArtworkInjector` を通じてカスタムアートワークを注入
   - 即時適用を試行（パフォーマンス最適化）
   - 失敗時はコルーチンで再試行

## 関連ドキュメント

- [ゲームアーキテクチャ概要](게임_아키텍처_개요.md): ゲームアーキテクチャ概要
- [ゲームクラス構造](게임_클래스_구조.md): コアクラスおよびデータ構造の詳細説明
- [ゲームフローとメソッド](게임_플로우_및_메서드.md): ゲームフローとメソッド動作の詳細説明
- [ゲーム終了ロジック](게임_종료_로직.md): ゲーム終了ロジックと MOD の相互作用の詳細説明

---

**参考**: このドキュメントの内容は推定であり、実際のゲームコードと異なる場合があります。正確な情報はゲーム開発元 (INTI CREATES) の公式ドキュメントを参照するか、デコンパイラを使用して直接確認する必要があります。
