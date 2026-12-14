using HarmonyLib;
using System.Reflection;
using UnityEngine;

public class TessellationOption
{

    // Must be called by mod init too
    // Since our patch is too late for early init
    public static void ApplyTerrainOptions()
    {
        if (GameManager.IsDedicatedServer) return; // Nothing to do here
        if (MeshDescription.meshes.Length < MeshDescription.MESH_TERRAIN) return;
        var mesh = MeshDescription.meshes[MeshDescription.MESH_TERRAIN];
        // Set tessellation options according to game settings
        float edgeLength;
        float tessFactor;
        switch (PlayerPrefs.GetInt("TerrainTessellation"))
        {
            case 1: // Lowest
                edgeLength = 128.0f;
                tessFactor = 2.0f;
                break;
            case 2: // Low
                edgeLength = 96.0f;
                tessFactor = 2.666667f;
                break;
            case 3: // Medium
                edgeLength = 64.0f;
                tessFactor = 4.0f;
                break;
            case 4: // High
                edgeLength = 32.0f;
                tessFactor = 8.0f;
                break;
            case 5: // Ultra
                edgeLength = 16.0f;
                tessFactor = 16.0f;
                break;
            case 6: // Ultra+
                edgeLength = 8.0f;
                tessFactor = 32.0f;
                break;
            default:
                edgeLength = 256.0f;
                tessFactor = 1.0f;
                break;
        }
        SetTessellation(mesh.material, edgeLength, tessFactor);
        SetTessellation(mesh.materialDistant, edgeLength, tessFactor);
    }

    static void SetTessellation(Material material, float edgeLength, float tessFactor)
    {
        if (material == null) return;
        if (material.HasProperty("_Tess")) material.SetFloat("_Tess", edgeLength);
        if (material.HasProperty("_Phong")) material.SetFloat("_Phong", 0.725f);
        if (material.HasProperty("_TessParams1"))
        {
            Vector4 parameters = material.GetVector("_TessParams1");
            parameters.x = tessFactor;
            material.SetVector("_TessParams1", parameters);
        }
        if (material.HasProperty("_TessPhongBias"))
            material.SetFloat("_TessPhongBias", 0.725f);
    }

    // Our combo box (should only even have one)
    static XUiC_ComboBoxList<string> comboTessOpt = null;

    // Hook our new combo box into the ui workflow
    [HarmonyPatch(typeof(XUiC_OptionsVideo), "Init")]
    public class XUiC_OptionsVideo_Init
    {
        // The original handler (use reflection for protected)
        static readonly MethodInfo handler = AccessTools.Method(
            typeof(XUiC_OptionsVideo), "AnyPresetValueChanged");

        static void Prefix(XUiC_OptionsVideo __instance)
        {
            // The UI element with our combo box
            comboTessOpt = __instance
                .GetChildById("TerrainTessellation")
                .GetChildByType<XUiC_ComboBoxList<string>>();
            // Hook into event to invoke the regular UI handler
            comboTessOpt.OnValueChangedGeneric += (XUiController sender) => {
                handler.Invoke(__instance, new object[] { sender });
            };

        }
    }

    // Patch into function when apply is hit on the UI
    [HarmonyPatch(typeof(XUiC_OptionsVideo), "applyChanges")]
    public class XUiC_OptionsVideo_applyChanges
    {
        static void Prefix(XUiC_OptionsVideo __instance)
        {
            PlayerPrefs.SetInt("TerrainTessellation", comboTessOpt.SelectedIndex);
        }
    }

    // Patch into function when video settings UI is loaded
    [HarmonyPatch(typeof(XUiC_OptionsVideo), "updateGraphicOptions")]
    public class XUiC_OptionsVideo_updateGraphicOptions
    {
        static void Prefix(XUiC_OptionsVideo __instance)
        {
            comboTessOpt.SelectedIndex = PlayerPrefs.GetInt("TerrainTessellation");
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
        }
    }
    
}
