# Run and edit Eldoria

## Play online and share with friends

Open [welovemyanmar.vercel.app](https://welovemyanmar.vercel.app/) in a desktop browser, or share that link with friends. The WebGL player starts in the page after loading; create a local account or sign in to enter the game. Phones and tablets show touch controls.

This is a single-player prototype. Each friend plays their own session and saves progress in their browser/device; players do not share a multiplayer world.

Desktop controls: **WASD** move, mouse to look, mouse wheel to zoom, **Shift** run, **Space** jump, **E** interact, **R** bus, **I** inventory, **M** map, **J** journal, **Esc** pause.

## Play the Windows build

1. Open `C:\Users\Lin\OneDrive\Desktop\Game\Builds\Windows\Eldoria_Bagan.exe` in File Explorer, or run this from PowerShell:

   ```powershell
   & 'C:\Users\Lin\OneDrive\Desktop\Game\Builds\Windows\Eldoria_Bagan.exe'
   ```

   If Eldoria was already running during the rebuild, close that game window and launch it again to load the updated character and animations.

2. Create a local account or sign in. The Mixamo character appears after you enter the playable world; the title and account screens do not show the player. In local mode, account records and progress are saved on this computer.
3. Use WASD to move, the mouse to orbit, the wheel to zoom, Shift to run, Space to jump, **C** to sit on a nearby available seat (or on the ground if no seat is nearby), **V** to stand, and **B** to play the stair-climb animation. E greets/interacts, and the left mouse button performs a melee strike. Press C by a bus shelter to use its bench. Boarding the shuttle seats the traveler inside. Press R at a Route A shelter to open the live timetable; when the shuttle is stopped with its doors open, press R once to pay 5 coins and board. I opens inventory, M opens the map, J opens the journal, and Esc opens pause.
   The traveler now uses the supplied briefcase standing idle, Foot IK for standing and walking, and a slower default walking pace so the feet track the ground more naturally.
4. After boarding, choose a stop with the mouse or the up/down arrows, then press Enter or **Confirm ride to ...**. Change or cancel a destination without another charge. The shuttle follows the laterite main road and exits only at an open-door stop. The paid trip resumes after relaunch.
5. On Android phones and tablets, hold the left virtual joystick to move. Drag the right side of the screen to look around and pinch or use the Zoom buttons to change camera distance. The on-screen buttons cover jump, run, attack, interact/exit, bus, climb, sit, stand, inventory, map, journal, pause, and zoom. Keep the device in landscape orientation.

You can also run `Scripts\Run-Eldoria.ps1` or use **Terminal → Run Task → Run Eldoria Windows build** in VS Code.

## Open the Unity project

- Project folder: `C:\Users\Lin\OneDrive\Desktop\Game`
- Unity version: `6000.6.8f1`
- Entry scene: `Assets\Scenes\Willowmere.unity` (keeps its original filename; the generated environment is Bagan-inspired Myanmar)

Open the folder in Unity Hub, then open the entry scene and press Play. To open it from PowerShell:

```powershell
& 'C:\Users\Lin\OneDrive\Desktop\Game\Scripts\Run-UnityEditor.ps1'
```

The Unity Editor menu **Eldoria → Build Windows executable** writes the current game to `Builds\Windows\Eldoria_Bagan.exe`.

The Unity Editor menu **Eldoria → Build Web for Vercel** writes a browser build to `Builds\WebGL`. The public repository includes the published WebGL output at its root and Vercel compression headers in `vercel.json`. After rebuilding, copy the generated `index.html`, `Build`, and `TemplateData` into the repository root and push to `main` to redeploy.

The Unity Editor menu **Eldoria → Build Android APK** writes `Builds\Android\Eldoria_Bagan.apk` when Android Build Support, Android SDK & NDK Tools, and OpenJDK are installed for this Unity Editor version.

## Edit and debug in VS Code

1. Open PowerShell in the project folder and run `code .`, or use **File → Open Folder** and select the project folder above.
2. Install the recommended **Unity for Visual Studio Code** extension if VS Code prompts you. It brings C# and Unity debugging support; the Unity project uses the `Visual Studio Editor` package to generate C# project files.
3. In Unity, open **Edit → Preferences → External Tools**, select **Visual Studio Code**, and click **Regenerate project files**.
4. Open a `.cs` file in VS Code to load Unity IntelliSense. Press F5 and choose **Attach to Unity Editor** while the project is open in Unity.
5. Use **Terminal → Run Task** to launch the Unity project or the Windows build.

## Firebase email authentication

Local registration remains available until Firebase is configured. To turn on real email verification and password reset:

1. Create or select a Firebase project, enable **Email/Password** in Firebase Authentication, and configure its verification and reset email templates.
2. Copy `Assets\Resources\FirebaseAuthConfig.sample.json` to `Assets\Resources\FirebaseAuthConfig.json`.
3. Put the Firebase project's **Web API key** and project ID in that file. The Web API key is a client identifier; do not put a service-account key or other server credential in the game.
4. Let Unity reimport the file, then build and test with a real address you control.

Firebase sends the email actions. Until this file is configured, the Forgot Password screen clearly reports that local-only mode cannot send email.
