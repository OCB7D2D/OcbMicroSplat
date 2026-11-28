using HarmonyLib;
using UnityEngine;

public class ExtendPerTextureLookup
{
    public const int PropertyTextureWidth = 128;
    public const int PropertyTextureHeight = 32;
    private const int SourceTextureWidth = 32;

    private static int GetTextureWidth()
    {
        int maxTextures = OcbMicroSplat.Config.TerrainShaderConfig.MaxTextures;
        if (maxTextures <= 32) return 32;
        if (maxTextures <= 64) return 64;
        return PropertyTextureWidth;
    }

    private static int GetTextureWidthForCount(int textureCount)
    {
        if (textureCount <= 32) return 32;
        if (textureCount <= 64) return 64;
        return PropertyTextureWidth;
    }

    private static int GetRequiredWidth(int textureIndex, int storageWidth)
    {
        int width = Mathf.Max(storageWidth, GetTextureWidth());
        if (textureIndex >= 0)
            width = Mathf.Max(width, GetTextureWidthForCount(textureIndex + 1));
        return width;
    }

    private static void EnsurePropertyData(ref Color[] values,
        ref int storageWidth, int requiredWidth)
    {
        int targetWidth = Mathf.Max(storageWidth, requiredWidth);
        if (values.Length == targetWidth * PropertyTextureHeight
            && storageWidth == targetWidth)
            return;

        int sourceWidth = Mathf.Max(SourceTextureWidth, storageWidth);
        Color[] expanded = new Color[targetWidth * PropertyTextureHeight];
        int sourceRows = Mathf.Min(PropertyTextureHeight,
            values.Length / sourceWidth);
        int sourceColumns = Mathf.Min(sourceWidth, targetWidth);
        for (int row = 0; row < sourceRows; row++)
        {
            for (int textureIndex = 0; textureIndex < sourceColumns;
                textureIndex++)
            {
                expanded[row * targetWidth + textureIndex]
                    = values[row * sourceWidth + textureIndex];
            }
        }

        values = expanded;
        storageWidth = targetWidth;
    }

    private static int GetValueIndex(int textureIndex, int propertyIndex,
        int storageWidth)
        => propertyIndex * storageWidth + textureIndex;

    [HarmonyPatch(typeof(MicroSplatPropData), "RevisionData")]
    class MicroSplatPropDataRevisionData
    {
        static bool Prefix(ref Color[] ___values, ref int ___sMaxTextures)
        {
            EnsurePropertyData(ref ___values, ref ___sMaxTextures,
                GetRequiredWidth(-1, ___sMaxTextures));
            return false;
        }
    }

    [HarmonyPatch(typeof(MicroSplatPropData), "GetValue",
        new[] { typeof(int), typeof(int) })]
    class MicroSplatPropDataGetValue
    {
        static bool Prefix(MicroSplatPropData __instance,
            int __0, int __1, ref Color __result, ref Color[] ___values,
            ref int ___sMaxTextures)
        {
            EnsurePropertyData(ref ___values, ref ___sMaxTextures,
                GetRequiredWidth(__0, ___sMaxTextures));
            __result = ___values[GetValueIndex(__0, __1, ___sMaxTextures)];
            return false;
        }
    }

    [HarmonyPatch(typeof(MicroSplatPropData), "SetValue",
        new[] { typeof(int), typeof(int), typeof(Color) })]
    class MicroSplatPropDataSetColor
    {
        static bool Prefix(int __0, int __1, Color __2,
            ref Color[] ___values, ref int ___sMaxTextures)
        {
            EnsurePropertyData(ref ___values, ref ___sMaxTextures,
                GetRequiredWidth(__0, ___sMaxTextures));
            ___values[GetValueIndex(__0, __1, ___sMaxTextures)] = __2;
            return false;
        }
    }

    [HarmonyPatch(typeof(MicroSplatPropData), "SetValue",
        new[] { typeof(int), typeof(int), typeof(int), typeof(float) })]
    class MicroSplatPropDataSetFloat
    {
        static bool Prefix(int __0, int __1, int __2, float __3,
            ref Color[] ___values, ref int ___sMaxTextures)
        {
            EnsurePropertyData(ref ___values, ref ___sMaxTextures,
                GetRequiredWidth(__0, ___sMaxTextures));
            int index = GetValueIndex(__0, __1, ___sMaxTextures);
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
            ref Color[] ___values, ref int ___sMaxTextures)
        {
            EnsurePropertyData(ref ___values, ref ___sMaxTextures,
                GetRequiredWidth(__0, ___sMaxTextures));
            int index = GetValueIndex(__0, __1, ___sMaxTextures);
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
            ref Texture2D __result, ref int ___sMaxTextures)
        {
            EnsurePropertyData(ref ___values, ref ___sMaxTextures,
                GetRequiredWidth(-1, ___sMaxTextures));
            int textureWidth = GetTextureWidth();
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

            Color[] pixels = new Color[textureWidth * PropertyTextureHeight];
            for (int row = 0; row < PropertyTextureHeight; row++)
            {
                for (int textureIndex = 0;
                    textureIndex < textureWidth;
                    textureIndex++)
                {
                    pixels[row * textureWidth + textureIndex]
                        = ___values[GetValueIndex(textureIndex, row,
                            ___sMaxTextures)];
                }
            }

            ___tex.SetPixels(pixels);
            ___tex.Apply();
            __result = ___tex;
            return false;
        }
    }
}
