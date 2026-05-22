using System;
using System.Linq;
using System.Reflection;
using MelonLoader;

namespace GRC_auto.AutoPlay
{
    internal static class AutoPlayRecordBlockHook
    {
        private const string HarmonyTypeName = "HarmonyLib.Harmony";
        private const string HarmonyMethodTypeName = "HarmonyLib.HarmonyMethod";

        private const string ResultUpdaterTypeName = "IntiCreates.cRythmGameResultSceneUpdater";
        private const string ResultInitializeMethodName = "initializePreFade";
        private const string ResultAnimMethodName = "coUpdateResultAnim";
        private const string SaveDirectorTypeName = "IntiCreates.sSaveDataDirector";
        private const string SaveMethodName = "requestGameDataSaveToFile";

        private static bool _installed;
        internal static bool IsInstalled => _installed;

        internal static bool TryInstall(string harmonyId, out string error)
        {
            error = null;

            if (_installed)
                return true;

            try
            {
                var harmonyType = UnityReflection.FindType(HarmonyTypeName);
                var harmonyMethodType = UnityReflection.FindType(HarmonyMethodTypeName);
                if (harmonyType == null || harmonyMethodType == null)
                {
                    error = "Harmony 타입을 찾지 못했습니다.";
                    return false;
                }

                var harmony = Activator.CreateInstance(harmonyType, new object[] { harmonyId });
                if (harmony == null)
                {
                    error = "Harmony 인스턴스 생성에 실패했습니다.";
                    return false;
                }

                var patchCount = 0;
                var resultType = UnityReflection.FindType(ResultUpdaterTypeName);
                if (resultType != null)
                {
                    var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                    var initialize = resultType.GetMethods(flags)
                        .FirstOrDefault(m => m.Name == ResultInitializeMethodName && m.GetParameters().Length == 1);

                    if (initialize != null)
                    {
                        var prefix = typeof(AutoPlayRecordBlockHook).GetMethod(nameof(ResultInitialize_Prefix), BindingFlags.NonPublic | BindingFlags.Static);
                        var postfix = typeof(AutoPlayRecordBlockHook).GetMethod(nameof(ResultInitialize_Postfix), BindingFlags.NonPublic | BindingFlags.Static);
                        PatchOne(harmonyType, harmony, harmonyMethodType, initialize, prefix, postfix);
                        patchCount++;
                    }

                    var resultAnim = resultType.GetMethods(flags)
                        .FirstOrDefault(m => m.Name == ResultAnimMethodName && m.GetParameters().Length == 0);

                    if (resultAnim != null)
                    {
                        var prefix = typeof(AutoPlayRecordBlockHook).GetMethod(nameof(ResultAnim_Prefix), BindingFlags.NonPublic | BindingFlags.Static);
                        PatchOne(harmonyType, harmony, harmonyMethodType, resultAnim, prefix, null);
                        patchCount++;
                    }

                }

                var saveType = UnityReflection.FindType(SaveDirectorTypeName);
                if (saveType != null)
                {
                    var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                    var save = saveType.GetMethods(flags)
                        .FirstOrDefault(m => m.Name == SaveMethodName);

                    if (save != null)
                    {
                        var prefix = typeof(AutoPlayRecordBlockHook).GetMethod(nameof(RequestSave_Prefix), BindingFlags.NonPublic | BindingFlags.Static);
                        PatchOne(harmonyType, harmony, harmonyMethodType, save, prefix, null);
                        patchCount++;
                    }
                }

                if (patchCount == 0)
                {
                    error = "결과/저장 차단 대상 메서드를 찾지 못했습니다.";
                    return false;
                }

                _installed = true;
                return true;
            }
            catch (Exception ex)
            {
                error = ex.GetType().Name + ": " + ex.Message;
                return false;
            }
        }

        private static void PatchOne(Type harmonyType, object harmonyInstance, Type harmonyMethodType, MethodInfo original, MethodInfo prefix, MethodInfo postfix)
        {
            var harmonyPrefix = prefix == null ? null : CreateHarmonyMethod(harmonyMethodType, prefix);
            var harmonyPostfix = postfix == null ? null : CreateHarmonyMethod(harmonyMethodType, postfix);
            var patch = FindPatchMethod(harmonyType, harmonyMethodType);
            if (patch == null)
                throw new MissingMethodException("Harmony.Patch 메서드를 찾지 못했습니다.");

            patch.Invoke(harmonyInstance, new object[] { original, harmonyPrefix, harmonyPostfix, null, null });
        }

        private static object CreateHarmonyMethod(Type harmonyMethodType, MethodInfo target)
        {
            var ctor = harmonyMethodType.GetConstructors(BindingFlags.Public | BindingFlags.Instance)
                .FirstOrDefault(c =>
                {
                    var p = c.GetParameters();
                    return p.Length == 1 && p[0].ParameterType == typeof(MethodInfo);
                });

            if (ctor != null)
                return ctor.Invoke(new object[] { target });

            var inst = Activator.CreateInstance(harmonyMethodType);
            if (inst == null)
                return null;

            var prop = harmonyMethodType.GetProperty("method", BindingFlags.Public | BindingFlags.Instance);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(inst, target, null);
                return inst;
            }

            var field = harmonyMethodType.GetField("method", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (field != null)
            {
                field.SetValue(inst, target);
                return inst;
            }

            return null;
        }

        private static MethodInfo FindPatchMethod(Type harmonyType, Type harmonyMethodType)
        {
            var methods = harmonyType.GetMethods(BindingFlags.Public | BindingFlags.Instance).Where(m => m.Name == "Patch").ToArray();
            foreach (var m in methods)
            {
                var p = m.GetParameters();
                if (p.Length != 5)
                    continue;

                if (!typeof(MethodBase).IsAssignableFrom(p[0].ParameterType))
                    continue;

                var ok = true;
                for (var i = 1; i < 5; i++)
                {
                    if (p[i].ParameterType != harmonyMethodType)
                    {
                        ok = false;
                        break;
                    }
                }

                if (ok)
                    return m;
            }

            return null;
        }

        private static void ResultInitialize_Prefix(object __instance, object __0, ref ResultSnapshot __state)
        {
            __state = null;

            try
            {
                if (!AutoPlayRuntime.ShouldBlockAutoPlayRecords())
                    return;

                __state = ResultSnapshot.TryCapture(__instance, __0);
            }
            catch (Exception ex)
            {
                MelonLogger.Warning("[GRC AutoPlay] 기록 차단 스냅샷 실패: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        private static void ResultInitialize_Postfix(object __instance, ResultSnapshot __state)
        {
            try
            {
                if (!AutoPlayRuntime.ShouldBlockAutoPlayRecords())
                    return;

                ForceResultHighScoreZero(__instance);

                if (__state == null)
                {
                    MelonLogger.Warning("[GRC AutoPlay] 오토 플레이 결과 기록 차단: 스냅샷 없음");
                    return;
                }

                if (__state.TryRestore())
                {
                    ClearSaveDirty(__instance);
                    MelonLogger.Msg("[GRC AutoPlay] 오토 플레이 결과 기록 차단: 베스트/콤보/횟수/클리어 상태 원복, 표시 하이스코어 0");
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Warning("[GRC AutoPlay] 기록 차단 원복 실패: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        private static void ResultAnim_Prefix(object __instance)
        {
            try
            {
                if (!AutoPlayRuntime.ShouldBlockAutoPlayRecords())
                    return;

                ForceResultHighScoreZero(__instance);
            }
            catch (Exception ex)
            {
                MelonLogger.Warning("[GRC AutoPlay] 결과 표시 하이스코어 차단 실패: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        private static bool RequestSave_Prefix(object __instance)
        {
            if (!AutoPlayRuntime.ShouldBlockAutoPlayRecords())
                return true;

            ClearSaveDirty(__instance);
            MelonLogger.Msg("[GRC AutoPlay] 오토 플레이 결과 저장 차단: 세이브 파일 저장 요청 스킵");
            AutoPlayRuntime.ClearAutoPlayRecordBlockPending();
            return false;
        }

        private static void ClearSaveDirty(object saveDirectorOrResultUpdater)
        {
            try
            {
                var saveDirector = saveDirectorOrResultUpdater;
                if (saveDirector != null && saveDirector.GetType().FullName == ResultUpdaterTypeName)
                    saveDirector = GetMemberValue(saveDirectorOrResultUpdater, "mSaveDirector");

                if (saveDirector == null)
                    return;

                SetMemberValue(saveDirector, "mIsDirtySaveData", false);
            }
            catch
            {
                // best effort only
            }
        }

        private static void ForceResultHighScoreZero(object resultUpdater)
        {
            SetMemberValue(resultUpdater, "mOldPlayHighScore", 0);
        }

        private sealed class ResultSnapshot
        {
            private Array _playerMusicData;
            private int _musicId;
            private object _playData;
            private Array _highScoreArray;
            private Array _maxComboArray;
            private Array _playCountArray;
            private Array _playFlagArray;
            private int _oldHighScore;
            private int _newHighScoreBeforeRestore;
            private object _unlockPlayData;
            private int _unlockId;
            private bool _unlockWasUnlocked;
            private bool _unlockWasNew;

            internal static ResultSnapshot TryCapture(object resultUpdater, object sceneParam)
            {
                if (resultUpdater == null || sceneParam == null)
                    return null;

                var musicData = GetMemberValue(sceneParam, "musicData");
                if (musicData == null)
                    return null;

                var id = Convert.ToInt32(GetMemberValue(musicData, "id"));

                var saveDirector = GetMemberValue(resultUpdater, "mSaveDirector");
                if (saveDirector == null)
                    return null;

                var gameData = Invoke(saveDirector, "getCurrentActiveGameData");
                if (gameData == null)
                    return null;

                var playerMusicData = GetMemberValue(gameData, "playerMusicData") as Array;
                if (playerMusicData == null || id < 0 || id >= playerMusicData.Length)
                    return null;

                var playData = playerMusicData.GetValue(id);
                if (playData == null)
                    return null;

                var snapshot = new ResultSnapshot
                {
                    _playerMusicData = playerMusicData,
                    _musicId = id,
                    _playData = playData,
                    _highScoreArray = CloneArray(GetMemberValue(playData, "highScoreArray") as Array),
                    _maxComboArray = CloneArray(GetMemberValue(playData, "maxComboArray") as Array),
                    _playCountArray = CloneArray(GetMemberValue(playData, "playCountArray") as Array),
                    _playFlagArray = CloneArray(GetMemberValue(playData, "playFlagArray") as Array)
                };
                snapshot._oldHighScore = snapshot.GetHighScoreFromSnapshot();

                snapshot.TryCaptureUnlockTarget(musicData, playerMusicData);
                return snapshot;
            }

            internal bool TryRestore()
            {
                if (_playData == null)
                    return false;

                var playData = _playerMusicData != null && _musicId >= 0 && _musicId < _playerMusicData.Length
                    ? _playerMusicData.GetValue(_musicId)
                    : _playData;

                _newHighScoreBeforeRestore = GetHighScoreFromPlayData(playData);

                RestoreArray(playData, "highScoreArray", _highScoreArray);
                RestoreArray(playData, "maxComboArray", _maxComboArray);
                RestoreArray(playData, "playCountArray", _playCountArray);
                RestoreArray(playData, "playFlagArray", _playFlagArray);

                if (_playerMusicData != null && _musicId >= 0 && _musicId < _playerMusicData.Length)
                    _playerMusicData.SetValue(playData, _musicId);

                if (_unlockPlayData != null)
                {
                    var unlockPlayData = _playerMusicData != null && _unlockId >= 0 && _unlockId < _playerMusicData.Length
                        ? _playerMusicData.GetValue(_unlockId)
                        : _unlockPlayData;

                    SetMemberValue(unlockPlayData, "isUnlock", _unlockWasUnlocked);
                    SetMemberValue(unlockPlayData, "isNew", _unlockWasNew);

                    if (_playerMusicData != null && _unlockId >= 0 && _unlockId < _playerMusicData.Length)
                        _playerMusicData.SetValue(unlockPlayData, _unlockId);
                }

                return true;
            }

            internal void CaptureAfterResultUpdate()
            {
                var playData = _playerMusicData != null && _musicId >= 0 && _musicId < _playerMusicData.Length
                    ? _playerMusicData.GetValue(_musicId)
                    : _playData;

                _newHighScoreBeforeRestore = GetHighScoreFromPlayData(playData);
            }

            internal string GetSummary()
            {
                return "musicId=" + _musicId + ", oldHighScore=" + _oldHighScore + ", beforeRestoreHighScore=" + _newHighScoreBeforeRestore;
            }

            private void TryCaptureUnlockTarget(object musicData, Array playerMusicData)
            {
                try
                {
                    var unlockTarget = GetMemberValue(musicData, "unlockTargetMusic");
                    if (unlockTarget == null)
                        return;

                    var unlockId = Convert.ToInt32(unlockTarget);
                    if (unlockId < 0 || unlockId >= playerMusicData.Length)
                        return;

                    _unlockId = unlockId;
                    _unlockPlayData = playerMusicData.GetValue(unlockId);
                    if (_unlockPlayData == null)
                        return;

                    _unlockWasUnlocked = Convert.ToBoolean(GetMemberValue(_unlockPlayData, "isUnlock"));
                    _unlockWasNew = Convert.ToBoolean(GetMemberValue(_unlockPlayData, "isNew"));
                }
                catch
                {
                    _unlockPlayData = null;
                }
            }

            private int GetHighScoreFromSnapshot()
            {
                if (_highScoreArray == null || _highScoreArray.Length == 0)
                    return -1;

                var max = -1;
                for (var i = 0; i < _highScoreArray.Length; i++)
                {
                    var value = Convert.ToInt32(_highScoreArray.GetValue(i));
                    if (value > max)
                        max = value;
                }

                return max;
            }

            private static int GetHighScoreFromPlayData(object playData)
            {
                var array = GetMemberValue(playData, "highScoreArray") as Array;
                if (array == null || array.Length == 0)
                    return -1;

                var max = -1;
                for (var i = 0; i < array.Length; i++)
                {
                    var value = Convert.ToInt32(array.GetValue(i));
                    if (value > max)
                        max = value;
                }

                return max;
            }
        }

        private static Array CloneArray(Array array)
        {
            return array == null ? null : (Array)array.Clone();
        }

        private static void RestoreArray(object obj, string arrayName, Array snapshot)
        {
            if (obj == null || snapshot == null)
                return;

            SetMemberValue(obj, arrayName, snapshot.Clone());
        }

        private static object GetMemberValue(object obj, string name)
        {
            if (obj == null)
                return null;

            var t = obj.GetType();
            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var field = t.GetField(name, flags);
            if (field != null)
                return field.GetValue(obj);

            var prop = t.GetProperty(name, flags);
            return prop != null && prop.CanRead ? prop.GetValue(obj, null) : null;
        }

        private static void SetMemberValue(object obj, string name, object value)
        {
            if (obj == null)
                return;

            var t = obj.GetType();
            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var field = t.GetField(name, flags);
            if (field != null)
            {
                field.SetValue(obj, value);
                return;
            }

            var prop = t.GetProperty(name, flags);
            if (prop != null && prop.CanWrite)
                prop.SetValue(obj, value, null);
        }

        private static object Invoke(object obj, string methodName)
        {
            if (obj == null)
                return null;

            var method = obj.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return method == null ? null : method.Invoke(obj, null);
        }

        private static void DumpInstance(string label, object obj)
        {
            try
            {
                if (obj == null)
                {
                    MelonLogger.Msg("[GRC AutoPlay] 덤프 " + label + ": null");
                    return;
                }

                var type = obj.GetType();
                MelonLogger.Msg("[GRC AutoPlay] 덤프 " + label + ": instance=" + SafeDescribe(obj) + ", type=" + type.FullName);

                var fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .OrderBy(f => f.Name)
                    .Take(120)
                    .ToArray();

                for (var i = 0; i < fields.Length; i++)
                {
                    var field = fields[i];
                    object value = null;
                    var ok = true;
                    try
                    {
                        value = field.GetValue(obj);
                    }
                    catch
                    {
                        ok = false;
                    }

                    MelonLogger.Msg("[GRC AutoPlay] 덤프 " + label + "." + field.Name + " = " + (ok ? SafeDescribe(value) : "<read-failed>"));
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Warning("[GRC AutoPlay] 덤프 실패(" + label + "): " + ex.GetType().Name);
            }
        }

        private static string SafeDescribe(object value)
        {
            if (value == null)
                return "null";

            try
            {
                var type = value.GetType();
                if (value is string)
                    return "\"" + value + "\"";
                if (type.IsPrimitive || type.IsEnum || value is decimal)
                    return Convert.ToString(value);

                var array = value as Array;
                if (array != null)
                    return DescribeArray(array);

                var fullName = type.FullName ?? type.Name;
                if (fullName.StartsWith("UnityEngine.", StringComparison.Ordinal))
                    return fullName + "(" + value + ")";

                return fullName + "(" + value + ")";
            }
            catch
            {
                return "<describe-failed>";
            }
        }

        private static string DescribeArray(Array array)
        {
            if (array == null)
                return "null";

            var length = array.Length;
            var text = array.GetType().GetElementType() + "[" + length + "]";
            var previewCount = Math.Min(length, 8);
            var preview = new string[previewCount];
            for (var i = 0; i < previewCount; i++)
            {
                try
                {
                    preview[i] = SafeDescribe(array.GetValue(i));
                }
                catch
                {
                    preview[i] = "<read-failed>";
                }
            }

            return text + " {" + string.Join(", ", preview) + (length > previewCount ? ", ..." : string.Empty) + "}";
        }
    }
}
