using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using UnityEngine;

public class MicroSplatVoxels
{

    // ####################################################################
    // ####################################################################

    public const int VoxelIndexOffset = 1024;
    public const int VoxelIndexOffsetEnd = 2048;
    public const int MaxVoxelConfigs = VoxelIndexOffsetEnd - VoxelIndexOffset;

    private sealed class AtlasSlot
    {
        public UVRectTiling UV;
        public Texture2D Diffuse;
        public Texture2D Normal;
        public Texture2D Specular;

        public bool Matches(TextureAtlasTerrain atlas, int index)
        {
            return index < atlas.uvMapping.Length && UV.Equals(atlas.uvMapping[index])
                && index < atlas.diffuse.Length && ReferenceEquals(Diffuse, atlas.diffuse[index])
                && index < atlas.normal.Length && ReferenceEquals(Normal, atlas.normal[index])
                && index < atlas.specular.Length && ReferenceEquals(Specular, atlas.specular[index]);
        }
    }

    private static readonly ConditionalWeakTable<TextureAtlasTerrain, Dictionary<int, AtlasSlot>> OwnedAtlasSlots
        = new ConditionalWeakTable<TextureAtlasTerrain, Dictionary<int, AtlasSlot>>();

    // ####################################################################
    // ####################################################################

    public readonly Dictionary<string, MicroSplatVoxel> Voxels
        = new Dictionary<string, MicroSplatVoxel>();

    public readonly List<MicroSplatVoxel> Voxel
        = new List<MicroSplatVoxel>();

    // ####################################################################
    // ####################################################################

    public MicroSplatVoxel GetOrCreateVoxelConfig(string name)
    {
        if (Voxels.TryGetValue(name, out MicroSplatVoxel voxel)) return voxel;
        Voxels.Add(name, voxel = new MicroSplatVoxel(name, Voxels.Count));
        Voxel.Add(voxel);
        return voxel;
    }

    // ####################################################################
    // ####################################################################

    public void Parse(XElement xml)
    {
        if (!xml.HasAttribute("name")) throw new Exception(
            $"Mandatory attribute `name` missing on {xml.Name}");
        string name = xml.GetAttribute("name");
        if (!Voxels.TryGetValue(name, out MicroSplatVoxel voxel))
        {
            #if DBGTRACE
            Log.Warning("Skipping voxel {0} (Unused)", name);
            #endif
        }
        else 
        {
            voxel.Parse(xml);
            #if DEBUG
            // Log.Warning("Patch voxel {0} (#{1})",
            //     name, voxel.GetTexId());
            #endif
        }
    }

    // ####################################################################
    // ####################################################################

    public void MarkVoxelTextures()
    {
        foreach (KeyValuePair<string, MicroSplatVoxel> voxel in Voxels)
        {
            foreach (KeyValuePair<string, float> kv in voxel.Value.textures)
            {
                var texture = OcbMicroSplat.Config.GetTextureConfig(kv.Key);
                Log.Out("  Mark Voxel Texture {0}", voxel.Key);
                if (texture != null) texture.RegisterVoxelUsage(voxel.Value); 
                else Log.Error("Couldn't find MicroSplat {0}", kv.Key);
            }
        }
    }

    // ####################################################################
    // ####################################################################

    public void Reset()
    {
        Voxels.Clear();
        Voxel.Clear();
    }

    // ####################################################################
    // ####################################################################

    public void PrepareAtlas(MeshDescription terrain)
    {
        if (terrain == null || !(terrain.textureAtlas is TextureAtlasTerrain atlas))
            throw new InvalidOperationException("Cannot initialize MicroSplat voxels: terrain atlas is unavailable");
        if (Voxels.Count > MaxVoxelConfigs)
            throw new InvalidOperationException($"MicroSplat supports at most {MaxVoxelConfigs} custom voxel configurations; found {Voxels.Count}");
        HarmonyMicroSplatVoxels.ValidateTerrainTextureIds(this);
        EnsureAtlasCapacity(atlas);
    }

    // Do the actual patching
    public void WorldChanged(MeshDescription terrain)
    {
        PrepareAtlas(terrain);
        var atlas = (TextureAtlasTerrain)terrain.textureAtlas;
        #if DEBUG
        Log.Out("=============================================");
        Log.Out($"Patch into old terrain texture atlas");
        Log.Out("=============================================");
        #endif
        // using (ResetQualitySettings reset = new ResetQualitySettings())
        foreach (var kvv in Voxels)
        {
            var voxel = kvv.Value;
            // Find single texture with most weight
            float maxWeight = float.MinValue;
            string texture = string.Empty;
            foreach (var kvt in voxel.textures)
            {
                if (maxWeight > kvt.Value) continue;
                maxWeight = kvt.Value;
                texture = kvt.Key;
            }
            // Skip this voxel if there is no best texture
            if (string.IsNullOrEmpty(texture)) continue;
            // Get old index to patch to and involved texture
            var idx = voxel.Index + VoxelIndexOffset;
            var cfg = OcbMicroSplat.Config.GetTextureConfig(texture);
            // Patch the different texture into the old atlas
            // This is idempotent, worst case texture isn't used
            Log.Out("- Patching texture {0} => {1} (voxel {3} id {2})", texture, cfg.SlotIdx, idx, voxel.Name);
            if (cfg.Diffuse != null) PatchVoxelTexture(cfg.Diffuse, ref atlas.diffuse[idx], voxel.Name);
            if (cfg.Normal != null) PatchVoxelTexture(cfg.Normal, ref atlas.normal[idx], voxel.Name);
            if (cfg.Specular != null) PatchVoxelTexture(cfg.Specular, ref atlas.specular[idx], voxel.Name);
            // Extend the UV map for e.g. falling blocks
            atlas.uvMapping[idx] = new UVRectTiling()
            {
                index = 0, bGlobalUV = true,
                blockW = 8, blockH = 8,
                uv = new Rect(34, 34, 247, 247),
                textureName = voxel.Name,
                // Not sure it's worth to customize this!?
                material = MaterialBlock.fromString("stone"),
                // Are these even used for this case
                color = new Color(1, 0, 1),
            };
            OwnedAtlasSlots.GetOrCreateValue(atlas)[idx] = new AtlasSlot
            {
                UV = atlas.uvMapping[idx],
                Diffuse = atlas.diffuse[idx],
                Normal = atlas.normal[idx],
                Specular = atlas.specular[idx],
            };
        }
        #if DEBUG
        Log.Out("Finished patching old terrain atlas");
        #endif
    }

    private static void EnsureAtlasCapacity(TextureAtlasTerrain atlas)
    {
        if (atlas.uvMapping == null || atlas.diffuse == null || atlas.normal == null || atlas.specular == null)
            throw new InvalidOperationException("Cannot reserve MicroSplat voxel IDs: terrain atlas arrays are not initialized");

        OwnedAtlasSlots.TryGetValue(atlas, out var owned);
        for (int id = VoxelIndexOffset; id < VoxelIndexOffsetEnd; id++)
        {
            bool occupied = (id < atlas.uvMapping.Length && !atlas.uvMapping[id].Equals(default(UVRectTiling)))
                || (id < atlas.diffuse.Length && atlas.diffuse[id] != null)
                || (id < atlas.normal.Length && atlas.normal[id] != null)
                || (id < atlas.specular.Length && atlas.specular[id] != null);
            if (occupied && (owned == null || !owned.TryGetValue(id, out var slot) || !slot.Matches(atlas, id)))
                throw new InvalidOperationException($"Cannot reserve MicroSplat voxel ID {id}: terrain atlas entry is already in use");
        }

        ExpandAtlasArrays(atlas);
    }

    public static void ExpandAtlasArrays(TextureAtlasTerrain atlas)
    {
        if (atlas.uvMapping == null || atlas.diffuse == null || atlas.normal == null || atlas.specular == null)
            throw new InvalidOperationException("Cannot extend MicroSplat terrain atlas: arrays are not initialized");
        if (atlas.uvMapping.Length < VoxelIndexOffsetEnd)
            Array.Resize(ref atlas.uvMapping, VoxelIndexOffsetEnd);
        if (atlas.diffuse.Length < VoxelIndexOffsetEnd)
            Array.Resize(ref atlas.diffuse, VoxelIndexOffsetEnd);
        if (atlas.normal.Length < VoxelIndexOffsetEnd)
            Array.Resize(ref atlas.normal, VoxelIndexOffsetEnd);
        if (atlas.specular.Length < VoxelIndexOffsetEnd)
            Array.Resize(ref atlas.specular, VoxelIndexOffsetEnd);
    }

    private static void PatchVoxelTexture(ResourceAssetUrl asset, ref Texture2D value, string name)
    {
        Texture tex = MicroSplatTextureUtils.LoadTexture(
            asset.Path, out int srcidx);
        if (tex == null) Log.Error(
            "Error loading {1} from {0}",
            asset.Path.BundlePath,
            asset.Path.AssetName);
        if (tex is Texture2D texture) value = texture;
        else if (tex is Texture2DArray arr)
        {
            if (arr.depth <= srcidx) Log.Error("Index outside of source texture array");
            var copy = new Texture2D(arr.width, arr.height, arr.graphicsFormat, arr.mipmapCount,
                UnityEngine.Experimental.Rendering.TextureCreationFlags.MipChain);
            if (!string.IsNullOrEmpty(name)) copy.name = "custom_" + name;
            Graphics.CopyTexture(tex, srcidx, copy, 0);
            value = copy;
        }
    }

    // ####################################################################
    // ####################################################################

}
