# Environment Art

The active environment presentation is built from two original 6x4 world atlases under
`Assets/Resources/Synaptrace/Pixel`:

- `synaptrace-world-tiles-calibration.png` supplies the clean calibration-space language used by `Main.unity`.
- `synaptrace-world-tiles-transit.png` supplies the fractured, cable-exposed language used by `RuinedTransitHub.unity`.

Both atlases share the same 24 semantic roles, so scene code can change a world's theme without changing its collision or traversal layout. The import processor removes the generated neutral preview background and keeps point filtering, hard alpha, and uncompressed colour.

`PixelWorldStyler` paints four real Unity Tilemap layers: background architecture, structural surfaces, functional signals, and foreground distortion. Existing colliders remain authoritative for gameplay.
