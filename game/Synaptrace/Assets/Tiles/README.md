# World Tile Workflow

Use `Synaptrace > World > Build Synaptrace Tile Assets` after changing either source atlas. The builder slices each 1536x1024 atlas into a strict 6x4 grid and creates 24 `Tile` assets per theme under `Assets/Resources/Synaptrace/Tiles`.

The ordered roles are platform left/middle/right/isolated, wall top/middle/bottom, three structural fills, void frame, micro-check, cyan/yellow/magenta/red signals, route right/up, calibration marker, data rain, background panel, support rib, glitch shards, and cable rail.

The generated Tile assets are presentation-only. Do not add Tilemap colliders unless the gameplay geometry is deliberately being redesigned as well.
