# Rapid Freeze

Skate down a winding frozen river through snowy forests and fields. Keep as many of your 100 points as you can before time runs out.

There are two independent versions. [Open the Unity project](Unity/README.md) for the C# game, or use the browser version below. GitHub Pages publishes only the browser version.

## Play

[Play Rapid Freeze in your browser](https://brianhoulihan.github.io/rapidfreeze/). No installation is needed.

Open **Rapid Freeze.html** in a WebGL 2 browser. The standalone file includes the game, fonts, and audio synthesis, so it works offline. If you have only the source files, follow the build steps below.

The game opens in **Dusk** mode. Choose **Day** on the start screen for daylight. The preview changes immediately, and your choice stays active for replays. Both modes use the same course and scoring.

The run lasts 60 seconds by default. Select the timer before starting to pick a preset or enter 1–3,600 whole seconds.

- Press **A / D** or **← / →** to steer. On touchscreens, hold the left or right side.
- Press **Space** to start or pause. **Esc** also toggles pause during a run.
- The skater follows the bends automatically and gains speed as the run progresses.
- Holes cost 15 points, branches cost 10, and bank hits cost 5. A short recovery period prevents a single impact from draining the score.
- Your score stops at zero. You can keep skating until the timer expires, then review your run and try a new obstacle layout.

## Build

Use Node.js 22 or newer. Run these commands from the project directory.

```sh
npm ci
npm run build
```

This writes the portable **Rapid Freeze.html** file and the assets under `build/` used by `index.html`. For development, `npm run dev` watches the source and serves it at [localhost](http://127.0.0.1:5173/). Refresh the browser after changes.

## Publish

Pushing to `master` runs the [Pages workflow](.github/workflows/pages.yml). It runs the tests, builds the game, and publishes the standalone HTML as `index.html`. The site has no external assets to upload separately.

## Verify

- `npm test` checks the simulation, scoring, and course generation.
- `npm run test:browser` builds the game, tests the controls in headless Chrome, and saves screenshots under `build/`.
- `node tests/preview.mjs --live` runs those browser checks against the published game after a deployment.
- `npm run benchmark` runs a ten-second frame timing sample against the most recent build.
- `node tests/UnityChecks/compare.mjs` runs the C# simulation against the browser game with identical seeds and steering inputs. It needs the .NET 9 SDK and includes a 3,600-second course.

The browser checks look for Chrome or Edge on Windows and Chrome or Chromium on Linux. Set `CHROME_PATH` to select another Chromium executable.

## Source

The simulation lives in `src/course.js`, including the penalty values and obstacle spacing. The game loop and controls live in `src/game.js`. Three.js renders the procedural landscape, ice, and animated skater. The build embeds the licenses for Three.js and the Lilita One and Nunito fonts.
