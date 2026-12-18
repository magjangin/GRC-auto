[한국어](../GRC%20커스텀%20리드미/BMS_파싱_및_변환_로직_가이드.md) · [English](../GRC%20커스텀%20리드미-en/BMS_파싱_및_변환_로직_가이드.md) · [日本語](../GRC%20커스텀%20리드미-ja/BMS_파싱_및_변환_로직_가이드.md) · [简体中文](../GRC%20커스텀%20리드미-zh-CN/BMS_파싱_및_변환_로직_가이드.md)

> 本文档为韩语原版的翻译。

# BMS 解析与游戏音符转换逻辑指南

## 概述

本文档说明解析 BMS 文件并将其转换为游戏音符数据的完整流程。

**参考**：BMS 解析与音符注入**仅在选择自制谱面时**执行。选择游戏自带原曲时，仍使用原版游戏谱面。

## 整体架构

```text
BMS 文件 (.bms)
    ↓
[BmsParser] - 解析 BMS 文件
    ↓
BmsNote 列表
    ↓
[BmsNoteConverter] - 转换为游戏音符
    ↓
NoteCreateData 数组 (游戏音符)
```

## 1. BMS 文件解析 (`BmsParser`)

### 1.1 主要类与结构

#### `BmsNote` 类
```csharp
public class BmsNote
{
    public int Channel { get; set; }             // BMS 通道编号
    public float Tick { get; set; }              // measure 单位位置
    public float Time { get; set; }              // 秒单位时间
    public int Lane { get; set; }                // 游戏轨道 (0-2)
    public bool IsLeft { get; set; }             // 是否为左轨道
    public NoteType Type { get; set; }           // 音符类型
    public NoteDirection? Direction { get; set; }// 方向 (滑键/精灵)
    public float Duration { get; set; }          // 长按/精灵时长 (秒)
}
```

#### `NoteType` 枚举
- `Touch`：普通音符 (`01`)
- `Hold`：长按音符开始 (`02`)
- `HoldEnd`：长按音符结束 (`19`)
- `Flick`：滑键音符 (`03-0A`)
- `Fairy`：精灵音符 (`11-18`)
- `FairyEnd`：精灵结束音符 (`1A-1B`)

#### `NoteDirection` 枚举
- 8 个方向：`Left`、`LeftUp`、`Up`、`RightUp`、`Right`、`RightDown`、`Down`、`LeftDown`

### 1.2 通道映射

BMS 通道 → 游戏轨道映射：

| BMS 通道 | 游戏轨道 | 位置 |
|----------|----------|------|
| `16` | `0` | Left 1 |
| `11` | `1` | Left 2 |
| `12` | `2` | Left 3 |
| `14` | `0` | Right 1 |
| `15` | `1` | Right 2 |
| `18` | `2` | Right 3 |

### 1.3 解析流程

#### 步骤 1：收集 BPM 信息
```text
// 基础 BPM (#BPM)
#BPM 120.0

// BPM 索引 (#BPMXX: value)
#BPM01: 140.0
```

#### 步骤 2：解析音符数据
```text
// 小节定义格式: #XXXYY: data
#00111: 0001000000000000  // measure 1, 通道 11, 十六进制数据
```

**数据格式：**
- 由 2 位十六进制数组成
- 每个值表示小节内的位置
- 非零值表示存在音符

**音符类型判定：**
- `01`：Touch 音符
- `02`：Hold 开始
- `03-0A`：Flick（按方向区分）
- `11-18`：Fairy（按方向区分）
- `19`：Hold 结束
- `1A-1B`：Fairy 结束

#### 步骤 3：匹配长按音符
- 在同一轨道上匹配 `02`（开始）与 `19`（结束）
- 计算 `Duration`（Tick 单位）

#### 步骤 4：匹配精灵音符
- 在同一轨道上匹配 `11-18`（开始）与 `1A-1B`（结束）
- 计算 `Duration`（Tick 单位）

#### 步骤 5：计算时间
- 考虑 BPM 变化将 `Tick → Time` 转换
- `1 measure = 4 beats`
- 若存在 BPM 变化则分段累计计算

### 1.4 时间计算算法

```csharp
private static float CalculateTime(float tick, float baseBpm, float baseFreq, List<BpmChange> sortedBpmChanges)
{
    // 若无 BPM 变化
    if (sortedBpmChanges.Count == 0)
    {
        return tick * 4f * baseFreq;  // 1 measure = 4 beats
    }
    
    // 若存在 BPM 变化则分段计算
    // 累计计算到达每个 BPM 变化点的时间
}
```

## 2. 游戏音符转换 (`BmsNoteConverter`)

### 2.1 转换流程

#### 步骤 1：基础音符转换
```csharp
ConvertBmsNotesToNoteCreateData(List<BmsNote> bmsNotes)
```

1. 按时间顺序对 BMS 音符排序
2. 将每个音符转换为 `NoteCreateData`
3. 单独保存长按/精灵结束音符

#### 步骤 2：处理长按结束音符
- 将结束音符添加到长按起始音符的 `connectNodeDataArray`
- 调用 `HoldNoteProcessor.ProcessHoldEndNotes()`

#### 步骤 3：处理精灵结束音符
- 将结束音符添加到精灵起始音符的 `connectNodeDataArray`
- 调用 `FairyNoteProcessor.ProcessFairyEndNotes()`

#### 步骤 4：设置末尾音符
- 为 `perfectSample` 最大的音符设置 `isLast = true`
- 同时考虑 `connectNodeDataArray` 中的结束音符

### 2.2 生成 `NoteCreateData` (`NoteCreateDataBuilder`)

#### 主要字段设置

| 字段名 | 说明 | 转换方法 |
|--------|------|----------|
| `perfectSample` | 精确时机 (采样) | `Time * 48000` |
| `laneLeftRightID` | 左/右轨道 | `IsLeft` → Enum |
| `subLaneID` | 子轨道 (`0-2`) | `Lane` → Enum |
| `noteTypeID` | 音符类型 | `NoteType` → Enum |
| `directionIndex` | 方向 (滑键/精灵) | `Direction` → Enum |
| `turnDireciton` | 旋转方向 (精灵) | 从 `Direction` 提取 |
| `noteSize` | 音符大小 | 默认值：`Scale1` |
| `connectNodeDataArray` | 连接音符数组 | 长按/精灵结束音符 |

#### 音符构造函数参数信息

`NoteCreateDataBuilder.LogNoteCreationDetails()` 方法会在生成音符时记录构造函数参数信息：

**收集到的参数信息：**
- `_l` (`Int32`)：轨道编号 (`Lane`)
- `_t` (`Single`)：时间（秒为单位，`Time`）
- `_sample` (`Int32`)：`perfectSample`（采样单位）
- `_type` (`NoteType`)：音符类型
- `_lr` (`Boolean`/`String`)：Left/Right 信息
- `_dir` (`Direction`)：方向信息（若存在）

**日志格式：**
```text
[NoteCreateDataBuilder] 已确认 NoteCreateData(Int32, Single, Int32, NoteType, Boolean, Direction) 构造函数
[NoteCreateDataBuilder] 成功找到 NoteCreateData 构造函数: 6 个参数
```

该信息用于调试音符生成过程并确认游戏实际构造函数签名。

#### 按音符类型的特殊处理

**Touch 音符：**
- `directionIndex`：`CENTER_MIDDLE`（默认值）
- `connectNodeDataArray`：空数组

**Hold 音符：**
- `directionIndex`：根据轨道自动设置
- `connectNodeDataArray`：包含结束音符

**Flick 音符：**
- `directionIndex`：滑键方向（`03-0A` → 8 个方向）
- `connectNodeDataArray`：空数组

**Fairy 音符：**
- `directionIndex`：精灵方向（`11-18` → 8 个方向）
- `turnDireciton`：`LEFT`/`RIGHT`（从方向提取）
- `connectNodeDataArray`：包含结束音符

## 3. 音符处理器

### 3.1 `HoldNoteProcessor`

#### `MatchHoldNotes()`
- 在同一轨道上匹配 `02`（开始）与 `19`（结束）
- 计算 `Duration`（Tick 单位）

#### `ProcessHoldEndNotes()`
- 将结束音符添加到长按起始音符的 `connectNodeDataArray`
- 结束音符的 `directionIndex`：`CENTER_MIDDLE`
- 结束音符的 `noteSize`：`Scale1`

**匹配算法：**
```csharp
// 使用 Dictionary 实现 O(1) 查找
var key = $"{Lane}_{IsLeft}_{EndTime:F3}";
holdStartMap[key] = (noteObj, bmsNote);
```

### 3.2 `FairyNoteProcessor`

#### `MatchFairyNotes()`
- 在同一轨道上匹配 `11-18`（开始）与 `1A-1B`（结束）
- 计算 `Duration`（Tick 单位）

#### `ProcessFairyEndNotes()`
- 将结束音符添加到精灵起始音符的 `connectNodeDataArray`
- 结束音符的 `directionIndex`：`CENTER_TOP`
- 结束音符的 `turnDireciton`：与起始音符相同（复制）
- 结束音符的 `noteSize`：`Scale1`

**匹配算法：**
- 与 Hold 相同的基于 Dictionary 的查找
- 允许 `0.01` 秒以内的时间误差

### 3.3 `NoteProcessorHelper`

#### `AddEndNoteToConnectNodeArray()`
- 将结束音符添加到起始音符的 `connectNodeDataArray`
- 动态扩容数组大小
- 设置结束音符字段：
  - `directionIndex`：指定值（`CENTER_MIDDLE`/`CENTER_TOP`）
  - `noteSize`：`Scale1`
  - `turnDireciton`：若为精灵音符则与起始音符相同

## 4. 性能优化

### 4.1 缓存策略

**`BmsNote` 搜索缓存：**
```csharp
// 基于 Time 的 Dictionary 缓存
private static Dictionary<float, BmsNote> _timeToBmsNoteCache;
```

**Reflection 字段缓存：**
- 在 `FieldAccessHelper` 中缓存字段信息
- 在 `EnumValueHelper` 中缓存 Enum 值

### 4.2 排序优化

- BMS 音符仅排序一次（按时间顺序）
- BPM 变化列表仅排序一次

### 4.3 基于 Dictionary 的查找

- 匹配长按/精灵结束音符时使用 `Dictionary`
- O(1) 查找时间

## 5. 数据流程图

```text
BMS 文件
    ↓
[ParseBmsFile]
    ↓
BmsNote 列表 (Tick 单位)
    ↓
[MatchHoldNotes] [MatchFairyNotes]
    ↓
BmsNote 列表 (含 Duration)
    ↓
[CalculateTime] (每个音符)
    ↓
BmsNote 列表 (Time 单位)
    ↓
[ConvertBmsNotesToNoteCreateData]
    ↓
[CreateNoteCreateData] (每个音符)
    ↓
NoteCreateData 列表
    ↓
[ProcessHoldEndNotes] [ProcessFairyEndNotes]
    ↓
NoteCreateData 数组 (含 connectNodeDataArray)
    ↓
[SetLastNoteFlag]
    ↓
最终 NoteCreateData 数组
```

## 6. 核心算法

### 6.1 BPM 变化处理

```csharp
// 存在 BPM 变化时的分段计算时间
float time = 0f;
float lastTick = 0f;
float lastFreq = baseFreq;

foreach (var change in sortedBpmChanges)
{
    if (change.Tick > tick) break;
    
    // 计算上一段
    if (change.Tick > lastTick)
    {
        var offset = change.Tick - lastTick;
        time += offset * 4f * lastFreq;  // 1 measure = 4 beats
        lastTick = change.Tick;
    }
    lastFreq = change.Freq;
}

// 最后一段
if (tick > lastTick)
{
    var offset = tick - lastTick;
    time += offset * 4f * lastFreq;
}
```

### 6.2 音符类型判定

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

### 6.3 结束音符匹配

```csharp
// 基于 Dictionary 的快速查找
var key = $"{Lane}_{IsLeft}_{EndTime:F3}";
if (startMap.TryGetValue(key, out var start))
{
    // 检查时间差 (0.01 秒以内)
    if (Math.Abs(start.BmsNote.Time + start.BmsNote.Duration - endNote.Time) < 0.01f)
    {
        // 添加到 connectNodeDataArray
        AddEndNoteToConnectNodeArray(...);
    }
}
```

## 7. 错误处理

### 7.1 解析错误
- 文件不存在或无法读取时：返回空列表
- 格式错误的行：跳过该行
- BPM 解析失败：使用默认值 `120 BPM`

### 7.2 转换错误
- 音符转换失败：跳过该音符并继续
- 结束音符匹配失败：输出警告日志
- Reflection 失败：使用默认值或跳过

### 7.3 日志记录
- 每个关键步骤输出日志
- 发生错误时记录详细堆栈跟踪
- 为优化性能移除冗余日志（调试用途）

## 8. 可扩展性

### 8.1 新增音符类型
1. 添加到 `NoteType` 枚举
2. 在 `GetNoteType()` 方法中添加判定逻辑
3. 在 `CreateNoteCreateData()` 中添加转换逻辑

### 8.2 支持新通道
1. 在 `ChannelToLaneMap` 中添加映射
2. 扩展通道编号范围

### 8.3 改进 BPM 变化支持
- 当前主要使用基础 BPM
- 可扩展支持完整的 BPM 索引表

## 9. 参考事项

### 9.1 采样率
- 游戏音频采样率：`48000 Hz`
- `perfectSample = Time * 48000`

### 9.2 时间单位
- BMS：`Tick`（measure 单位）
- 中间态：`Time`（秒单位）
- 游戏：`Sample`（采样单位）

### 9.3 measure 与 beat
- `1 measure = 4 beats`
- `BPM = beats per minute`
- `1 beat = 60 / BPM 秒`

## 10. 测试检查清单

- [ ] 普通音符 (`Touch`) 解析与转换
- [ ] 长按音符 (`02-19`) 解析与匹配
- [ ] 精灵音符 (`11-18`, `1A-1B`) 解析与匹配
- [ ] 滑键音符 (`03-0A`) 8 方向解析
- [ ] BPM 变化处理
- [ ] 多轨道同时处理
- [ ] 末尾音符 `isLast` 设置
- [ ] `connectNodeDataArray` 准确性
- [ ] 大体积 BMS 文件处理
- [ ] 异常情况处理
