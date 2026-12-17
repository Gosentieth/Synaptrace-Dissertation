# Counterpart

**Synaptrace · The Severed City / Creative Direction 2.0**

Character and motion study for a single engineered shapeshifter. Counterpart is the title of the study. Her name is open.

[Open the offline gallery](index.html) · [Front and side views](concepts/turnaround.png) · [Expressions](concepts/expressions.png) · [Anatomy](concepts/anatomy.png) · [Pixel poses](sheets/model-sheet.png) · [Scale test](sheets/scale.png)

![The human disguise standing at ease and the natural predator crouched with her tail open](concepts/counterpart.png)

## What to compare

Start with **Turnaround**. Align the shoulders, work belt, knees and boot tops across both pairs. Then compare **Faces**. The knowing look in the human portrait becomes a grin when she lets the disguise go. In **Motion**, select **Camera** to judge her size against the deck and an existing enemy. Use **4×** and step through **Transform** to inspect the eyes, horn roots and opening tail.

The illustrations describe the adult woman's build, expression and clothing. The pixel poses establish what survives at play scale. The playable reference remains commit `8478a7a`. This study leaves the Unity operators, approved scenery, enemy artwork, movement, combat, saves and research systems intact.

## One woman in two forms

**Shared construction.** Keep the high cheekbones, long jaw line, sloping brows and slightly raised corner of the mouth. Both forms have the same shoulders, waist, pelvis and leg lengths. The fitted jacket has room across the chest and draws in above the belt. Fuller seat and thigh panels let the knees come up in a sprint. Folds collect at the knee guards and boot cuffs. The more pronounced diagonal in the predator figure comes from bending the knees and pitching the torso forward.

**Hair.** Keep a smooth, shoulder-length fall, an off-centre fringe, long face-framing strands and two red clips at the temple. The crown follows the skull. The ends trail in one broad curve on acceleration, then settle close to the collar. This supersedes the earlier spiky silhouette. One cut carries both colour transitions.

**Field clothing.** The split ivory yoke puts a light shape directly under her face. The petrol jacket, cargo pockets, gloves and reinforced boots belong among the city's maintenance crews. The orange pull tab and hanging belt strap repeat the safety markings of the city. A flexible opening behind the belt is a proposed way to clear the tail root. The three-quarter and profile drawings are the guides for that future construction detail.

| Feature | Human disguise | Natural predator |
| --- | --- | --- |
| Bearing | Weight resting on one leg, hands loose, steady eye contact | Lower stance, head lifted, hands open, eyes fixed on a target |
| Hair | Brunette through amber to honey blonde | Charcoal through raspberry to magenta pink |
| Face | Warm skin, white sclera, dark pupils, slightly tapered ears, pointed teeth glimpsed in a laugh | Grey-lavender skin, dark sclera, gold pupils, extended ears, three cheek chevrons with gold pores |
| Outline | Horns and tail completely concealed | Paired swept horns and a long, jointed tail with two folding blades |

The [anatomy plate](concepts/anatomy.png) gives the horns and tail blades related sickle curves. The horn bases sit behind the hair clips. The mouth can open along the rear jaw seam while the cheek, eye and brow continue to express intent. The tail starts at the sacrum, with overlapping dark plates outside the bend and pale segments inside. Its tips close into a narrow point for running and separate around a visible gap at rest. Bite range, tail contact and damage windows are undecided.

## Shared pixel standard

![Both forms at the same deck height in Transit Hub](sheets/transit-hub-comparison.png)
![The same forms alongside a sentinel in Neural Facility](sheets/neural-facility-comparison.png)

**Scale choice.** Use **44 native pixels** from crown to sole in the neutral human profile. The predator's first idle pose reaches **50 pixels** including the horns. Allow another pixel for breathing. The front and profile construction uses a head roughly one quarter of the sprite height. The larger head gives the gaze and hair colour room to read. Keep the more natural proportions of the illustration for close-ups.

The [40, 44 and 48 pixel comparison](sheets/scale.png) keeps the deck, camera and poses fixed. The centre uses the native drawing. The other sizes are nearest-neighbour estimates. At 40 the fringe, eye and yoke compete for the same few rows. At 48 the shoulders occupy more of the platform gap without adding drawn information. At 44 the warm and cool hair ends, collar, legs and blade opening remain distinct.

- **Grid and camera.** Stage the player at 32 pixels per world unit, matching a 16-pixel half-unit deck tile. The existing orthographic size of 6 gives 12 units of vertical coverage, or 384 pixels. The viewer uses a 682 × 384 frame. Preserve the existing sentinel scale of 27 pixels per unit and the camp scale of 32.
- **Collision.** The current 0.78 × 1.18 unit player collider projects to about 25 × 38 pixels at this density. The artwork extends above it. Keep the soles on the deck. Check clearance beneath ledges and around the tail in a future playable test before deciding how hits should register.
- **Clusters.** Draw on integer coordinates. Use a one-pixel blue-black outside edge, larger joined shapes for shadow and midtone, and short highlights on top-facing ridges. Use solid pixels and point sampling. A few isolated light pixels are enough for a pupil, clip or blade edge.
- **Lighting.** Keep the face, collar and boot tips legible against the darkest rail. In Transit Hub, separate honey-blonde ends from the sunset with a dark edge. In Neural Facility, protect the magenta tail from violet light with a dark spine and pale underside. Keep high-contrast accents on the moving figure. The district backgrounds retain their existing palettes and detail.
- **Motion.** Anchor frames at the feet. Lead with the hips and shoulders, then let the hair, loose strap and tail follow. Keep the tail clear of the lead hand. Use a travelling seam and four short-lived, single-pixel motes for transformation. Leave enough empty space around the outline to read a change without a flash.

These are staged comparisons using the game's existing `Pixel/City` textures, including the train, camp and sentinel. The deck layout was assembled for the study. These images show placement and contrast only. They are separate from Unity captures and participant evidence.

### Colour keys

| Material | Shadow to light | Accent |
| --- | --- | --- |
| Shared workwear | `#0D1126` · `#28283F` · `#42435B` and `#18404A` · `#2B6567` | Ivory `#FFF4D9` and safety orange `#FF853D` |
| Human hair and skin | `#311E28` · `#90513A` · `#ECA047` · `#FFDC83` | Skin `#D88359` · `#FFC18A` |
| Predator hair and skin | `#20192D` · `#9E2359` · `#ED327D` · `#FF79AC` | Skin `#AE87AF` · `#E1B6D2` and pupil `#FFF075` |
| Tail and horns | `#3C263F` · `#713556` · `#DFCBB4` | Living edge `#F84287` |

## Animation handoff

[Transparent sprite atlas](sheets/counterpart.png) · [Frame timings and pivot](sheets/counterpart.json) · [Native drawing source](sprites.cjs)

There are **54 populated cells** in nine rows. Count rows and columns from zero, from the upper left. Each cell is 112 × 64 with the foot pivot at (56, 56) from the top left. For a bottom-left normalized Unity pivot, use (0.5, 0.125). Empty trailing cells are padding. Play only the listed frames.

| Rows | Study | Frames per row | Timing | Read |
| --- | --- | ---: | --- | --- |
| 0, 1 | Idle | 6 | 1.26 s | Breath, short blink, delayed tail lift and opening |
| 2, 3 | Run | 10 | 0.75 s | Opposite arm and leg, weight transfer, trailing strap |
| 4, 5 | Leap | 5 | 0.70 s | Load, push, apex, descent, compression |
| 6, 7 | Front | 1 | Held | Shared build, hair and collar alignment |
| 8 | Transform | 10 | 1.34 s one way | Gaze, hair and crown, jaw and posture, tail extension, settle |

Human precedes predator in each pair. The transformation endpoints match the two first idle cels exactly. The viewer plays the transition back in reverse for comparison. Its running loop stays in place and its leap follows a demonstration arc. These timings are starting points for animation direction. Gameplay speed, physics and attack timing remain open.

To rebuild from the repository root with Git LFS artwork present, use the existing pixel-world dependency lock. The offline gallery also works directly from the extracted art pack without Node.

```powershell
npm.cmd ci --prefix assets-external/pixel-world
node assets-external/biological-identity/export.cjs
```

The exporter checks frame bounds, opacity, timing counts, the neutral heights and transformation endpoints. It writes the PNGs and frame map under `sheets`, plus a self-contained `Builds/BiologicalIdentity/Counterpart.html` and a smaller `motion.html`. The labelled sheets use Segoe UI and Consolas on Windows.

## References and open decisions

I could verify a [non-explicit fan drawing of Herzha by DRaGoALDo](https://www.newgrounds.com/art/view/dragoaldo/herzha-sfw-version). It shows the relationship between angular brows, a toothy smile, tall horns and sharply tapered ears. I could not verify an official non-explicit model sheet. The drawing is monochrome and gives limited evidence about posture and tail construction. The hair gradients, body proportions, facial pores and blade anatomy here are Synaptrace decisions.

[Kuro Games' update notes](https://wutheringwaves.kurogames.com/en/main/news/detail/4447) describe Aemeath switching between herself and a mechanical form. The useful design question was how early a player can recognise a change of state. Here her eyes give the first warning, and the tail completes the change. The [illustration prompts](prompts.md) record the original drawings and revisions. Only Synaptrace drawings were used as image inputs.

The Neural Facility origin and the Severance remain provisional. If assimilation is developed later, experiment with carrying her deliberate glance and movement cadence into an unfamiliar body. Her natural form remains the intended combat identity. Before a playable trial, settle the role of the current classes and decide how aimed shots, hits and damage events would map to biological attacks. Keep pilot measurements separate from this visual review.
