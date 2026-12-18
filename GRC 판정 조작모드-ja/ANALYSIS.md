[한국어](../GRC%20판정%20조작모드/ANALYSIS.md) · [English](../GRC%20판정%20조작모드-en/ANALYSIS.md) · [日本語](../GRC%20판정%20조작모드-ja/ANALYSIS.md) · [简体中文](../GRC%20판정%20조작모드-zh-CN/ANALYSIS.md)

> このドキュメントは韓国語版の翻訳です。

# GRC judge 分析ドキュメント

このドキュメントは、`GRC judge` MOD の内部動作を**コード基準で詳細に分析**したものです。

## 1) MOD 概要

- **プラットフォーム／ローダー**: MelonLoader
- **パッチフレームワーク**: Harmony
- **対象ゲーム**: `INTI CREATES / GUNVOLT RECORDS Cychronicle`
- **主な目標**
  - ゲームの「判定処理」パスをフックして判定情報を観察（統計収集）
  - 必要に応じて判定結果を強制的に特定の値（デフォルト: `Perfect`）に置換

## 2) エントリポイントおよび初期化フロー

### 2.1 MelonLoader エントリ

- アセンブリ属性:
  - `Properties/AssemblyInfo.cs` に `MelonInfo`、`MelonGame` が宣言されており、ローダーがゲーム／MOD のマッチングを行います。

### 2.2 初期化: `GRCJudgeMod.OnInitializeMelon()`

初期化で実行する処理:

- MelonPreferences 設定の作成
  - カテゴリ: `GRCJudge`
  - エントリ: `debugmod` (`bool`)
- Harmony インスタンス作成: `"GRC.judge"`
- **ゲームアセンブリ (`Assembly-CSharp`) のロード待機コルーチン**を開始
- **判定操作の自動有効化**
  - `ForceAllPerfect()` 呼び出し → 内部的に `JudgeHooks.SetJudgeManipulation(true, JudgeGrade.Perfect)`

重要ポイント:

- この MOD は「観察」だけを行うのではなく、初期化時点で**デフォルトで置換（Perfect 強制）**機能がオンになります。

## 3) フック（パッチ）ポイント

### 3.1 対象アセンブリ

- `AppDomain.CurrentDomain.GetAssemblies()` から名前が `Assembly-CSharp` であるアセンブリを検索して使用します。

### 3.2 対象型／メソッド

- 型: `IntiCreates.cNotecWorkBase`
- メソッド: `onJudgeMent`（instance、public/non-public すべて探索）

パッチ方式:

- Prefix: `JudgeHooks.OnJudgeMentPrefix`
- Postfix: `JudgeHooks.OnJudgeMentPostfix`

設計意図:

- `onJudgeMent` はノーツ判定処理の中心にある可能性が高く、
- パラメータとして `OnJudgeParam`（または類似の構造体／クラス）が渡されると想定してこれを操作／観察します。

## 4) 判定操作（Perfect 強制）メカニズム

### 4.1 操作スイッチ

- `JudgeHooks` 内部の静的状態:
  - `enableJudgeManipulation` (`bool`)
  - `forcedJudgeGrade` (`JudgeGrade?`)

設定 API:

- `JudgeHooks.SetJudgeManipulation(bool enable, JudgeGrade? forcedGrade = null)`

### 4.2 操作対象外: `num` 判定のスキップ

判定操作はすべての判定に適用されるわけではありません。

- `IsNumJudgment(onJudgeParam, onJudgeParamType)` が `true` の場合、操作／監視をスキップします。
- 実装では `OnJudgeParam` オブジェクトから以下の候補フィールド／プロパティを探索し、文字列に `NUM` が含まれるかを検査します:
  - `noteType`、`noteTypeId`、`type` 系（大文字・小文字／アンダースコアのバリエーション含む）

意味（推定）:

- 「数字ノーツ／数字判定」のように通常判定とは異なる体系で処理されるケースがあるため、例外処理していると考えられます。

### 4.3 Prefix 操作: `OnJudgeMentPrefix`

戦略:

1. `__args` から `OnJudgeParam` と見られる引数を探します。
   - 条件: `Name == "OnJudgeParam"`、`FullName` に `"OnJudgeParam"` を含む、または `Name` に `"Judge"` と `"Param"` を含む
2. `num` 判定であれば即座にリターン
3. `OnJudgeParam` 内部の「判定タイプ／結果」と見られるフィールド／プロパティを幅広く探索し、強制判定値を注入します。

探索候補（フィールド／プロパティ名）:

- `judgeType`、`type`、`result`、`judge`、`grade`、`judgeGrade`、`judgeResult` など多様なバリエーション

注入方式:

- 対象が **Enum** の場合:
  - 強制グレード文字列（例: `PERFECT`）との一致／部分一致で enum 値を探して設定
  - `JUDGE_PERFECT`、`TYPE_PERFECT`、`E_PERFECT` など可能なパターンまで含めてマッチング幅を拡大
- 対象が **int** の場合:
  - 内部マッピングを通じて注入:
    - `Perfect=0`、`Great=1`、`Good=2`、`Miss=3`

意味:

- ゲーム内部の判定 enum／整数表現がプロジェクトの `JudgeGrade` と厳密に一致しない可能性があるため、
  - 「名前ベースの一致」＋「部分一致」＋「整数マッピング」の 3 重防御で強制判定を試みます。

### 4.4 Postfix 操作: `OnJudgeMentPostfix`

Postfix でも 2 つの処理を行います:

- **(A) 再操作**: Prefix で失敗した場合に備え、再度 `OnJudgeParam` のすべての enum フィールドを走査して `PERFECT`（または強制値）に類似する enum を探して設定
- **(B) 監視**: `OnJudgeParam.judgeType` から判定グレードを抽出して統計に累積

## 5) 判定監視（統計累積）構造

### 5.1 データモデル

- `JudgeGrade` (`Perfect/Great/Good/Miss`)
- `JudgeResult`
  - `Grade`
  - `TimeDifference`（サンプル単位の差、絶対値）
  - `IsEarly`（早く押したかどうか）
- `JudgeStatistics`
  - `Dictionary<JudgeGrade, int> counts`
  - `AddJudge`、`GetCount`、`GetTotalCount`
  - `GetAccuracy()` = `(Perfect + Great) / Total * 100`

### 5.2 累積フロー

- `GRCJudgeMod` が静的な `JudgeStatistics` を保持
  - `GRCJudgeMod.GetStatistics()` でアクセス
- `JudgeHooks.OnJudgeMentPostfix` で判定をパースすると:
  - `new JudgeResult(...)`
  - `GRCJudgeMod.GetStatistics().AddJudge(result)`

現在のコードにおける時刻／early 情報:

- `OnJudgeMentPostfix` は `OnJudgeParam` 内部のフィールド名を走査し
  - `time/diff/delta` キーワードがあれば `timeDifference` 候補として使用
  - `early/before` キーワードがあれば `isEarly` 候補として使用
- ただし、フィールド名／型はゲームビルドごとに変わる可能性があるため「best-effort」抽出となっています。

## 6) オートプレイ（Reflection）制御

### 6.1 インスタンス探索

- シーン初期化時 (`OnSceneWasInitialized`) に
  - シーン名に `FairyMode`、`PlayMovie`、`Play` が含まれれば
  - `IntiCreates.cFairyModeNotesManager` 型を取得し
  - `UnityEngine.Object.FindObjectOfType<T>()` をリフレクションで呼び出してインスタンスを探します。

### 6.2 制御／参照

- 有効化／無効化:
  - `setIsAutoPlay(bool)` メソッドをリフレクションで探して呼び出し
- 状態参照:
  - `mIsCurrentAutoPlay` フィールドをリフレクションで参照

現状の限界:

- API は存在するものの、現在のプロジェクトにはこれを呼び出す**ホットキー／コマンド／UI が実装されていません**。

## 7) ログ／デバッグモードの観察ポイント

- `debugmod` 設定が存在しますが、
  - `JudgeHooks.OnJudgeMentPostfix` は一部のログを `DebugMod` で制御します。
- 一方、`JudgeHooks.JudgePostfix` は常に `MelonLogger.Msg(...)` で判定ログを出力します。

解釈:

- 過去に汎用フック (`JudgePrefix/JudgePostfix`) を使用していたところから `onJudgeMent` 専用 (`OnJudgeMentPrefix/OnJudgeMentPostfix`) へ移行する過程で、ログ方針が一貫しないまま残った痕跡である可能性があります。
- 実際、現在の `GRCJudgeMod` は `JudgePrefix/JudgePostfix` をパッチに使用せず、`OnJudgeMentPrefix/OnJudgeMentPostfix` のみをパッチしています。

## 8) 壊れうる箇所（リスク）

- **型／メソッド名の変更**: `IntiCreates.cNotecWorkBase.onJudgeMent` が名前変更／シグネチャ変更されるとフック失敗
- **`OnJudgeParam` 構造の変更**:
  - `judgeType` フィールドがなくなるか別名になると抽出失敗
  - enum 値名が `PERFECT` と全く異なると名前マッチング失敗
- **整数マッピングの不一致**:
  - `Perfect=0` などのマッピングがゲームと異なると誤った置換が発生する可能性
- **パフォーマンス／ログ過剰**:
  - 判定は非常に高頻度で発生するため、ログが過剰だとフレームドロップやログファイルの肥大化を招く可能性

## 9) 改善提案（今後の作業アイデア）

- **トグル機能の提供**
  - Perfect 強制の on/off、強制グレード選択 (`Perfect/Great/Good/Miss`)、オートプレイのトグルをホットキーやコンソールコマンドに連携
- **ログ方針の統一**
  - すべての判定ログを `debugmod` でゲートするか rate-limit を適用
- **判定抽出の安定化**
  - `OnJudgeParam` の実際のフィールド名を一度探索してキャッシュし、毎回の全数調査コストを削減
  - ゲームバージョン別のマッピングテーブル（型名／フィールド名／enum 名）を分離して保守性を向上
- **置換範囲の制御**
  - `num` 以外にも特定のノーツタイプ／状況（例: ロングノーツのティックなど）を除外できるよう設定化

## 10) 参考ファイルマップ

- MOD エントリ／初期化: `GRC judge/GRCJudgeMod.cs`
- フック／操作／パースロジック: `GRC judge/JudgeHooks.cs`
- データモデル: `GRC judge/JudgeGrade.cs`、`GRC judge/JudgeResult.cs`、`GRC judge/JudgeStatistics.cs`
- MelonLoader アセンブリ属性: `GRC judge/Properties/AssemblyInfo.cs`
