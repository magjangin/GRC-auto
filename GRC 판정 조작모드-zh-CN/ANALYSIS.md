[한국어](../GRC%20판정%20조작모드/ANALYSIS.md) · [English](../GRC%20판정%20조작모드-en/ANALYSIS.md) · [日本語](../GRC%20판정%20조작모드-ja/ANALYSIS.md) · [简体中文](../GRC%20판정%20조작모드-zh-CN/ANALYSIS.md)

> 本文档为韩语原版的翻译。

# GRC judge 分析文档

本文档基于**代码层面对 `GRC judge` 模组的内部运行机制进行详细分析**。

## 1) 模组概述

- **平台/加载器**：MelonLoader
- **补丁框架**：Harmony
- **目标游戏**：`INTI CREATES / GUNVOLT RECORDS Cychronicle`
- **核心目标**
  - Hook 游戏的“判定处理”路径以观察判定信息（统计收集）
  - 必要时将判定结果强制替换为指定值（默认：`Perfect`）

## 2) 入口点与初始化流程

### 2.1 MelonLoader 入口

- 程序集特性：
  - 在 `Properties/AssemblyInfo.cs` 中声明了 `MelonInfo` 和 `MelonGame`，供加载器匹配游戏与模组。

### 2.2 初始化：`GRCJudgeMod.OnInitializeMelon()`

初始化阶段执行的操作：

- 创建 MelonPreferences 配置
  - 分类：`GRCJudge`
  - 条目：`debugmod`（`bool`）
- 创建 Harmony 实例：`"GRC.judge"`
- 启动**等待游戏程序集（`Assembly-CSharp`）加载的协程**
- **自动启用判定修改**
  - 调用 `ForceAllPerfect()` → 内部调用 `JudgeHooks.SetJudgeManipulation(true, JudgeGrade.Perfect)`

重点说明：

- 该模组并非仅做“观察”，在初始化时**默认即开启替换（强制 Perfect）**功能。

## 3) Hook（补丁）位置

### 3.1 目标程序集

- 从 `AppDomain.CurrentDomain.GetAssemblies()` 中查找名为 `Assembly-CSharp` 的程序集。

### 3.2 目标类型/方法

- 类型：`IntiCreates.cNotecWorkBase`
- 方法：`onJudgeMent`（实例方法，同时查找 public/non-public）

补丁方式：

- Prefix：`JudgeHooks.OnJudgeMentPrefix`
- Postfix：`JudgeHooks.OnJudgeMentPostfix`

设计意图：

- `onJudgeMent` 极可能处于音符判定处理的核心位置，
- 假设参数中会传入 `OnJudgeParam`（或类似结构体/类），并对其进行修改和观察。

## 4) 判定修改（强制 Perfect）机制

### 4.1 修改开关

- `JudgeHooks` 内部静态状态：
  - `enableJudgeManipulation`（`bool`）
  - `forcedJudgeGrade`（`JudgeGrade?`）

配置 API：

- `JudgeHooks.SetJudgeManipulation(bool enable, JudgeGrade? forcedGrade = null)`

### 4.2 排除修改对象：跳过 `num` 判定

判定修改并非应用于所有判定。

- 若 `IsNumJudgment(onJudgeParam, onJudgeParamType)` 返回 `true`，则跳过修改与监控。
- 实现中会搜索 `OnJudgeParam` 对象上的以下候选字段/属性，检查其字符串是否包含 `NUM`：
  - `noteType`、`noteTypeId`、`type` 系列（含大小写与下划线变体）

含义（推测）：

- 可能存在如“数字音符/数字判定”等采用不同于普通判定体系处理的情况，因此将其作为例外排除。

### 4.3 Prefix 修改：`OnJudgeMentPrefix`

策略：

1. 从 `__args` 中查找看似 `OnJudgeParam` 的参数。
   - 条件：`Name == "OnJudgeParam"`、`FullName` 包含 `"OnJudgeParam"`，或 `Name` 同时包含 `"Judge"` 和 `"Param"`
2. 若为 `num` 判定则立即返回
3. 广泛搜索 `OnJudgeParam` 内部看似“判定类型/结果”的字段/属性，并注入强制判定值。

搜索候选（字段/属性名）：

- `judgeType`、`type`、`result`、`judge`、`grade`、`judgeGrade`、`judgeResult` 等多种变体

注入方式：

- 若目标为 **Enum**：
  - 通过与强制等级字符串（如 `PERFECT`）的精确/部分匹配查找枚举值并设置
  - 将匹配范围扩展至 `JUDGE_PERFECT`、`TYPE_PERFECT`、`E_PERFECT` 等可能模式
- 若目标为 **int**：
  - 通过内部映射注入：
    - `Perfect=0`、`Great=1`、`Good=2`、`Miss=3`

含义：

- 游戏内部的判定枚举/整数表示可能与本项目的 `JudgeGrade` 不完全一致，
  - 因此采用“基于名称匹配”+“部分匹配”+“整数映射”的三重防护来尝试强制判定。

### 4.4 Postfix 修改：`OnJudgeMentPostfix`

Postfix 同样执行两项操作：

- **(A) 二次修改**：为防止 Prefix 失败，再次遍历 `OnJudgeParam` 的所有枚举字段，查找类似 `PERFECT`（或强制值）的枚举项并赋值
- **(B) 监控**：从 `OnJudgeParam.judgeType` 提取判定等级并累加到统计数据中

## 5) 判定监控（统计累计）结构

### 5.1 数据模型

- `JudgeGrade`（`Perfect/Great/Good/Miss`）
- `JudgeResult`
  - `Grade`
  - `TimeDifference`（采样单位差值，绝对值）
  - `IsEarly`（是否提前按下）
- `JudgeStatistics`
  - `Dictionary<JudgeGrade, int> counts`
  - `AddJudge`、`GetCount`、`GetTotalCount`
  - `GetAccuracy()` = `(Perfect + Great) / Total * 100`

### 5.2 累计流程

- `GRCJudgeMod` 持有静态 `JudgeStatistics`
  - 通过 `GRCJudgeMod.GetStatistics()` 访问
- 当 `JudgeHooks.OnJudgeMentPostfix` 解析出判定时：
  - `new JudgeResult(...)`
  - `GRCJudgeMod.GetStatistics().AddJudge(result)`

当前代码中的时间/early 信息：

- `OnJudgeMentPostfix` 会扫描 `OnJudgeParam` 内部的字段名：
  - 含 `time/diff/delta` 关键词的字段用作 `timeDifference` 候选
  - 含 `early/before` 关键词的字段用作 `isEarly` 候选
- 不过由于不同游戏版本的字段名/类型可能变化，属于“尽力提取（best-effort）”。

## 6) 自动演奏（Reflection）控制

### 6.1 实例搜索

- 在场景初始化时（`OnSceneWasInitialized`）：
  - 若场景名称包含 `FairyMode`、`PlayMovie`、`Play`
  - 获取 `IntiCreates.cFairyModeNotesManager` 类型
  - 通过反射调用 `UnityEngine.Object.FindObjectOfType<T>()` 查找实例

### 6.2 控制/查询

- 启用/禁用：
  - 通过反射查找并调用 `setIsAutoPlay(bool)` 方法
- 状态查询：
  - 通过反射读取 `mIsCurrentAutoPlay` 字段

当前限制：

- 虽然已有 API，但当前项目中**尚未实现调用它的快捷键/命令/UI**。

## 7) 日志/调试模式观察点

- 虽然存在 `debugmod` 配置，
  - `JudgeHooks.OnJudgeMentPostfix` 会用 `DebugMod` 控制部分日志。
- 而 `JudgeHooks.JudgePostfix` 则始终通过 `MelonLogger.Msg(...)` 输出判定日志。

分析：

- 这可能是过去从通用 Hook（`JudgePrefix/JudgePostfix`）迁移到 `onJudgeMent` 专用 Hook（`OnJudgeMentPrefix/OnJudgeMentPostfix`）过程中，日志策略未完全统一而遗留的痕迹。
- 实际上当前 `GRCJudgeMod` 并未使用 `JudgePrefix/JudgePostfix` 打补丁，仅对 `OnJudgeMentPrefix/OnJudgeMentPostfix` 打补丁。

## 8) 潜在失效点（风险）

- **类型/方法重命名**：若 `IntiCreates.cNotecWorkBase.onJudgeMent` 被重命名或签名变更，Hook 将失败
- **`OnJudgeParam` 结构变更**：
  - `judgeType` 字段被移除或改名会导致提取失败
  - 枚举值名称与 `PERFECT` 完全不同会导致名称匹配失败
- **整数映射不一致**：
  - 若 `Perfect=0` 等映射与游戏内部不一致，可能导致错误替换
- **性能/日志过多**：
  - 判定发生频率极高，日志过多会导致帧率下降或日志文件膨胀

## 9) 改进建议（后续方向）

- **提供开关功能**
  - 将强制 Perfect 开关、强制等级选择（`Perfect/Great/Good/Miss`）以及自动演奏开关绑定到快捷键或控制台命令
- **统一日志策略**
  - 将所有判定日志统一受 `debugmod` 控制或进行限频（rate-limit）
- **稳定判定提取**
  - 仅探索一次并缓存 `OnJudgeParam` 的实际字段名，避免每次全量扫描
  - 按游戏版本拆分映射表（类型名/字段名/枚举名），便于维护
- **控制替换范围**
  - 支持配置化排除除 `num` 之外的特定音符类型或场景（如长按音符 Tick 等）

## 10) 参考文件映射

- 模组入口/初始化：`GRC judge/GRCJudgeMod.cs`
- Hook/修改/解析逻辑：`GRC judge/JudgeHooks.cs`
- 数据模型：`GRC judge/JudgeGrade.cs`、`GRC judge/JudgeResult.cs`、`GRC judge/JudgeStatistics.cs`
- MelonLoader 程序集特性：`GRC judge/Properties/AssemblyInfo.cs`
