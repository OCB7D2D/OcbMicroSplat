using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using static MicroSplatPropData;
using static StringParsers;

public class OcbMicroSplatCmd : ConsoleCmdAbstract
{

    private static string info = "microsplat";
    public override string[] getCommands()
    {
        return new string[2] { info, "msplat" };
    }

    public override string getDescription()
    {
        return "Adjust settings for MicroSplat shaders";
    }

    public override bool IsExecuteOnClient => true;
    public override bool AllowedInMainMenu => false;

    private AnimationCurve ParseAnimationKeys(string v)
    {
        var curve = new AnimationCurve();
        foreach (var pair in v.Split(';'))
        {
            var frame = Array.ConvertAll(pair.Split(','),
                value => float.Parse(value));
            switch (frame.Length)
            {
                case 2: curve.AddKey(new Keyframe(frame[0], frame[1])); break;
                case 4: curve.AddKey(new Keyframe(frame[0], frame[1], frame[2], frame[3])); break;
                case 6: curve.AddKey(new Keyframe(frame[0], frame[1], frame[2], frame[3], frame[4], frame[6])); break;
                default: Log.Warning("Invalid number of parameters for keyframe"); break;
            }
        }
        return curve;
    }

    void SetMatProperty(Material mat, string type, string name, string value)
    {
        if (mat.HasProperty(name))
        {
            switch (type)
            {
                case "f":
                case "float":
                    mat.SetFloat(name, ParseFloat(value));
                    break;
                case "v2":
                case "vec2":
                case "vector2":
                    mat.SetVector(name, ParseVector2(value));
                    break;
                case "v3":
                case "vec3":
                case "vector3":
                    mat.SetVector(name, ParseVector3(value));
                    break;
                case "v4":
                case "vec4":
                case "vector4":
                    mat.SetVector(name, ParseVector4(value));
                    break;
            }
        }
        else
        {
            Log.Warning("Material {0} missing {1}",
                mat.name, name);
        }
    }

    object GetMatProperty(Material mat, string type, string name)
    {
        if (mat.HasProperty(name))
        {
            switch (type)
            {
                case "f":
                case "float":
                    return mat.GetFloat(name);
                case "v2":
                case "vec2":
                case "vector2":
                case "v3":
                case "vec3":
                case "vector3":
                case "v4":
                case "vec4":
                case "vector4":
                    return mat.GetVector(name);
                default:
                    return $"Unknown type {type}";
            }
        }
        return $"missing {name}";
    }

    public float GetValue(MicroSplatPropData prop, int textureIndex, MicroSplatPropData.PerTexFloat channel)
    {
        int y = (int)((double)channel / 4.0);
        int channel1 = Mathf.RoundToInt((int)channel - y * 4);
        // Mathf.RoundToInt((float)(((double)(y) - (double)y) * 4.0));
        // Log.Out("Getting value {0} -> {1}[{2}]", (int)channel, y, channel1);
        return prop.GetValue(textureIndex, y)[channel1];
    }

    void DumpShaderConfig(Material mat)
    {
        if (mat.HasTexture("_NoiseHeight")) Log.Out("NoiseHeight: {0}", mat.GetTexture("_NoiseHeight"));
        if (mat.HasTexture("_DetailNoise")) Log.Out("DetailNoise: {0}", mat.GetTexture("_DetailNoise"));
        if (mat.HasTexture("_DistanceNoise")) Log.Out("DistanceNoise: {0}", mat.GetTexture("_DistanceNoise"));
        if (mat.HasTexture("_NormalNoise")) Log.Out("NormalNoise: {0}", mat.GetTexture("_NormalNoise"));
        if (mat.HasTexture("_NormalNoise2")) Log.Out("NormalNoise2: {0}", mat.GetTexture("_NormalNoise2"));
        if (mat.HasTexture("_NormalNoise3")) Log.Out("NormalNoise3: {0}", mat.GetTexture("_NormalNoise3"));
        if (mat.HasTexture("_TexDecalsAlbedo")) Log.Out("TexDecalsAlbedo: {0}", mat.GetTexture("_TexDecalsAlbedo"));
        if (mat.HasTexture("_DecalNormalSAO")) Log.Out("DecalNormalSAO: {0}", mat.GetTexture("_DecalNormalSAO"));
        if (mat.HasTexture("_DecalEmisMetal")) Log.Out("DecalEmisMetal: {0}", mat.GetTexture("_DecalEmisMetal"));
        if (mat.HasVector("_WorldHeightRange")) Log.Out("WorldHeightRange: {0}", mat.GetVector("_WorldHeightRange"));
        if (mat.HasVector("_NoiseHeightData")) Log.Out("NoiseHeightData: {0}", mat.GetVector("_NoiseHeightData"));
        if (mat.HasFloat("_DistanceResampleAlbedoStrength")) Log.Out("DistanceResampleAlbedoStrength: {0}", mat.GetFloat("_DistanceResampleAlbedoStrength"));
        if (mat.HasFloat("_DistanceResampleNormalStrength")) Log.Out("DistanceResampleNormalStrength: {0}", mat.GetFloat("_DistanceResampleNormalStrength"));
        if (mat.HasFloat("_DistanceResampleMaterialStrength")) Log.Out("DistanceResampleMaterialStrength: {0}", mat.GetFloat("_DistanceResampleMaterialStrength"));
        if (mat.HasVector("_NormalNoiseScaleStrength")) Log.Out("NormalNoiseScaleStrength: {0}", mat.GetVector("_NormalNoiseScaleStrength"));
        if (mat.HasVector("_NormalNoiseScaleStrength2")) Log.Out("NormalNoiseScaleStrength2: {0}", mat.GetVector("_NormalNoiseScaleStrength2"));
        if (mat.HasVector("_NormalNoiseScaleStrength3")) Log.Out("NormalNoiseScaleStrength3: {0}", mat.GetVector("_NormalNoiseScaleStrength3"));
        if (mat.HasVector("_DetailNoiseScaleStrengthFade")) Log.Out("DetailNoiseScaleStrengthFade: {0}", mat.GetVector("_DetailNoiseScaleStrengthFade"));
        if (mat.HasVector("_DistanceNoiseScaleStrengthFade")) Log.Out("DistanceNoiseScaleStrengthFade: {0}", mat.GetVector("_DistanceNoiseScaleStrengthFade"));
        if (mat.HasVector("_ResampleDistanceParams")) Log.Out("ResampleDistanceParams: {0}", mat.GetVector("_ResampleDistanceParams"));
        if (mat.HasVector("_ResampleDistanceNoise")) Log.Out("ResampleDistanceNoise: {0}", mat.GetVector("_ResampleDistanceNoise"));
        if (mat.HasFloat("_TriplanarContrast")) Log.Out("TriplanarContrast: {0}", mat.GetFloat("_TriplanarContrast"));
        if (mat.HasVector("_TriplanarUVScale")) Log.Out("TriplanarUVScale: {0}", mat.GetVector("_TriplanarUVScale"));
        if (mat.HasFloat("_DecalsOpacity")) Log.Out("DecalsOpacity: {0}", mat.GetFloat("_DecalsOpacity"));
        if (mat.HasFloat("_DecalsHeightBlend")) Log.Out("DecalsHeightBlend: {0}", mat.GetFloat("_DecalsHeightBlend"));
        if (mat.HasFloat("_TessPhongBias")) Log.Out("TessPhongBias: {0}", mat.GetFloat("_TessPhongBias"));
        if (mat.HasFloat("_TessRecalcNormals")) Log.Out("TessRecalcNormals: {0}", mat.GetFloat("_TessRecalcNormals"));
        if (mat.HasVector("_TessParams2")) Log.Out("TessParams2: {0}", mat.GetVector("_TessParams2"));
        // if (mat.HasVector("_TessParams1")) Log.Out("TessParams1: {0}", mat.GetVector("_TessParams1"));
    }

    private static string CleanList(object val)
    {
        if (val == null) return "";
        var str = val.ToString();
        if (str.Length == 0) return "";
        if (str[str.Length - 1] == ')')
            str = str.Remove(str.Length - 1, 1);
        if (str[0] == '(') str = str.Remove(0, 1);
        return str;
    }

    private static bool IsEnabled = true;

    private static void SetMaxTextureTier(MeshDescription mesh, string value)
    {
        #if DEBUG
        if (!int.TryParse(value, out int tier) || tier < 24 || tier > 88 || tier % 4 != 0)
        {
            Log.Warning("Usage: msplat maxtex <24-88, in steps of 4>");
            return;
        }

        for (int i = 24; i <= 88; i += 4)
        {
            string keyword = "_MAX" + i + "TEXTURES";
            mesh.material.DisableKeyword(keyword);
            mesh.materialDistant.DisableKeyword(keyword);
        }

        string selected = "_MAX" + tier + "TEXTURES";
        mesh.material.EnableKeyword(selected);
        mesh.materialDistant.EnableKeyword(selected);
        Log.Warning("Requested {0} for both terrain materials. The shader bundle must contain this variant; lower tiers may render incorrectly.", selected);
        #else
        Log.Warning("Texture tier selection is only available in debug builds with a development shader bundle");
        #endif
    }

    private static bool HandleTerrainModeKeyword(MeshDescription mesh, string command, string keyword)
    {
        if (command != "kwdon" && command != "kwdoff" && command != "kwdtgl")
            return false;

        #if !DEBUG
        if (keyword.StartsWith("_MAX", StringComparison.OrdinalIgnoreCase) &&
            keyword.EndsWith("TEXTURES", StringComparison.OrdinalIgnoreCase))
        {
            Log.Warning("Texture tier keywords are not available in release shaders");
            return true;
        }
        #endif
        if (string.Equals(keyword, "_OPTIMIZE_SPARSE_VERTEX7D2D", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(keyword, "_OPTIMIZE_ZERO_BIOME7D2D", StringComparison.OrdinalIgnoreCase))
        {
            Log.Warning("The experimental terrain optimization keywords are no longer available");
            return true;
        }

        bool packed = string.Equals(keyword, "_PACKED_VERTEX7D2D", StringComparison.OrdinalIgnoreCase);
        bool sparse = string.Equals(keyword, "_SPARSE_VERTEX7D2D", StringComparison.OrdinalIgnoreCase);
        if (!packed && !sparse)
        {
            if ((GameOptions.UsesTerrainVariantModes(mesh.material) ||
                 GameOptions.UsesTerrainVariantModes(mesh.materialDistant)) &&
                (string.Equals(keyword, "_VERTEX7D2D", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(keyword, "_DISTANT7D2D", StringComparison.OrdinalIgnoreCase)))
            {
                Log.Warning("Terrain shader modes are selected through the packed and sparse keywords");
                return true;
            }
            return false;
        }

        #if !DEBUG
        Log.Warning("Release shaders always use sparse near terrain and distant terrain");
        return true;
        #else
        int mode = GameOptions.GetPackedVertexMode(mesh.material);
        bool enabled = packed ? mode != 0 : mode == 2;
        bool enable = command == "kwdon" || (command == "kwdtgl" && !enabled);
        int requested = packed ? (enable ? Math.Max(mode, 1) : 0)
            : (enable ? 2 : (mode == 2 ? 1 : mode));
        if (OcbMicroSplat.Config.RequiresPackedSparse && requested != 2)
        {
            Log.Warning("Cannot disable {0}: this world requires packed sparse terrain", keyword);
            return true;
        }
        GameOptions.SetPackedVertexMode(mesh, requested);
        return true;
        #endif
    }

    public override void Execute(List<string> _params, CommandSenderInfo _senderInfo)
    {

        if (GameManager.IsDedicatedServer) return; // Nothing to do here
        if (MeshDescription.meshes.Length < MeshDescription.MESH_TERRAIN) return;
        var mesh = MeshDescription.meshes[MeshDescription.MESH_TERRAIN];

        if (_params.Count == 1)
            switch (_params[0])
            {
                case "dump":
                    Log.Out("Dumping all microsplat textures");
                    var watch = new Stopwatch();
                    watch.Start();
                    MicroSplatDump.DumpSplatMaps();
                    MicroSplatDump.DumpMicroSplat();
                    MicroSplatDump.DumpOldTerrain();
                    watch.Stop();
                    Log.Out("Export took {0} seconds",
                        watch.ElapsedMilliseconds / 1000f);
                    return;
                case "dumpdecals":
                    var path = "exports/decals";
                    var rv = System.IO.Directory.CreateDirectory(path);
                    Log.Out("Exporting to {0}", rv.FullName);
                    OcbTextureDumper.DumpTexure(string.Format("{0}/decals.splat.png", path), OcbMicroSplatDecals.decalsTexture);
                    return;
                case "heightanalyze":
                    MicroSplatDump.HeightAnalyize();
                    return;
                case "shader":
                    Log.Out("Inspect shader {0}",
                        mesh.material.shader);
                    DumpShaderConfig(mesh.material);
                    return;
                case "maxtex":
                    #if DEBUG
                    Log.Warning("Usage: msplat maxtex <24-88, in steps of 4>");
                    #else
                    Log.Warning("Texture tier selection is only available in debug builds with a development shader bundle");
                    #endif
                    return;
                case "layers":
                    if (VoxelMeshTerrain.msProcData is MicroSplatProceduralTextureConfig cfg)
                    {
                        for (int i = 0; i < cfg.layers.Count; i++)
                        {
                            var layer = cfg.layers[i];
                            Log.Out("Layer {0} => Biome #{1}, texture #{2}", i,
                                MicroSplatBiomeColor.GetBiomeIndex(layer.biomeWeights),
                                layer.textureIndex);
                        }
                    }
                    return;
                case "toggle":
                    if (IsEnabled)
                    {
                        _params[0] = "off";
                        Execute(_params, _senderInfo);
                        IsEnabled = false;
                    }
                    else
                    {
                        _params[0] = "on";
                        Execute(_params, _senderInfo);
                        IsEnabled = true;
                    }
                    return;
                case "off":
                    VoxelMeshTerrain.InitMicroSplat();
                    string textureAtlasClass = mesh.TextureAtlasClass;
                    Type type = Type.GetType(textureAtlasClass + ",Assembly-CSharp");
                    TextureAtlas instance = (TextureAtlas)Activator.CreateInstance(type);
                    var meshDescCol = WorldStaticData.meshDescCol;
                    instance.LoadTextureAtlas(MeshDescription.MESH_TERRAIN, meshDescCol, true);
                    mesh.Init(MeshDescription.MESH_TERRAIN, instance);
                    LoadManager.AddressableRequestTask<Material> assetRequestTask = LoadManager.
                        LoadAssetFromAddressables<Material>("TerrainTextures",
                        "Microsplat/MicroSplatTerrainInGame.mat", _loadSync: true);
                    var material = UnityEngine.Object.Instantiate(assetRequestTask.Asset);
                    mesh.materials[0].shader = material.shader;
                    mesh.materials[0].name = "Near Terrain";
                    mesh.materials[0].SetFloat("_ShaderMode", 2f);
                    mesh.materialDistant.shader = material.shader;
                    mesh.materialDistant.SetFloat("_ShaderMode", 1f);
                    mesh.materialDistant.name = "Distant Terrain";
                    mesh.ReloadTextureArrays(true);
                    assetRequestTask.Release();
                    return;
                case "on":
                    OcbMicroSplat.Config.TerrainShaderConfig.LoadTerrainShaders(mesh);
                    var data = VoxelMeshTerrain.msProcData;
                    var curveTex = data.GetCurveTexture();
                    var paramTex = data.GetParamTexture();
                    VoxelMeshTerrain.msProcCurveTex = curveTex;
                    VoxelMeshTerrain.msProcParamTex = paramTex;
                    mesh.material.SetTexture("_ProcTexCurves", curveTex);
                    mesh.material.SetTexture("_ProcTexParams", paramTex);
                    mesh.materialDistant.SetTexture("_ProcTexCurves", curveTex);
                    mesh.materialDistant.SetTexture("_ProcTexParams", paramTex);
                    OcbMicroSplat.Config.TerrainShaderConfig.WorldChanged(mesh);
                    return;
            }

        if (_params.Count == 2)
        {
            if (HandleTerrainModeKeyword(mesh, _params[0], _params[1]))
                return;
            switch (_params[0])
            {
                case "maxtex":
                    SetMaxTextureTier(mesh, _params[1]);
                    return;
                case "prop":
                    var slot = int.Parse(_params[1]);

                    MicroSplatPropData prop = VoxelMeshTerrain.msPropData;
                    foreach (PerTexFloat channel in Enum.GetValues(typeof(MicroSplatPropData.PerTexFloat)))
                    {
                        Log.Out(" {0} => {1}", channel, GetValue(prop, slot, channel));
                    }
                    return;
                case "layer":
                    var idx = int.Parse(_params[1]);
                    var data = VoxelMeshTerrain.msProcData;
                    var layer = data.layers[idx];
                    Log.Out("<property name=\"weight\" value=\"{0}\"/>", layer.weight);
                    Log.Out("<property name=\"biome-mask-color\" value=\"{0}\"/>", CleanList(layer.biomeWeights));
                    // Log.Out("<property name=\"biome-weights-b\" value=\"{0}\"/>", CleanList(layer.biomeWeights2));
                    Log.Out("<property name=\"noise-active\" value=\"{0}\"/>", layer.noiseActive);
                    Log.Out("<property name=\"noise-frequency\" value=\"{0}\"/>", layer.noiseFrequency);
                    Log.Out("<property name=\"noise-offset\" value=\"{0}\"/>", layer.noiseOffset);
                    Log.Out("<property name=\"noise-range\" value=\"{0}\"/>", CleanList(layer.noiseRange));
                    Log.Out("<property name=\"microsplat-index\" value=\"{0}\"/>", layer.textureIndex);
                    Log.Out("<property name=\"slope-active\" value=\"{0}\"/>", layer.slopeActive);
                    Log.Out("<property name=\"slope-curve-mode\" value=\"{0}\"/>", layer.slopeCurveMode);
                    if (layer.slopeCurve?.length >= 0)
                    {
                        Log.Out("<slope-keyframes>");
                        foreach (var frame in layer.slopeCurve.keys)
                            Log.Out("  <keyframe time=\"{0}\" value=\"{1}\" inTangent=\"{2}\" outTangent=\"{3}\" inWeight=\"{4}\" outWeight=\"{5}\" weightedMode=\"{6}\" />",
                                frame.time, frame.value, frame.inTangent, frame.outTangent, frame.inWeight, frame.outWeight, frame.weightedMode);
                        Log.Out("</slope-keyframes>");
                    }
                    Log.Out("<property name=\"height-active\" value=\"{0}\"/>", layer.heightActive);
                    Log.Out("<property name=\"height-curve-mode\" value=\"{0}\"/>", layer.heightCurveMode);
                    if (layer.heightCurve?.length >= 0)
                    {
                        Log.Out("<height-keyframes>");
                        foreach (var frame in layer.heightCurve.keys)
                            Log.Out("  <keyframe time=\"{0}\" value=\"{1}\" inTangent=\"{2}\" outTangent=\"{3}\" inWeight=\"{4}\" outWeight=\"{5}\" weightedMode=\"{6}\" />",
                                frame.time, frame.value, frame.inTangent, frame.outTangent, frame.inWeight, frame.outWeight, frame.weightedMode);
                        Log.Out("</height-keyframes>");
                    }
                    Log.Out("<property name=\"erosion-active\" value=\"{0}\"/>", layer.erosionMapActive);
                    Log.Out("<property name=\"erosion-curve-mode\" value=\"{0}\"/>", layer.erosionCurveMode);
                    Log.Out("<property name=\"cavity-active\" value=\"{0}\"/>", layer.cavityMapActive);
                    Log.Out("<property name=\"cavity-curve-mode\" value=\"{0}\"/>", layer.cavityCurveMode);
                    return;
                case "kwdon":
                    mesh.material.EnableKeyword(_params[1]);
                    mesh.materialDistant.EnableKeyword(_params[1]);
                    return;
                case "kwdoff":
                    mesh.material.DisableKeyword(_params[1]);
                    mesh.materialDistant.DisableKeyword(_params[1]);
                    return;
            }
        }

        if (_params.Count == 3)
            switch (_params[0])
            {
                case "prop":
                    MicroSplatPropData prop = VoxelMeshTerrain.msPropData;
                    for (int i = 0; i < MicroSplatXmlConfig.MaxTextureCount; i += 1)
                    {
                        prop.SetValue(i, (PerTexFloat)int.Parse(_params[1]), float.Parse(_params[2]));
                    }
                    var tex = prop.GetTexture();
                    mesh.material.SetTexture("_PerTexProps", tex);
                    mesh.materialDistant.SetTexture("_PerTexProps", tex);
                    return;
                case "get":
                    Log.Out("Showing current value of {0}", _params[0]);
                    Log.Out(" details: {0}", GetMatProperty(mesh.material, _params[1], _params[2]));
                    Log.Out(" distant: {0}", GetMatProperty(mesh.material, _params[1], _params[2]));
                    return;
                case "splat0":
                    int channel = int.Parse(_params[1]);
                    int value = int.Parse(_params[2]);
                    string levelName = GamePrefs.GetString(EnumGamePrefs.GameWorld)?.Trim();
                    var worldPath = PathAbstractions.WorldsSearchPaths.GetLocation(levelName);
                    Texture2D splat3 = TextureUtils.LoadTexture(worldPath.FullPath + "/splat3_processed.png");
                    if (value >= 0)
                    {
                        var pixels = splat3.GetPixels();
                        for (int i = 0; i < pixels.Length; i++)
                        {
                            pixels[i][channel] = value;
                        }
                        splat3.SetPixels(pixels);
                        splat3.Apply(true, false);
                    }
                    mesh.materialDistant.SetTexture("_CustomControl0", splat3);
                    mesh.material.SetTexture("_CustomControl0", splat3);
                    return;
            }
        if (_params.Count == 4)
            switch (_params[0])
            {
                case "set":
                    // E.g. set v4 _SnowDistanceResampleScaleStrengthFade 1,2,3,4
                    SetMatProperty(mesh.material, _params[1], _params[2], _params[3]);
                    SetMatProperty(mesh.materialDistant, _params[1], _params[2], _params[3]);
                    return;
                case "layer":
                    var idx = int.Parse(_params[1]);
                    var data = VoxelMeshTerrain.msProcData;
                    var layer = data.layers[idx];
                    switch (_params[2])
                    {
                        case "weight": layer.weight = float.Parse(_params[3]); break;
                        case "noise-active": layer.noiseActive = bool.Parse(_params[3]); break;
                        case "noise-frequency": layer.noiseFrequency = float.Parse(_params[3]); break;
                        case "noise-offset": layer.noiseOffset = float.Parse(_params[3]); break;
                        case "noise-range": layer.noiseRange = StringParsers.ParseVector2(_params[3]); break;
                        case "height-active": layer.heightActive = bool.Parse(_params[3]); break;
                        case "slope-active": layer.slopeActive = bool.Parse(_params[3]); break;
                        case "erosion-active": layer.erosionMapActive = bool.Parse(_params[3]); break;
                        case "cavity-active": layer.cavityMapActive = bool.Parse(_params[3]); break;
                        case "height-curve-mode": layer.heightCurveMode = EnumUtils.Parse(_params[3],
                            MicroSplatProceduralTextureConfig.Layer.CurveMode.Curve); break;
                        case "slope-curve-mode": layer.slopeCurveMode = EnumUtils.Parse(_params[3],
                            MicroSplatProceduralTextureConfig.Layer.CurveMode.Curve); break;
                        case "erosion-curve-mode": layer.erosionCurveMode = EnumUtils.Parse(_params[3],
                            MicroSplatProceduralTextureConfig.Layer.CurveMode.Curve); break;
                        case "cavity-curve-mode": layer.cavityCurveMode = EnumUtils.Parse(_params[3],
                            MicroSplatProceduralTextureConfig.Layer.CurveMode.Curve); break;
                        case "microsplat-index": layer.textureIndex = int.Parse(_params[3]); break;
                        case "biome-mask-color": Log.Error("biome-mask-color no longer supported, use biome-index instead"); break;
                        case "biome-index":
                            int index = int.Parse(_params[3]);
                            layer.biomeWeights = MicroSplatBiomeColor.BiomeColMap[index];
                            layer.biomeWeights2 = Color.clear;
                        break;
                        // case "biome-weights-b": layer.biomeWeights2 = ParseVector4(_params[3]); break;
                        case "slope-keyframes": layer.slopeCurve = ParseAnimationKeys(_params[3]); break;
                        case "height-keyframes": layer.heightCurve = ParseAnimationKeys(_params[3]); break;
                        case "erosion-keyframes": layer.erosionMapCurve = ParseAnimationKeys(_params[3]); break;
                        case "cavity-keyframes": layer.cavityMapCurve = ParseAnimationKeys(_params[3]); break;
                        default: Log.Warning("Unknown param " + _params[2]); break;
                    }
                    var curveTex = data.GetCurveTexture();
                    var paramTex = data.GetParamTexture();
                    //MicroSplatBiome._msProcCurveTex = curveTex;
                    //MicroSplatBiome._msProcParamTex = paramTex;
                    VoxelMeshTerrain.msProcCurveTex = curveTex;
                    VoxelMeshTerrain.msProcParamTex = paramTex;
                    mesh.material.SetTexture("_ProcTexCurves", curveTex);
                    mesh.material.SetTexture("_ProcTexParams", paramTex);
                    mesh.materialDistant.SetTexture("_ProcTexCurves", curveTex);
                    mesh.materialDistant.SetTexture("_ProcTexParams", paramTex);
                    // DynamicMeshManager.Instance.RefreshAll();
                    // mesh.ReloadTextureArrays(true);
                    return;
            }

        // If not returned by now we have not done
        Log.Warning("Invalid `microsplat` command");

    }

}
