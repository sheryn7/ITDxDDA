# Evergreen — ITDxDDA Assignment 1 (DDA)

**Module:** ITD — Immersive Media
**Class:** Diploma in Immersive Media, Year 2 (2026/27), Semester 2.2
**Team:** Kamun (Kamun4277@gmail.com) · Sheryn Batrisyia
**Submission date:** 20 December 2026 (extended deadline)

---

## 1. What the application is

*Evergreen* is an AR greenhouse experience. The player points an Android phone at a
printed image target, a 3D greenhouse appears, and finding and caring for the plants
records progress in Firebase. A separate web dashboard lets an administrator watch
players and edit greenhouse content; the running app receives those content edits in
real time.

This document covers the **DDA (data-driven application)** side of the assignment:
Firebase Authentication, Realtime Database, the web administration frontend, and the
integration between Unity and Firebase. The AR scene and 3D models were produced by
Sheryn Batrisyia; the final APK was built from the combined project by Kamun.

| Item | Value |
|---|---|
| Firebase project | `dda-asg1-evergreen` |
| Realtime Database | `https://dda-asg1-evergreen-default-rtdb.asia-southeast1.firebasedatabase.app` |
| Unity version | 6.3 LTS (6000.3.13f1) |
| Firebase Unity SDK | 14.0.0 |
| Firebase JS SDK | 11.6.1 (compat, CDN) |
| Web frontend | https://ka-mun.github.io/evergreen-dda-web/ |
| Source code | https://github.com/sheryn7/ITDxDDA |

---

## 2. Platforms and requirements

**Unity / mobile**
- Android phone with ARCore support (the delivered APK was installed and run on a
  **Xiaomi Redmi 15C**; that model is not ARCore-certified, so AR gameplay itself was
  tested in the Unity Editor with XR Simulation)
- Android 14 (API 34) or newer
- Internet connection for sign-in and first data load
- Unity 6.3 LTS with AR Foundation, Firebase Unity SDK 14.0.0

**Web dashboard**
- Any modern browser (Chrome, Edge, Firefox, Safari)
- No install, no build step: plain HTML/CSS/JavaScript + Firebase CDN
- Internet connection (Firebase Auth + Realtime Database)

---

## 3. How to run

### 3.1 Unity project
1. Open the project folder in Unity 6.3 LTS (6000.3.13f1).
2. Open `Assets/Scenes/Login.unity` — it is scene 0 in Build Settings and uses the team's
   own Log In / Register screen.
3. If the Firebase objects are missing, run `DDA > Fix Login Scene` from the menu bar. It
   adds the manager object and the controller script and wires every reference, without
   changing the screen's layout or styling.
4. Press Play, or build to an ARCore Android device.
5. Sign in with an existing account or tap **Register** to create one. The app then loads
   `Assets/Scenes/ITDxDDA.unity` (scene 1) with the HUD already signed in.

> Signing out always returns to `Login.unity`; no DDA login card is placed over the AR
> interface.

> **Demonstration account:** `123@gmail.com` / `[demo password — fill this in on the PDF only, not in the repo]`
> This account is also the administrator (`admins/<uid> = true`).

### 3.2 Web dashboard
1. Open the deployed URL, or serve `Web/public` locally:
   ```powershell
   cd Web/public
   npx serve .
   ```
   then open `http://localhost:3000`.
2. Sign in with the administrator account above.
3. The players table and leaderboard fill from Realtime Database immediately.

### 3.3 Building the Android APK
1. Connect the Android phone with **USB debugging** enabled.
2. In Unity, choose **DDA → Build Android APK** (menu item added by
   `Assets/Editor/DDABuildAndroid.cs`). It forces the ARM64 architecture that the
   Firebase Android libraries need and writes `Submission/DDA_Asg1_Evergreen.apk`.
3. From a terminal next to the Unity install:
   ```powershell
   adb install -r Submission/DDA_Asg1_Evergreen.apk
   ```
4. The APK is debug-signed, package `com.unity.template.ar_mobile`, min SDK 34 —
   the same package name as `Assets/google-services.json`, so Firebase starts
   without an "unauthorised build" error.

### 3.4 Administrator access
An account becomes an administrator when its uid exists under `admins/` in the
database:

```json
{ "admins": { "<uid>": true } }
```

The dashboard checks this node after sign-in. A normal player account can still sign
in, but sees *"This account is not an admin."* and is signed out.

---

## 4. What content is displayed

| Where | Content | Source |
|---|---|---|
| Login screen | Team's own Log In / Register design: email, password, confirm password, error line, page switch | `Assets/Scenes/Login.unity` + Firebase Auth |
| Evergreen header | Plants discovered out of the total (e.g. `1/2 plants discovered`) | `users/{uid}/progress` (live) |
| Unity content receiver | Latest greenhouse title/description, exposed to team UI through `GreenhouseContent.Changed`; no separate card is drawn | `content/greenhouse` (live) |
| Web — players table | Email, plants discovered, scans, completed, last login | `users` (live listener) |
| Web — leaderboard | Top 10 players by plants discovered, name + count | `users` ordered by `progress/collectedCount` |
| Web — content editor | Greenhouse title, description | `content/greenhouse` (read + write) |
| Web — connection pill | `Live` / `Reconnecting.` | `.info/connected` |

### Database shape

```
admins/{uid}                        = true
users/{uid}/profile/displayName     string
users/{uid}/profile/email           string
users/{uid}/profile/createdAt       unix seconds
users/{uid}/profile/lastLogin       unix seconds
users/{uid}/progress/scannedCount   number
users/{uid}/progress/collectedCount number
users/{uid}/progress/completed      boolean
users/{uid}/progress/updatedAt      unix seconds
users/{uid}/scanned/{targetId}      = true
users/{uid}/collected/{itemId}      = true
content/greenhouse/title            string
content/greenhouse/description      string
content/greenhouse/updatedAt        unix seconds
```

---

## 5. Security rules and indexes

Rules are enforced server-side, so the web client cannot read or write anything the
signed-in user is not entitled to.

```json
{
  "rules": {
    ".read": false,
    ".write": false,

    "admins": {
      "$uid": {
        ".read": "auth != null && auth.uid === $uid",
        ".write": false
      }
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

What this gives us:

- **Players** can read and write only `users/<their own uid>`.
- **Administrators** can read all of `users`; the leaderboard query therefore works.
- **Content** is publicly readable (the Unity app reads it after sign-in) but only
  administrators can change it.
- `.indexOn: ["progress/collectedCount"]` keeps the ordered leaderboard query fast and
  stops Firebase warning about unindexed queries.

**Verified behaviour**

| Request | Result |
|---|---|
| `GET /users.json` with no token | `401 Permission denied` |
| `GET /users.json` as administrator | `200` with all users |
| `GET /content.json` with no token | `200` |
| `PUT /content/greenhouse` as player | `401 Permission denied` |

---

## 6. Authentication handling

Implemented in `FirebaseAuthManager.cs` (Unity) and `app.js` (web).

| Case | What the user sees |
|---|---|
| Empty email / password | "Please enter your email." / "Please enter your password." |
| Malformed email | "That email address doesn't look right." |
| Password under 6 characters | "Passwords need at least 6 characters." |
| New account, existing email | "That email already has an account. Try signing in instead." |
| Wrong password | "Incorrect password. Please try again." |
| No such account | "No account found for that email. Tap CREATE ACCOUNT first." |
| Firebase "internal error" on first sign-in | "Couldn't sign in with those details. New here? Tap CREATE ACCOUNT first." |
| Too many attempts | "Too many attempts. Wait a minute, then try again." |
| No connection | "Can't reach Firebase. Check your internet connection." |
| Email sign-in disabled in console | "Email sign-in is disabled in the Firebase console." |
| Build package not authorised | "This build isn't authorised in Firebase. Check the package name in Player Settings." |
| Web: non-admin account | "This account is not an admin." |
| Forgot password | Reset email sent; message shown even if the address is unknown (avoids account enumeration) |

The web dashboard uses shorter variants of the same messages (for example
"Email or password is incorrect.") because the login form is the only place errors are
shown there.

Additional behaviour:

- Session persists across app restarts (`auth.CurrentUser` is restored).
- Sign-out clears all database listeners and returns to the Login scene.
- The sign-in form is disabled while a request is in flight.
- Retrying after a failed Firebase start re-runs initialisation instead of asking the
  user to restart.

---

## 7. Real-time behaviour and fallback

**Unity → Firebase → web**
1. `ScanReporter` detects a tracked image and writes
   `users/{uid}/scanned/{targetId} = true`, incrementing `scannedCount`.
2. Completing a plant task in the plant log (trimming the pothos, watering the xanadu)
   calls `MarkPlantCollected`, which writes `users/{uid}/collected/{plantId} = true`
   and increments `collectedCount`.
3. The HUD shows the new count as `1/2 plants discovered`.
4. The dashboard's `users` listener fires: the table row updates, and the indexed
   `collectedCount` query refreshes the leaderboard, with no page refresh.

**Web → Firebase → Unity**
1. The administrator edits the greenhouse title/description and presses **SAVE**.
2. `content/greenhouse` is updated.
3. `GreenhouseContent` in the running app receives `ValueChanged`, caches the latest
   title/description and raises `Changed` for a team UI element. It deliberately draws
   no separate greenhouse card over the AR interface.

**Fallback when the connection drops**

| Layer | Mechanism |
|---|---|
| Unity startup | `FirebaseBootstrap` retries initialisation and reports state; the UI can retry |
| Unity data | `KeepSynced(true)` on the progress and content nodes; writes are guarded and report a readable error |
| Unity content | Last successful payload cached in `PlayerPrefs`, so the latest values survive a dropped connection |
| Web | `.info/connected` listener shows `Live` / `Reconnecting.`; SAVE is disabled while offline and explains why if pressed |
| Both | Listeners are detached on sign-out so no stale callbacks run |

---

## 8. Wireframes and game flow

### 8.1 App — login (`Login.unity`)

```
+--------------------------------------+
|               Log In                 |
|                                      |
|   Email Address  [                ]  |
|   Password       [                ]  |
|                                      |
|   [             Log In            ]  |
|                                      |
|   New gardener?  Register            |
|   error message appears here         |
+--------------------------------------+

Register page: Email Address, Password,
Confirm Password, [ Register ],
"Already a gardener? Log In"
```

Signing in or registering loads `ITDxDDA.unity`; the Firebase session carries over, so
the HUD appears already signed in.

### 8.2 App — HUD after sign-in

```
+--------------------------------------+
| Evergreen                  [SIGN OUT]|
| 1/2 plants discovered                |
|                                      |
|       AR camera + team's scan UI     |
|                                      |
| [           Plant Log             ]  |
+--------------------------------------+
```

The counter is the existing `ARCanvas/ScanPanel/TopBanner/ProgressText` element inside
the team's green Evergreen header, not another DDA panel. The signed-in email, demo
button and greenhouse card are removed. The only separate DDA control is the small
Sign Out button at the top-right. The count uses the same `collectedCount` as the plant
log; the total lives in `GardenGoal.TotalPlants` and is **2** because the plant log
currently has two plants (Pothos and Xanadu).

### 8.3 Game flow

```
Launch
  │
  ▼
Login scene (Firebase initialises here)
  │
  ├─ Firebase failed ──► readable error + retry
  │
  ├─ Existing session? ──yes──► AR scene (HUD)
  │                    └─no───► Log In / Register pages
  │
  ▼
Sign in / create account
  │
  ▼
AR scene — Evergreen header + live plant count
  │
  ▼
Point camera at image target
  │
  ▼
Greenhouse appears
  │
  ▼
Scan reported
  ├─ write scanned/{targetId}
  └─ scannedCount += 1
  │
  ▼
Plant task completed (trim pothos / water xanadu)
  ├─ write collected/{plantId}
  └─ collectedCount += 1  ──► HUD "1/2 plants discovered"
  │
  ▼
Dashboard updates instantly (table + leaderboard)
  │
  └─ Admin edits content ──► app receives and caches the new values instantly
```

### 8.4 Web dashboard

```
+--------------------------------------------------------------+
| Dashboard                                                    |
| Signed in as admin@…                       [ Live ] [SIGN OUT]|
+--------------------------------------------------------------+
| PLAYERS (LIVE)                                               |
| ------------------------------------------------------------ |
| Email               Plants   Scanned   Completed   Last login |
| ravi@…                   2         3        Yes         …       |
| aisha@…                  1         1         No         …       |
| ------------------------------------------------------------ |
+---------------------------+----------------------------------+
| LEADERBOARD (TOP 10)      | CONTENT · GREENHOUSE            |
| 1  Ravi           2 plants| Title    [ Greenhouse         ]  |
| 2  Aisha          1 plant | Desc     [ …                  ]  |
| 3  Daniel         1 plant |                                  |
| 4  Mei Ling       0 plants|                                  |
| 5  Player Two     0 plants| [            SAVE             ]  |
+---------------------------+----------------------------------+
```

Below 720 px wide, the table becomes stacked player cards and the content editor
moves under the leaderboard, so the dashboard is usable on a phone.

---

## 9. Feature checklist summary

The detailed checklist is in `DDA_Asg1_FeatureChecklist.pdf`.

| DDA feature | Marks | Done |
|---|---|---|
| Deployed to a mobile device | 2 | Yes — Firebase-enabled ARM64 APK installed and launched on a Xiaomi Redmi 15C; login, Firebase session, header counter and sign-out verified on the device |
| Realtime Database rules and indexes | 3 | Yes — rules above published; 401/200 verified |
| Handling of user authentication issues | 5 | Yes — mapped errors, reset, session, admin gate |
| Sensible deployed web frontend | 3 | Yes — https://ka-mun.github.io/evergreen-dda-web/ |
| Web admin frontend real-time with Firebase | 10 | Yes — live table, leaderboard, content editor |
| Full end-to-end integration (Web + Unity + Firebase) | 5 | Yes — scan writes, dashboard reads; dashboard writes, app reads |

| UI/UX feature | Marks | Done |
|---|---|---|
| User-friendly error messages | 3 | Yes — both Unity and web map Firebase errors to plain English |
| Seamless fallback for Database/Auth | 3 | Yes — retry, KeepSynced, cache, connection pill |
| UI elements purposefully used and placed | 4 | Yes — one task per screen, authorisation state always visible |
| Responsive web design | 2 | Yes — 720 px breakpoint, stacked table |

---

## 10. Known limitations and bugs

- Administrator rights are a database flag (`admins/<uid>`), not a Firebase custom
  claim. Adding an administrator requires writing that node.
- The app reads `content/greenhouse` only after sign-in. There is currently no separate
  in-app greenhouse card: `GreenhouseContent` still receives and caches the values and
  exposes `Changed` so a future element in the team's own UI can display them.
- The plants-discovered total is fixed at **2** (`GardenGoal.TotalPlants`) to match the
  current plant log. Adding a plant means updating that constant and the plant log UI
  together.
- The leaderboard shows the top 10 only.
- If a player's `profile/displayName` is missing, the leaderboard falls back to the
  email prefix, then the uid.
- Mobile deployment requires Google Play Services for AR (ARCore); the emulator is not
  supported.
- Image tracking needs a well-lit, flat print of the target. Glossy, curved or dimly lit
  surfaces slow detection. The greenhouse is a single 9.7 MB glTF model.
- The Redmi 15C used for device testing is not ARCore-certified, so the AR session cannot
  start on it; AR interactions were tested in Unity Play mode with XR Simulation.
- The plant placement and watering-can drag scripts use the legacy Input API; Unity 6
  shows a deprecation warning at build time, but the gestures work on device.

---

## 11. References and credits

### AI assistance

Parts of the C# Firebase scripts (`FirebaseAuthManager`, `FirebaseDatabaseManager`,
`PlayerData`, `HudController`, `LoginUIController`, `LoginSceneController`,
`GreenhouseContent`, `ScanReporter`, `PlantPlacement`), the editor setup tools
(`DDALoginUISetup`, `DDALoginSceneSetup`, `DDAHudLayout`) and the web dashboard
(`Web/public/app.js`, `index.html`, `styles.css`) were drafted with the assistance of an
AI coding assistant (OpenCode, Big Pickle model, December 2026). All generated code was
reviewed, tested on-device and modified by the author before submission.

### Libraries and external assets

- Firebase Unity SDK 14.0.0 — Google, Apache License 2.0
- Firebase JS SDK 11.6.1 (compat) — Google, Apache License 2.0
- Firebase documentation — https://firebase.google.com/docs
- Unity AR Foundation / XR Interaction Toolkit — Unity Technologies
- Google Fonts: Bowlby One, Inter, Reddit Mono — SIL Open Font License
- MDN Web Docs (HTML/CSS/JS reference) — https://developer.mozilla.org
- Greenhouse 3D model and textures: "Greenhouse" by Ally Furnish —
  https://sketchfab.com/3d-models/greenhouse-bf455e7e9c434bd0abc2351fb3d24975 —
  licensed under CC-BY-4.0 (http://creativecommons.org/licenses/by/4.0/).
  Full credit text kept in `Assets/Models/greenhouse/license.txt`.

### Original work

- All application code, scene composition, UI layout and dashboard design were produced
  by the team, except the libraries and assets listed above.
- The AR scene was produced by Sheryn Batrisyia. The greenhouse model and textures are
  "Greenhouse" by Ally Furnish, used under CC-BY-4.0 as credited above.
- Sample player data in the database export was created for demonstration.

---

## 12. Repository

- Source: https://github.com/sheryn7/ITDxDDA
- Combined branch (AR gameplay + Firebase + web): `integration-test`
- Web source: `Web/`
- Web deployment repository: https://github.com/ka-mun/evergreen-dda-web
- Deployed dashboard: https://ka-mun.github.io/evergreen-dda-web/
