# How terrain rendering works

This guide is for 7 Days to Die modders who want to understand where terrain
textures come from. You do not need to write shaders to use it. See the
[main README](README.md) for installation, texture-array creation and links to
example mods.

The explanation describes the **intended sparse near-terrain path**. Current
builds may still offer dense and packed non-sparse modes for compatibility;
do not assume that every existing release or shader bundle already uses sparse
mode. Distant terrain is a separate path.

## The big picture

```text
World and mod configuration
  |-- biome map + biome layers -------------------+
  |-- road / ground splatmaps -------------------+|
  |-- terrain blocks and their texture settings -||-+
  |                                              || |
  +--> game creates near and distant meshes       || |
                 |                                || |
                 v                                vv v
       shader combines texture choices and weights
                 |
       texture arrays + per-texture settings
                 |
                 v
          visible terrain surface
```

The shader is a program run on the graphics card to draw a surface. A
**texture** is an image used for appearance; MicroSplat stores many terrain
textures in **texture arrays**, like numbered stacks of images. A texture
slot identifies the corresponding images and settings for one surface
material. For example, an array slice may provide color, while corresponding
normal and material data affect the apparent surface detail.

A **weight** says how much a texture contributes at a point. It is not the
same as a texture ID: the ID says *which* texture; the weight says *how much*.
Several sources can contribute to the surface, and quality settings limit how
many are ultimately blended.

## Near and distant terrain

| | Near terrain | Distant terrain |
| --- | --- | --- |
| Mesh | Detailed terrain generated around the player | Simplified representation farther away |
| Texture information | Biome data plus texture information carried by the terrain vertices | Biome data and world splatmaps |
| Custom ore or other individual voxel textures | Can appear where the detailed terrain mesh contains them | Not individually represented by the distant path |

Both paths can show biome textures. The distant path samples road and ground
splatmaps directly; near terrain uses the information provided on its mesh
vertices. A road or other mapped surface can therefore be represented in both,
but the two representations need not match perfectly. A custom ore becoming
visible only when its detailed chunk loads is expected, not necessarily a
texture configuration error. Other differences can come from mesh detail,
quality settings, tessellation or the source maps.

## A little GPU vocabulary

A **mesh** is made of **triangles**, each with three corners called
**vertices**. Each vertex contains a position and can carry extra data, such
as a surface normal, color or texture coordinates. A normal describes which
way a surface faces; it helps calculate slope and lighting.

The important rendering stages, simplified:

1. The **vertex stage** processes each vertex and prepares information for
   drawing. Depending on settings, optional tessellation can subdivide and
   displace the surface to add geometric detail.
2. The GPU determines which screen locations a triangle covers. It
   **interpolates** suitable values smoothly between its corners: for example,
   a blend strength can change gradually across the triangle.
3. The **fragment stage** works at those covered screen locations, choosing
   and sampling textures and combining their contributions. Lighting and other
   rendering steps then produce the displayed result.

Values sent from the earlier stages to fragments are often called
**interpolators** or **varyings**. A field named UV or texture coordinate is
normally used for positions in an image, but it can also carry other numbers.
For near terrain, the game/mod supplies a vertex texture ID and strength in
texture-coordinate data and biome blend information in vertex color data.
Those are data channels, not necessarily colors or image coordinates in the
usual sense.

## Biomes and procedural layers

A biome describes *where* a terrain style applies; a **biome layer** describes
*which texture* to use and under which conditions. For example, a forest can
have a grass layer for flatter ground and a rock layer for steeper slopes.
Multiple layers may reference the same texture.

The world biome map determines the biome at a location. This mod encodes
biome identities in a mask using up to 16 distinct `biome-index` values,
0-15. These are encoded combinations, not simply eight independent RGBA
channels. Assign each biome a distinct index and use the matching index in
its layers. The underlying biome selection is categorical; do not rely on
arbitrary overlapping biome masks as if they were independently painted
weights.

For each applicable layer, the shader considers its configured weight and
can apply slope, height and noise settings. Layer order matters: the
procedural calculation has a limited amount of weight to distribute and
processes layers in order. The resulting candidates are combined with other
terrain contributions, including vertex textures or distant splatmaps.
Biome strength on a near vertex influences how much of the procedural result
can show through.

For example, the following is a **configuration fragment**, not a complete
mod. It assumes `forest_custom` is an existing biome and `forest_grass` is a
configured MicroSplat texture:

```xml
<biomes-config world="*">
    <biome-color name="forest_custom" biome-index="5"/>
    <biome-layer name="forest-grass">
        <property name="biome-index" value="5"/>
        <property name="microsplat-texture" value="forest_grass"/>
        <property name="weight" value="1.0"/>
        <property name="slope-active" value="false"/>
        <property name="height-active" value="false"/>
    </biome-layer>
</biomes-config>
```

Put these elements under the appropriate `worldglobal.xml` patch and choose
an index not already used by another biome in that world. The texture must
be defined separately and backed by suitable array assets. `biome-weight-1`
through `biome-weight-8` are old settings: use `biome-index` instead.

## Road and ground splatmaps

A **splatmap** is a map whose channels describe where terrain textures
should contribute. The processed road/ground splatmaps provide eight
contributions corresponding to texture slots 4-11. Some describe roads;
others describe ground. They are distinct from the biome identity mask.

On distant terrain these maps are sampled to supply texture weights. Strong
splatmap contributions reduce how much of the procedural biome appears there.
Near terrain uses the detailed mesh's vertex information instead, so changing
a distant map alone should not be assumed to reproduce the same result nearby.

## Vertex textures and custom voxels

Near terrain vertices can identify a texture and its strength independently
of the biome layers. For example, exposed iron ore can contribute an ore
texture while neighboring vertices contribute stone or biome ground. These
contributions blend across the triangle. A vertex texture is a *way of
supplying a texture to the mesh*; it is not itself a separate kind of image
or a separate texture array.

A **custom voxel** is one way to configure a terrain block to supply such a
vertex texture. The block names a `MicroSplatVoxel` configuration, which
references a `microsplat-texture`. The mod assigns the texture a slot and
supplies it while the game builds the terrain mesh. Different blocks can
reference the same voxel configuration. Custom voxel configurations
currently support **one texture each**.

Illustrative fragments, with the texture asset itself defined separately:

```xml
<!-- In a blocks.xml patch, inside the terrain block definition -->
<property name="MicroSplatVoxel" value="my_ore_voxel"/>

<!-- In a worldglobal.xml patch -->
<microsplat-voxel name="my_ore_voxel">
    <texture name="my_ore_texture" weight="1"/>
</microsplat-voxel>
```

See [OcbMicroSplatOreVoxels](https://github.com/OCB7D2D/OcbMicroSplatOreVoxels)
for a complete mod rather than copying these fragments alone. Ordinary
terrain blocks can also use their terrain texture index; custom voxel
configurations are not the only source of vertex texture data.

`TopSoilVoxel` specifies vertex texture strength, and `TopSoilBiome`
specifies biome strength. Each contains two values: one for undamaged
topsoil and one for the other state. For example, the shipped snow texture
config uses
`<property name="TopSoilVoxel" value="0,1"/>` and
`<property name="TopSoilBiome" value="1,0"/>` to favor the biome on
undamaged topsoil and the voxel texture in the other state. The exact
appearance also depends on the block path, neighboring vertices and other
blending settings.

The mod also patches the **legacy terrain atlas** for custom voxels. This
serves other game rendering paths such as falling blocks; the legacy atlas ID
is not the same thing as the MicroSplat texture-array slot.

## How a triangle blends vertex textures

This section compares the original game's dense 24-texture approach with the
intended sparse path. It describes **vertex texture contributions**, not a
limit on the biome layers or splatmap textures that can also contribute.

Consider a triangle whose three vertices each request one texture at full
strength:

```text
                  A: grass (ID 2)
                    /\
                   /  \
                  / P  \
                 /      \
       B: iron  /________\ C: stone
         (ID 17)           (ID 19)
```

At point P, suppose its **barycentric coordinates** are `(0.5, 0.3, 0.2)`.
These three proportions describe P's position relative to A, B and C; they
add to one. With full strength at every corner, the vertex contributions at
P are 50% grass, 30% iron and 20% stone. At a corner, its own proportion is
1 and the other two are 0. Actual corner strengths can reduce these
contributions, and the final surface can also include biome or other inputs.

### Original dense approach

The old 24-texture approach expands each vertex's texture into separate
weight channels, one for each possible texture. The GPU interpolates all
those channels across the triangle:

```text
                 weights for slots 0 ... 23
A (grass):       [0, 0, 1, ..., 0, ..., 0]
B (iron):        [0, 0, 0, ..., 1, ..., 0]
C (stone):       [0, 0, 0, ..., 0, ..., 1]
                              |
                  interpolate each slot's weight
                              v
P:               grass 0.5, iron 0.3, stone 0.2; others 0
```

The numbers in a texture ID are labels, not quantities: interpolating ID 2
and ID 17 directly would produce intermediate numbers that accidentally
refer to unrelated textures. Interpolating a separate weight for each slot
avoids that problem, but requires channels for all supported slots.

### Sparse approach

Instead of passing a weight for every possible texture, the sparse path keeps
the triangle's three corner IDs and strengths as discrete information and
interpolates the barycentric coordinates. The fragment reconstructs each
candidate's contribution:

```text
Triangle data:  IDs [2, 17, 19]   strengths [1, 1, 1]
At P:           barycentric coordinates [0.5, 0.3, 0.2]
                              |
                              v
P:               grass 0.5, iron 0.3, stone 0.2
```

If two corners use the same texture ID, their contributions are added.
There are at most three distinct **vertex** texture candidates for this
triangle, regardless of how many texture slots the world has. Procedural
biome layers and other sources are separate and can add more candidates.
This is why the sparse representation can support many more slot IDs
without giving every possible slot its own interpolated weight channel.

## Limits that matter to modders

These are different limits, not interchangeable counts:

| What | Limit and implications |
| --- | --- |
| MicroSplat texture slots | IDs **0-1022**, up to **1023 slots** including slots already used by the game and other mods. ID 1023 is reserved. The GPU's maximum texture-array slices and available resources can impose a lower practical limit. |
| Biome identities | **16** mask identities, `biome-index` 0-15, shared by the world's biomes. |
| Procedural biome layers | **32** layer rows in the procedural parameter/curve textures, shared across the world, not 32 per biome. A layer and a texture slot are different things. |
| Custom voxel configurations | Up to **1024** configurations use legacy-atlas IDs **1024-2047**. The range must not already be occupied by terrain atlas entries or terrain blocks; a collision prevents initialization. This does not grant 1024 additional MicroSplat texture slots. |
| Base terrain textures blended at a surface point | Shader-quality-dependent: up to **2** at low/lowest, **3** at medium/high, or **4** at ultra. More candidates may exist; some will not make the final blend. Decal effects are separate. |

The 1023-slot number is the sparse ID capacity, **not a promise that every
path or installed bundle can render all of them**. The current runtime still
uses texture-tier shader variants, and those tiers affect paths beyond sparse
near-vertex selection. Test the actual world, shader bundle, quality settings
and hardware, especially with high-numbered slots. Older bundles do not
necessarily support the extended range.

If too many layers compete in one place, a small weight change can replace
one of the selected textures and produce a visible transition. Reducing the
number of competing layers or adjusting their weights can make the result
more stable. More slots do not remove the per-point blend limit.

## Troubleshooting

- **A custom ore only appears nearby:** check whether it is simply outside
  the detailed terrain range; distant terrain does not carry individual voxel
  texture choices.
- **A biome layer is missing:** check the world filter, biome name and
  `biome-index`, texture name, layer order, slope/height settings and whether
  vertex or splat contributions leave room for the biome. Check the game log.
- **A texture seems to disappear at boundaries or lower quality:** inspect
  competing weights and the quality-dependent blend limit.
- **A road differs near and far:** check both the detailed terrain/block
  representation and the processed splatmaps; they are different inputs.
- **A falling block looks different:** inspect the legacy atlas mapping as
  well as the MicroSplat texture configuration.
- **A high-ID texture fails or a world will not load:** check the shader
  bundle and GPU limits, texture-slot availability and log errors, including
  collisions in the reserved legacy-atlas range.

The `msplat layers` console command reports configured biome layer indices,
biome identities and texture slots. It does not show the final pixel blend.

## Further reading

- [MicroSplat](https://assetstore.unity.com/packages/tools/terrain/microsplat-96478)
  and its [procedural texturing module](https://assetstore.unity.com/packages/tools/terrain/microsplat-runtime-procedural-texturing-143039).
- [Unity: mesh vertex data](https://docs.unity3d.com/Manual/mesh-vertex-data.html)
  and [texture arrays](https://docs.unity3d.com/Manual/class-Texture2DArray.html).
- [Unity animation curves](https://docs.unity3d.com/ScriptReference/AnimationCurve.html)
  for the idea behind slope and height response curves.
- [OcbMicroSplatTestBiomes](https://github.com/OCB7D2D/OcbMicroSplatTestBiomes)
  and [OcbMicroSplatOreVoxels](https://github.com/OCB7D2D/OcbMicroSplatOreVoxels)
  for configuration examples. Older examples may use settings superseded by
  the current `biome-index` API.
