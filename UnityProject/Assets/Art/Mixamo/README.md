# Mixamo character and animations

The supplied Mixamo FBXs are imported here. `Ch31_nonPBR.fbx` is the skinned player character; the animation FBXs are retargeted to its Humanoid Avatar. `Standing W_Briefcase Idle.fbx` supplies the player's standing idle pose. Unity generates `BaganHumanoid.controller`, and `Assets/Resources/Prefabs/BaganTraveler.prefab` is the player model used by the game.

The setup command generates a controller that uses `Walking` for ordinary forward movement, `Start Walking` and `Stop Walking` for transitions, `Fast Run` for sprinting, `Jumping` for jumps, and the supplied sitting clips for seats and bus rides. Press **C** near a free bus-stop bench to sit there, or anywhere else to sit on the ground; press **V** to stand. Boarding the shuttle seats the traveler automatically. Press **B** to play the stair-climbing animation from `Ascending Stairs`. Idle has a subtle procedural breathing and weight-shift pose. The other clips remain available for later movement states.

Ordinary walking uses the supplied `Walking.fbx` clip with Foot IK enabled, and the default walk speed is set to a natural pace. Idle and running states also use Foot IK. The player is placed on the generated terrain or road surface when spawning and loading a saved position.

To regenerate the setup in Unity, use **Eldoria → Setup Mixamo character**. Keep the source FBXs in this folder; do not distribute them as a standalone asset pack.
