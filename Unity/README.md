# Rapid Freeze for Unity

This folder is a standalone Unity 6.3 LTS project. It contains the C# game, scene, shaders, and fonts. The player generates the landscape, skater, and audio locally. No browser, JavaScript, npm install, or network connection is needed to play a built copy.

## First launch

1. Install [Unity 6000.3.28f1](https://unity.com/releases/editor/whats-new/6000.3.28f1) in Unity Hub and activate your Unity license.
2. In Unity Hub, use **Add** and select the **Unity** folder containing `Assets`, `Packages`, and `ProjectSettings`. On Windows with the default editor location, you can also double-click **Open Rapid Freeze in Unity.cmd** in the parent folder. For a custom location, the launcher accepts the full path to Unity.exe in the `UNITY_EDITOR` environment variable.
3. Open **Assets → River** or choose **Rapid Freeze → Open river**. Press **Play**. The scene hierarchy starts with a single Rapid Freeze object. The camera, skater, scenery, and menus appear when Play mode starts.

## Play

- Choose **Dusk** (default) or **Day**. Tap the clock to set a run from 1 to 3,600 seconds. The default is 60.
- Start with **Start skating**, Space, or Enter. Steer with A and D, the arrow keys, or by holding the left or right side of the screen. You can also click and hold with the mouse.
- Each run begins with 100 points. Ice holes cost 15, branches cost 10, and riverbanks cost 5. A short grace period protects you from repeated penalties. The timer keeps running at zero points.
- Press Space or Escape, or tap **II**, to pause. Resume, restart, or go back to the menu. After time runs out, review the breakdown and try a new course.

## Verify and build

Choose **Rapid Freeze → Check project** to check the scene asset, shader imports, fonts, and opening collision. For a quick play check, stay centered for three seconds. The skater should miss the first two obstacles, then hit the first center hole and drop to 85 points. Pause and resume, try both lighting presets, and set a short run to check the results and replay buttons.

Choose **Rapid Freeze → Build Windows player** to create `Builds/Windows/Rapid Freeze.exe`. Keep the entire output directory together. From a terminal with the project closed, the corresponding Unity editor arguments are `-batchmode -quit -projectPath "<absolute path to Unity folder>" -executeMethod RapidFreeze.Editor.RiverTools.BuildWindows`.

For iPhone, use Unity's iOS Build Support module and switch to the iOS target in Build Profiles. Set your own bundle ID and signing team, then build the generated Xcode project on macOS. Verify touch controls, sound, safe areas, and frame rate on a physical device before distribution.

## Source map

| File | Role |
| --- | --- |
| `Assets/SkatingRun.cs` | Standalone C# movement, obstacle generation, contact tests, recovery, score, and timer |
| `Assets/RapidFreezeGame.cs` and `Assets/Hud.cs` | Game states, keyboard and touch input, menus, and end-of-run results |
| `Assets/WinterView.cs` and `Assets/Resources/` | Chase camera, reflected view, snow, sky, ice, and lighting |
| `Assets/Geometry.cs` and `Assets/Landscape.cs` | Reusable meshes for terrain, trees, cabin, water holes, and branches |
| `Assets/Skater.cs` and `Assets/SkatingAudio.cs` | Animated limbs, skate blades, scarf, spray, and synthesized sound effects |

The project uses Unity's built-in render pipeline and the legacy Input Manager. The simulation keeps the original game’s steering and collision rules. It uses a maximum 10 ms simulation step independent of the rendering frame rate. Lilita One and Nunito are bundled under the SIL Open Font License, with license files in `Assets/Resources`.
