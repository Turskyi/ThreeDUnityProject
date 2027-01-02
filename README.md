[![Stand With Ukraine](https://raw.githubusercontent.com/vshymanskyy/StandWithUkraine/main/banner-direct-single.svg)](https://stand-with-ukraine.pp.ua)

# Dim Time

A full 3D platformer game where players control Dim the hero in 360-degree 3D space, jumping across floating islands, dodging 3D hazards, stomping enemies, and exploring magical realms.

## PROJECT SPECIFICATION

• Programming language: [C#](https://learn.microsoft.com/en-us/dotnet/csharp/tour-of-csharp/);

• Interface: [Unity 3D](https://unity.com/unity-hub);

• SDK: [Unity](https://unity.com/developer-tools);

• Web content hosting: [Firebase Hosting](https://firebase.google.com/docs/hosting);

• Domain: [unitythreedgame.web.app](https://unitythreedgame.web.app);

• macOS TestFlight Beta: [testflight.apple.com/join/xnCDEcG4](https://testflight.apple.com/join/xnCDEcG4);

• CI/CD: [GitHub Actions](https://docs.github.com/en/actions) is used to deploy the updated game to [unitythreedgame.web.app](https://unitythreedgame.web.app) after every push to the main branch.

---

## The World of Dim Time

Set in the parallel homage multiverse inspired by animated fantasy cartoons like *Adventure Time* (specifically the parallel universe concept of *Fionna and Cake*):

* **Main Hero:** **Dim** (a brave 3D pixel/low-poly hero, short for Dmytro).
* **The Multiverse Setting:** Dim steps through an Aurora Dimensional Rift into a 3D realm of floating sky islands, ancient sun temples, 3D crystal caverns, and enchanted mountain forests infused with **Ukrainian and Canadian cultural semantics and folklore**:
  * **Ukrainian Semantics:** 3D Pysanka (Easter egg) Sun Compasses, 3D Trypillian solar temple pillars, Carpathian Pine Peaks, Dnipro River Glaciers, Bandura chimes, Sunflower Glades, Tryzub Hero Flags.
  * **Canadian Semantics:** 3D Maple-Aurora skies, Rocky Mountain Ledges, Prairie Horizon Caverns, Great Shield Granite Towers, 3D Inuksuk landmarks, Beaver-Dam floating log platforms.
  * **Whimsical Adventure Vibe:** Playful 3D enemy stomping, floating retro text popups (*"MATHEMATICAL!"*, *"ALGEBRAIC!"*, *"РОМБІЧНО!"*), secret waving snails, bacon pancakes, and crystal gems.

---

## How to Run & Test Locally

### Option 1: Play Instantly in Unity Editor (Recommended)

1. Open [Unity Hub](https://unity.com/unity-hub).
2. Click **Add** (or **Open Project from disk**) and select `/Users/dmytro/development/unity/ThreeDGameProject`.
3. Open the project in Unity.
4. In the **Project** window, navigate to `Assets/Scenes/` and double-click `Start Screen.unity` (or `Level 1.unity`).
5. Press the **Play** button (`▶`) in the Unity Editor toolbar to test all game features and code changes instantly.

### Option 2: Build & Preview WebGL in Browser

> **Note:** A WebGL static server (like Python's `http.server`) only serves already compiled WebGL files. You must generate a new WebGL build in Unity whenever you modify C# scripts or scenes before serving the `build/` folder.

#### Step 1: Generate a New WebGL Build in Unity
1. Open the project in **Unity Editor**.
2. Go to **File > Build Settings...**
3. Ensure all campaign scenes (including `Start Screen`, all `Level` scenes, and `End Screen`) are listed in **Scenes In Build**.
4. Select **WebGL** as the Platform.
5. Click **Build** and choose the `build/` directory in the project root.

#### Step 2: Serve the `build/` Folder Locally
Once Unity finishes building:

* **Using Python:**
  ```bash
  cd build
  python3 -m http.server 8000
  ```
  Then open **`http://localhost:8000`** in your browser.

* **Using Node.js (`npx serve`):**
  ```bash
  npx serve build
  ```

---

## How to Deploy & Release to Web (Firebase Hosting)

To update and release the live web version hosted on **[unitythreedgame.web.app](https://unitythreedgame.web.app)**:

### Step 1: Build WebGL in Unity (Standard Native Build)
1. Open Unity Editor and go to **File > Build Settings...**
2. Select **WebGL** under **Platform** (click *Switch Platform* if needed).
3. Ensure all campaign scenes (`StartScreen`, `Level01` through `Level08`, `EndScreen`) are checked in **Scenes In Build**.
4. Click **Build** and choose the `build/` directory in the project root.

### Step 2: Deploy to Firebase Hosting
1. Open terminal in the project root and run:
   ```bash
   npx -y firebase-tools@latest deploy --only hosting
   ```
2. Your updated game is live at **[unitythreedgame.web.app](https://unitythreedgame.web.app)**!

---

### Alternative: Automated CI/CD Deployment (GitHub Actions)
1. Commit & push the updated `build/` files:
   ```bash
   git add build/
   git commit -m "Update WebGL build for Firebase Hosting"
   git push origin main
   ```
2. GitHub Actions automatically deploys the compiled WebGL files in `build/` directly to **[unitythreedgame.web.app](https://unitythreedgame.web.app)** after every push to `main`!

---

## macOS TestFlight Beta Testing

Join the public macOS beta on Apple TestFlight:
👉 **[https://testflight.apple.com/join/xnCDEcG4](https://testflight.apple.com/join/xnCDEcG4)**

---

## How to Release on macOS App Store (App Store Connect)

### Step 0: Register App ID on Apple Developer Portal
1. Go to [developer.apple.com/account](https://developer.apple.com/account) → **Certificates, Identifiers & Profiles** → **Identifiers**.
2. Click **`+`** -> Select **App IDs** -> **App**.
3. Set **Description:** `Dim Time` | **Bundle ID (Explicit):** `com.turskyi.dimtime`.
4. Click **Register**.

### Step 1: Create App Entry on App Store Connect
1. Go to [appstoreconnect.apple.com](https://appstoreconnect.apple.com) → **My Apps** → Click **`+` (New App)**.
2. Select **Platform:** `macOS` | **Name:** `Dim Time`.
3. **Bundle ID:** Select `com.turskyi.dimtime` | **SKU:** `com.turskyi.dimtime`.
4. Click **Create**.

### Step 2: Export Xcode Project from Unity
1. In Unity Editor, go to **File > Build Settings...**
2. Ensure all campaign scenes (including `Start Screen`, all `Level` scenes, and `End Screen`) are checked under **Scenes In Build**.
3. Platform: Select **Windows, Mac, Linux** → Target Platform: **macOS**.
4. Check **Create Xcode Project**.
5. **Version & Build Number Check:**
   * Go to **Player Settings... > Player**:
   * Set **Product Name:** `Dim Time`
   * Set **Version:** e.g., `1.0.0` *(Marketing Version)*.
   * Under **Other Settings > Build Number:** Set build number *(App Store Connect requires a higher Build Number for every new upload)*.
6. Click **Build** and select an output directory (e.g. `macOS_Xcode_Build`).

### Step 3: Configure Xcode & Perform Mandatory Smoke Test
1. Open the exported `.xcodeproj` file in **Xcode**.
2. In **Signing & Capabilities**:
   * Check **Automatically manage signing** and select your **Apple Developer Team**.
   * Click **`+ Capability`** -> Add **App Sandbox** *(required by Apple)*.
3. In **Build Settings** → Set **macOS Deployment Target** to **`14.0`** (or `12.0`+).
4. **MANDATORY SMOKE TEST:**
   * In the top destination bar, select **My Mac** as the run destination.
   * Click **Run (`▶`)** in Xcode to launch the app locally.
   * Click **Start Game**, navigate Dim in 3D across the map, jump on platforms, and verify no crashes/freezes occur.
   * Press **Stop (`■`)** in Xcode once verified.

### Step 4: Archive & Upload to App Store Connect
1. In Xcode's top menu bar, select **Product > Archive**.
2. In the **Organizer** window, select the archive > Click **Distribute App**.
3. Select **App Store Connect** > Click **Upload**.
4. Xcode will sign, validate, and upload your build directly to App Store Connect.

### Step 5: Submit for Review
1. Go to [appstoreconnect.apple.com](https://appstoreconnect.apple.com) > Select **Dim Time**.
2. Scroll to the **Build** section > Click **`+`** and attach the uploaded build.
3. Add screenshots (1280x800 or 2880x1800 PNG), description, support URL, and privacy policy URL.
4. Click **Submit for Review**!
