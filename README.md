# Fake Verticality in 2D Top-Down Games

A floor-stack system that fakes vertical depth in a top-down Unity game without going 3D. One active floor, the others shown as smaller scaled-down "ghost" layers below or above. Parallax, scaling, sorting layers, and a portal-based transition handle the illusion.

This is a sliced-out showcase of the floor system from TeknoRat. Not a buildable project on its own. The portal coroutine references DOTween, a player state controller, and a camera follow component that all live in the main repo.

## What's in here

```
Scripts/Systems/FloorSystem/
  FloorManager.cs                # singleton, owns the current floor, drives ChangeFloor
  Floor.cs                       # one per floor, caches its YSort + colliders, holds index + sorting step
  FloorParallax.cs               # per-floor parallax + scale based on distance to current floor
  Portal.cs                      # interactable transition between floors, owns the camera tween sequence
  YSort.cs                       # depth sorting per sprite, with floor offset and hierarchy modes
  LocalParallax.cs               # cheap intra-floor parallax for foliage / dust
  RotationParallax.cs            # rotation-based parallax variant
  LockSpriteShapeBottomEdge.cs   # editor helper, locks a Sprite Shape's bottom edge during edits
  GradientItemsAlongLine.cs      # editor helper for placing decor along a line
```

## How it works

### One active floor, the rest are ghosts

`FloorManager.ChangeFloor(targetIndex)` is the heart of the system. When the player steps to a new floor:

1. The previous floor's colliders are disabled.
2. The new floor's colliders are enabled.
3. Every floor with `index <= target` stays active and visible. Every floor with `index > target` is `SetActive(false)`.
4. The player's `YSort.FloorOffset` is set to the target's `ComputedFloorOffset`, and re-sorted.
5. Every player `SpriteRenderer.sortingLayerName` is flipped to the floor's `playerSortingLayer`.
6. `FloorParallax.CurrentFloorIndex` (static) is updated. Every parallax component reads from this one source.
7. `OnFloorChanged` event fires for any subscribers (audio zones, lighting, quest gates).

### FloorParallax math

Each ghost floor runs in `LateUpdate`:

```
distance     = floor.FloorIndex - s_currentFloorIndex
cameraDelta  = camera.position - s_initialCameraPosition
factor       = parallaxFactor * distance

origin.pos   = originPosition - cameraDelta * factor
localScale   = originScale * max(0.01, 1 - parallaxScaleFactor * |distance|)
```

When the player moves up, lower floors shrink and drift slightly. When the player moves down, they expand back. Smoothing uses a `_transitionOffset` lerped to zero so floor switches don't snap.

### Portal transitions

`Portal.cs` is an `IInteractable`. Walking into one runs a coroutine that:

1. Freezes the player (state -> Transitioning, collider off, velocity zeroed).
2. Fades the sprite, zooms the camera in on the portal, blurs.
3. Holds for `freezeDuration`.
4. Teleports the player to the destination spawn (using `FloorParallax.GetPositionAtOriginalScale` to unwind ghost-floor scale on the way out).
5. Calls `FloorManager.ChangeFloor(nextFloor)`, snaps the new active floor's parallax.
6. Pans the camera to the destination, fades back in, unblurs.

`UpSequence` and `DownSequence` differ in camera order. Going up, the camera tightens on the current portal first. Going down, the player teleports first and the camera flies out from the destination door.

### YSort

`order = -sortPoint.y * mult + offset + FloorOffset`. Static objects sort once on enable and disable the component. Dynamic objects keep updating. Hierarchy sorting adds a per-child increment for sub-stacks.

## What lives in the parent repo

- `DG.Tweening` (DOTween) drives every camera animation in `Portal.cs`.
- `LazyFollowCamera2D` is the camera the portal grabs.
- `Core.States.PlayerStates` + `Gameplay.Player.PlayerInteractionController` for the player state machine and interactions.

Inline comments mark these where they show up.

## Why this is interesting

The world is flat. The system uses no real 3D. But scale, parallax, sorting layers, and a sharp transition coroutine convince the player there's a building above them. Most of the trick is keeping the rules tiny and well-ordered.
