# World Tile Workflow

Use `Synaptrace > World > Build Synaptrace Tile Assets` after changing either source atlas. The builder slices each 1536x1024 atlas into a strict 6x4 grid, creates 24 atlas `Tile` assets plus a functional jump-pad Tile per theme under `Assets/Resources/Synaptrace/Tiles`, and refreshes two populated Unity Tile Palette prefabs under `Assets/Tiles/Synaptrace Palettes`.

Choose **Synaptrace - Calibration Complex** or **Synaptrace - Ruined Transit Hub** from the Tile Palette dropdown, select the target world Tilemap, and paint normally. The palette cells use the same 0.5-unit grid as the generated world. The yellow-core jump pad is the first tile on the fifth row; painting it also places its launch trigger. The individual Tile assets under `Assets/Resources/Synaptrace/Tiles` can also be dragged into a custom palette such as `New Palette`.

The first four walkable surface roles use a dark-slate tint so the pale protagonist remains readable against the floor. Wall, signal, route, and background roles retain their authored colors.

The ordered roles are platform left/middle/right/isolated, wall top/middle/bottom, three structural fills, void frame, micro-check, cyan/yellow/magenta/red signals, route right/up, calibration marker, data rain, background panel, support rib, glitch shards, and cable rail.

The generated Tile assets are presentation-only. Do not add Tilemap colliders unless the gameplay geometry is deliberately being redesigned as well.
