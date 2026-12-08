using System.Xml.Linq;
using UnityEngine;
using static StringParsers;
static class DynamicPropertiesExtensions
{
    public static void ParseVec(this DynamicProperties instance, string _propName, ref Vector4 optionalValue)
    {
        if (instance.Values.TryGetValue(_propName, out var _value))
        {
            optionalValue = StringParsers.ParseVector4(_value);
        }
    }
}

public class MicroSplatShader
{

    // ####################################################################
    // ####################################################################

    public int MaxTextures = 24;

    // ####################################################################
    // ####################################################################

    private Texture2D TexNoiseDetail;
    private Texture2D TexNoiseDistant;
    private Texture2D TexNoisePerlin;
    private Texture2D TexNoiseNormal1;
    private Texture2D TexNoiseNormal2;
    private Texture2D TexNoiseNormal3;

    private Texture2DArray TexDecalsAlbedo;
    private Texture2DArray TexDecalsNormalSAO;
    private Texture2DArray TexDecalsEmisMetal;

    // ####################################################################
    // ####################################################################

    private DataLoader.DataPathIdentifier PathShader;
    private DataLoader.DataPathIdentifier MetalShader;
    private DataLoader.DataPathIdentifier PathShaderTess;
    private DataLoader.DataPathIdentifier MetalShaderTess;
    private DataLoader.DataPathIdentifier PathTexNoiseDetail;
    private DataLoader.DataPathIdentifier PathTexNoiseDistant;
    private DataLoader.DataPathIdentifier PathTexNoisePerlin;
    private DataLoader.DataPathIdentifier PathTexNoiseNormal1;
    private DataLoader.DataPathIdentifier PathTexNoiseNormal2;
    private DataLoader.DataPathIdentifier PathTexNoiseNormal3;

    private DataLoader.DataPathIdentifier PathDecalsAlbedo;
    private DataLoader.DataPathIdentifier PathDecalsNormalSAO;
    private DataLoader.DataPathIdentifier PathDecalsEmisMetal;

    // ####################################################################
    // ####################################################################

    // Base parameters for procedural biome height filters
    // Biome height filters will scale to these absolute values
    private Vector2 WorldHeightRange = new Vector2(0.0f, 500f);
    // Set frequency and amplitude for height noise
    private Vector2 NoiseHeightData = new Vector2(0.5f, 0.275f);

    // Set strength factor for texture resampling
    private float DistanceResampleAlbedoStrength = 0.85f;
    private float DistanceResampleNormalStrength = 0.65f;
    private float DistanceResampleMaterialStrength = 0.35f;

    // Set frequency and amplitude for normal noise
    // Depending on quality, only some may be active
    private Vector2 NoiseNormal1Params = new Vector2(0.6f, 0.225f);
    private Vector2 NoiseNormal2Params = new Vector2(0.325f, 0.175f);
    private Vector2 NoiseNormal3Params = new Vector2(0.1350f, 0.125f);

    // Params for close-up resample (uv scale, strength, near fading)
    private Vector3 DetailNoiseScaleStrengthFade = new Vector4(4.0f, 0.5f, 75.0f);

    // Params for distance resample (uv scale, strength, near and far fading)
    private Vector4 DistanceNoiseScaleStrengthFade = new Vector4(0.25f, 0.5f, 100f, 500f);

    // Params for distance resample (uv scale, near, far fading)
    private Vector3 ResampleDistanceParams = new Vector4(0.25f, 0.5f, 100);

    // Set frequency and amplitude for distant resample noise
    private Vector2 ResampleDistanceNoise = new Vector2(0.5f, 0.5f);

    // Contrast for triplanar sampling (0 to disable it)
    private float TriplanarContrast = 8;

    // UV scaling for triplanar sampling (and offset)
    private Vector4 TriplanarUVScale = new Vector4(1, 1, 0, 0);

    // How visible should decals be on terrain
    private float DecalsOpacity = 1.0f;

    // How much should decals blend by height map
    private float DecalsHeightBlend = 0.5f;

    // How much to move vertices into barycentric interpolation
    // Bigger values(0 to 1) make single blocks more spheric
    // Big values may "grow" through thin neighbouring blocks
    private float TessPhongBias = 0.25f;

    // How much to use recalculated normals for triangles
    // Big values (1) will loose smooth shading completely
    // But can compensate for texture repeating "strikes"
    private float TessRecalcNormals = 0.075f;

    // displacement, shaping, upbias, (edge is unused)
    private Vector4 TessParams2 = new Vector4(1f, 0.85f, 0.75f, 0);

    // Governed via hardcoded settings to switch in the UI
    // tessallation, mipBias, distance fade min, max
    // Note: can't be set, only mentiond for reference
    // private Vector4 TessParams1 = new Vector4(128, 3, 15, 30);

    // ####################################################################
    // ####################################################################

    private DataLoader.DataPathIdentifier GetPath(
        DynamicProperties props, string name, string def = null)
    {
        if (props.Values.TryGetValue(name, out var path))
            return DataLoader.ParseDataPathIdentifier(path);
        return DataLoader.ParseDataPathIdentifier(def);
    }

    public static Vector4 ParseVector4(string _input)
    {
        SeparatorPositions separatorPositions = GetSeparatorPositions(_input, ',', 3);
        if (separatorPositions.TotalFound != 3) return Vector4.zero;
        return new Vector4(ParseFloat(_input, 0, separatorPositions.Sep1 - 1),
            ParseFloat(_input, separatorPositions.Sep1 + 1, separatorPositions.Sep2 - 1),
            ParseFloat(_input, separatorPositions.Sep2 + 1, separatorPositions.Sep3 - 1),
            ParseFloat(_input, separatorPositions.Sep3 + 1));
    }

    private void ParseVector4(DynamicProperties props, string _propName, ref Vector4 vector)
    {
        if (props.Values.TryGetValue(_propName, out var _value)) vector = ParseVector4(_value);
    }

    // ####################################################################
    // ####################################################################

    static string GetShaderQuality()
    {
        switch (GamePrefs.GetInt(EnumGamePrefs.OptionsGfxTerrainQuality))
        {
            case 0: return "Low";
            case 1: return "Low";
            case 2: return "Med";
            case 3: return "High";
            case 4: return "Ultra";
            default: return "Med";
        }
    }

    public static void UpdateShaderQuality(Material mat)
    {
        mat.DisableKeyword("_Q_NA");
        mat.DisableKeyword("_Q_LOW");
        mat.DisableKeyword("_Q_MED");
        mat.DisableKeyword("_Q_HIGH");
        mat.DisableKeyword("_Q_ULTRA");
        switch (GamePrefs.GetInt(EnumGamePrefs.OptionsGfxTerrainQuality))
        {
            case 0: mat.EnableKeyword("_Q_NA"); return;
            case 1: mat.EnableKeyword("_Q_LOW"); return;
            case 2: mat.EnableKeyword("_Q_MED"); return;
            case 3: mat.EnableKeyword("_Q_HIGH"); return;
            case 4: mat.EnableKeyword("_Q_ULTRA"); return;
            default: mat.EnableKeyword("_Q_NA"); return;
        }
    }

    private void LoadAsset<T>(DataLoader.DataPathIdentifier path,
        ref T asset, bool reset = true) where T : Object
    {
        if (reset) asset = null; // Reset first?
        if (!string.IsNullOrEmpty(path.AssetName))
        {
            string name = string.Format(path.AssetName, GetShaderQuality(), "Uber");
            if (asset != null && asset.name == name) return; // Still valid?
            Log.Out("Loading {0}?{1}", System.IO.Path.GetFileName(path.BundlePath), name);
            AssetBundleManager.Instance.LoadAssetBundle(path.BundlePath);
            asset = AssetBundleManager.Instance.Get<T>(path.BundlePath, name);
            if (asset == null) Log.Warning("Failed to load {0}", name);
            if (asset != null) asset.name = name;
        }
    }

    // ####################################################################
    // ####################################################################

    private void LoadTextures()
    {
        LoadAsset(PathTexNoisePerlin, ref TexNoisePerlin, false);
        LoadAsset(PathTexNoiseDetail, ref TexNoiseDetail, false);
        LoadAsset(PathTexNoiseDistant, ref TexNoiseDistant, false);
        LoadAsset(PathTexNoiseNormal1, ref TexNoiseNormal1, false);
        LoadAsset(PathTexNoiseNormal2, ref TexNoiseNormal2, false);
        LoadAsset(PathTexNoiseNormal3, ref TexNoiseNormal3, false);
        LoadAsset(PathDecalsAlbedo, ref TexDecalsAlbedo, false);
        LoadAsset(PathDecalsNormalSAO, ref TexDecalsNormalSAO, false);
        LoadAsset(PathDecalsEmisMetal, ref TexDecalsEmisMetal, false);
    }

    private void UnloadTexture(ref Texture2D texture)
    {
        // This seems to cause issues!?
        // Resources.UnloadAsset(texture);
        // Release the reference
        texture = null;
    }

    private void UnloadTexture(ref Texture2DArray texture)
    {
        // This seems to cause issues!?
        // Resources.UnloadAsset(texture);
        // Release the reference
        texture = null;
    }

    private void UnloadTextures()
    {
        UnloadTexture(ref TexNoisePerlin);
        UnloadTexture(ref TexNoiseDetail);
        UnloadTexture(ref TexNoiseDistant);
        UnloadTexture(ref TexNoiseNormal1);
        UnloadTexture(ref TexNoiseNormal2);
        UnloadTexture(ref TexNoiseNormal3);
        // UnloadTexture(ref TexDecalsAlbedo);
        // UnloadTexture(ref TexDecalsNormalSAO);
        // UnloadTexture(ref TexDecalsNormalSAO);
    }

    // ####################################################################
    // ####################################################################

    public void LoadTerrainShaders(MeshDescription terrain)
    {
        Shader shader = null; DataLoader.DataPathIdentifier path;
        // Skip using our shader e.g. in prefab editor
        if (GameManager.IsSplatMapAvailable() == false) return;
        // Try to load the shader assets (may load from platform specific asset bundle)
        bool IsMetal = SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Metal;
        // Get path according to target platform (mac/win/nix)
        if (PlayerPrefs.GetInt("TerrainTessellation") > 0)
        { path = IsMetal ? MetalShaderTess : PathShaderTess; }
        else { path = IsMetal ? MetalShader : PathShader; }
        // Load the asset from given bundle
        LoadAsset(path, ref shader, false);
        // Give error messages to the console if loading failed
        if (shader == null) Log.Error(
            "Could not load custom shader: {0}/{1}",
            path.BundlePath, path.AssetName);
        // Use the new loaded shaders for terrain if found in resources
        if (shader != null && terrain.material != null)
            terrain.material.shader = shader;
        if (shader != null && terrain.materialDistant != null)
            terrain.materialDistant.shader = shader;
        GameOptions.ApplyTerrainOptions();
    }

    // ####################################################################
    // ####################################################################

    public void InitMicroSplatMaterial(Material mat)
    {
        if (mat == null) return;

        var config = OcbMicroSplat.Config.MicroSplatWorldConfig;
        mat.SetInt("_PCLayerCount", config.BiomeLayers.Count);

        mat.SetTexture("_NoiseHeight", TexNoisePerlin);
        mat.SetTexture("_DetailNoise", TexNoiseDetail);
        mat.SetTexture("_DistanceNoise", TexNoiseDistant);
        mat.SetTexture("_NormalNoise", TexNoiseNormal1);
        mat.SetTexture("_NormalNoise2", TexNoiseNormal2);
        mat.SetTexture("_NormalNoise3", TexNoiseNormal3);
        mat.SetTexture("_DecalAlbedo", TexDecalsAlbedo);
        mat.SetTexture("_DecalNormalSAO", TexDecalsNormalSAO);
        mat.SetTexture("_DecalEmisMetal", TexDecalsEmisMetal);

        mat.SetVector("_WorldHeightRange", WorldHeightRange);
        mat.SetVector("_NoiseHeightData", NoiseHeightData);
        mat.SetFloat("_DistanceResampleAlbedoStrength", DistanceResampleAlbedoStrength);
        mat.SetFloat("_DistanceResampleNormalStrength", DistanceResampleNormalStrength);
        mat.SetFloat("_DistanceResampleMaterialStrength", DistanceResampleMaterialStrength);
        mat.SetVector("_NormalNoiseScaleStrength", NoiseNormal1Params);
        mat.SetVector("_NormalNoiseScaleStrength2", NoiseNormal2Params);
        mat.SetVector("_NormalNoiseScaleStrength3", NoiseNormal3Params);
        mat.SetVector("_DetailNoiseScaleStrengthFade", DetailNoiseScaleStrengthFade);
        mat.SetVector("_DistanceNoiseScaleStrengthFade", DistanceNoiseScaleStrengthFade);
        mat.SetVector("_ResampleDistanceParams", ResampleDistanceParams);
        mat.SetVector("_ResampleDistanceNoise", ResampleDistanceNoise);
        mat.SetFloat("_TriplanarContrast", TriplanarContrast);
        mat.SetVector("_TriplanarUVScale", TriplanarUVScale);
        mat.SetFloat("_DecalsOpacity", DecalsOpacity);
        mat.SetFloat("_DecalsHeightBlend", DecalsHeightBlend);
        mat.SetFloat("_TessPhongBias", TessPhongBias);
        mat.SetFloat("_TessRecalcNormals", TessRecalcNormals);
        mat.SetVector("_TessParams2", TessParams2);
        if (mat.HasProperty("_PackedTextureCount"))
            mat.SetFloat("_PackedTextureCount", OcbMicroSplat.Config.TextureCount);
        else if (OcbMicroSplat.Config.RequiresPackedSparse)
            throw new System.InvalidOperationException(
                "The loaded terrain shader does not support more than 88 texture slots");
        // mat.SetVector("_TessParams1", TessParams1);

        // Disable keyword first that are could be active 
        if (MaxTextures != 24) mat.DisableKeyword("_MAX24TEXTURES");
        if (MaxTextures != 28) mat.DisableKeyword("_MAX28TEXTURES");
        if (MaxTextures != 32) mat.DisableKeyword("_MAX32TEXTURES");
        if (MaxTextures != 36) mat.DisableKeyword("_MAX36TEXTURES");
        if (MaxTextures != 40) mat.DisableKeyword("_MAX40TEXTURES");
        if (MaxTextures != 44) mat.DisableKeyword("_MAX44TEXTURES");
        if (MaxTextures != 48) mat.DisableKeyword("_MAX48TEXTURES");
        if (MaxTextures != 52) mat.DisableKeyword("_MAX52TEXTURES");
        if (MaxTextures != 56) mat.DisableKeyword("_MAX56TEXTURES");
        if (MaxTextures != 60) mat.DisableKeyword("_MAX60TEXTURES");
        if (MaxTextures != 64) mat.DisableKeyword("_MAX64TEXTURES");
        if (MaxTextures != 68) mat.DisableKeyword("_MAX68TEXTURES");
        if (MaxTextures != 72) mat.DisableKeyword("_MAX72TEXTURES");
        if (MaxTextures != 76) mat.DisableKeyword("_MAX76TEXTURES");
        if (MaxTextures != 80) mat.DisableKeyword("_MAX80TEXTURES");
        if (MaxTextures != 84) mat.DisableKeyword("_MAX84TEXTURES");
        if (MaxTextures != 88) mat.DisableKeyword("_MAX88TEXTURES");

        // Now enable the actual active keyword
        switch (MaxTextures)
        {
            case 24: mat.EnableKeyword("_MAX24TEXTURES"); break;
            case 28: mat.EnableKeyword("_MAX28TEXTURES"); break;
            case 32: mat.EnableKeyword("_MAX32TEXTURES"); break;
            case 36: mat.EnableKeyword("_MAX36TEXTURES"); break;
            case 40: mat.EnableKeyword("_MAX40TEXTURES"); break;
            case 44: mat.EnableKeyword("_MAX44TEXTURES"); break;
            case 48: mat.EnableKeyword("_MAX48TEXTURES"); break;
            case 52: mat.EnableKeyword("_MAX52TEXTURES"); break;
            case 56: mat.EnableKeyword("_MAX56TEXTURES"); break;
            case 60: mat.EnableKeyword("_MAX60TEXTURES"); break;
            case 64: mat.EnableKeyword("_MAX64TEXTURES"); break;
            case 68: mat.EnableKeyword("_MAX68TEXTURES"); break;
            case 72: mat.EnableKeyword("_MAX72TEXTURES"); break;
            case 76: mat.EnableKeyword("_MAX76TEXTURES"); break;
            case 80: mat.EnableKeyword("_MAX80TEXTURES"); break;
            case 84: mat.EnableKeyword("_MAX84TEXTURES"); break;
            case 88: mat.EnableKeyword("_MAX88TEXTURES"); break;
            default: Log.Error("Unknown shader for {0} max textures", MaxTextures); break;
        }

        Log.Out("!!!!!!!!! Enabling shader for {0} textures", MaxTextures);
    }

    public void WorldChanged(MeshDescription terrain)
    {
        #if DEBUG
        Log.Out("=============================================");
        Log.Out($"Load/enable custom microsplat shaders ({MaxTextures})");
        Log.Out("=============================================");
        #endif
        // Play safe, just in case
        if (terrain == null) return;
        // Load quality terrain shader
        LoadTerrainShaders(terrain);
        // Load resources now
        LoadTextures();
        // Apply config to the newly assigned shader
        InitMicroSplatMaterial(terrain.material);
        InitMicroSplatMaterial(terrain.materialDistant);
        // Unload once assigned
        UnloadTextures();
    }

    // ####################################################################
    // ####################################################################

    public void Parse(XElement child)
    {
        var props = MicroSplatXmlConfig.GetDynamicProperties(child);
        PathShader = GetPath(props, "Shader", "#@modfolder:Resources/OcbMicroSplat.unity3d?assets/OcbMicroSplat/OcbMicroSplatUber");
        PathShaderTess = GetPath(props, "ShaderTess", "#@modfolder:Resources/OcbMicroSplat.unity3d?assets/OcbMicroSplat/OcbMicroSplatUberTess");
        MetalShader = GetPath(props, "MetalShader", "#@modfolder:Resources/OcbMicroSplat.metal.unity3d?assets/OcbMicroSplat/OcbMicroSplatUber");
        MetalShaderTess = GetPath(props, "MetalTess", "#@modfolder:Resources/OcbMicroSplat.metal.unity3d?assets/OcbMicroSplat/OcbMicroSplatUberTess");
        PathTexNoisePerlin = GetPath(props, "NoisePerlin", "#@modfolder:Resources/OcbMicroSplat.unity3d?assets/OcbMicroSplat/microsplat_def_perlin");
        PathTexNoiseDetail = GetPath(props, "NoiseDetail", "#@modfolder:Resources/OcbMicroSplat.unity3d?assets/OcbMicroSplat/microsplat_def_detail_noise");
        PathTexNoiseDistant = GetPath(props, "NoiseDistant", "#@modfolder:Resources/OcbMicroSplat.unity3d?assets/OcbMicroSplat/microsplat_def_detail_noise");
        PathTexNoiseNormal1 = GetPath(props, "NoiseNormal1", "#@modfolder:Resources/OcbMicroSplat.unity3d?assets/OcbMicroSplat/microsplat_def_detail_normal_01");
        PathTexNoiseNormal2 = GetPath(props, "NoiseNormal2", "#@modfolder:Resources/OcbMicroSplat.unity3d?assets/OcbMicroSplat/microsplat_def_detail_normal_02");
        PathTexNoiseNormal3 = GetPath(props, "NoiseNormal3", "#@modfolder:Resources/OcbMicroSplat.unity3d?assets/OcbMicroSplat/microsplat_def_detail_normal_03");
        PathDecalsAlbedo = GetPath(props, "DecalsAlbedo", "#@modfolder:Resources/OcbMicroSplat.unity3d?assets/OcbMicroSplat/TA_Decals_diff_tarray");
        PathDecalsNormalSAO = GetPath(props, "DecalsNormal", "#@modfolder:Resources/OcbMicroSplat.unity3d?assets/OcbMicroSplat/TA_Decals_norm_tarray");
        PathDecalsEmisMetal = GetPath(props, "DecalsSHAO", "#@modfolder:Resources/OcbMicroSplat.unity3d?assets/OcbMicroSplat/TA_Decals_shao_tarray");

        props.ParseVec("WorldHeightRange", ref WorldHeightRange);
        props.ParseVec("NoiseHeightData", ref NoiseHeightData);
        props.ParseFloat("DistanceResampleAlbedoStrength", ref DistanceResampleAlbedoStrength);
        props.ParseFloat("DistanceResampleNormalStrength", ref DistanceResampleNormalStrength);
        props.ParseFloat("DistanceResampleMaterialStrength", ref DistanceResampleMaterialStrength);
        props.ParseVec("NoiseNormal1Params", ref NoiseNormal1Params);
        props.ParseVec("NoiseNormal2Params", ref NoiseNormal2Params);
        props.ParseVec("NoiseNormal3Params", ref NoiseNormal3Params);
        props.ParseVec("DetailNoiseScaleStrengthFade", ref DetailNoiseScaleStrengthFade);
        props.ParseVec("DistanceNoiseScaleStrengthFade", ref DistanceNoiseScaleStrengthFade);
        props.ParseVec("ResampleDistanceParams", ref ResampleDistanceParams);
        props.ParseVec("ResampleDistanceNoise", ref ResampleDistanceNoise);
        props.ParseFloat("TriplanarContrast", ref TriplanarContrast);
        props.ParseVec("TriplanarUVScale", ref TriplanarUVScale);
        props.ParseFloat("DecalsOpacity", ref DecalsOpacity);
        props.ParseFloat("DecalsHeightBlend", ref DecalsHeightBlend);
        props.ParseFloat("TessPhongBias", ref TessPhongBias);
        props.ParseFloat("TessRecalcNormals", ref TessRecalcNormals);
        props.ParseVec("TessParams2", ref TessParams2);
        // ParseVector4(props, "TessParams1", ref TessParams1);
    }

    // ####################################################################
    // ####################################################################

}
