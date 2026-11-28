using HarmonyLib;
using UnityEngine;

public class ExtendMicroSplatTo128
{
    private const int PropertyTextureWidth = 32;
    private const int MaxTextureSlots = 128;
    private const int PropertyDataSize
        = PropertyTextureWidth * MaxTextureSlots;

    private static int GetPropertyTextureHeight()
    {
        int maxTextures = OcbMicroSplat.Config.TerrainShaderConfig.MaxTextures;
        if (maxTextures <= 32) return 32;
        if (maxTextures <= 64) return 64;
        return MaxTextureSlots;
    }

    [HarmonyPatch(typeof(MicroSplatPropData), "RevisionData")]
    class MicroSplatPropDataRevisionData
    {
        static bool Prefix(ref Color[] ___values)
        {
            if (___values.Length != PropertyDataSize)
            {
                Color[] values = new Color[PropertyDataSize];
                if (___values.Length > values.Length)
                {
                    throw new System.InvalidOperationException(
                        "MicroSplat property data exceeds 128 texture slots");
                }
                for (int i = 0; i < ___values.Length; i++)
                {
                    values[i] = ___values[i];
                }

                ___values = values;
            }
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
            __instance.RevisionData();
            int textureHeight = GetPropertyTextureHeight();
            if (___tex == null
                || ___tex.width != PropertyTextureWidth
                || ___tex.height != textureHeight)
            {
                if (SystemInfo.SupportsTextureFormat(TextureFormat.RGBAFloat))
                {
                    ___tex = new Texture2D(PropertyTextureWidth, textureHeight, TextureFormat.RGBAFloat, mipChain: false, linear: true);
                }
                else if (SystemInfo.SupportsTextureFormat(TextureFormat.RGBAHalf))
                {
                    ___tex = new Texture2D(PropertyTextureWidth, textureHeight, TextureFormat.RGBAHalf, mipChain: false, linear: true);
                }
                else
                {
                    Debug.LogError("Could not create RGBAFloat or RGBAHalf format textures, per texture properties will be clamped to 0-1 range, which will break things");
                    ___tex = new Texture2D(PropertyTextureWidth, textureHeight, TextureFormat.RGBA32, mipChain: false, linear: true);
                }

                ___tex.hideFlags = HideFlags.HideAndDontSave;
                ___tex.wrapMode = TextureWrapMode.Clamp;
                ___tex.filterMode = FilterMode.Point;
            }
            Color[] pixels = new Color[PropertyTextureWidth * textureHeight];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = ___values[i];
            }
            ___tex.SetPixels(pixels);
            ___tex.Apply();
            __result = ___tex;
            return false;
        }
    }


}
