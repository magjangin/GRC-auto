[한국어](../GRC%20커스텀%20리드미/BMS_파싱_및_변환_로직_가이드.md) · [English](../GRC%20커스텀%20리드미-en/BMS_파싱_및_변환_로직_가이드.md) · [日本語](../GRC%20커스텀%20리드미-ja/BMS_파싱_및_변환_로직_가이드.md) · [简体中文](../GRC%20커스텀%20리드미-zh-CN/BMS_파싱_및_변환_로직_가이드.md)

> This is a translation of the Korean document.

# BMS Parsing and Game Note Conversion Logic Guide

## Overview

This document explains the complete process of parsing BMS files and converting them into the game's note data.

**Note**: BMS parsing and note injection run **only when a custom chart is selected**. When a standard song is selected, the original game chart is used.

## Overall Architecture

```text
BMS File (.bms)
    ↓
[BmsParser] - Parse BMS file
    ↓
List<BmsNote>
    ↓
[BmsNoteConverter] - Convert to game notes
    ↓
NoteCreateData[] (Game notes)
```

## 1. BMS File Parsing (`BmsParser`)

### 1.1 Key Classes and Structures

#### `BmsNote` Class
```csharp
public class BmsNote
{
    public int Channel { get; set; }             // BMS channel number
    public float Tick { get; set; }              // Position in measures
    public float Time { get; set; }              // Time in seconds
    public int Lane { get; set; }                // Game lane (0-2)
    public bool IsLeft { get; set; }             // Whether on left side
    public NoteType Type { get; set; }           // Note type
    public NoteDirection? Direction { get; set; }// Direction (Flick/Fairy)
    public float Duration { get; set; }          // Hold/Fairy duration (seconds)
}
```

#### `NoteType` Enum
- `Touch`: Normal note (`01`)
- `Hold`: Hold note start (`02`)
- `HoldEnd`: Hold note end (`19`)
- `Flick`: Flick note (`03-0A`)
- `Fairy`: Fairy note (`11-18`)
- `FairyEnd`: Fairy end note (`1A-1B`)

#### `NoteDirection` Enum
- 8 directions: `Left`, `LeftUp`, `Up`, `RightUp`, `Right`, `RightDown`, `Down`, `LeftDown`

### 1.2 Channel Mapping

BMS channel → Game lane mapping:

| BMS Channel | Game Lane | Position |
|-------------|-----------|----------|
| `16` | `0` | Left 1 |
| `11` | `1` | Left 2 |
| `12` | `2` | Left 3 |
| `14` | `0` | Right 1 |
| `15` | `1` | Right 2 |
| `18` | `2` | Right 3 |

### 1.3 Parsing Process

#### Step 1: Collect BPM Information
```text
// Base BPM (#BPM)
#BPM 120.0

// BPM index (#BPMXX: value)
#BPM01: 140.0
```

#### Step 2: Parse Note Data
```text
// Measure definition format: #XXXYY: data
#00111: 0001000000000000  // measure 1, channel 11, hex data
```

**Data format:**
- Composed of 2-digit hexadecimal pairs
- Each value represents a position within the measure
- Non-zero values indicate a note exists

**Note type detection:**
- `01`: Touch note
- `02`: Hold start
- `03-0A`: Flick (by direction)
- `11-18`: Fairy (by direction)
- `19`: Hold end
- `1A-1B`: Fairy end

#### Step 3: Match Hold Notes
- Match `02` (start) and `19` (end) on the same lane
- Compute `Duration` (in ticks)

#### Step 4: Match Fairy Notes
- Match `11-18` (start) and `1A-1B` (end) on the same lane
- Compute `Duration` (in ticks)

#### Step 5: Compute Time
- Convert `Tick → Time` taking BPM changes into account
- `1 measure = 4 beats`
- If BPM changes exist, accumulate time segment by segment

### 1.4 Time Calculation Algorithm

```csharp
private static float CalculateTime(float tick, float baseBpm, float baseFreq, List<BpmChange> sortedBpmChanges)
{
    // If there are no BPM changes
    if (sortedBpmChanges.Count == 0)
    {
        return tick * 4f * baseFreq;  // 1 measure = 4 beats
    }
    
    // If BPM changes exist, compute segment by segment
    // Accumulate time up to each BPM change point
}
```

## 2. Game Note Conversion (`BmsNoteConverter`)

### 2.1 Conversion Process

#### Step 1: Basic Note Conversion
```csharp
ConvertBmsNotesToNoteCreateData(List<BmsNote> bmsNotes)
```

1. Sort BMS notes chronologically
2. Convert each note to `NoteCreateData`
3. Store Hold/Fairy end notes separately

#### Step 2: Process Hold End Notes
- Append end note to the Hold start note's `connectNodeDataArray`
- Call `HoldNoteProcessor.ProcessHoldEndNotes()`

#### Step 3: Process Fairy End Notes
- Append end note to the Fairy start note's `connectNodeDataArray`
- Call `FairyNoteProcessor.ProcessFairyEndNotes()`

#### Step 4: Set the Last Note Flag
- Set `isLast = true` on the note with the largest `perfectSample`
- Also consider end notes in `connectNodeDataArray`

### 2.2 Building `NoteCreateData` (`NoteCreateDataBuilder`)

#### Key Field Assignments

| Field | Description | Conversion Method |
|-------|-------------|-------------------|
| `perfectSample` | Exact timing (samples) | `Time * 48000` |
| `laneLeftRightID` | Left/Right lane | `IsLeft` → Enum |
| `subLaneID` | Sub-lane (`0-2`) | `Lane` → Enum |
| `noteTypeID` | Note type | `NoteType` → Enum |
| `directionIndex` | Direction (Flick/Fairy) | `Direction` → Enum |
| `turnDireciton` | Turn direction (Fairy) | Extracted from `Direction` |
| `noteSize` | Note size | Default: `Scale1` |
| `connectNodeDataArray` | Connected note array | Hold/Fairy end notes |

#### Note Constructor Parameter Info

`NoteCreateDataBuilder.LogNoteCreationDetails()` logs constructor parameter details when creating notes:

**Collected parameter info:**
- `_l` (`Int32`): Lane index (`Lane`)
- `_t` (`Single`): Time (in seconds, `Time`)
- `_sample` (`Int32`): `perfectSample` (in samples)
- `_type` (`NoteType`): Note type
- `_lr` (`Boolean`/`String`): Left/Right info
- `_dir` (`Direction`): Direction info (if present)

**Log format:**
```text
[NoteCreateDataBuilder] NoteCreateData(Int32, Single, Int32, NoteType, Boolean, Direction) constructor verified
[NoteCreateDataBuilder] Successfully located NoteCreateData constructor: 6 parameters
```

This information is used to debug note creation and verify the game's actual constructor signature.

#### Special Handling per Note Type

**Touch note:**
- `directionIndex`: `CENTER_MIDDLE` (default)
- `connectNodeDataArray`: Empty array

**Hold note:**
- `directionIndex`: Automatically set based on lane
- `connectNodeDataArray`: Includes end note

**Flick note:**
- `directionIndex`: Flick direction (`03-0A` → 8 directions)
- `connectNodeDataArray`: Empty array

**Fairy note:**
- `directionIndex`: Fairy direction (`11-18` → 8 directions)
- `turnDireciton`: `LEFT`/`RIGHT` (extracted from direction)
- `connectNodeDataArray`: Includes end note

## 3. Note Processors

### 3.1 `HoldNoteProcessor`

#### `MatchHoldNotes()`
- Matches `02` (start) and `19` (end) on the same lane
- Computes `Duration` (in ticks)

#### `ProcessHoldEndNotes()`
- Adds end note to Hold start note's `connectNodeDataArray`
- End note `directionIndex`: `CENTER_MIDDLE`
- End note `noteSize`: `Scale1`

**Matching algorithm:**
```csharp
// O(1) lookup using Dictionary
var key = $"{Lane}_{IsLeft}_{EndTime:F3}";
holdStartMap[key] = (noteObj, bmsNote);
```

### 3.2 `FairyNoteProcessor`

#### `MatchFairyNotes()`
- Matches `11-18` (start) and `1A-1B` (end) on the same lane
- Computes `Duration` (in ticks)

#### `ProcessFairyEndNotes()`
- Adds end note to Fairy start note's `connectNodeDataArray`
- End note `directionIndex`: `CENTER_TOP`
- End note `turnDireciton`: Same as start note (copied)
- End note `noteSize`: `Scale1`

**Matching algorithm:**
- Same Dictionary-based lookup as Hold notes
- Allows timing difference within `0.01` seconds

### 3.3 `NoteProcessorHelper`

#### `AddEndNoteToConnectNodeArray()`
- Appends end note to the start note's `connectNodeDataArray`
- Dynamically grows the array size
- Sets end note fields:
  - `directionIndex`: Specified value (`CENTER_MIDDLE`/`CENTER_TOP`)
  - `noteSize`: `Scale1`
  - `turnDireciton`: Matches start note if Fairy

## 4. Performance Optimization

### 4.1 Caching Strategy

**`BmsNote` lookup caching:**
```csharp
// Time-keyed Dictionary cache
private static Dictionary<float, BmsNote> _timeToBmsNoteCache;
```

**Reflection field caching:**
- Caches `FieldInfo` in `FieldAccessHelper`
- Caches Enum values in `EnumValueHelper`

### 4.2 Sorting Optimization

- BMS notes are sorted only once (chronologically)
- BPM change list is sorted only once

### 4.3 Dictionary-Based Lookup

- Uses `Dictionary` when matching Hold/Fairy end notes
- O(1) lookup time

## 5. Data Flow Diagram

```text
BMS File
    ↓
[ParseBmsFile]
    ↓
List<BmsNote> (in Ticks)
    ↓
[MatchHoldNotes] [MatchFairyNotes]
    ↓
List<BmsNote> (with Duration)
    ↓
[CalculateTime] (per note)
    ↓
List<BmsNote> (in Time)
    ↓
[ConvertBmsNotesToNoteCreateData]
    ↓
[CreateNoteCreateData] (per note)
    ↓
List<NoteCreateData>
    ↓
[ProcessHoldEndNotes] [ProcessFairyEndNotes]
    ↓
NoteCreateData[] (with connectNodeDataArray)
    ↓
[SetLastNoteFlag]
    ↓
Final NoteCreateData[]
```

## 6. Key Algorithms

### 6.1 BPM Change Handling

```csharp
// Segment-by-segment time calculation when BPM changes exist
float time = 0f;
float lastTick = 0f;
float lastFreq = baseFreq;

foreach (var change in sortedBpmChanges)
{
    if (change.Tick > tick) break;
    
    // Compute previous segment
    if (change.Tick > lastTick)
    {
        var offset = change.Tick - lastTick;
        time += offset * 4f * lastFreq;  // 1 measure = 4 beats
        lastTick = change.Tick;
    }
    lastFreq = change.Freq;
}

// Final segment
if (tick > lastTick)
{
    var offset = tick - lastTick;
    time += offset * 4f * lastFreq;
}
```

### 6.2 Note Type Detection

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

### 6.3 End Note Matching

```csharp
// Fast Dictionary-based lookup
var key = $"{Lane}_{IsLeft}_{EndTime:F3}";
if (startMap.TryGetValue(key, out var start))
{
    // Verify timing difference (within 0.01s)
    if (Math.Abs(start.BmsNote.Time + start.BmsNote.Duration - endNote.Time) < 0.01f)
    {
        // Append to connectNodeDataArray
        AddEndNoteToConnectNodeArray(...);
    }
}
```

## 7. Error Handling

### 7.1 Parsing Errors
- File missing or unreadable: returns an empty list
- Malformed line: skips that line
- BPM parse failure: falls back to default `120 BPM`

### 7.2 Conversion Errors
- Note conversion failure: skips that note and continues
- End note match failure: logs a warning
- Reflection failure: falls back to defaults or skips

### 7.3 Logging
- Logs at major pipeline stages
- Detailed stack traces on errors
- Redundant debug logs trimmed for performance

## 8. Extensibility

### 8.1 Adding a New Note Type
1. Add to `NoteType` enum
2. Add detection logic in `GetNoteType()`
3. Add conversion logic in `CreateNoteCreateData()`

### 8.2 Supporting New Channels
1. Add mapping in `ChannelToLaneMap`
2. Expand channel number range

### 8.3 Improving BPM Changes
- Currently uses base BPM primarily in some paths
- Can expand full BPM index table support

## 9. Reference Notes

### 9.1 Sample Rate
- Game audio sample rate: `48000 Hz`
- `perfectSample = Time * 48000`

### 9.2 Time Units
- BMS: `Tick` (in measures)
- Intermediate: `Time` (in seconds)
- Game: `Sample` (in samples)

### 9.3 Measures and Beats
- `1 measure = 4 beats`
- `BPM = beats per minute`
- `1 beat = 60 / BPM seconds`

## 10. Test Checklist

- [ ] Normal note (`Touch`) parsing & conversion
- [ ] Hold note (`02-19`) parsing & matching
- [ ] Fairy note (`11-18`, `1A-1B`) parsing & matching
- [ ] Flick note (`03-0A`) 8-direction parsing
- [ ] BPM change handling
- [ ] Concurrent multi-lane handling
- [ ] Setting `isLast` on the final note
- [ ] Accuracy of `connectNodeDataArray`
- [ ] Large BMS file processing
- [ ] Error case handling
