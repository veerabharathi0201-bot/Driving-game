# Indian Driving Trainer (Unity 6, Android)

## What this project is
A realistic manual-car driving practice game for Indian learners, played on an Android phone in landscape. A first-person, right-hand-drive hatchback with a 5-speed manual gearbox, on Indian roads (keep left). The goal is to teach the order of actions (mirror, signal, clutch, gear, release, accelerate), clutch control (bite point, stalling, half-clutch on slopes) and reading Indian traffic. Final target: a mock RTO driving test.

Owner: Veera, RPA developer (UiPath, C#/.NET background), learning Unity. Explain Unity steps simply when she must click something herself.

## Veera has NO laptop (important)
She works only from her Android phone. So:
- Claude writes all code in Claude Code cloud sessions and pushes to GitHub: `veerabharathi0201-bot/Driving-game`.
- The Unity editor is never opened by hand. Scenes are built from code (Editor menu scripts that also run in batch mode via `-executeMethod`).
- **APKs are built by GitHub Actions with GameCI** (`game-ci/unity-test-runner`, `game-ci/unity-builder`) and published on the repo's **Releases** page, so she can download and install the APK in her phone's browser.
- Unity Personal licence: GameCI needs `UNITY_LICENSE` (the `.ulf` file contents), `UNITY_EMAIL` and `UNITY_PASSWORD` as GitHub repo secrets. Getting the `.ulf` needs one sign-in on a computer with Unity Hub (friend's laptop or browsing centre). Never commit the `.ulf`.
- Unity Remote is not usable (needs a PC). Every phone test is a fresh APK from CI.
- Explain any GitHub step as phone-browser steps (github.com in Chrome, "Desktop site" if a setting is hidden).

## How to work with me
- Before writing code, ask any doubt as a short one-line question.
- Deliver complete files, never partial snippets.
- Test before handing over:
  - Pure C# (drivetrain): `dotnet test DotnetTests` in the cloud session (needs `dotnet-sdk-8.0`). Fix failures.
  - Unity EditMode/PlayMode tests: run in GitHub Actions (GameCI test runner) before the build job.
- Work phase by phase. Do not start a phase until the previous phase passes its gate.
- Commit to Git after each working step with a clear message.
- Prefer building scenes from code (an Editor script menu item, also callable with `-executeMethod`) over manual click instructions, so the scene can be rebuilt any time.

## Folder layout
```
Assets/
  Scripts/                  DrivingTrainer.asmdef (runtime)
    Core/         AppBootstrap.cs (30 fps, landscape), FpsOverlay.cs, OrbitCamera.cs (Phase 1 demo)
    Vehicle/      Drivetrain.cs, IndicatorLogic.cs (pure C#), CarController.cs (bicycle model)
    Input/        namespace DrivingTrainer.Controls (not .Input: it would hide UnityEngine.Input)
                  DriverInput.cs (merges touch + keyboard), TouchPedal.cs, TouchSteeringWheel.cs, GearLeverUI.cs,
                  GearGate.cs + PedalRamp.cs (pure C#)
    Cockpit/      namespace DrivingTrainer.Hud: CockpitUI.cs (builds the touch screen at run time), UiKit.cs, TapButton.cs
    Feel/         CarFeel.cs (body pitch/roll, judder, shake), Haptics.cs (Android Vibrator), EngineAudio.cs (all sounds made in code)
    Instructor/   Instructor.cs, Penalties.cs
    Editor/       DrivingTrainer.Editor.asmdef (Editor only), ProjectSetup.cs (all settings from code),
                  SceneBuilder.cs (menu: Driving > Build Test Scene), BuildScript.cs (CI entry point)
  Tests/
    EditMode/     DrivetrainTests.cs, DrivingTrainer.Tests.EditMode.asmdef
  Scenes/         TestGround.unity
DotnetTests/      DotnetTests.csproj: runs the pure C# tests without Unity (outside Assets, Unity ignores it)
.github/workflows/build.yml  CI: .NET tests, Unity EditMode tests, APK build + GitHub Release
docs/SETUP.md     Veera's phone-friendly steps: licence, secrets, run build, install APK
```
Keep the drivetrain maths in plain C# (`Drivetrain.cs`) so it can be unit-tested without the editor.

## Drivetrain spec (already tuned and tested in a browser prototype; port these numbers)
Units SI. Run in FixedUpdate with 8 to 16 substeps (physics is stiff at the clutch).
- Car: mass 1000 kg, wheel radius 0.30 m, final drive 4.1, drivetrain efficiency 0.9, wheelbase 2.4 m, front-wheel drive.
- Gears: R −3.5, N 0, 1st 3.6, 2nd 2.1, 3rd 1.4, 4th 1.0, 5th 0.8.
- Engine: inertia 0.2 kg·m². Max torque (Nm) = clamp(95 − ((rpm − 3500)/3000)² × 45, 35, 95). Friction torque = 6 + rpm × 0.002. Rev limiter cuts throttle above 6400 rpm.
- Idle control (ECU): effective throttle = max(throttle, clamp((850 − rpm)/300, 0, 1) × 0.85). Idle ≈ 800 rpm.
- Stall: engine on and engine speed < 37 rad/s (~350 rpm) → engine off.
- Clutch pedal: 1 = fully pressed, 0 = released. Engagement e = clamp((0.72 − pedal)/0.42, 0, 1)². Bite point around pedal 0.55 (a setting).
- Clutch torque = e × 220 × tanh((ωengine − ωwheelSide)/3), where ωwheelSide = (v / r) × ratio × finalDrive.
- Engine: ω += (Tengine − Tclutch)/inertia × dt. Drive force = Tclutch × ratio × finalDrive × eff / r.
- Engine off: friction 12 + rpm × 0.004 slows it to 0.
- Resistances: brake up to 9000 N, handbrake 3200 N, rolling 160 N, drag 0.45 × v|v|, gravity along slopes. When nearly stopped (|v| < 0.03) and the forces are below the resistances, hold v = 0 (static friction).
- Keyboard pedal behaviour: gas ramps up 0.9/s and falls 2.5/s; brake ramps up 1.8/s, falls 4/s; clutch presses at 3/s, releases at 0.3/s inside the bite zone (0.30 to 0.72) and 2.2/s outside it. Touch pedals are analog (finger position) and override these.
- Rules: gear change needs clutch ≥ 0.85 while the engine runs, otherwise grind sound, haptic and a penalty. Reverse only when stopped. Engine start needs clutch pressed or neutral.

Phase 2 uses this model to drive Unity WheelColliders (motorTorque on the front wheels, brakeTorque on all, handbrake on the rear) or a simple kinematic bicycle model first, whichever gives stable results sooner. Ask Veera before switching.
Status: Phase 2 uses the kinematic bicycle model (CarController), as in the browser demo. Steering ratio 15 (450° → 30° wheels), grip limit 8.3 m/s². Pulling the lever to neutral needs no clutch.

## Tests the drivetrain must pass (EditMode) — all passing
1. Start in neutral with clutch released → engine runs, idles 750 to 850 rpm.
2. Clutch down, 1st gear, hold gas (~70%), release clutch over ~1.5 s → car moves, no stall, about 15 km/h after 3 s of gas.
3. Same but no gas and a fast release → stalls.
4. Start in 3rd gear with no gas → stalls.
5. Brake to a stop in gear without pressing the clutch → stalls.
6. Shift without clutch while engine runs → refused (grind).
7. On a 12.5% slope with handbrake on, clutch held at bite with gas (~70%), handbrake released → rolls back less than 0.3 m.
8. Shifting 1 → 2 → 3 with clutch → speed rises, rpm stays under 6500.

Tuning notes: with this model ~35% gas reaches only ~7 km/h in test 2, and ~40% gas on the 12.5% hill bogs to ~550 rpm and stalls. That matches real cars; the instructor should tell learners to hold ~1500–2000 rpm on hills.

## Phase plan (each phase ends with a gate)
**Phase 1 – Setup.** Unity 6 LTS project files (ProjectSettings, Packages/manifest.json with URP, Input System, Splines, Test Framework), folder layout, SceneBuilder that creates a flat practice ground with a box car and a camera, GitHub Actions (GameCI) that runs tests, builds the APK and publishes a Release.
Gate: an APK downloaded from GitHub Releases opens on her phone in landscape at a steady 30 fps.

**Phase 2 – The car.** Drivetrain.cs + tests above (done), CarController, keyboard input (for CI PlayMode tests), touch controls:
- Steering wheel bottom-left, drag in a circle, ±450° (1.25 turns), self-centres when released.
- Three tall analog pedals bottom-right in real order: CLUTCH, BRAKE, GAS. Pressure = how far the finger slides down; dashed bite line on the clutch.
- H-pattern gear lever (Maruti layout: 1 top-left, 2 bottom-left, 3/4 centre, 5 top-right, R bottom-right), dragged; blocks and grinds without clutch.
- Buttons: ENGINE start/stop, P handbrake, ◀ ▶ indicators (auto-cancel after the turn), horn.
- Simple cockpit camera on the right-hand seat, speedometer and tachometer, warning lights on stall.
- Engine sound pitched by rpm, stall thud, gear clunk, grind.
- Car feel: idle rock, clutch judder when slipping at low rpm, shake before stall, nose dip on braking, squat on acceleration, lean in turns. Phone vibration (Handheld.Vibrate is too coarse; use AndroidJavaObject Vibrator with short pulses) for stall, judder, speed breakers, collisions, gear changes.
Gate: on the phone, a learner can start, move off without stalling after a few tries, change 1→3 and back, stop, and the clutch feels right.

**Phase 3 – RTO ground.** 8-track (two circles radius 9 m, lane half-width 2.25 m, dimensions in a ScriptableObject), H-track reversing, hill ramp 12.5% with stop line, parking bays, cones. Instructor voice/text, penalties, pass at 70/100.
**Phase 4 – Town.** Small Tamil Nadu town with Splines roads: colony, market, main road with signals and a roundabout. Speed breakers, potholes. Three working mirrors with low-res render textures.
**Phase 5 – Indian traffic.** Two-wheelers, autos, buses, cars, pedestrians, cows and dogs, each with aggression/lane-discipline/honk values. Only the player car has full physics; traffic follows splines within ~150 m.
**Phase 6 – Lessons and mock RTO test,** night and rain, learner's licence quiz, performance pass (URP, baked lighting, LODs, ASTC, Low/Medium/High presets), Play Store internal testing.

## Versions
Unity 6000.3.28f1 (Unity 6.3 LTS; GameCI image `unityci/editor:ubuntu-6000.3.28f1-android-3`). URP 17.3.0, Input System 1.20.1, Splines 2.7.2, Test Framework 1.6.0, uGUI 2.0.0.
Active input handling = Both. Project settings are applied by `ProjectSetup.Apply()`; generated assets (URP asset, scene, materials) are rebuilt in CI.

## Android build settings
Package name `com.veera.drivingtrainer`, IL2CPP, ARM64, minimum API 26, target API 36, landscape only, target 30 fps (`Application.targetFrameRate = 30`). Test on Veera's phone and one cheaper phone; Unity does not support Android emulators.
For sideloading, allow "Install unknown apps" for the phone's browser. CI builds are signed with the release keystore (PKCS12, alias `drivingtrainer`, valid to 2056) from the secrets ANDROID_KEYSTORE_BASE64, ANDROID_KEYSTORE_PASS, ANDROID_KEYALIAS_NAME, ANDROID_KEYALIAS_PASS (BuildScript.ApplySigning), so updates install over the previous version. Builds 1-7 were debug-signed. The only readable copy of the key is on the owner's laptop (Documents\DrivingTrainer-signing); never commit it.
