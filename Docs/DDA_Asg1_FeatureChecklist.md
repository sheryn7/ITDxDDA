# Evergreen — ITDxDDA Assignment 1 (DDA) Feature Checklist

**Team:** Kamun · Sheryn Batrisyia
**Module / Class:** ITD — Immersive Media / Diploma in Immersive Media, Year 2 (2026/27), Semester 2.2
**Firebase project:** `dda-asg1-evergreen`
**Repository:** https://github.com/sheryn7/ITDxDDA
**Deployed web dashboard:** https://ka-mun.github.io/evergreen-dda-web/

---

## DDA features

| Completed | Feature | Marks | How / evidence |
|:---:|---|---:|---|
| ☑ | The application can be deployed to a mobile device | 2 | Firebase-enabled ARM64 build installed and launched on a physical Android phone (Xiaomi Redmi 15C). On the device we verified the install, the Evergreen login screen, Firebase sign-in, the live header counter and sign-out. The Redmi 15C is not ARCore-certified, so AR scanning/plant care was tested in Unity Play mode with XR Simulation, where `[DDA] Scan reported: greenHouse` and `users/{uid}/progress` update. Rebuilt from this project with **DDA → Build Android APK** (`Assets/Editor/DDABuildAndroid.cs`), output `Submission/DDA_Asg1_Evergreen.apk`. |
| ☑ | The application incorporates Real-time Database rules and indexes | 3 | Rules published: `users` readable by that user or an admin, writable only by that user; `content` publicly readable, admin-writable; `admins` self-read. `users/.indexOn = ["progress/collectedCount"]`. Verified live: `GET /users.json` → 401 unauthenticated, 200 as admin; `GET /content.json` → 200. |
| ☑ | Handling of User Authentication issues | 5 | `FirebaseAuthManager.cs` + `LoginSceneController.cs` (`Assets/Scenes/Login.unity`, the app's first scene) and `LoginUIController.cs` (AR scene fallback): sign up, sign in, sign out, password reset, persisted session, admin gate, mapped error messages (wrong password, invalid email, existing email, weak password, too many attempts, no connection, internal error). Web dashboard has the same error mapping and an admin check. |
| ☑ | A sensible related web frontend that is deployed | 3 | Static dashboard in `Web/public` deployed to GitHub Pages at https://ka-mun.github.io/evergreen-dda-web/. Sign-in, live players table, leaderboard, content editor, responsive layout. Firebase Hosting config included (`firebase.json`, `.firebaserc`). |
| ☑ | A web portion made as an extension / administration frontend that interacts with Firebase in real time | 10 | Live `users` listener updates the table with no refresh; leaderboard uses `orderByChild("progress/collectedCount").limitToLast(10)`; content editor writes `content/greenhouse`; connection pill listens to `.info/connected`; sign-out detaches listeners. Demonstrated in the video: completing a plant in the app → dashboard plant count changes instantly. |
| ☑ | Full-fledged end-to-end integration with Web + Unity + Firebase | 5 | Two-way: (1) Unity scan and plant care → `MarkScanned` + `MarkPlantCollected` → dashboard plant/scan counts update live; (2) dashboard edits `content/greenhouse` → `GreenhouseContent.cs` receives and caches the new values live and raises `Changed` for team UI. No separate greenhouse card is drawn over the AR interface. Both directions shown in the video. |

---

## UI/UX features

| Completed | Feature | Marks | How / evidence |
|:---:|---|---:|---|
| ☑ | The application shows user-friendly error messages | 3 | Every auth failure maps to plain English in Unity (`Describe()` in `FirebaseAuthManager`) and web (`ERROR_MESSAGES` + `errorText()` in `app.js`). Status text is colour-coded (info / error / success). Database write failures say progress is kept locally. |
| ☑ | The application has a seamless fallback mechanism for Database/Auth handling | 3 | Unity: `FirebaseBootstrap` state machine with retry; `KeepSynced(true)`; local `Latest` progress copy; guarded writes; cached greenhouse content in `PlayerPrefs`; listeners re-attached on sign-in. Web: `.info/connected` pill (`Live` / `Reconnecting.`), SAVE disabled while offline, retry message if pressed. |
| ☑ | UI elements are purposefully used and placed | 4 | One task per screen: the team's dedicated Log In / Register screen, then the AR interface; the plants-discovered counter is reused inside the existing Evergreen header, with only a small Sign Out button added. No email strip, demo button or greenhouse card covers the AR UI. Dashboard puts live status, players, leaderboard and editing in one view; destructive/administrative actions are distinct. |
| ☑ | Responsive web design for the web frontend | 2 | Breakpoint at 720 px: top bar stacks, table becomes per-player cards (`data-label` pattern), content editor moves below the leaderboard, buttons full-width. Tested in a narrow desktop window and on a phone. |

---

## Notes for the marker

- **Admin account:** `123@gmail.com` (uid `YkWcdcaAn4buuC1k478lReI06oF2`, also `admins/<uid> = true`).
- **Database export:** `DDA_Asg1_Evergreen_Database.json` contains sample users plus `content/greenhouse`. The HUD's `x/y` total matches the plant log (currently two plants: Pothos and Xanadu).
- **Video:** `DDA_Asg1_Evergreen_Video.mp4` follows the flow in the readme: auth → scan → live dashboard → live content edit → deployed site → rules check.
- AR-specific features (image tracking, AR interaction, custom assets, audio, etc.) are listed on the ITD checklist submitted with the AR portion.
