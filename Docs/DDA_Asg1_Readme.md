# Evergreen — ITDxDDA Assignment 1 (DDA)

**Module:** [Module code] — Immersive Media / ITD
**Class:** [Class]
**Team:** [Your name] ([Admin/email]) · [Partner name]
**Submission date:** 13 December 2026

---

## 1. What the application is

*Evergreen* is an AR greenhouse experience. The player points an Android phone at a
printed image target, a 3D greenhouse appears, and scanning it records progress in
Firebase. A separate web dashboard lets an administrator watch players, edit the
greenhouse content, and see changes appear in the running app in real time.

This document covers the **DDA (data-driven application)** side of the assignment:
Firebase Authentication, Realtime Database, the web administration frontend, and the
integration between Unity and Firebase. The AR scene, 3D models and final APK were
produced by [Partner name].

| Item | Value |
|---|---|
| Firebase project | `dda-asg1-evergreen` |
| Realtime Database | `https://dda-asg1-evergreen-default-rtdb.asia-southeast1.firebasedatabase.app` |
| Unity version | 6.0.3 (6000.3.13f1) |
| Firebase Unity SDK | 14.0.0 |
| Firebase JS SDK | 11.6.1 (compat, CDN) |
| Web frontend | https://ka-mun.github.io/evergreen-dda-web/ |
| Source code | https://github.com/sheryn7/ITDxDDA |

---

## 2. Platforms and requirements

**Unity / mobile**
- Android phone with ARCore support (tested on **[phone model]**)
- Android 8.0 or newer
- Internet connection for sign-in and first data load
- Unity 6.0.3 with AR Foundation, Firebase Unity SDK 14.0.0

**Web dashboard**
- Any modern browser (Chrome, Edge, Firefox, Safari)
- No install, no build step: plain HTML/CSS/JavaScript + Firebase CDN
- Internet connection (Firebase Auth + Realtime Database)

---

## 3. How to run

### 3.1 Unity project
1. Open the project folder in Unity 6.0.3.
2. Open `Assets/Scenes/ITDxDDA.unity`.
3. If the login UI is missing, run `DDA > Setup Login UI` from the menu bar. It builds
   the Canvas, the login card and the HUD, and wires every reference automatically.
4. Press Play, or build to an ARCore Android device.
5. Sign in with an existing account or tap **CREATE ACCOUNT**.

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
| Login card | Title, subtitle, email, password, sign-in / create-account / forgot-password, live status message | Local UI + Firebase Auth |
| HUD | Signed-in email, score, number of scans | `users/{uid}/progress` (live) |
| Content card | Greenhouse title, description, reward per scan | `content/greenhouse` (live) |
| Web — players table | Email, score, scans, completed, last login | `users` (live listener) |
| Web — leaderboard | Top 10 players by score, name + points | `users` ordered by `progress/score` |
| Web — content editor | Greenhouse title, description, reward | `content/greenhouse` (read + write) |
| Web — connection pill | `Live` / `Reconnecting.` | `.info/connected` |

### Database shape

```
admins/{uid}                        = true
users/{uid}/profile/displayName     string
users/{uid}/profile/email           string
users/{uid}/profile/createdAt       unix seconds
users/{uid}/profile/lastLogin       unix seconds
users/{uid}/progress/score          number
users/{uid}/progress/scannedCount   number
users/{uid}/progress/collectedCount number
users/{uid}/progress/completed      boolean
users/{uid}/progress/updatedAt      unix seconds
users/{uid}/scanned/{targetId}      = true
users/{uid}/collected/{itemId}      = true
content/greenhouse/title            string
content/greenhouse/description      string
content/greenhouse/reward           number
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
      ".indexOn": ["progress/score"],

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
- `.indexOn: ["progress/score"]` keeps the ordered leaderboard query fast and stops
  Firebase warning about unindexed queries.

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
- Sign-out clears all database listeners and returns to the login card.
- The sign-in form is disabled while a request is in flight.
- Retrying after a failed Firebase start re-runs initialisation instead of asking the
  user to restart.

---

## 7. Real-time behaviour and fallback

**Unity → Firebase → web**
1. `ScanReporter` detects a tracked image.
2. It writes `users/{uid}/scanned/{targetId} = true`.
3. It calls `AddScore(GreenhouseContent.Reward)` and increments `scannedCount`.
4. The dashboard's `users` listener fires: the table row and leaderboard update with no
   refresh.

**Web → Firebase → Unity**
1. The administrator edits the greenhouse title/description/reward and presses **SAVE**.
2. `content/greenhouse` is updated.
3. `GreenhouseContent` in the running app receives `ValueChanged` and updates the
   content card immediately.
4. The next scan awards the new reward value.

**Fallback when the connection drops**

| Layer | Mechanism |
|---|---|
| Unity startup | `FirebaseBootstrap` retries initialisation and reports state; the UI can retry |
| Unity data | `KeepSynced(true)` on the progress and content nodes; writes are guarded and report a readable error |
| Unity content | Last successful payload cached in `PlayerPrefs`, so the card never blanks |
| Web | `.info/connected` listener shows `Live` / `Reconnecting.`; SAVE is disabled while offline and explains why if pressed |
| Both | Listeners are detached on sign-out so no stale callbacks run |

---

## 8. Wireframes and game flow

### 8.1 App — login

```
+--------------------------------------+
|              EVERGREEN               |
|   Sign in to save your progress      |
|                                      |
|   [ Email address                  ] |
|   [ Password (6+ characters)       ] |
|                                      |
|   [            SIGN IN             ] |
|   [         CREATE ACCOUNT         ] |
|                                      |
|          Forgot password?            |
|   Connected. Sign in to save...      |
+--------------------------------------+
```

### 8.2 App — HUD after sign-in

```
+--------------------------------------+
| Signed in as player@example.com      |
| Score 410   |   Scanned 3            |
|                                      |
| [ DEMO +1 POINT ]        [ SIGN OUT ]|
| +----------------------------------+ |
| | Greenhouse                       | |
| | Reward 25 pts per scan           | |
| | A glasshouse alive with plants.  | |
| +----------------------------------+ |
+--------------------------------------+
```

### 8.3 Game flow

```
Launch
  │
  ├─ Firebase initialises ──failed──► readable error + retry
  │
  ├─ Existing session? ──yes──► HUD
  │                    └─no───► login card
  │
  ▼
Sign in / create account
  │
  ▼
HUD + live score + greenhouse content card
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
  ├─ score += reward
  └─ scannedCount += 1
  │
  ▼
Dashboard updates instantly (table + leaderboard)
  │
  └─ Admin edits content ──► app card updates instantly
```

### 8.4 Web dashboard

```
+--------------------------------------------------------------+
| Dashboard                                                    |
| Signed in as admin@…                       [ Live ] [SIGN OUT]|
+--------------------------------------------------------------+
| PLAYERS (LIVE)                                               |
| ------------------------------------------------------------ |
| Email               Score   Scanned   Completed   Last login |
| ravi@…                410       1        No          …       |
| aisha@…               340       1        No          …       |
| ------------------------------------------------------------ |
+---------------------------+----------------------------------+
| LEADERBOARD (TOP 10)      | CONTENT · GREENHOUSE            |
| 1  Ravi          410 pts  | Title    [ Greenhouse         ]  |
| 2  Aisha         340 pts  | Desc     [ …                  ]  |
| 3  Daniel        180 pts  | Reward   [ 25                 ]  |
| 4  Mei Ling       60 pts  |                                  |
| 5  Player Two     10 pts  | [            SAVE             ]  |
+---------------------------+----------------------------------+
```

Below 720 px wide, the table becomes stacked player cards and the content editor
moves under the leaderboard, so the dashboard is usable on a phone.

---

## 9. Feature checklist summary

The detailed checklist is in `DDA_Asg1_FeatureChecklist.pdf`.

| DDA feature | Marks | Done |
|---|---|---|
| Deployed to a mobile device | 2 | Yes — Firebase build installed and scan verified on device; final APK by [Partner name] |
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
- The greenhouse content card appears only after sign-in, because the app reads
  `content/greenhouse` once a user is authenticated.
- The reward shown in the app is the last value received (or the cached value). If an
  administrator changes it while the app is closed, the app picks it up on next launch.
- The leaderboard shows the top 10 only.
- If a player's `profile/displayName` is missing, the leaderboard falls back to the
  email prefix, then the uid.
- Mobile deployment requires a device with ARCore; the emulator is not supported.
- [Partner: note any AR-side limitations — image target size, lighting, occlusion,
  model performance on low-end devices.]
- [Partner: note the legacy Input usage in `RotateGreenhouse.cs` if it is still present;
  the project uses the Input System package.]

---

## 11. References and credits

### AI assistance

Parts of the C# Firebase scripts (`FirebaseAuthManager`, `FirebaseDatabaseManager`,
`LoginUIController`, `GreenhouseContent`), the editor setup tool (`DDALoginUISetup`) and
the web dashboard (`Web/public/app.js`, `index.html`, `styles.css`) were drafted with
the assistance of an AI coding assistant (OpenCode, Big Pickle model, December 2026).
All generated code was reviewed, tested on-device and modified by the author before
submission.

### Libraries and external assets

- Firebase Unity SDK 14.0.0 — Google, Apache License 2.0
- Firebase JS SDK 11.6.1 (compat) — Google, Apache License 2.0
- Firebase documentation — https://firebase.google.com/docs
- Unity AR Foundation / XR Interaction Toolkit — Unity Technologies
- Google Fonts: Bowlby One, Inter, Reddit Mono — SIL Open Font License
- MDN Web Docs (HTML/CSS/JS reference) — https://developer.mozilla.org
- [3D model / texture attribution: state where `source/GreenHouseWithPlants.obj` and
  `textures/*` came from — e.g. created by the team, or asset name + author + link]

### Original work

- All application code, scene composition, UI layout and dashboard design were produced
  by the team, except the libraries and assets listed above.
- The greenhouse 3D model, textures and AR scene were produced by [Partner name].
- Sample player data in the database export was created for demonstration.

---

## 12. Repository

- Source: https://github.com/sheryn7/ITDxDDA
- DDA branch: `working-firebase`
- Web source: `Web/` (published to the `gh-pages` branch)
- Web deployment repository: https://github.com/ka-mun/evergreen-dda-web
- Deployed dashboard: https://ka-mun.github.io/evergreen-dda-web/
