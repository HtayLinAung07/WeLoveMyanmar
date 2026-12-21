# Run and edit Eldoria

## Play the Windows build

1. Open `C:\Users\Lin\OneDrive\Desktop\Game\Builds\Windows\Eldoria_Bagan.exe` in File Explorer, or run this from PowerShell:

   ```powershell
   & 'C:\Users\Lin\OneDrive\Desktop\Game\Builds\Windows\Eldoria_Bagan.exe'
   ```

   If Eldoria was already running during the rebuild, close that game window and launch it again to load the updated character and animations.

2. On the title screen, choose **Play as Guest** to enter the world immediately without logging in or creating an account. Guest progress saves on this device and is restored next time you use guest play. Sign-in and registration remain optional. The Mixamo character appears after the title screen; the title and account screens do not show the player.
3. Use WASD to move, the mouse to orbit, the wheel to zoom, Shift to run, Space to jump, **C** to sit on a nearby available seat (or fall onto the ground when no seat is nearby), **V** to stand, and **B** to play the stair-climb animation. E interacts, and the left mouse button performs a melee strike. Press C by a bus shelter to use its bench. Boarding the shuttle seats the traveler inside. Press R at a Route A shelter to open the live timetable; when the shuttle is stopped with its doors open, press R once to pay 5 coins and board. Press E beside a stopped Bagan horse cart to ride as a passenger; it follows the main road between Nyaung U, Old Bagan and New Bagan, and E lets you get off only at a stop. The public cart is free. I opens inventory, M opens the map, J opens the journal, and Esc opens pause.

## Visit the Bagan sanctuary

Walk from the starting village toward the **Walk-in Buddha hall** marker on the map. Follow its laterite path through the open front arch; the golden seated Buddha is straight ahead inside. Stand on the red prayer mat facing the statue and press **E**. The character bows and holds a short prayer pose; press **E** or **V** to rise early, or let the prayer finish. A second Ananda-inspired pagoda across the temple plain is also open to visitors. On phones and tablets, use the **Talk / Exit** button at the mat.

## The Bagan sunset environment

The Bagan scene uses a photographic sunrise panorama with distant temples, hills, clouds and hot-air balloons, plus photo foliage and detailed laterite, dry-field, brick, teak and thatch textures across the playable foreground. The close pagoda has an open entrance and a Buddha sanctuary inside. The raised teak house sits in a separate packed-earth courtyard with its own fence and a short path to the village road, so the yard stays off the street. In **Pause → Settings**, choose **Day**, **Night**, **Cycle**, or **Sunset**.

## Play in a phone or tablet browser

Open the WebGL game link in a phone or tablet browser and enter the playable world. The game shows an on-screen joystick, a drag area for looking around, and labeled shortcut buttons on phones and tablets. Desktop browsers use keyboard and mouse controls without the touch overlay. On mobile, the Bus button is the equivalent of **R** and still uses the in-game fare confirmation. To pray inside the Bagan sanctuary, walk through the front arch, stand at the red mat facing the Buddha, and tap **Talk / Exit**.

On Android phones and tablets, hold the left virtual joystick to move. Drag the right side of the screen to look around and pinch or use the Zoom buttons to change camera distance. The on-screen buttons cover jump, run, attack, interact/exit, bus, climb, sit, stand, inventory, map, journal, pause, and zoom. Keep the device in landscape orientation. The traveler uses the supplied standing idle animation and Foot IK for standing and walking.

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

The Unity Editor menu **Eldoria → Build Web for Vercel** writes a browser build to `Builds\WebGL`. Upload that build output—not the Unity project source—to the `welovemyanmar` repository, then connect that repository to Vercel with **Other** as the framework and `.` as the output directory.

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

