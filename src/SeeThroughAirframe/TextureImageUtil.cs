using System;
using System.Reflection;
using UnityEngine;

namespace SeeThroughAirframe
{
    // Unity 6000.3 ImageConversionModule exposes ReadOnlySpan<byte>
    // overloads that cannot be referenced from the legacy .NET 4.7.1
    // project format. Invoke the byte[] overloads through reflection so the
    // plugin still compiles against the updated Managed assemblies.
    internal static class TextureImageUtil
    {
        private static bool _resolved;
        private static MethodInfo _loadImageMethod;
        private static MethodInfo _loadImageBoolMethod;
        private static MethodInfo _encodePngMethod;

        public static bool LoadImage(Texture2D texture, byte[] bytes)
        {
            if (texture == null || bytes == null)
            {
                return false;
            }

            Resolve();
            if (_loadImageMethod == null)
            {
                return false;
            }

            try
            {
                object result = _loadImageMethod.Invoke(
                    null,
                    new object[] { texture, bytes });
                return result is bool && (bool)result;
            }
            catch
            {
                return false;
            }
        }

        public static bool LoadImage(
            Texture2D texture,
            byte[] bytes,
            bool markNonReadable)
        {
            if (texture == null || bytes == null)
            {
                return false;
            }

            Resolve();
            if (_loadImageBoolMethod == null)
            {
                return LoadImage(texture, bytes);
            }

            try
            {
                object result = _loadImageBoolMethod.Invoke(
                    null,
                    new object[] { texture, bytes, markNonReadable });
                return result is bool && (bool)result;
            }
            catch
            {
                return false;
            }
        }

        public static byte[] EncodeToPNG(Texture2D texture)
        {
            if (texture == null)
            {
                return new byte[0];
            }

            Resolve();
            if (_encodePngMethod == null)
            {
                return new byte[0];
            }

            try
            {
                object result = _encodePngMethod.Invoke(
                    null,
                    new object[] { texture });
                return result as byte[] ?? new byte[0];
            }
            catch
            {
                return new byte[0];
            }
        }

        private static void Resolve()
        {
            if (_resolved)
            {
                return;
            }

            _resolved = true;
            try
            {
                Type conversionType = Type.GetType(
                    "UnityEngine.ImageConversion, UnityEngine.ImageConversionModule");
                if (conversionType == null)
                {
                    Assembly[] assemblies =
                        AppDomain.CurrentDomain.GetAssemblies();
                    for (int i = 0; i < assemblies.Length; i++)
                    {
                        try
                        {
                            Type candidate = assemblies[i].GetType(
                                "UnityEngine.ImageConversion",
                                false);
                            if (candidate != null)
                            {
                                conversionType = candidate;
                                break;
                            }
                        }
                        catch
                        {
                        }
                    }
                }

                if (conversionType == null)
                {
                    try
                    {
                        Assembly assembly = Assembly.Load(
                            "UnityEngine.ImageConversionModule");
                        conversionType = assembly.GetType(
                            "UnityEngine.ImageConversion",
                            false);
                    }
                    catch
                    {
                    }
                }

                if (conversionType == null)
                {
                    return;
                }

                const BindingFlags flags =
                    BindingFlags.Public | BindingFlags.Static;
                _loadImageMethod = conversionType.GetMethod(
                    "LoadImage",
                    flags,
                    null,
                    new[] { typeof(Texture2D), typeof(byte[]) },
                    null);
                _loadImageBoolMethod = conversionType.GetMethod(
                    "LoadImage",
                    flags,
                    null,
                    new[] { typeof(Texture2D), typeof(byte[]), typeof(bool) },
                    null);
                _encodePngMethod = conversionType.GetMethod(
                    "EncodeToPNG",
                    flags,
                    null,
                    new[] { typeof(Texture2D) },
                    null);
            }
            catch
            {
            }
        }
    }
}
