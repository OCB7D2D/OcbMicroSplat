using HarmonyLib;
using System.Reflection;
using UnityEngine;

public class GameOptions
{

    // Our combo box (should only even have one)
    // static XUiC_ComboBoxList<string> comboTessOpt = null;
    // static XUiC_ComboBoxList<string> comboAntiTileOpt = null;
    // static XUiC_ComboBoxBool comboParallaxOpt = null;
    // static XUiC_ComboBoxBool comboParallaxOpt = null;

    static void DisableKeyword(MeshDescription mesh, string keyword)
    {
        mesh.material.DisableKeyword(keyword);
        mesh.materialDistant.DisableKeyword(keyword);
    }

    static void EnableKeyword(MeshDescription mesh, string keyword)
    {
        mesh.material.EnableKeyword(keyword);
        mesh.materialDistant.EnableKeyword(keyword);
    }

    public static bool UsesTerrainVariantModes(Material material)
        => material.HasProperty("_TerrainVariantModes");

    public static int GetPackedVertexMode(Material material)
    {
        if (material.IsKeywordEnabled("_SPARSE_VERTEX7D2D") &&
            (UsesTerrainVariantModes(material) || material.IsKeywordEnabled("_PACKED_VERTEX7D2D")))
            return 2;
        return material.IsKeywordEnabled("_PACKED_VERTEX7D2D") ? 1 : 0;
    }

    private static void SetTerrainVariant(Material material, bool distant, int mode)
    {
        if (UsesTerrainVariantModes(material))
        {
            material.DisableKeyword("_VERTEX7D2D");
            material.DisableKeyword("_DISTANT7D2D");
            material.DisableKeyword("_PACKED_VERTEX7D2D");
            material.DisableKeyword("_SPARSE_VERTEX7D2D");
            material.EnableKeyword(distant ? "_DISTANT7D2D" :
                mode == 0 ? "_VERTEX7D2D" :
                mode == 1 ? "_PACKED_VERTEX7D2D" : "_SPARSE_VERTEX7D2D");
        }
        else
        {
            material.EnableKeyword(distant ? "_DISTANT7D2D" : "_VERTEX7D2D");
            if (mode == 0) material.DisableKeyword("_PACKED_VERTEX7D2D");
            else material.EnableKeyword("_PACKED_VERTEX7D2D");
            if (mode < 2) material.DisableKeyword("_SPARSE_VERTEX7D2D");
            else material.EnableKeyword("_SPARSE_VERTEX7D2D");
        }
    }

    public static void SetPackedVertexMode(MeshDescription mesh, int mode)
    {
        #if DEBUG
        if (mode != 0 && mode != 1) mode = 2;
        #else
        mode = 2;
        #endif
        SetTerrainVariant(mesh.material, false, mode);
        SetTerrainVariant(mesh.materialDistant, true, mode);
    }

    static void SetFloat(MeshDescription mesh, string name, float value)
    {
        mesh.material.SetFloat(name, value);
        mesh.materialDistant.SetFloat(name, value);
    }

    static void SetVector(MeshDescription mesh, string name, Vector4 value)
    {
        mesh.material.SetVector(name, value);
        mesh.materialDistant.SetVector(name, value);
    }

    static void SetTexture(MeshDescription mesh, string name, Texture value)
    {
        mesh.material.SetTexture(name, value);
        mesh.materialDistant.SetTexture(name, value);
    }

    // Must be called by mod init too
    // Since our patch is too late for early init
    public static void ApplyTerrainOptions()
    {
        if (GameManager.IsDedicatedServer) return; // Nothing to do here
        if (MeshDescription.meshes.Length < MeshDescription.MESH_TERRAIN) return;
        var mesh = MeshDescription.meshes[MeshDescription.MESH_TERRAIN];
        // Setup the two different material types
        MicroSplatShader.UpdateShaderQuality(mesh.material);
        MicroSplatShader.UpdateShaderQuality(mesh.materialDistant);
        // Disable all resampling keywords first
        DisableKeyword(mesh, "_QR_LOW");
        DisableKeyword(mesh, "_QR_MED");
        DisableKeyword(mesh, "_QR_HIGH");
        // DisableKeyword(mesh, "_QR_ULTRA");
        // Now enable exactly one of the set again
        switch (PlayerPrefs.GetInt("TerrainAntiTiling"))
        {
            case 1: EnableKeyword(mesh, "_QR_LOW"); break;
            case 2: EnableKeyword(mesh, "_QR_MED"); break;
            case 3: EnableKeyword(mesh, "_QR_HIGH"); break;
            // case 4: EnableKeyword(mesh, "_QR_ULTRA"); break;
        }

        #if DEBUG
        int packedVertex = PlayerPrefs.GetInt("TerrainPackedVertex");
        if (OcbMicroSplat.Config.RequiresPackedSparse && packedVertex < 2)
        {
            Log.Warning("World uses {0} texture slots; packed sparse terrain is required above {1}",
                OcbMicroSplat.Config.TextureCount, MicroSplatXmlConfig.MaxDenseTextureCount);
            packedVertex = 2;
        }
        SetPackedVertexMode(mesh, packedVertex);
        #else
        SetPackedVertexMode(mesh, 2);
        #endif

        /*
        switch (PlayerPrefs.GetInt("TerrainParallax"))
        {
            case 0: // Off
                // Log.Out("Disable Parallax 0");
                mesh.material.DisableKeyword("_RESAMPLECLUSTERS");
                mesh.materialDistant.DisableKeyword("_RESAMPLECLUSTERS");
                break;
            case 1: // On
                // Log.Out("Enable Parallax 0");
                mesh.material.EnableKeyword("_RESAMPLECLUSTERS");
                mesh.materialDistant.EnableKeyword("_RESAMPLECLUSTERS");
                break;
        }
        */
        // Set tessellation options according to game settings
        switch (PlayerPrefs.GetInt("TerrainTessellation"))
        {
            // _Tess = edgeLength
            case 1: // Lowest
                SetFloat(mesh, "_Tess", 128.0f);
                // tess, mipBias, fade dist min, max
                SetVector(mesh, "_TessParams1", new Vector4(3, 5, 15, 20));
                break;
            case 2: // Low
                SetFloat(mesh, "_Tess", 96.0f);
                // tess, mipBias, fade dist min, max
                SetVector(mesh, "_TessParams1", new Vector4(4, 5, 16, 20));
                break;
            case 3: // Medium
                SetFloat(mesh, "_Tess", 64.0f);
                // tess, mipBias, fade dist min, max
                SetVector(mesh, "_TessParams1", new Vector4(5, 5, 17, 20));
                break;
            case 4: // High
                SetFloat(mesh, "_Tess", 32.0f);
                // tess, mipBias, fade dist min, max
                SetVector(mesh, "_TessParams1", new Vector4(6, 4, 18, 22));
                break;
            case 5: // Ultra
                SetFloat(mesh, "_Tess", 16.0f);
                // tess, mipBias, fade dist min, max
                SetVector(mesh, "_TessParams1", new Vector4(8, 4, 19, 24));
                break;
            case 6: // Ultra+
                SetFloat(mesh, "_Tess", 8.0f);
                // tess, mipBias, fade dist min, max
                SetVector(mesh, "_TessParams1", new Vector4(10, 4, 22, 28));
                break;
            default:
                SetFloat(mesh, "_Tess", 256.0f);
                // tess, mipBias, fade dist min, max
                SetVector(mesh, "_TessParams1", new Vector4(5, 5, 17, 20));
                break;
        }

        // _Phong = move to bary-center
        SetFloat(mesh, "_Phong", 0.725f);

        // Set decals splatmap to our dynamic render texture
        SetTexture(mesh, "_DecalSplat", OcbMicroSplatDecals.decalsTexture);

    }

    // Hook our new combo box into the ui workflow
    [HarmonyPatch(typeof(XUiC_OptionsVideo), "Init")]
    public class XUiC_OptionsVideo_Init
    {
        static void Postfix(XUiC_OptionsVideo __instance)
        {
            WireCustomCombo(__instance, "TerrainTessellation");
            WireCustomCombo(__instance, "TerrainAntiTiling");
            #if DEBUG
            WireCustomCombo(__instance, "TerrainPackedVertex");
            #else
            var packedOption = __instance.GetChildById("OptionTerrainPackedVertex");
            if (packedOption != null && packedOption.ViewComponent != null)
                packedOption.ViewComponent.IsVisible = false;
            else
                Log.Warning("[MicroSplat] video option 'OptionTerrainPackedVertex' not found");
            #endif
        }
        static void WireCustomCombo(XUiC_OptionsVideo view, string key)
        {
            if (!(view.GetChildById("Option" + key) is XUiC_OptionEntryCustom entry))
            {
                Log.Warning("[MicroSplat] video option 'Option " + key + "' not found (XUi patch missing?)");
                return;
            }
            XUiC_ComboBoxList<string> combo = entry.GetChildByType<XUiC_ComboBoxList<string>>();
            if (combo == null)
            {
                Log.Warning("[MicroSplat] combobox for '" + key + "' not found");
                return;
            }
            // Open  stored value into the combo
            entry.GetSettingValue = () => combo.SelectedIndex = Mathf.Clamp(PlayerPrefs.GetInt(key, 0), 0, Mathf.Max(0, combo.Elements.Count - 1));
            // Save and apply the selected index
            entry.ApplyChanges = _ => PlayerPrefs.SetInt(key, combo.SelectedIndex);
            // Sets "*" changed marker next to the label
            entry.IsChangedDelegate = () => combo.SelectedIndex != PlayerPrefs.GetInt(key, 0);
        }
    }

    // Patch into function when options are applied to materials
    [HarmonyPatch(typeof(GameOptionsManager), "ApplyTerrainOptions")]
    public class GameOptionsManager_ApplyTerrainOptions
    {
        static void Postfix()
        {
            ApplyTerrainOptions();
        }
    }

    // Patch into function when video settings are set to defaults
    [HarmonyPatch(typeof(GameOptionsManager), "SetGraphicsQuality")]
    public class GameOptionsManager_SetGraphicsQuality
    {
        static void Postfix()
        {
            switch (GamePrefs.GetInt(EnumGamePrefs.OptionsGfxQualityPreset))
            {
                case 1: PlayerPrefs.SetInt("TerrainTessellation", 1); break;
                case 2: PlayerPrefs.SetInt("TerrainTessellation", 2); break;
                case 3: PlayerPrefs.SetInt("TerrainTessellation", 3); break;
                case 4: PlayerPrefs.SetInt("TerrainTessellation", 4); break;
                default: PlayerPrefs.SetInt("TerrainTessellation", 0); break;
            }
            switch (GamePrefs.GetInt(EnumGamePrefs.OptionsGfxQualityPreset))
            {
                case 1: PlayerPrefs.SetInt("TerrainParallax", 1); break;
                case 2: PlayerPrefs.SetInt("TerrainParallax", 1); break;
                case 3: PlayerPrefs.SetInt("TerrainParallax", 2); break;
                case 4: PlayerPrefs.SetInt("TerrainParallax", 2); break;
                default: PlayerPrefs.SetInt("TerrainParallax", 1); break;
            }
        }
    }
    
}
