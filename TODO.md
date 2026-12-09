# Future work

These are deferred investigations, not approved implementations.

- [ ] Evaluate an unpacked-corner-ID sparse shader variant and benchmark it
  against the packed sparse path, which is currently preferred.
- [ ] Investigate an opt-in `multi_compile` variant for 64 procedural biome
  layers, preserving the existing 32-layer default and its performance.
- [ ] Investigate opt-in support for up to 256 biome identities using both
  biome masks, and potentially 1024 procedural layers. Preserve the existing
  16-biome/32-layer default. Consider biome-indexed layer evaluation, layer
  order, biome transitions, texture addressing, duplicate handling, game
  limits and performance; validate transitions visually. This is a broader
  potential extension of the 64-layer investigation.
