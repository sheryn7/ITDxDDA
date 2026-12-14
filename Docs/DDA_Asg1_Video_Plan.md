# Evergreen — How to record the demo video (and trailer)

Two different videos, one recording session:

| Video | Purpose | Length | File |
|---|---|---|---|
| **Demo video** | Proves the DDA features work (marked) | 3–5 min, single take | `Submission/DDA_Asg1_Evergreen_Video.mp4` |
| **Promotional trailer** | Marks under "Promotional Material" | 30–45 s, edited | `Submission/DDA_Asg1_Evergreen_Trailer.mp4` |

The demo video is the important one. Record it first, then cut the trailer from the same footage.

---

## 1. What the demo video must show

Markers look for evidence, not polish. Hit these in order:

1. **Login** — wrong password shows a friendly error, then a correct sign-in.
2. **Header counter** — `0/2 plants discovered` inside the green Evergreen header.
3. **Scan** — the greenhouse appears, which proves image tracking + the scan write.
4. **Plant 1** — Pothos trimmed → header becomes `1/2`.
5. **Website live update** — dashboard row changes to 1 plant with no refresh.
6. **Plant 2** — Xanadu watered → header becomes `2/2`, success screen.
7. **Website live update 2** — dashboard shows 2 plants, leaderboard reorders.
8. **Web → app** — edit the greenhouse content, press SAVE, then show Unity receiving it.
9. **Sign out** — returns to the Login scene.
10. **Responsive web** — narrow the browser to show the stacked mobile layout.

That covers the 2 + 3 + 5 + 3 + 10 + 5 + 3 + 3 + 4 + 2 marks from the rubric.

---

## 2. Before you record (T-20 minutes)

### 2.1 Reset the demo account to 0/2
The video only looks convincing if the counter starts at zero. In Firebase Console:

1. Open **Realtime Database → Data**.
2. Go to `users/YkWcdcaAn4buuC1k478lReI06oF2` (the `123@gmail.com` account).
3. Delete the `collected` node.
4. In `progress`, set `collectedCount` to `0`, `completed` to `false`, `scannedCount` to `0`.
5. Delete the `scanned` node.

Alternatively use a brand-new account (tap **Register** in the app); that also demonstrates registration. If you use a new account, the dashboard must still be signed in as `123@gmail.com`.

### 2.2 Open everything and do one dry run
1. Unity → `Assets/Scenes/Login.unity` → press **Play**.
2. Game view: set **16:9** (1920×1080) so the recording is clean.
3. Confirm **XR Simulation** is active: the Game view shows a simulated room, not a black screen.
4. Open the dashboard, sign in as `123@gmail.com`, leave it on the main screen.
5. Do one complete run (login → scan → both plants → website edit) to catch anything broken. Then **reset the account again** for the real take.

### 2.3 Clean the desktop
- Close chat apps, email, personal tabs, Discord overlays.
- Windows → **Focus assist / Do not disturb** on.
- Browser: 100% zoom, one window, only the dashboard + a blank tab.
- Phone: silent, face-down (unless you use it for the login insert — see 6.2).
- Unity Console visible only when you need to show `[DDA] Greenhouse content received`.

---

## 3. Recording setup

### Option A — OBS Studio (recommended)
Not installed yet; one command:

```powershell
winget install --id OBSProject.OBSStudio -e
```

Settings:
- **Display Capture** (full desktop) at 1920×1080, 30 fps.
- Output: MP4, CQP 20, NVENC or x264.
- Record the whole desktop so switching Unity ↔ browser is one continuous take (markers trust an uncut video).
- Audio: microphone if you want narration; otherwise leave silent and add captions later.

### Option B — built-in Windows tools
- **Snipping Tool** → record (Win + Shift + S → video icon). Full screen, no install.
- **Xbox Game Bar** (Win + G) → capture one window, so it cannot follow you into the browser.
- Snipping Tool is the simplest no-install fallback. Start it, choose full screen, record.

### Phone insert (optional, 10–15 s)
Shows the APK running on real hardware:

```powershell
& 'C:\Program Files\Unity\Hub\Editor\6000.3.13f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe' shell screenrecord --size 720x1600 --bit-rate 6000000 /sdcard/dda-phone.mp4
# do the login, then press Ctrl+C
& '...\adb.exe' pull /sdcard/dda-phone.mp4 C:\Users\acer\ITDxDDA\Submission\phone-clip.mp4
```

Say in the video/caption that AR itself runs in Unity Play mode (XR Simulation) because the Redmi 15C is not ARCore-certified.

---

## 4. The take — shot list

Single take, no cuts. Talk while you click if you are comfortable; otherwise caption it afterwards.

| Time | Do this | What the marker sees |
|---|---|---|
| 0:00 | Dashboard visible, `Live` pill green | Live connection to Firebase |
| 0:10 | Switch to Unity, press Play (Login scene) | App entry screen |
| 0:20 | Type a wrong password → tap Log In | Friendly error message |
| 0:35 | Correct password → Log In | AR scene loads |
| 0:45 | Point at the header | `0/2 plants discovered`, small SIGN OUT |
| 0:50 | XR Simulation: hold right mouse to look, **WASD** to walk to the simulated poster | Camera/simulation movement |
| 1:05 | Greenhouse appears; caption "scan reported" | Image tracking works |
| 1:15 | Open **Plant Log** → Pothos | Scan unlocked the plant log |
| 1:25 | Press **Trim Plant**, finish the pruning | Mission success |
| 1:40 | Look at the header | `1/2 plants discovered` |
| 1:45 | Alt-Tab to dashboard | Row updates live |
| 1:55 | Caption "no refresh" | Real-time listener |
| 2:05 | Back to Unity → Xanadu → drag the watering can to the pot | Second mission |
| 2:30 | Success → header | `2/2 plants discovered` |
| 2:40 | Dashboard again | 2 plants, leaderboard reorders |
| 2:55 | Content editor: change the title to `Evergreen Greenhouse — Spring 2027` → SAVE | Web writes to Firebase |
| 3:10 | Back to Unity → Console | `[DDA] Greenhouse content received: Evergreen Greenhouse — Spring 2027` |
| 3:25 | Press **SIGN OUT** | Returns to Login scene |
| 3:35 | Dashboard → resize the window narrow | Stacked cards, mobile layout |
| 3:45 | Stop recording | — |

If you make a mistake, **keep going** and fix it on camera (markers prefer an honest single take). Only restart if the data is wrong.

### Troubleshooting during the take

| Problem | Fix |
|---|---|
| Black Game view | XR Simulation not active — Play again from `Login.unity`; check the Game view has the simulation room |
| Greenhouse never appears | Walk closer to the poster; the target is `greenHouse`; the simulation image is on the wall/table |
| Counter doesn't increase | You are signed out, or the plant log was completed before the reset — reset `progress/collectedCount` and re-run |
| Dashboard row doesn't change | Sign in as the **admin** account, check the `Live` pill, hard refresh once before recording |
| Console message missing | `GreenhouseContent` logs only after a change; press SAVE again after the app is in the AR scene |
| Firebase errors | Internet down or rules reverted — check Console → Rules |

---

## 5. Turning the raw recording into the submission file

Keep the raw file. Then compress and trim:

```powershell
$ff = (Get-Command ffmpeg).Source
& $ff -i raw.mp4 -ss 00:00:03 -to 00:04:00 `
  -c:v libx264 -crf 21 -preset medium -pix_fmt yuv420p `
  -c:a aac -b:a 160k "Submission\DDA_Asg1_Evergreen_Video.mp4"
```

If the recording is longer than 5 minutes, speed up the whole clip instead of cutting. The simplest reliable version (no narration):

```powershell
# 2x speed, no audio
& $ff -i raw.mp4 -filter_complex "[0:v]setpts=0.5*PTS[v]" -map "[v]" -an `
  -c:v libx264 -crf 21 -pix_fmt yuv420p fast.mp4
```

If you recorded a voiceover, keep the audio in sync with `atempo`:

```powershell
& $ff -i raw.mp4 -filter_complex "[0:v]setpts=0.5*PTS[v];[0:a]atempo=2.0[a]" `
  -map "[v]" -map "[a]" -c:v libx264 -crf 21 -c:a aac -b:a 160k fast.mp4
```

For partial speed-ups (for example only the scanning section), use **CapCut** — it is much easier to drag the speed of one clip than to write filter graphs.

Add a 3-second title card and a 5-second end card in **CapCut** (free) or **Canva** — both also do captions and music more easily than ffmpeg. Title card text:

```
Evergreen
ITDxDDA Assignment 1 — DDA demonstration
Unity AR + Firebase + Web dashboard
```

End card:

```
Live dashboard: ka-mun.github.io/evergreen-dda-web
Source: github.com/sheryn7/ITDxDDA
```

---

## 6. The promotional trailer (3 marks)

Cut 30–45 seconds from the same footage, no talking:

1. 0–3 s: Evergreen logo / title card.
2. 3–8 s: scan → greenhouse pops in (the "wow" shot).
3. 8–15 s: trim Pothos, water Xanadu, success popups.
4. 15–22 s: dashboard live update, leaderboard.
5. 22–30 s: content edit on the website → app receives it.
6. 30–38 s: end card with the links + "Grow smarter with Evergreen."

Music: a free track from the YouTube Audio Library or Pixabay Music. Keep it quiet under the game sounds.

### Social media posts (2 marks)
Make two posts, for example Instagram + TikTok. Use screenshots from the trailer and the dashboard.

**Post 1 — launch post**
> Meet Evergreen 🌿 An AR greenhouse you can explore from your desk. Scan, prune, water, and watch your plant collection grow — all saved live to the cloud. Built with Unity, Firebase and a web dashboard. #Evergreen #AR #Unity #Firebase #ImmersiveMedia

**Post 2 — progress post**
> From 0/2 to 2/2 🌱 Every plant you care for updates the live dashboard instantly. Web + Unity + Firebase working together. #MadeWithUnity #ARCore #Firebase #StudentProject

Save proof (screenshot of each published post + the URL) in `Submission/Promo/`.

---

## 7. Final checklist before upload

- [ ] Demo video ≤ 5 min, shows counter `0/2 → 1/2 → 2/2`
- [ ] Shows dashboard updating live (no refresh)
- [ ] Shows the website SAVE reaching Unity
- [ ] Shows sign out returning to Login
- [ ] Shows the responsive/narrow layout
- [ ] Mentions that AR was recorded in Unity Play mode (Redmi not ARCore-certified)
- [ ] File named `DDA_Asg1_Evergreen_Video.mp4` in `Submission/`
- [ ] Trailer exported
- [ ] Two social posts published + screenshots saved
