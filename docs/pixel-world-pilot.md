# The Severed City pixel preview

## Visual direction

Open [the interactive study](../assets-external/pixel-world/index.html) from a local checkout. Select a scene and use the arrow buttons or A and D. Space jumps and Shift phases. Half speed, zoom and pause help inspect silhouettes. The study demonstrates motion and staging. It has no combat damage or persistent saves. The runner is a temporary stand-in.

| Location | Visual cue | Campaign use |
| --- | --- | --- |
| Transit Hub | A sunset behind the station roof and a passing train | Learn to follow the lit deck edges |
| Wreckage Basin | Crane hooks, hot metal and stacked cargo | Skitters close gaps while brutes hold the viaduct and archive |
| Sunken District | A cold moon, broken aqueducts and reflected light | Hovering signal orbs patrol above the flooded route |
| Neural Facility | Violet equipment racks and a suspended crystal | Sentinels guard the uplink |
| Signal Spire | The eclipsed sun and a winged machine with a bright core | Fight the three-phase Warden after restoring four relays |
| Camps | Canvas shelter, stove and beacon | Walk into a new camp to save and replenish. The map returns you to unlocked district camps |

Unity places a camp at each of the five district spawns and one at the arena approach. The stand-alone camp vignette uses a lakeside backdrop. Unity retains each host district's scenery. The existing checkpoint IDs, arena gate, platform rectangles, enemy attack profiles and save format are unchanged.

## Rebuild the art

The Unity-ready textures are checked in under `game/Synaptrace/Assets/Resources/Synaptrace/Pixel/City`. The runtime needs no Node installation. To change the art, edit `assets-external/pixel-world/city.js`, then run these commands at the repository root.

```sh
npm ci --prefix assets-external/pixel-world
npm run build --prefix assets-external/pixel-world
```

The exporter checks the names, dimensions and transparency of all 18 textures and writes an offline copy to `Builds/PixelWorld.html`. The reference viewport is 480 × 270. Scenery has 40 extra pixels on each side for parallax. Each 16 × 16 deck tile occupies half a world unit. The character rigs and mouse aiming stay continuous. The frame study and the campaign have different physical scales.

## Pilot checks

Treat version 1.2.0-preview.1 as a development build until the Unity suites, a Windows build and a manual traversal have passed. Keep the archived 1.1.0 package for comparison. Before a pilot, check all four relay climbs, service lifts, combat telegraphs, each camp on approach and after reloading, and both Warden cover ledges. Check a tap, a held jump and an early release on a lift. Verify map and pause input, then review the exported data.

1. Agree on the research protocol, consent process and measures before recruiting. Use an anonymous run code and keep the participant-to-run mapping separate from the game files.
2. Freeze the build, operator, task, duration or completion rule, difficulty condition and online learning setting. Record the assigned condition and order separately. For a within-player comparison, counterbalance the order across participants.
3. Start each run with a fresh, isolated data directory using `-synaptrace-data <absolute-directory>`. Check the class and mode on the title screen and start a new journey. Unity player preferences can persist outside the data directory. Use the same bundled model for a fresh Q-learning baseline.
4. Keep testing overrides off. A developer export alone leaves ordinary play intact. Export the bundle from Settings → Developer tools before leaving the game, or collect the automatic telemetry files after exit. Preserve incomplete runs and record interruptions.
5. Run the following from the repository root on a folder of copied telemetry exports. Keep the source data and derived CSV outside version control.

```sh
python ml/pilot_sessions.py "path/to/pilot-folder" > pilot-sessions.csv
```

The script keeps the latest export per session ID. Check every row against the pilot log. Review flags identify missing context, continued journeys, changed conditions or classes, test overrides, automation, prior learning and zero active time. A session ID identifies a run, not a participant. The decision log contains `telemetrySessionId` to join actions to the run. The chronological event buffer is limited to 2,000 entries. Cumulative counts and the settings-change flag survive buffer rollover.

Compare completion proportions using all eligible starts. Report active time to completion for finishers separately. Deaths per active minute and successful shots divided by shots fired require nonzero denominators. A relay count on a continued journey includes restored progress. Neither movement time nor deaths alone measure engagement. Use a prespecified player-reported measure if the study claims an effect on engagement. The existing model results come from simulated players.
