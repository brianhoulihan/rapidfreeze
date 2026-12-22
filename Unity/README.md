# Shiver River for Unity

This folder is a standalone Unity 6.7 LTS project. It contains the C# game, scene, shaders, and fonts. The player generates the landscape, skater, and audio locally. No browser, JavaScript, npm install, or network connection is needed to play a built copy.

## First launch

1. Install [Unity Hub](https://unity.com/download), sign in, and activate your Unity license. Install Unity 6000.7.0f1 to match the editor used by GitHub Actions.
2. In Unity Hub, use **Add** and select the **Unity** folder containing `Assets`, `Packages`, and `ProjectSettings`. On Windows, you can also double-click **Open Rapid Freeze in Unity.cmd** in the parent folder. For a custom location, set the `UNITY_EDITOR` environment variable to the full path to Unity.exe.
3. Open **Assets → River** or choose **Shiver River → Open river**. Press **Play**. The scene hierarchy starts with a single Shiver River object. The camera, skater, scenery, and menus appear when Play mode starts.

## Play

- Choose **Dusk** (default) or **Day** with either game mode.
- **Timed** is optional. Tap the clock to set a run from 1 to 3,600 seconds. The default is 60. Skating continues until the timer expires even if your points reach zero.
- **Endless** is selected by default and runs until you reach zero points. The clock counts up and speed increases every 10 seconds by 10% of the starting speed. The results show time survived and distance skated. Switching back to Timed restores your timer setting.
- Start with **Start skating**, Space, or Enter. On desktop, steer with A/D, the arrow keys or the mouse. Jump with **W**, **Up** or the center button.
- Choose **Controls** from the main menu or pause screen. **Done** saves your choice, steering sensitivity and iPhone haptics preference.
  - **Drag & Tap** (mobile default) — drag anywhere to steer. Tap anywhere to jump, including with another finger while steering. Pause and Sound keep their usual actions.
    - Choose **Customize Layout** to move the steering indicator or adjust its size and opacity. **Swap sides** mirrors it. **Reset** restores the current orientation. Use **Save**, then **Done**. Portrait and landscape save separately.
  - **Tilt & Tap** — hold your phone comfortably when starting or resuming to set the neutral angle. Tilt left or right to steer. Tap anywhere below the header to jump. Requires an accelerometer.
  - **Classic** (desktop default) — hold either side to steer and tap **Jump** in the middle.
- Aim to take off about half a second before reaching an obstacle. You can still steer in the air, with less control. Land before jumping again.
- **Top 10** appears after every completed run. Endless ranks survival time to hundredths of a second. Timed ranks remaining points separately for each timer duration, including custom settings. Ties favor newer runs. Scores and local finish dates and times stay on this device. The orange highlight marks the just-finished run if it placed. Select **Run details** to review collisions and points lost.
- Each run begins with 100 points. Jump over or steer around small holes (15 points) and branches (10). Riverbanks cost 5. A short grace period protects you from repeated penalties.
- Around 20 seconds in, jump across cracks (10) and fallen logs (15) that span the river. Around 40 seconds in, steer around open water (20) and snow-covered rocks (10). After about a minute, watch for branches alongside those hazards. These sections depend on distance, so falling in can delay them.
- Every start and replay gives you four seconds of clear ice. The first three obstacles vary in type, position and spacing on each run. Press Space or Escape, or tap the two-bar pause icon, to pause. Press **R** when paused or on the results screen to restart in the same mode. Space and Enter also replay a finished run.
- The menu is quiet. Tap **Sound** to mute, then **Muted** to turn sound back on and hear a two-note chime. On iPhone, check Silent Mode, media volume, and whether sound is going to headphones.

## Verify and build

Choose **Shiver River → Check project** to check the scene asset, shader imports, fonts, and opening collision. For a quick play check, stay centered for four seconds and verify you still have 100 points. Replay a few times to see different opening layouts. Pause and resume, try both lighting presets, and set a short run to check the results and replay buttons.

For a jump check, start again, stay centered, and jump at about seven seconds. You should clear the first center hole with 100 points. Check that the skate sound stops in the air and resumes on landing.

To check audio recovery, change the audio output during a run, for example by disconnecting headphones. Resume if paused. Listen for the blades and the next impact. Repeat while muted and verify that the game stays silent until you turn sound back on.

Choose **Shiver River → Build Windows player** to create `Builds/Windows/Shiver River.exe`. Keep the entire output directory together. From a terminal with the project closed, the corresponding Unity editor arguments are `-batchmode -quit -projectPath "<absolute path to Unity folder>" -executeMethod RapidFreeze.Editor.RiverTools.BuildWindows`.

## iPhone and TestFlight

For a local export, add **iOS Build Support** to the editor in Unity Hub. Switch to **iOS** in Build Profiles, then choose **Shiver River → Export iOS project**. Unity writes `Builds/iOS/Unity-iPhone.xcodeproj`. Windows can generate the project. Compiling and signing it requires Xcode on a Mac.

The [iOS TestFlight workflow](../.github/workflows/ios-testflight.yml) checks the release configuration and compares the C# simulation with the browser version on Linux. For a release, a GitHub-hosted Mac checks the iPhone SDK. GameCI activates Unity and exports the scene, then Xcode archives the app, signs it using Apple's cloud-managed signing, and uploads it to App Store Connect. The build number includes the workflow run number and attempt. No Xcode project, archive, or signing key is published as a workflow artifact.

### One-time setup for the repository owner

Add each value under **Settings → Secrets and variables → Actions → New repository secret** in the `rapidfreeze` repository. Secrets in another personal repository do not automatically carry over.

| Secret name | Value |
| --- | --- |
| `UNITY_EMAIL` | Email of the Unity account used for the build |
| `UNITY_PASSWORD` | Password for that account, used by GameCI to activate a Unity Personal seat |
| `APP_STORE_CONNECT_KEY_ID` | Key ID for the App Store Connect team API key |
| `APP_STORE_CONNECT_ISSUER_ID` | Issuer ID shown in App Store Connect under Users and Access → Integrations |
| `APP_STORE_CONNECT_PRIVATE_KEY` | Full contents of the matching Apple `.p8` file, including both header lines and all line breaks |

Use a Unity account eligible for Personal with a free activation available and an Apple team key authorized for signing and uploads. Enter credentials only in GitHub's encrypted secret fields. Keep them out of source files, issues, chat, and workflow inputs. Review code and workflow changes before running a release. Forks need their own Apple team and bundle ID.

### Send a build

Select **Actions → iOS TestFlight → Run workflow**, select **master**, then run it. A push to master that changes Unity source or this workflow also requests a release when the head commit message contains `[testflight]`. Other matching pushes run checks only. If either set of credentials is missing, the summary reports a skipped upload.

If GitHub cancels a build because no Apple silicon runner is available, include `[intel-mac]` alongside `[testflight]` on the next qualifying push to use the Intel macOS 26 pool for that build. The iPhone target stays the same.

Check the **Build, sign and upload to TestFlight** job and wait for Apple's processing in **App Store Connect → Shiver River → TestFlight**. A green check on the gameplay job alone does not mean a build was uploaded. Verify touch controls, sound, safe areas, and frame rate on an iPhone. Inviting testers and releasing on the public App Store are separate steps.

## Source map

| File | Role |
| --- | --- |
| `Assets/SkatingRun.cs` | Standalone C# movement, obstacle generation, contact tests, recovery, score, and timer |
| `Assets/RapidFreezeGame.cs` and `Assets/Hud.cs` | Game states, keyboard and touch input, menus, and end-of-run results |
| `Assets/WinterView.cs` and `Assets/Resources/` | Chase camera, reflected view, snow, sky, ice, and lighting |
| `Assets/Geometry.cs` and `Assets/Landscape.cs` | Reusable meshes for terrain, trees, cabin, water holes, and branches |
| `Assets/Skater.cs` and `Assets/SkatingAudio.cs` | Animated limbs, skate blades, scarf, spray, and synthesized sound effects |

The project uses Unity's built-in render pipeline and the legacy Input Manager. The simulation keeps the original game’s steering and collision rules. It uses a maximum 10 ms simulation step independent of the rendering frame rate. Lilita One and Nunito are bundled under the SIL Open Font License, with license files in `Assets/Resources`.
