using HarmonyLib;
using UnityEngine;

public class ExtendPerTextureLookup
{
    public const int PropertyTextureWidth = 1024;
    public const int PropertyTextureHeight = 32;
    private const int SourceTextureWidth = 32;
    private const int PreviousTextureWidth = 128;

    private static void EnsurePropertyData(ref Color[] values)
    {
        if (values.Length == PropertyTextureWidth * PropertyTextureHeight)
            return;

        Color[] expanded = new Color[
            PropertyTextureWidth * PropertyTextureHeight];
        int sourceWidth = values.Length == PreviousTextureWidth * PropertyTextureHeight
            ? PreviousTextureWidth : SourceTextureWidth;
        int sourceRows = Mathf.Min(PropertyTextureHeight,
            values.Length / sourceWidth);
        for (int row = 0; row < sourceRows; row++)
        {
            for (int textureIndex = 0; textureIndex < sourceWidth;
                textureIndex++)
            {
                expanded[row * PropertyTextureWidth + textureIndex]
                    = values[row * sourceWidth + textureIndex];
            }
        }

        values = expanded;
    }

    private static int GetValueIndex(int textureIndex, int propertyIndex)
        => propertyIndex * PropertyTextureWidth + textureIndex;

    [HarmonyPatch(typeof(MicroSplatPropData), "RevisionData")]
    class MicroSplatPropDataRevisionData
    {
        static bool Prefix(ref Color[] ___values)
        {
            EnsurePropertyData(ref ___values);
            return false;
        }
    }

    [HarmonyPatch(typeof(MicroSplatPropData), "GetValue",
        new[] { typeof(int), typeof(int) })]
    class MicroSplatPropDataGetValue
    {
        static bool Prefix(int __0, int __1, ref Color __result,
            ref Color[] ___values)
        {
            EnsurePropertyData(ref ___values);
            __result = ___values[GetValueIndex(__0, __1)];
            return false;
        }
    }

    [HarmonyPatch(typeof(MicroSplatPropData), "SetValue",
        new[] { typeof(int), typeof(int), typeof(Color) })]
    class MicroSplatPropDataSetColor
    {
        static bool Prefix(int __0, int __1, Color __2,
            ref Color[] ___values)
        {
            EnsurePropertyData(ref ___values);
            ___values[GetValueIndex(__0, __1)] = __2;
            return false;
        }
    }

    [HarmonyPatch(typeof(MicroSplatPropData), "SetValue",
        new[] { typeof(int), typeof(int), typeof(int), typeof(float) })]
    class MicroSplatPropDataSetFloat
    {
        static bool Prefix(int __0, int __1, int __2, float __3,
            ref Color[] ___values)
        {
            EnsurePropertyData(ref ___values);
            int index = GetValueIndex(__0, __1);
            Color value = ___values[index];
            value[__2] = __3;
            ___values[index] = value;
            return false;
        }
    }

    [HarmonyPatch(typeof(MicroSplatPropData), "SetValue",
        new[] { typeof(int), typeof(int), typeof(int), typeof(Vector2) })]
    class MicroSplatPropDataSetVector2
    {
        static bool Prefix(int __0, int __1, int __2, Vector2 __3,
            ref Color[] ___values)
        {
            EnsurePropertyData(ref ___values);
            int index = GetValueIndex(__0, __1);
            Color value = ___values[index];
            if (__2 == 0)
            {
                value.r = __3.x;
                value.g = __3.y;
            }
            else
            {
                value.b = __3.x;
                value.a = __3.y;
            }
            ___values[index] = value;
            return false;
        }
    }

    [HarmonyPatch(typeof(MicroSplatPropData), "GetTexture")]
    class MicroSplatPropDataGetTexture
    {
        static bool Prefix(MicroSplatPropData __instance,
            ref Texture2D ___tex, ref Color[] ___values,
            ref Texture2D __result)
        {
            EnsurePropertyData(ref ___values);
            int textureWidth = PropertyTextureWidth;
            if (___tex == null
                || ___tex.width != textureWidth
                || ___tex.height != PropertyTextureHeight)
            {
                if (SystemInfo.SupportsTextureFormat(TextureFormat.RGBAFloat))
                {
                    ___tex = new Texture2D(textureWidth,
                        PropertyTextureHeight, TextureFormat.RGBAFloat,
                        mipChain: false, linear: true);
                }
                else if (SystemInfo.SupportsTextureFormat(TextureFormat.RGBAHalf))
                {
                    ___tex = new Texture2D(textureWidth,
                        PropertyTextureHeight, TextureFormat.RGBAHalf,
                        mipChain: false, linear: true);
                }
                else
                {
                    Debug.LogError("Could not create RGBAFloat or RGBAHalf format textures, per texture properties will be clamped to 0-1 range, which will break things");
                    ___tex = new Texture2D(textureWidth,
                        PropertyTextureHeight, TextureFormat.RGBA32,
                        mipChain: false, linear: true);
                }

                ___tex.hideFlags = HideFlags.HideAndDontSave;
                ___tex.wrapMode = TextureWrapMode.Clamp;
                ___tex.filterMode = FilterMode.Point;
            }

            ___tex.SetPixels(___values);
            ___tex.Apply();
            __result = ___tex;
            return false;
        }
    }
}
