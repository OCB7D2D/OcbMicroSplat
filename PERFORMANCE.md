# Terrain shader performance notes

## Benchmark: 2026-12-09

One paused Pine Forest scene was tested with the tessellated terrain shader,
Direct3D 11, and an NVIDIA GeForce RTX 5090 (driver 610.88). The game window
was 3840x2160. The pause menu remained visible and the in-game clock stayed
at 22:17. Results are specific to this scene and hardware; visual equivalence
was not established.

Each measurement followed a five-second warm-up and sampled RTSS's
instantaneous frame-time counter every 250 ms for 30 seconds. FPS below is
the reciprocal of the mean sampled frame time, not an average of every
rendered frame.

| Near terrain mode | MAX tier | Mean sampled frame time | Approximate FPS |
| --- | ---: | ---: | ---: |
| Dense | 24 | 9.879 ms | 101.2 |
| Dense | 88 | 15.532 ms | 64.4 |
| Packed, non-sparse | 88 | 12.737 ms | 78.5 |
| Packed, sparse | 24 | 9.860 ms | 101.4 |
| Packed, sparse | 88 | 10.073 ms | 99.3 |
| Sparse + sparse optimization | 88 | 10.178 ms | 98.3 |
| Sparse + zero-biome optimization | 88 | 10.036 ms | 99.6 |
| Sparse + both optimizations | 88 | 9.974 ms | 100.3 |

The final dense MAX88 repeat was 15.620 ms (64.0 FPS). The small differences
between sparse optimization variants are not conclusive from these samples.
Dense MAX24 can omit texture slots above 23, so its speed does not establish
correctness for a world requiring more slots. Sparse near-terrain selection
can consider configured IDs beyond the MAX tier, but the tier also affects
other shader paths; MAX24 is not automatically safe for the whole shader.

## Reproducing comparisons

These commands and optimization variants describe the shader used in the
benchmark. Current release builds use sparse near terrain without MAX-tier
variants; the two experimental optimization keywords have been removed.
To compare dense and sparse modes, manually include `PragmasDev.cginc` in
each shader pass, export that bundle, and use a Debug runtime build.

The console command `msplat maxtex 24` selects a MAX tier on both terrain
materials; `msplat maxtex 88` restores MAX88. Only select tiers compiled into
the loaded bundle. The bundle used in this test was built with the local
temporary pragma selecting MAX24, MAX28, and MAX88.

Near terrain modes can be selected using:

- `msplat kwdoff _PACKED_VERTEX7D2D`: dense.
- `msplat kwdon _PACKED_VERTEX7D2D`: packed, non-sparse when starting dense.
- `msplat kwdon _SPARSE_VERTEX7D2D`: packed sparse.
- `msplat kwdoff _SPARSE_VERTEX7D2D`: packed, non-sparse.

Worlds using more than 88 texture slots require sparse mode; the debug runtime
rejects commands that would disable it. The original dense MAX88 mode was
restored after the paused measurements. The two optimization keywords used
for the historical measurements are no longer available.

For further tests, keep camera, pause state, shader quality, anti-tiling and
tessellation settings fixed. Repeat measurements in multiple scenes and on
other hardware, check texture and tessellation visuals, and use per-frame GPU
profiling when available. The paused menu itself is part of this benchmark.

## Future optimization candidates

- Hoist procedural biome calculations that are invariant across layers, or
  skip a layer early only when its contribution is provably zero.
- Investigate reducing triplanar projections on near-horizontal surfaces;
  compare visuals, not only frame time.
- Compare non-tessellated variants without the geometry stage, particularly
  distant terrain. This needs a shader design change and validation.
- Measure layer-count and anti-tiling quality tradeoffs.

The release shader now uses sparse near terrain and distant terrain only.
Broader hardware, feature and visual validation remains important; development
builds retain dense mode for comparison.
