[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> 本文是韩文 README 的翻译。

# GRC AutoPlay

这是一个用于 GUNVOLT RECORDS Cychronicle 的 MelonLoader 模组。

其目标是在游玩场景中自动开启游戏内部的 AutoPlay 值，并拦截 AutoPlay 状态下产生的结果，使其不会被保存为记录、最佳成绩或通关记录。

## 主要功能

- 进入游玩场景时自动启用 AutoPlay
- 离开游玩场景后自动关闭 AutoPlay
- 通过 Hook `setIsAutoPlay` 保持 AutoPlay 值
- 通过 Hook 结果/存档相关代码拦截 AutoPlay 记录的保存
- 支持基于 MelonPreferences 的设置
- 不直接引用 UnityEngine，通过运行时反射工作

## 项目结构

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

## 环境要求

- GUNVOLT RECORDS Cychronicle
- 已安装 MelonLoader 的游戏文件夹
- Visual Studio 或 MSBuild
- .NET Framework 4.7.2 构建环境

## 构建准备

需要先将 `MelonLoader.dll` 放入 `GRC auto/lib/` 文件夹才能构建。

示例位置：

```text
<游戏文件夹>/MelonLoader/net472/MelonLoader.dll
```

仓库中不包含 `MelonLoader.dll`。请使用你自己已安装的游戏/模组环境中的 DLL。

## 构建

默认 Debug 构建：

```bat
build_mod.bat
```

Release 构建：

```bat
build_mod.bat Release
```

如需直接指定游戏安装路径，可将其作为第二个参数传入。

```bat
build_mod.bat Release "H:\steam\steamapps\common\GUNVOLT RECORDS Cychronicle"
```

构建成功后，会将生成的 `GRC auto.dll` 复制到游戏的 `Mods` 文件夹。

## 设置

设置会生成在 MelonLoader 的 `UserData/MelonPreferences.cfg` 中。

节名称：

```ini
[GRC_AutoPlay]
```

主要设置：

```ini
AutoEnableInAllowedScenes = true
AutoDisableOutsideAllowedScenes = true
AutoDesiredValue = true
EnableManualToggleKeys = false
BlockRecordsForAutoPlay = true
OnlyInPlayScenes = true
SceneNameKeywordsCsv = FairyMode,PlayMovie,Play
```

如需使用手动按键操作，请将 `EnableManualToggleKeys` 改为 `true`。

默认按键：

- `F7`：输出状态日志
- `F8`：切换 AutoPlay
- `F9`：开启 AutoPlay
- `F10`：关闭 AutoPlay

## 注意事项

- 本模组通过反射和 Hook 处理游戏内部实现，因此游戏更新后可能无法正常工作。
- AutoPlay 记录拦截是一项安全措施，但不保证覆盖所有版本和所有结果保存路径。
- 公开仓库中不上传构建产物（`bin`、`obj`）和本地 DLL（`MelonLoader.dll`）。

## 参考文档

- [`GRC 판정 조작모드-zh-CN/`](GRC%20판정%20조작모드-zh-CN/ANALYSIS.md)（判定操作模组文档）：AutoPlay 结果拦截相关的分析文档
- [`GRC 커스텀 리드미-zh-CN/`](GRC%20커스텀%20리드미-zh-CN/README.md)（自定义 README 文档）：另外的自制谱面/BMS 分析文档
