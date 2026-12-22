# Run Eldoria

## Play the public game

Open [welovemyanmar.vercel.app](https://welovemyanmar.vercel.app/) in a desktop or mobile browser. Choose **Play as Guest** to enter the world. Each browser saves its own local progress. The landscape is built as continuous 3D ground with distant 3D hills and temples, under a procedural day/night sky; it no longer uses a landscape photograph behind the playable scene. Separate 3D balloons travel across the sky. Follow the stone-edged path to the marked Walk-in sunset pagoda to approach and enter the 3D temple.

## Controls

On desktop, use **WASD** to move, the mouse to look, **Shift** to run, **Space** to jump, **E** to interact, **R** for the bus, **K** for a nearby horse cart, **P** to pray, **C** to sit or fall, and **V** to stand. Use **I** for inventory, **M** for the map, **J** for the journal, and **Esc** for pause. When riding a horse, WASD walks and steers; hold **Shift** to gallop and release it to walk. Press **E** to dismount.

On a phone or tablet, use the left on-screen joystick to move, drag the right side to look, and tap the labeled buttons. **Cart** is the horse-cart shortcut and **Pray** plays the prayer animation. Tap **Bus** at a bus stop to pay the fare and board. At the horse stable, choose a horse rental for 1, 2, or 3 coins. While mounted, hold **Gallop** to run and release it to return to a normal walk.

## Open the Unity project

1. In Unity Hub, add and open the `UnityProject` folder with Unity **6000.6.8f1**.
2. Open `Assets/Scenes/Willowmere.unity` and press Play.
3. Choose **Play as Guest** on the title screen.

The Unity Editor menu **Eldoria** has Windows and WebGL build commands. They write to `UnityProject/Builds/Windows` and `UnityProject/Builds/WebGL`.

The public GitHub repository excludes downloaded Mixamo FBX files and generated character assets. The public browser build already contains the playable character and animations. To recreate those imported assets in a local Unity project, add your licensed Mixamo FBXs under `UnityProject/Assets/Art/Mixamo` and run the **Eldoria → Setup Mixamo character** menu command.
