# Getting the game onto your phone (no laptop needed)

GitHub builds the game for you in the cloud. You do steps 1 and 2 **once**, then step 3 and 4 every time you want a new version.

## 1. Get the Unity licence file (one time, needs a computer for ~20 minutes)
Unity only lets a free (Personal) licence be activated by signing in on a computer. A friend's laptop or a browsing centre is fine. Nothing stays installed for you afterwards if you uninstall.

1. On the computer, download and install **Unity Hub** from unity.com/download (you do **not** need to install the Unity editor).
2. Open Unity Hub and **sign in** with your Unity account (create one free if needed).
3. Click the ⚙ **Preferences** (top-left, next to your profile) > **Licenses** > **Add** > **Get a free personal license** > **Agree**.
4. Find the licence file:
   - Windows: `C:\ProgramData\Unity\Unity_lic.ulf` (ProgramData is hidden: type the path into File Explorer's address bar)
   - Mac: `/Library/Application Support/Unity/Unity_lic.ulf`
5. Open `Unity_lic.ulf` in Notepad and keep it open for step 2. Do **not** send this file to anyone or put it in the repo.
6. When finished on a shared computer: in Unity Hub, sign out, and delete the `.ulf` file.

## 2. Add three secrets to the GitHub repo (one time; easiest on the same computer)
1. Open github.com/veerabharathi0201-bot/Driving-game
2. **Settings** > **Secrets and variables** > **Actions** > **New repository secret**. Add these three:

| Name | Value |
|---|---|
| `UNITY_LICENSE` | the **whole** text of `Unity_lic.ulf` (Ctrl+A, Ctrl+C in Notepad, then paste) |
| `UNITY_EMAIL` | your Unity account e-mail |
| `UNITY_PASSWORD` | your Unity account password |

On a phone, the Settings tab only appears in Chrome's **Desktop site** mode (⋮ menu > Desktop site).

## 3. Build the APK (every time you want a new version, from your phone)
1. Open the repo in Chrome > **Actions** tab.
2. Tap **Test and build APK** on the left (in Desktop site mode) > **Run workflow** > **Run workflow**.
3. Wait about 20 to 30 minutes (the first build is the slowest). A green tick means it worked.
   A red cross: tell Claude, and it will read the error log.

(Claude can also start a build itself by putting `[apk]` in a commit message.)

## 4. Install on your phone
1. Repo home page > **Releases** (right side, or scroll down on mobile) > the newest **Driving Trainer build N**.
2. Under **Assets**, tap `DrivingTrainer.apk` to download it.
3. Open the downloaded file. If Android asks, allow **Install unknown apps** for Chrome, then go back and tap **Install**.
4. If Play Protect warns about an unknown app, tap **More details** > **Install anyway** (it's your own app).
5. If an update will not install ("App not installed"), uninstall the old Driving Trainer first. (We'll add a permanent signing key later so updates install over the top.)

## Phase 1 gate check
Open the app and hold the phone sideways. You should see a red box car on a road with a camera slowly circling it.
In the top-left box, **FPS** should sit at **30** and **Min 10 s** should stay green (27 or more).
Tell Claude what you see, plus your phone model.
