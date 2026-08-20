# Player Animation

The current player presentation uses two original 4x2 sprite sheets: an eight-frame run cycle and an eight-frame action/state sheet. `PlayerVisualAnimator` selects those frames directly from the controller state and mirrors the renderer for facing direction.

The existing Animator Controller and clips remain available for authored static/idle workflows. Future clip-driven animation can be stored here if the direct frame-selection system is migrated to an Animator-based pipeline.
