[한국어](../GRC%20커스텀%20리드미/BMS_파싱_및_변환_로직_가이드.md) · [English](../GRC%20커스텀%20리드미-en/BMS_파싱_및_변환_로직_가이드.md) · [日本語](../GRC%20커스텀%20리드미-ja/BMS_파싱_및_변환_로직_가이드.md) · [简体中文](../GRC%20커스텀%20리드미-zh-CN/BMS_파싱_및_변환_로직_가이드.md)

> このドキュメントは韓国語版の翻訳です。

# BMS パースおよびゲームノーツ変換ロジックガイド

## 概要

このドキュメントは、BMS ファイルをパースしてゲームのノーツデータに変換する全体プロセスを説明します。

**参考**: BMS パースおよびノーツ注入は**カスタム譜面選択時のみ**実行されます。通常曲を選択した場合は、元のゲーム譜面が使用されます。

## 全体アーキテクチャ

```text
BMS ファイル (.bms)
    ↓
[BmsParser] - BMS ファイルパース
    ↓
BmsNote リスト
    ↓
[BmsNoteConverter] - ゲームノーツ変換
    ↓
NoteCreateData 配列 (ゲームノーツ)
```

## 1. BMS ファイルパース (`BmsParser`)

### 1.1 主要クラスと構造

#### `BmsNote` クラス
```csharp
public class BmsNote
{
    public int Channel { get; set; }             // BMS チャンネル番号
    public float Tick { get; set; }              // measure 単位位置
    public float Time { get; set; }              // 秒単位時間
    public int Lane { get; set; }                // ゲームレーン (0-2)
    public bool IsLeft { get; set; }             // 左レーンかどうか
    public NoteType Type { get; set; }           // ノーツタイプ
    public NoteDirection? Direction { get; set; }// 方向 (フリック／フェアリー)
    public float Duration { get; set; }          // ホールド／フェアリー長 (秒)
}
```

#### `NoteType` 列挙型
- `Touch`: 通常ノーツ (`01`)
- `Hold`: ホールドノーツ開始 (`02`)
- `HoldEnd`: ホールドノーツ終端 (`19`)
- `Flick`: フリックノーツ (`03-0A`)
- `Fairy`: フェアリーノーツ (`11-18`)
- `FairyEnd`: フェアリー終端ノーツ (`1A-1B`)

#### `NoteDirection` 列挙型
- 8 方向: `Left`、`LeftUp`、`Up`、`RightUp`、`Right`、`RightDown`、`Down`、`LeftDown`

### 1.2 チャンネルマッピング

BMS チャンネル → ゲームレーンマッピング:

| BMS チャンネル | ゲームレーン | 位置 |
|----------------|--------------|------|
| `16` | `0` | Left 1 |
| `11` | `1` | Left 2 |
| `12` | `2` | Left 3 |
| `14` | `0` | Right 1 |
| `15` | `1` | Right 2 |
| `18` | `2` | Right 3 |

### 1.3 パースプロセス

#### ステップ 1: BPM 情報収集
```text
// 基本 BPM (#BPM)
#BPM 120.0

// BPM インデックス (#BPMXX: value)
#BPM01: 140.0
```

#### ステップ 2: ノーツデータパース
```text
// Measure 定義形式: #XXXYY: data
#00111: 0001000000000000  // measure 1, チャンネル 11, 16 進数データ
```

**データ形式:**
- 2 桁の 16 進数で構成
- 各値は measure 内の位置を表す
- 0 以外の値はノーツの存在を示す

**ノーツタイプ判別:**
- `01`: Touch ノーツ
- `02`: Hold 開始
- `03-0A`: Flick（方向別）
- `11-18`: Fairy（方向別）
- `19`: Hold 終端
- `1A-1B`: Fairy 終端

#### ステップ 3: ホールドノーツマッチング
- 同じレーンで `02`（開始）と `19`（終端）をマッチング
- `Duration` 計算（Tick 単位）

#### ステップ 4: フェアリーノーツマッチング
- 同じレーンで `11-18`（開始）と `1A-1B`（終端）をマッチング
- `Duration` 計算（Tick 単位）

#### ステップ 5: 時間計算
- BPM 変化を考慮して `Tick → Time` 変換
- `1 measure = 4 beats`
- BPM 変化がある場合は区間ごとに計算

### 1.4 時間計算アルゴリズム

```csharp
private static float CalculateTime(float tick, float baseBpm, float baseFreq, List<BpmChange> sortedBpmChanges)
{
    // BPM 変化がない場合
    if (sortedBpmChanges.Count == 0)
    {
        return tick * 4f * baseFreq;  // 1 measure = 4 beats
    }
    
    // BPM 変化がある場合は区間ごとに計算
    // 各 BPM 変化地点までの時間を累積計算
}
```

## 2. ゲームノーツ変換 (`BmsNoteConverter`)

### 2.1 変換プロセス

#### ステップ 1: 基本ノーツ変換
```csharp
ConvertBmsNotesToNoteCreateData(List<BmsNote> bmsNotes)
```

1. BMS ノーツを時間順にソート
2. 各ノーツを `NoteCreateData` に変換
3. ホールド／フェアリー終端ノーツは別途保存

#### ステップ 2: ホールド終端ノーツ処理
- ホールド開始ノーツの `connectNodeDataArray` に終端ノーツを追加
- `HoldNoteProcessor.ProcessHoldEndNotes()` 呼び出し

#### ステップ 3: フェアリー終端ノーツ処理
- フェアリー開始ノーツの `connectNodeDataArray` に終端ノーツを追加
- `FairyNoteProcessor.ProcessFairyEndNotes()` 呼び出し

#### ステップ 4: 最終ノーツ設定
- `perfectSample` が最大のノーツに `isLast = true` を設定
- `connectNodeDataArray` の終端ノーツも考慮

### 2.2 `NoteCreateData` 生成 (`NoteCreateDataBuilder`)

#### 主要フィールド設定

| フィールド名 | 説明 | 変換方法 |
|--------------|------|----------|
| `perfectSample` | 正確なタイミング (サンプル) | `Time * 48000` |
| `laneLeftRightID` | 左／右レーン | `IsLeft` → Enum |
| `subLaneID` | サブレーン (`0-2`) | `Lane` → Enum |
| `noteTypeID` | ノーツタイプ | `NoteType` → Enum |
| `directionIndex` | 方向 (フリック／フェアリー) | `Direction` → Enum |
| `turnDireciton` | 回転方向 (フェアリー) | `Direction` から抽出 |
| `noteSize` | ノーツサイズ | デフォルト: `Scale1` |
| `connectNodeDataArray` | 連結ノーツ配列 | ホールド／フェアリー終端ノーツ |

#### ノーツコンストラクタパラメータ情報

`NoteCreateDataBuilder.LogNoteCreationDetails()` メソッドは、ノーツ生成時にコンストラクタパラメータ情報をログ出力します:

**収集されるパラメータ情報:**
- `_l` (`Int32`): レーン番号 (`Lane`)
- `_t` (`Single`): 時間（秒単位, `Time`）
- `_sample` (`Int32`): `perfectSample`（サンプル単位）
- `_type` (`NoteType`): ノーツタイプ
- `_lr` (`Boolean`/`String`): Left/Right 情報
- `_dir` (`Direction`): 方向情報（存在する場合）

**ログ形式:**
```text
[NoteCreateDataBuilder] NoteCreateData(Int32, Single, Int32, NoteType, Boolean, Direction) コンストラクタ確認済み
[NoteCreateDataBuilder] NoteCreateData コンストラクタ検索成功: 6 パラメータ
```

この情報はノーツ生成過程をデバッグし、ゲームの実際のコンストラクタシグネチャを確認するために使用されます。

#### ノーツタイプ別の特殊処理

**Touch ノーツ:**
- `directionIndex`: `CENTER_MIDDLE`（デフォルト）
- `connectNodeDataArray`: 空配列

**Hold ノーツ:**
- `directionIndex`: レーンに応じて自動設定
- `connectNodeDataArray`: 終端ノーツを含む

**Flick ノーツ:**
- `directionIndex`: フリック方向（`03-0A` → 8 方向）
- `connectNodeDataArray`: 空配列

**Fairy ノーツ:**
- `directionIndex`: フェアリー方向（`11-18` → 8 方向）
- `turnDireciton`: `LEFT`/`RIGHT`（方向から抽出）
- `connectNodeDataArray`: 終端ノーツを含む

## 3. ノーツプロセッサ

### 3.1 `HoldNoteProcessor`

#### `MatchHoldNotes()`
- 同じレーンで `02`（開始）と `19`（終端）をマッチング
- `Duration` 計算（Tick 単位）

#### `ProcessHoldEndNotes()`
- ホールド開始ノーツの `connectNodeDataArray` に終端ノーツを追加
- 終端ノーツの `directionIndex`: `CENTER_MIDDLE`
- 終端ノーツの `noteSize`: `Scale1`

**マッチングアルゴリズム:**
```csharp
// Dictionary を使用した O(1) 検索
var key = $"{Lane}_{IsLeft}_{EndTime:F3}";
holdStartMap[key] = (noteObj, bmsNote);
```

### 3.2 `FairyNoteProcessor`

#### `MatchFairyNotes()`
- 同じレーンで `11-18`（開始）と `1A-1B`（終端）をマッチング
- `Duration` 計算（Tick 単位）

#### `ProcessFairyEndNotes()`
- フェアリー開始ノーツの `connectNodeDataArray` に終端ノーツを追加
- 終端ノーツの `directionIndex`: `CENTER_TOP`
- 終端ノーツの `turnDireciton`: 開始ノーツと同一（コピー）
- 終端ノーツの `noteSize`: `Scale1`

**マッチングアルゴリズム:**
- Hold と同じ Dictionary ベース検索
- 時間差 `0.01` 秒以内を許容

### 3.3 `NoteProcessorHelper`

#### `AddEndNoteToConnectNodeArray()`
- 開始ノーツの `connectNodeDataArray` に終端ノーツを追加
- 配列サイズを動的に拡張
- 終端ノーツフィールド設定:
  - `directionIndex`: 指定された値（`CENTER_MIDDLE`/`CENTER_TOP`）
  - `noteSize`: `Scale1`
  - `turnDireciton`: フェアリーの場合は開始ノーツと同一

## 4. パフォーマンス最適化

### 4.1 キャッシュ戦略

**`BmsNote` 検索キャッシュ:**
```csharp
// Time ベース Dictionary キャッシュ
private static Dictionary<float, BmsNote> _timeToBmsNoteCache;
```

**Reflection フィールドキャッシュ:**
- `FieldAccessHelper` でフィールド情報をキャッシュ
- `EnumValueHelper` で Enum 値をキャッシュ

### 4.2 ソート最適化

- BMS ノーツは 1 回のみソート（時間順）
- BPM 変化リストは 1 回のみソート

### 4.3 Dictionary ベース検索

- ホールド／フェアリー終端ノーツのマッチング時に `Dictionary` を使用
- O(1) の検索時間

## 5. データフロー図

```text
BMS ファイル
    ↓
[ParseBmsFile]
    ↓
BmsNote リスト (Tick 単位)
    ↓
[MatchHoldNotes] [MatchFairyNotes]
    ↓
BmsNote リスト (Duration 含む)
    ↓
[CalculateTime] (各ノーツ)
    ↓
BmsNote リスト (Time 単位)
    ↓
[ConvertBmsNotesToNoteCreateData]
    ↓
[CreateNoteCreateData] (各ノーツ)
    ↓
NoteCreateData リスト
    ↓
[ProcessHoldEndNotes] [ProcessFairyEndNotes]
    ↓
NoteCreateData 配列 (connectNodeDataArray 含む)
    ↓
[SetLastNoteFlag]
    ↓
最終 NoteCreateData 配列
```

## 6. 主要アルゴリズム

### 6.1 BPM 変化処理

```csharp
// BPM 変化がある場合の区間別時間計算
float time = 0f;
float lastTick = 0f;
float lastFreq = baseFreq;

foreach (var change in sortedBpmChanges)
{
    if (change.Tick > tick) break;
    
    // 前区間を計算
    if (change.Tick > lastTick)
    {
        var offset = change.Tick - lastTick;
        time += offset * 4f * lastFreq;  // 1 measure = 4 beats
        lastTick = change.Tick;
    }
    lastFreq = change.Freq;
}

// 最終区間
if (tick > lastTick)
{
    var offset = tick - lastTick;
    time += offset * 4f * lastFreq;
}
```

### 6.2 ノーツタイプ判別

```csharp
private static NoteType GetNoteType(int value, out NoteDirection? direction)
{
    if (value == 0x01) return NoteType.Touch;
    if (value == 0x02) return NoteType.Hold;
    if (value == 0x19) return NoteType.HoldEnd;
    if (value == 0x1A || value == 0x1B) return NoteType.FairyEnd;
    
    // Flick (03-0A)
    if (value >= 0x03 && value <= 0x0A)
    {
        direction = GetFlickDirection(value);
        return NoteType.Flick;
    }
    
    // Fairy (11-18)
    if (value >= 0x11 && value <= 0x18)
    {
        direction = GetFairyDirection(value);
        return NoteType.Fairy;
    }
    
    return NoteType.Touch;
}
```

### 6.3 終端ノーツマッチング

```csharp
// Dictionary ベースの高速検索
var key = $"{Lane}_{IsLeft}_{EndTime:F3}";
if (startMap.TryGetValue(key, out var start))
{
    // 時間差確認 (0.01 秒以内)
    if (Math.Abs(start.BmsNote.Time + start.BmsNote.Duration - endNote.Time) < 0.01f)
    {
        // connectNodeDataArray に追加
        AddEndNoteToConnectNodeArray(...);
    }
}
```

## 7. エラー処理

### 7.1 パースエラー
- ファイルが存在しないか読み込めない場合: 空リストを返却
- 不正な形式: 該当行をスキップ
- BPM パース失敗: デフォルト値 `120 BPM` を使用

### 7.2 変換エラー
- ノーツ変換失敗: 該当ノーツをスキップして続行
- 終端ノーツマッチング失敗: 警告ログを出力
- Reflection 失敗: デフォルト値を使用またはスキップ

### 7.3 ロギング
- 主要ステップごとにログ出力
- エラー発生時の詳細スタックトレース
- パフォーマンス最適化のための冗長ログ削減（デバッグ用）

## 8. 拡張性

### 8.1 新しいノーツタイプの追加
1. `NoteType` 列挙型に追加
2. `GetNoteType()` メソッドに判別ロジックを追加
3. `CreateNoteCreateData()` に変換ロジックを追加

### 8.2 新しいチャンネルのサポート
1. `ChannelToLaneMap` にマッピングを追加
2. チャンネル番号範囲を拡張

### 8.3 BPM 変化の改善
- 現在は基本 BPM を中心に使用
- BPM インデックステーブル対応の拡充が可能

## 9. 参考事項

### 9.1 サンプリングレート
- ゲームオーディオのサンプリングレート: `48000 Hz`
- `perfectSample = Time * 48000`

### 9.2 時間単位
- BMS: `Tick`（measure 単位）
- 中間: `Time`（秒単位）
- ゲーム: `Sample`（サンプル単位）

### 9.3 measure と beat
- `1 measure = 4 beats`
- `BPM = beats per minute`
- `1 beat = 60 / BPM 秒`

## 10. テストチェックリスト

- [ ] 通常ノーツ (`Touch`) パースおよび変換
- [ ] ホールドノーツ (`02-19`) パースおよびマッチング
- [ ] フェアリーノーツ (`11-18`, `1A-1B`) パースおよびマッチング
- [ ] フリックノーツ (`03-0A`) 8 方向パース
- [ ] BPM 変化処理
- [ ] 複数レーン同時処理
- [ ] 最終ノーツ `isLast` 設定
- [ ] `connectNodeDataArray` の正確性
- [ ] 大容量 BMS ファイル処理
- [ ] エラーケース処理
