using HarmonyLib;
using System.Collections.Generic;
using System.Xml.Linq;

public class MicroSplatXmlConfig
{
    public const int MaxTextureCount = 1023;
    public const int MaxDenseTextureCount = 88;

    public int TextureCount { get; private set; }
    public bool RequiresPackedSparse => TextureCount > MaxDenseTextureCount;

    // ####################################################################
    // ####################################################################

    public readonly MicroSplatShader TerrainShaderConfig = new MicroSplatShader();
    public readonly MicroSplatTextures MicroSplatTexturesConfigs = new MicroSplatTextures();
    public readonly MicroSplatRemaps MicroSplatRemapConfig = new MicroSplatRemaps();
    public readonly MicroSplatVoxels MicroSplatVoxelConfigs = new MicroSplatVoxels();
    public readonly MicroSplatWorld MicroSplatWorldConfig = new MicroSplatWorld();

    // Properties that configure MicroSplat shader
    public readonly DynamicProperties ShaderProps
        = new DynamicProperties();

    // Register names of block to repport
    public HashSet<string> ReportBlocks
        = new HashSet<string>();

    // ####################################################################
    // ####################################################################

    private void Parse(XElement root)
    {
        foreach (XElement child in root.Elements())
        {
            if (child.Name == "microsplat-shader")
                OcbMicroSplat.Config.TerrainShaderConfig.Parse(child);
            else if (child.Name == "biomes-config")
                OcbMicroSplat.Config.MicroSplatWorldConfig.Parse(child);
            else if (child.Name == "microsplat-remap")
                OcbMicroSplat.Config.MicroSplatRemapConfig.Parse(child);
            else if (child.Name == "microsplat-texture")
                OcbMicroSplat.Config.MicroSplatTexturesConfigs.Parse(child);
            else if (child.Name == "microsplat-voxel")
                OcbMicroSplat.Config.MicroSplatVoxelConfigs.Parse(child);
        }
    }

    // ####################################################################
    // ####################################################################

    public MicroSplatVoxel GetOrCreateVoxelConfig(string name)
        => MicroSplatVoxelConfigs.GetOrCreateVoxelConfig(name);

    // ####################################################################
    // ####################################################################

    public MicroSplatTexture GetTextureConfig(string name)
    {
        if (MicroSplatTexturesConfigs.Textures.TryGetValue(
            name, out MicroSplatTexture config))
                return config;
        return null;
    }

    public MicroSplatVoxel GetVoxelConfig(int idx)
    {
        if (idx >= 0 && idx < MicroSplatVoxelConfigs.Voxel.Count)
            return MicroSplatVoxelConfigs.Voxel[idx];
        Log.Error("Index out of range for voxel config {0}", idx);
        return null;
    }

    // ####################################################################
    // ####################################################################

    static public DynamicProperties GetDynamicProperties(
        XElement root, DynamicProperties props = null)
    {
        if (props == null) props = new DynamicProperties();
        foreach (var el in root.Elements("property")) props.Add(el);
        return props;
    }

    // ####################################################################
    // ####################################################################

    [HarmonyPatch(typeof(WorldGlobalFromXml), "Load")]
    static class WorldGlobalFromXmlLoadPatch
    {
        static void Prefix(XmlFile _xmlFile)
        {
            OcbMicroSplat.Config.ShaderProps.Clear();
            OcbMicroSplat.Config.MicroSplatWorldConfig.Reset();
            if (GameManager.IsDedicatedServer) return; // Nothing to do here
            if (MeshDescription.meshes.Length < MeshDescription.MESH_TERRAIN) return;
            MicroSplatXmlFilters.FilterMapOnlyNodes(_xmlFile.XmlDoc.Root);
            OcbMicroSplat.Config.Parse(_xmlFile.XmlDoc.Root);
        }
    }

    // ####################################################################
    // ####################################################################


    public void CalculateVoxelUvColors()
    {
        if (GameManager.IsDedicatedServer) return; // Nothing to do here
        if (MeshDescription.meshes.Length < MeshDescription.MESH_TERRAIN) return;
        foreach (var voxel in MicroSplatVoxelConfigs.Voxel)
            voxel?.CalculateUvColors();
    }

    public void SetMaxTexturesCount(int max, int highestTextureIndex)
    {
        TextureCount = highestTextureIndex + 1;
        if (max < 24) max = 24;
        else if (max < 28) max = 28;
        else if (max < 32) max = 32;
        else if (max < 36) max = 36;
        else if (max < 40) max = 40;
        else if (max < 44) max = 44;
        else if (max < 48) max = 48;
        else if (max < 52) max = 52;
        else if (max < 56) max = 56;
        else if (max < 60) max = 60;
        else if (max < 64) max = 64;
        else if (max < 68) max = 68;
        else if (max < 72) max = 72;
        else if (max < 76) max = 76;
        else if (max < 80) max = 80;
        else if (max < 84) max = 84;
        else max = MaxDenseTextureCount;
        TerrainShaderConfig.MaxTextures = max;
        Log.Out("## Max Shader Textures {0}", max);
    }

    // ####################################################################
    // ####################################################################

}
