# Enemy Art

The four enemy archetypes use original distorted red animation sheets under
`Assets/Resources/Synaptrace/Pixel`:

- Neural Skitter: fractured low crawler with displaced limbs.
- Signal Orb: unstable hovering red signal mass.
- Corrupted Sentinel: tall split humanoid guardian.
- Wreckage Brute: broad, heavy corrupted construct.

Every sheet is a 4x2 state grid consumed by the existing enemy animation code. Crimson, coral, burgundy, black voids, white-hot cuts, scanline displacement, and detached fragments form the shared enemy language. Enemy behaviour, colliders, telemetry, and difficulty hooks remain unchanged.
