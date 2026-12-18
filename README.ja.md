[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> この文書は韓国語 README の翻訳です。

# GRC AutoPlay

GUNVOLT RECORDS Cychronicle 用の MelonLoader MOD です。

プレイシーンでゲーム内部の AutoPlay の値を自動的にオンにし、AutoPlay 状態で生じた結果が記録／ベスト／クリアの保存につながらないようにブロックすることを目的としています。

## 主な機能

- プレイシーンに入ると AutoPlay を自動的に有効化
- プレイシーンを離れると AutoPlay を自動的に解除
- `setIsAutoPlay` のフックによる AutoPlay の値の維持
- 結果／セーブ関連のフックによる AutoPlay 記録の保存のブロック
- MelonPreferences ベースの設定に対応
- UnityEngine を直接参照せず、ランタイムのリフレクションで動作

## プロジェクト構成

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

## 必要環境

- GUNVOLT RECORDS Cychronicle
- MelonLoader がインストールされたゲームフォルダ
- Visual Studio または MSBuild
- .NET Framework 4.7.2 のビルド環境

## ビルドの準備

ビルドするには、`GRC auto/lib/` フォルダに `MelonLoader.dll` を入れる必要があります。

場所の例：

```text
<ゲームフォルダ>/MelonLoader/net472/MelonLoader.dll
```

リポジトリには `MelonLoader.dll` を含めていません。各自がインストールしたゲーム／MOD 環境の DLL を使ってください。

## ビルド

デフォルトの Debug ビルド：

```bat
build_mod.bat
```

Release ビルド：

```bat
build_mod.bat Release
```

ゲームのインストールパスを直接指定する場合は、2 番目の引数として渡せます。

```bat
build_mod.bat Release "H:\steam\steamapps\common\GUNVOLT RECORDS Cychronicle"
```

ビルドに成功すると、生成された `GRC auto.dll` をゲームの `Mods` フォルダにコピーします。

## 設定

設定は MelonLoader の `UserData/MelonPreferences.cfg` に作成されます。

セクション名：

```ini
[GRC_AutoPlay]
```

主な設定：

```ini
AutoEnableInAllowedScenes = true
AutoDisableOutsideAllowedScenes = true
AutoDesiredValue = true
EnableManualToggleKeys = false
BlockRecordsForAutoPlay = true
OnlyInPlayScenes = true
SceneNameKeywordsCsv = FairyMode,PlayMovie,Play
```

手動のキー操作を使う場合は、`EnableManualToggleKeys` を `true` に変更します。

デフォルトのキー：

- `F7`：状態ログを出力
- `F8`：AutoPlay の切り替え
- `F9`：AutoPlay をオン
- `F10`：AutoPlay をオフ

## 注意事項

- この MOD はゲーム内部の実装をリフレクションとフックで扱うため、ゲームのアップデートによっては動作しなくなる可能性があります。
- AutoPlay の記録ブロックは安全装置ですが、すべてのバージョンとすべての結果保存経路を保証するものではありません。
- 公開リポジトリには、ビルド成果物（`bin`、`obj`）とローカルの DLL（`MelonLoader.dll`）をアップロードしません。

## 参考ドキュメント

- [`GRC 판정 조작모드-ja/`](GRC%20판정%20조작모드-ja/ANALYSIS.md)（判定操作 MOD のドキュメント）：AutoPlay の結果ブロックに関する分析ドキュメント
- [`GRC 커스텀 리드미-ja/`](GRC%20커스텀%20리드미-ja/README.md)（カスタム README ドキュメント）：別途のカスタム譜面／BMS 分析ドキュメント
