using System;
using System.Linq;
using System.Reflection;
using MelonLoader;

namespace GRC_auto.AutoPlay
{
    /// <summary>
    /// Harmony(0Harmony.dll)를 컴파일 타임 참조 없이, 런타임 리플렉션으로 찾아 setIsAutoPlay를 후킹합니다.
    /// </summary>
    internal static class AutoPlayHook
    {
        private const string HarmonyTypeName = "HarmonyLib.Harmony";
        private const string HarmonyMethodTypeName = "HarmonyLib.HarmonyMethod";

        private const string ManagerTypeName = "IntiCreates.cFairyModeNotesManager";
        private const string TargetMethodName = "setIsAutoPlay";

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
                    error = "Harmony 타입을 찾지 못했습니다(HarmonyLib.Harmony / HarmonyLib.HarmonyMethod). " +
                            "MelonLoader에 포함된 Harmony가 로드되지 않았거나 네임스페이스/버전이 다를 수 있습니다.";
                    return false;
                }

                var managerType = UnityReflection.FindType(ManagerTypeName);
                if (managerType == null)
                {
                    error = "매니저 타입을 찾지 못했습니다: " + ManagerTypeName;
                    return false;
                }

                var harmony = Activator.CreateInstance(harmonyType, new object[] { harmonyId });
                if (harmony == null)
                {
                    error = "Harmony 인스턴스 생성에 실패했습니다.";
                    return false;
                }

                var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                var candidates = managerType.GetMethods(flags).Where(m => m.Name == TargetMethodName).ToArray();
                if (candidates.Length == 0)
                {
                    // 디버깅 힌트: 비슷한 이름의 메서드가 있는지 같이 보여주기 (업데이트로 이름이 바뀌는 경우가 많음)
                    var hint = managerType.GetMethods(flags)
                        .Select(m => m.Name)
                        .Where(n => n != null && (n.IndexOf("AutoPlay", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                                 n.IndexOf("auto", StringComparison.OrdinalIgnoreCase) >= 0))
                        .Distinct()
                        .Take(12)
                        .ToArray();

                    error = "대상 메서드를 찾지 못했습니다: " + ManagerTypeName + "." + TargetMethodName +
                            (hint.Length > 0 ? (" | 유사: " + string.Join(", ", hint)) : string.Empty);
                    return false;
                }

                var boolOverload = candidates.FirstOrDefault(m =>
                    m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType == typeof(bool));
                var noArgsOverload = candidates.FirstOrDefault(m => m.GetParameters().Length == 0);

                // Prefix MethodInfo
                var prefixBool = typeof(AutoPlayHook).GetMethod(nameof(SetIsAutoPlayBool_Prefix), BindingFlags.NonPublic | BindingFlags.Static);
                var prefixNoArgs = typeof(AutoPlayHook).GetMethod(nameof(SetIsAutoPlayNoArgs_Prefix), BindingFlags.NonPublic | BindingFlags.Static);
                if (prefixBool == null || prefixNoArgs == null)
                {
                    error = "Prefix 메서드를 찾지 못했습니다(내부 오류).";
                    return false;
                }

                var patchCount = 0;
                if (boolOverload != null)
                {
                    PatchOne(harmonyType, harmony, harmonyMethodType, boolOverload, prefixBool);
                    patchCount++;
                }

                if (noArgsOverload != null)
                {
                    PatchOne(harmonyType, harmony, harmonyMethodType, noArgsOverload, prefixNoArgs);
                    patchCount++;
                }

                if (patchCount == 0)
                {
                    error = "setIsAutoPlay의 호환 가능한 오버로드를 찾지 못했습니다.";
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

        private static void PatchOne(Type harmonyType, object harmonyInstance, Type harmonyMethodType, MethodInfo original, MethodInfo prefix)
        {
            var harmonyMethod = CreateHarmonyMethod(harmonyMethodType, prefix);
            if (harmonyMethod == null)
                throw new InvalidOperationException("HarmonyMethod 생성 실패(Prefix): " + prefix.Name);

            var patch = FindPatchMethod(harmonyType, harmonyMethodType);
            if (patch == null)
                throw new MissingMethodException("Harmony.Patch(MethodBase, HarmonyMethod, HarmonyMethod, HarmonyMethod, HarmonyMethod) 메서드를 찾지 못했습니다.");

            // Patch(original, prefix, postfix, transpiler, finalizer)
            patch.Invoke(harmonyInstance, new object[] { original, harmonyMethod, null, null, null });
        }

        private static object CreateHarmonyMethod(Type harmonyMethodType, MethodInfo target)
        {
            // HarmonyMethod(MethodInfo method)
            var ctor = harmonyMethodType.GetConstructors(BindingFlags.Public | BindingFlags.Instance)
                .FirstOrDefault(c =>
                {
                    var p = c.GetParameters();
                    return p.Length == 1 && p[0].ParameterType == typeof(MethodInfo);
                });

            if (ctor != null)
                return ctor.Invoke(new object[] { target });

            // 혹시 시그니처가 다른 경우를 대비한 fallback:
            // - HarmonyMethod has 'method' field/property (버전별 상이)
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
            // Harmony 2.x: Patch(MethodBase original, HarmonyMethod prefix, HarmonyMethod postfix, HarmonyMethod transpiler, HarmonyMethod finalizer)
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

        // ===== Harmony Prefixes =====

        // bool 오버로드: 첫 번째 인자를 __0로 잡아 변경합니다.
        private static void SetIsAutoPlayBool_Prefix(object __instance, ref bool __0)
        {
            try
            {
                var allowed = AutoPlayRuntime.IsAllowedSceneNow();
                var before = __0;

                // 로그는 '허용/비허용'과 무관하게 찍히게 해서, 정말 Prefix가 호출되는지 확인 가능
                if (AutoPlayRuntime.ShouldLogHookCall(out var suppressed))
                {
                    var scene = AutoPlayRuntime.GetActiveSceneName() ?? "?";
                    var note = allowed ? "허용" : "차단(허용되지 않은 씬)";
                    if (suppressed > 0)
                        MelonLogger.Msg($"[GRC AutoPlay] 후킹 호출됨(setIsAutoPlay[bool]) arg={before} -> {__0} | {note} | 씬={scene} (+{suppressed}회 생략)");
                    else
                        MelonLogger.Msg($"[GRC AutoPlay] 후킹 호출됨(setIsAutoPlay[bool]) arg={before} -> {__0} | {note} | 씬={scene}");
                }

                if (!allowed)
                    return;

                if (AutoPlayRuntime.TryGetLockedValue(out var locked))
                {
                    if (__0 != locked)
                        __0 = locked;
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Warning("[GRC AutoPlay] 후킹 Prefix 오류(bool): " + ex.GetType().Name);
            }
        }

        // no-args 오버로드: 인자 수정은 못 하므로, 호출 감시/호환용
        private static void SetIsAutoPlayNoArgs_Prefix(object __instance)
        {
            try
            {
                var allowed = AutoPlayRuntime.IsAllowedSceneNow();

                if (AutoPlayRuntime.ShouldLogHookCall(out var suppressed))
                {
                    var scene = AutoPlayRuntime.GetActiveSceneName() ?? "?";
                    var note = allowed ? "허용" : "차단(허용되지 않은 씬)";
                    if (suppressed > 0)
                        MelonLogger.Msg($"[GRC AutoPlay] 후킹 호출됨(setIsAutoPlay[no-args]) | {note} | 씬={scene} (+{suppressed}회 생략)");
                    else
                        MelonLogger.Msg($"[GRC AutoPlay] 후킹 호출됨(setIsAutoPlay[no-args]) | {note} | 씬={scene}");
                }

                if (!allowed)
                    return;
            }
            catch (Exception ex)
            {
                MelonLogger.Warning("[GRC AutoPlay] 후킹 Prefix 오류(no-args): " + ex.GetType().Name);
            }
        }
    }
}



