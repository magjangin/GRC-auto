using System;
using System.Linq;
using System.Reflection;

namespace GRC_auto.AutoPlay
{
    internal static class UnityReflection
    {
        private static Type _unityInputType;
        private static Type _unityKeyCodeType;
        private static MethodInfo _inputGetKeyDown;

        private static Type _sceneManagerType;
        private static MethodInfo _sceneManagerGetActiveScene;
        private static PropertyInfo _sceneNameProperty;

        private static Type _unityObjectType;
        private static MethodInfo _findObjectOfType_Type;
        private static MethodInfo _findObjectOfType_Type_Bool;

        internal static Type FindType(string fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName))
                return null;

            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            foreach (var asm in assemblies)
            {
                try
                {
                    var t = asm.GetType(fullName, throwOnError: false);
                    if (t != null)
                        return t;
                }
                catch
                {
                    // ignore
                }
            }

            return null;
        }

        internal static bool TryGetActiveSceneName(out string sceneName)
        {
            sceneName = null;
            try
            {
                if (_sceneManagerType == null)
                    _sceneManagerType = FindType("UnityEngine.SceneManagement.SceneManager");
                if (_sceneManagerType == null)
                    return false;

                if (_sceneManagerGetActiveScene == null)
                    _sceneManagerGetActiveScene = _sceneManagerType.GetMethod("GetActiveScene", BindingFlags.Public | BindingFlags.Static);
                if (_sceneManagerGetActiveScene == null)
                    return false;

                var scene = _sceneManagerGetActiveScene.Invoke(null, null);
                if (scene == null)
                    return false;

                if (_sceneNameProperty == null)
                    _sceneNameProperty = scene.GetType().GetProperty("name", BindingFlags.Public | BindingFlags.Instance);
                if (_sceneNameProperty == null)
                    return false;

                sceneName = _sceneNameProperty.GetValue(scene, null) as string;
                return !string.IsNullOrEmpty(sceneName);
            }
            catch
            {
                return false;
            }
        }

        internal static bool IsKeyDown(string keyCodeName)
        {
            if (string.IsNullOrWhiteSpace(keyCodeName))
                return false;

            try
            {
                if (_unityInputType == null)
                    _unityInputType = FindType("UnityEngine.Input");
                if (_unityKeyCodeType == null)
                    _unityKeyCodeType = FindType("UnityEngine.KeyCode");

                if (_unityInputType == null || _unityKeyCodeType == null)
                    return false;

                if (_inputGetKeyDown == null)
                {
                    _inputGetKeyDown = _unityInputType
                        .GetMethods(BindingFlags.Public | BindingFlags.Static)
                        .FirstOrDefault(m =>
                            m.Name == "GetKeyDown" &&
                            m.GetParameters().Length == 1 &&
                            m.GetParameters()[0].ParameterType == _unityKeyCodeType);
                }

                if (_inputGetKeyDown == null)
                    return false;

                object keyCode;
                try
                {
                    keyCode = Enum.Parse(_unityKeyCodeType, keyCodeName, ignoreCase: true);
                }
                catch
                {
                    return false;
                }

                var result = _inputGetKeyDown.Invoke(null, new[] { keyCode });
                return result is bool b && b;
            }
            catch
            {
                return false;
            }
        }

        internal static object FindObjectOfType(Type unityComponentType, bool includeInactive)
        {
            if (unityComponentType == null)
                return null;

            try
            {
                if (_unityObjectType == null)
                    _unityObjectType = FindType("UnityEngine.Object");
                if (_unityObjectType == null)
                    return null;

                if (_findObjectOfType_Type == null)
                {
                    _findObjectOfType_Type = _unityObjectType
                        .GetMethods(BindingFlags.Public | BindingFlags.Static)
                        .FirstOrDefault(m =>
                            m.Name == "FindObjectOfType" &&
                            m.GetParameters().Length == 1 &&
                            m.GetParameters()[0].ParameterType == typeof(Type));
                }

                if (_findObjectOfType_Type != null)
                    return _findObjectOfType_Type.Invoke(null, new object[] { unityComponentType });

                if (_findObjectOfType_Type_Bool == null)
                {
                    _findObjectOfType_Type_Bool = _unityObjectType
                        .GetMethods(BindingFlags.Public | BindingFlags.Static)
                        .FirstOrDefault(m =>
                            m.Name == "FindObjectOfType" &&
                            m.GetParameters().Length == 2 &&
                            m.GetParameters()[0].ParameterType == typeof(Type) &&
                            m.GetParameters()[1].ParameterType == typeof(bool));
                }

                if (_findObjectOfType_Type_Bool != null)
                    return _findObjectOfType_Type_Bool.Invoke(null, new object[] { unityComponentType, includeInactive });

                return null;
            }
            catch
            {
                return null;
            }
        }
    }
}



