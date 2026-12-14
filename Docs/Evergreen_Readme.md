# ITD Assignment 1

**Sheryn**

**Project Name:** Evergreen

**Read Me & Walkthrough**

**Submission date:** 20 December 2026 (extended deadline)

**DDA implementation (Firebase, authentication, web dashboard):** Kamun

---

## Application Overview

Evergreen is an educational mobile augmented reality (AR) application designed to introduce users to indoor plant care. Through exploring a virtual greenhouse and completing interactive tasks such as pruning and watering, users learn essential plant maintenance techniques in an engaging and immersive environment.

The project has three parts that work together:

- a **Unity AR mobile app** (AR gameplay, plant care, login);
- a **Firebase backend** (Authentication and Realtime Database);
- a **web administration dashboard** that reads and writes the same database in real time.

---

## Platform and Hardware Requirements

### Development Platform

- Unity 6.3 LTS (6000.3.13f1)
- AR Foundation
- XR Interaction Toolkit
- XR Simulation
- Windows operating system

### Unity Editor Requirements

- Computer capable of running Unity
- Keyboard and mouse
- Unity project files
- Configured XR Simulation environment

### Intended Mobile Platform

- ARCore-compatible Android device
- Functional rear camera
- Google Play Services for AR
- Evergreen image marker
- Sufficient lighting and a flat physical surface

### Web Dashboard Requirements

- Any modern browser (Chrome, Edge, Firefox, Safari)
- Internet connection for Firebase Authentication and Realtime Database
- No installation or build step

---

## Application Walkthrough

### Stage 1: Sign In / Register

Upon launching Evergreen, users are greeted with the Log In page. New users can register an account, while existing users can log in using their registered credentials. Successful authentication allows users to access the AR experience.

Accounts are handled by **Firebase Authentication** (email and password). The session persists across app restarts, and signing out returns the user to the Log In page.

### Stage 2: Scan the Evergreen Marker

Scan the Evergreen image marker to reveal a virtual 3D greenhouse. Users can press the floating Rotate button to explore the greenhouse from different angles. Successful image detection unlocks the Plant Log button.

The scan is also recorded in the database (`users/{uid}/scanned/{targetId}`), so the dashboard can show how many markers each player has found.

### Stage 3: Access the Plant Log

Users can view their overall progress and select one of two available plant-care missions: Pothos (Pruning) or Xanadu (Watering).

Overall progress is shown in the green Evergreen header as **`X/2 plants discovered`** (for example, `0/2` before any mission and `1/2` after the first). The counter is driven by the same value as the Plant Log and the web dashboard.

### Stage 4: AR Plant Placement

Move the camera to detect a flat surface. Click or tap a detected surface to place the selected plant and begin its care mission.

### Stage 5: Pothos — Pruning Mission

Read the plant information and care requirements. Press the Trim Plant button to activate the gardening shears animation, accompanied by snipping sound effects. Once both excess vines are removed, a Mission Complete popup appears and the progress bar updates.

### Stage 6: Xanadu — Watering Mission

Read the plant information and watering requirements. Drag the watering can towards the designated area beside the plant pot to trigger the pouring animation and watering sound effect. A Mission Complete popup appears upon successful completion.

### Stage 7: Final Completion

Each completed mission contributes 50% towards the overall progress. Once both missions are completed, a final congratulations screen is displayed. Users can select Return to Home to return to the scanning screen.

When both missions are complete, the header counter reads **`2/2 plants discovered`**, the user's record is marked `completed`, and the web dashboard updates without a page refresh.

---

## Key Controls

| Action | Unity Editor | Intended Mobile Controls |
|---|---|---|
| Enter login credentials | Keyboard | On-screen keyboard |
| Sign In / Register | Left click | Tap |
| Scan image marker | XR Simulation navigation | Move device camera |
| Rotate greenhouse | Left click | Tap |
| Select plant | Left click | Tap |
| Place plant | Left click | Tap detected surface |
| Prune Pothos | Click Trim button | Tap Trim button |
| Water Xanadu | Click and drag | Touch and drag |
| Navigate menus | Left click | Tap |

---

## Solution Guide and Completion Requirements

The application does not contain puzzles, quizzes or numerical answer keys. Instead, users complete two interactive plant-care tasks.

| Mission | Solution |
|---|---|
| Greenhouse discovery | Scan the Evergreen image marker successfully. |
| Pothos pruning | Place Pothos and press the Trim Plant button. |
| Xanadu watering | Place Xanadu and drag the watering can towards the designated watering area beside and above the pot. |
| Final completion | Successfully complete both plant-care missions. |

---

## DDA — Firebase, Authentication and Web Dashboard

### Overview

The DDA portion adds persistent accounts and live progress to the AR app, plus a browser-based administration dashboard. The Unity app and the web dashboard both talk to the same Firebase project, so a change made in one is visible in the other almost immediately.

| Item | Value |
|---|---|
| Firebase project | `dda-asg1-evergreen` |
| Realtime Database | `https://dda-asg1-evergreen-default-rtdb.asia-southeast1.firebasedatabase.app` |
| Firebase Unity SDK | 14.0.0 |
| Firebase JS SDK | 11.6.1 (compat, CDN) |
| Web dashboard | https://ka-mun.github.io/evergreen-dda-web/ |
| Source code | https://github.com/sheryn7/ITDxDDA (branch `integration-test`) |

### Database structure

```
admins/{uid}                         = true
users/{uid}/profile/displayName      string
users/{uid}/profile/email            string
users/{uid}/profile/createdAt        unix seconds
users/{uid}/profile/lastLogin        unix seconds
users/{uid}/progress/scannedCount    number
users/{uid}/progress/collectedCount  number
users/{uid}/progress/completed       boolean
users/{uid}/progress/updatedAt       unix seconds
users/{uid}/scanned/{targetId}       = true
users/{uid}/collected/{plantId}      = true
content/greenhouse/title             string
content/greenhouse/description       string
content/greenhouse/updatedAt         unix seconds
```

Progress is stored per account rather than in one global list, so a player can only change their own row. `collectedCount` is the single value used by the header, the dashboard table and the leaderboard; the `collected` map records which plants were completed.

### Authentication and error handling

Registration, sign-in, sign-out, password reset, persistent sessions and an administrator check are implemented in both Unity (`FirebaseAuthManager.cs`) and the web dashboard (`Web/public/app.js`).

| Case | What the user sees |
|---|---|
| Empty field | "Please enter your email." / "Please enter your password." |
| Malformed email | "That email address doesn't look right." |
| Password under 6 characters | "Passwords need at least 6 characters." |
| Existing email on register | "That email already has an account. Try signing in instead." |
| Wrong password | "Incorrect password. Please try again." |
| No such account | "No account found for that email. Tap CREATE ACCOUNT first." |
| Too many attempts | "Too many attempts. Wait a minute, then try again." |
| No connection | "Can't reach Firebase. Check your internet connection." |
| Non-admin on the dashboard | "This account is not an admin." and signed out |
| Forgot password | Reset email sent; the same message is shown even for unknown addresses |

The form is disabled while a request is in flight, and a failed Firebase start can be retried without restarting the app.

### Real-time data flow

**Unity → Firebase → web**

1. Scanning the marker writes `users/{uid}/scanned/{targetId} = true` and increases `scannedCount`.
2. Completing Pothos or Xanadu writes `users/{uid}/collected/{plantId} = true` and increases `collectedCount`.
3. The header immediately shows the new value (`1/2`, then `2/2`).
4. The dashboard's live `users` listener updates the player row and leaderboard with no refresh.

**Web → Firebase → Unity**

1. The administrator edits the greenhouse title or description and presses SAVE.
2. `content/greenhouse` is updated in the database.
3. The running app receives the change through `GreenhouseContent.cs`, caches it and logs that the new content arrived.

### Security rules and indexes

```json
{
  "rules": {
    ".read": false,
    ".write": false,
    "admins": {
      "$uid": { ".read": "auth != null && auth.uid === $uid", ".write": false }
    },
    "users": {
      ".read": "auth != null && root.child('admins').child(auth.uid).val() === true",
      ".indexOn": ["progress/collectedCount"],
      "$uid": {
        ".read": "auth != null && auth.uid === $uid",
        ".write": "auth != null && auth.uid === $uid"
      }
    },
    "content": {
      ".read": true,
      ".write": "auth != null && root.child('admins').child(auth.uid).val() === true"
    }
  }
}
```

- Players can read and write only their own `users/{uid}` node.
- Administrators can read all of `users`, which the dashboard needs.
- `content` is publicly readable but only administrators can change it.
- The `progress/collectedCount` index keeps the ordered leaderboard query fast and removes Firebase's "unindexed query" warning.

Checked against the live database: `GET /users.json` returns **401** without a token and **200** as an administrator; `GET /content.json` returns **200**; a player write to another user's node is rejected.

### Web dashboard

The dashboard is a static site (plain HTML, CSS, JavaScript and the Firebase compat CDN) deployed with GitHub Pages at **https://ka-mun.github.io/evergreen-dda-web/**.

- **Players table (live):** email, plants discovered, scans, completed and last login for every account.
- **Leaderboard:** top 10 players ordered by `progress/collectedCount`.
- **Content editor:** greenhouse title and description, written to `content/greenhouse`.
- **Connection pill:** `Live` / `Reconnecting.` from `.info/connected`.
- **Admin gate:** non-admin accounts are signed out after the check.
- **Responsive layout:** below 720 px the top bar stacks, the table becomes per-player cards and the content editor moves under the leaderboard.

### Fallback and offline behaviour

| Layer | Mechanism |
|---|---|
| Unity startup | `FirebaseBootstrap` retries initialisation and reports its state; the UI can retry |
| Unity data | `KeepSynced(true)` on progress and content; writes are guarded and report a readable error |
| Unity content | The last successful payload is cached in `PlayerPrefs` |
| Web | The connection pill shows `Live` / `Reconnecting.`; SAVE is disabled while offline and explains why |
| Both | Listeners are detached on sign-out so no stale callbacks run |

### How to run

**Unity / Android**

1. Open the project in Unity 6.3 LTS (6000.3.13f1).
2. `Assets/Scenes/Login.unity` is scene 0 and `Assets/Scenes/ITDxDDA.unity` is scene 1.
3. The Firebase configuration (`Assets/google-services.json`) is already included.
4. Press Play to test in the Editor with XR Simulation, or use **DDA → Build Android APK** to produce `Submission/DDA_Asg1_Evergreen.apk`.
5. Install on a phone with `adb install -r Submission/DDA_Asg1_Evergreen.apk`.

**Web**

1. Open https://ka-mun.github.io/evergreen-dda-web/.
2. Or serve `Web/public` locally (`npx serve .`); the Firebase config is at the top of `Web/public/app.js`.

**Demonstration account:** `123@gmail.com` / `[demo password — see submission note]`. This account is also the administrator (`admins/<uid> = true`).

### Project structure

```
ITDxDDA/
├─ Assets/
│  ├─ Scenes/            Login.unity, ITDxDDA.unity
│  ├─ Scripts/           gameplay scripts
│  │  └─ Firebase/       auth, database, HUD, greenhouse content, player data
│  ├─ Prefabs/           Pothos, Xanadu, shears, wateringCan
│  ├─ Models/            greenhouse model, textures and licence
│  ├─ Image/             UI art, logo, banners
│  ├─ Audio/             snipSFX, waterSFX
│  ├─ Editor/            DDA menu tools and Android build script
│  └─ XR/                AR Foundation loader and simulation settings
├─ Web/
│  ├─ public/            index.html, app.js, styles.css
│  ├─ database.rules.json
│  ├─ firebase.json
│  └─ .firebaserc
├─ Docs/                 readme, checklist and video plan
├─ Submission/           APK, PDFs, web ZIP, database JSON, video
└─ ProjectSettings/
```

### DDA testing

- **Mobile:** the ARM64 APK was installed and launched on a Xiaomi Redmi 15C. The install, Evergreen login screen, Firebase email/password sign-in, live header counter and sign-out were verified on the device.
- **AR interaction:** the Redmi 15C is not ARCore-certified, so the AR session cannot start on it. Scanning, plant placement, pruning and watering were tested in Unity Play mode with XR Simulation, against the live Firebase project.
- **Web:** sign-in, live players table, leaderboard, content editor, connection pill and the admin gate were tested on the deployed site.
- **Two-way integration:** completing a plant in the app updates the dashboard without a refresh; saving content on the dashboard reaches the running app.

### DDA feature checklist

| Feature | Marks | Evidence |
|---|---:|---|
| Deployed to a mobile device | 2 | Firebase-enabled ARM64 APK installed and launched on the Redmi 15C; login, Firebase session, header counter and sign-out verified |
| Realtime Database rules and indexes | 3 | Rules published; `users/.indexOn = ["progress/collectedCount"]`; 401/200 checks |
| Handling of user authentication issues | 5 | Register, login, logout, reset, persistent session, admin gate and plain-English errors |
| Sensible deployed web frontend | 3 | https://ka-mun.github.io/evergreen-dda-web/ |
| Web admin frontend real-time with Firebase | 10 | Live table, indexed leaderboard, content editor, connection pill |
| Full end-to-end integration (Web + Unity + Firebase) | 5 | App plant completion → dashboard updates; dashboard SAVE → app receives content |
| User-friendly error messages | 3 | Mapped Firebase errors in Unity and on the web |
| Seamless fallback for Database/Auth | 3 | Retry, KeepSynced, PlayerPrefs cache, connection pill |
| Purposeful UI placement | 4 | Counter reused inside the Evergreen header; only a small Sign Out button added |
| Responsive web design | 2 | 720 px breakpoint; stacked player cards and full-width controls |

---

## Known Limitations and Bugs

- The simulation environment may display an additional floating detected plane near the image marker during plant placement. Plane visualisations disappear once the plant is successfully placed.
- AR tracking and placement accuracy on mobile devices may vary depending on lighting conditions, camera movement and the available physical surfaces.
- The watering interaction uses a custom mouse and touchscreen dragging script instead of XR Grab Interactable and XR Socket Interactor.
- AR scanning could not be tested on the Redmi 15C because the model is not ARCore-certified; AR gameplay was tested with XR Simulation.
- Administrator rights are a database flag (`admins/<uid>`), not a Firebase custom claim. Adding an administrator requires writing that node.
- The plants-discovered total is fixed at **2** in `GardenGoal.TotalPlants`, matching the current Plant Log (Pothos and Xanadu).
- The leaderboard shows the top 10 players only.
- The APK is debug-signed, which is fine for assignment submission but not for store distribution.

---

## References and Asset Credits

### Development Tools

- Unity — AR application development and gameplay programming
- AR Foundation — AR image tracking and plane detection
- XR Interaction Toolkit — AR interaction infrastructure
- XR Simulation — AR gameplay testing within Unity Editor
- Canva — Interface and graphic design
- Adobe Illustrator — Image preparation and background removal
- Firebase (Authentication and Realtime Database) — Unity SDK 14.0.0 and JS SDK 11.6.1
- GitHub Pages — web dashboard hosting
- Google Fonts (Bowlby One, Inter, Reddit Mono) — web typography

### 3D Models and Materials

- Greenhouse model by Ally Furnish, obtained from Sketchfab.
  Source: https://skfb.ly/orCwW (CC-BY-4.0)
- Pothos, Xanadu, gardening shears and watering can models and animations created by Sheryn Batrisyia.
- Evergreen image marker created by the team.

### Audio Assets

- Sound Effects by freesound_community, obtained from Pixabay.
  Source: https://pixabay.com/sound-effects/

### Documentation and Research

- Firebase Authentication — https://firebase.google.com/docs/auth
- Firebase Realtime Database — https://firebase.google.com/docs/database
- Realtime Database security rules — https://firebase.google.com/docs/database/security
- Indexing data — https://firebase.google.com/docs/database/security/indexing-data
- Unity AR Foundation manual — https://docs.unity3d.com/Packages/com.unity.xr.arfoundation@6.5/manual/index.html
- ARCore supported devices — https://developers.google.com/ar/devices
- MDN Web Docs — https://developer.mozilla.org

### AI Assistance

Parts of the C# Firebase scripts (`FirebaseAuthManager`, `FirebaseDatabaseManager`, `PlayerData`, `HudController`, `GreenhouseContent`, `ScanReporter`, `LoginSceneController`, `PlantPlacement`), the editor setup tools (`DDALoginUISetup`, `DDALoginSceneSetup`, `DDAHudLayout`) and the web dashboard (`Web/public/app.js`, `index.html`, `styles.css`) were drafted with the assistance of an AI coding assistant (OpenCode — Big Pickle model, Claude, December 2026). All generated code was reviewed, tested and modified by the team before submission.

---

## Submission Contents

| File | Description |
|---|---|
| `DDA_Asg1_Evergreen.apk` | Firebase-enabled Android build |
| `DDA_Asg1_Readme.pdf` | This document |
| `DDA_Asg1_FeatureChecklist.pdf` | Feature checklist with evidence |
| `DDA_Asg1_Evergreen_Web.zip` | Web dashboard source |
| `DDA_Asg1_Evergreen_Database.json` | Realtime Database export with sample data |
| `DDA_Asg1_Evergreen_Video.mp4` | Walkthrough video |
| `DDA_Asg1_GithubLink.txt` | Repository and live links |
