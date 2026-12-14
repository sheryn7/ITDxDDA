/* ============================================================
   Evergreen · DDA admin dashboard
   Plain JavaScript + the Firebase compat SDK loaded in index.html.
   ============================================================ */

// Firebase console → Project settings → Your apps → Web app.
const firebaseConfig = {
  apiKey: "AIzaSyBnqSvl1ufcZWLalD8jFmpP0AxtLAve7P4",
  authDomain: "dda-asg1-evergreen.firebaseapp.com",
  databaseURL: "https://dda-asg1-evergreen-default-rtdb.asia-southeast1.firebasedatabase.app",
  projectId: "dda-asg1-evergreen",
  storageBucket: "dda-asg1-evergreen.firebasestorage.app",
  messagingSenderId: "751892005824",
  appId: "1:751892005824:web:2625910cf589736f7e7e25",
  measurementId: "G-M3HWJBWMMH"
};

firebase.initializeApp(firebaseConfig);
const auth = firebase.auth();
const db = firebase.database();

// The game has exactly two plants (Pothos and Xanadu), so progress is out of 2.
const TOTAL_PLANTS = 2;

/* ---------- page elements ---------- */
const loginScreen = document.getElementById("login-screen");
const dashboardScreen = document.getElementById("dashboard-screen");
const loginForm = document.getElementById("login-form");
const loginBtn = document.getElementById("login-btn");
const loginMsg = document.getElementById("login-msg");
const emailInput = document.getElementById("email");
const passwordInput = document.getElementById("password");
const adminEmail = document.getElementById("admin-email");
const logoutBtn = document.getElementById("logout-btn");
const connStatus = document.getElementById("conn-status");
const usersBody = document.getElementById("users-body");
const usersEmpty = document.getElementById("users-empty");
const usersTable = document.getElementById("users-table");
// Elements for the overview card
const statPlayers = document.getElementById("stat-players");
const statDiscovered = document.getElementById("stat-discovered");
const statCompleted = document.getElementById("stat-completed");
const overallText = document.getElementById("overall-text");
const overallFill = document.getElementById("overall-fill");
// Sign out button colour picker
const previewSignout = document.getElementById("preview-signout");
const swatchButtons = document.querySelectorAll(".swatch");
const contentMsg = document.getElementById("content-msg");

/* ---------- live database listeners (cleared on sign-out) ---------- */
let usersRef = null;
let connectionRef = null;
let isOnline = false;
let saving = false;

/* ---------- helpers ---------- */

// Firebase error codes → messages a human can act on.
const ERROR_MESSAGES = {
  "auth/invalid-credential": "Email or password is incorrect.",
  "auth/wrong-password": "Email or password is incorrect.",
  "auth/user-not-found": "Email or password is incorrect.",
  "auth/invalid-email": "That email address doesn't look right.",
  "auth/too-many-requests": "Too many attempts. Wait a minute.",
  "auth/network-request-failed": "No connection."
};

function errorText(err) {
  const known = ERROR_MESSAGES[(err && err.code) || ""];
  if (known) return known;

  const message = (err && err.message) || "";
  if (message.includes("PERMISSION_DENIED")) return "You don't have access to that data.";
  return message || "Something went wrong.";
}

function showMsg(element, text, isError) {
  element.textContent = text;
  element.className = isError ? "msg error" : "msg ok";
}

function clearMsg(element) {
  element.textContent = "";
  element.className = "msg";
}

function showLogin() {
  loginScreen.hidden = false;
  dashboardScreen.hidden = true;
}

function showDashboard() {
  loginScreen.hidden = true;
  dashboardScreen.hidden = false;
}

function formatDate(unixSeconds) {
  if (!unixSeconds) return "—";
  return new Date(Number(unixSeconds) * 1000).toLocaleString();
}

// Player name: display name, else the part before "@", else the uid.
function usernameOf(user, uid) {
  const profile = user.profile || {};
  if (profile.displayName && String(profile.displayName).trim()) {
    return String(profile.displayName).trim();
  }
  if (profile.email) return profile.email.split("@")[0];
  return uid;
}

// Capped at TOTAL_PLANTS so a player can never show more than 2/2.
function plantsOf(user) {
  const count = (user.progress && user.progress.collectedCount) || 0;
  return Math.min(Number(count) || 0, TOTAL_PLANTS);
}

// True when the player has scanned the greenhouse marker (scanned/greenHouse in the database).
function foundGreenhouse(user) {
  return !!(user.scanned && user.scanned.greenHouse);
}

// Names of the plants the player has cared for, read from the "collected" node.
// Keys such as "pothos" or "xanadu" are shown as "Pothos", "Xanadu".
function plantNames(user) {
  const collected = user.collected || {};
  return Object.keys(collected)
    .filter((key) => collected[key] !== false)
    .map((key) => {
      const words = key.replace(/[_-]+/g, " ").trim();
      return words.charAt(0).toUpperCase() + words.slice(1);
    });
}

// True when the player has cared for both plants.
function caredForBoth(user) {
  return plantsOf(user) >= TOTAL_PLANTS || !!(user.progress && user.progress.completed);
}

/* ---------- sign in / sign out ---------- */

loginForm.addEventListener("submit", async (event) => {
  event.preventDefault();
  clearMsg(loginMsg);
  loginBtn.disabled = true;

  try {
    await auth.signInWithEmailAndPassword(emailInput.value.trim(), passwordInput.value);
  } catch (err) {
    showMsg(loginMsg, errorText(err), true);
  } finally {
    loginBtn.disabled = false;
  }
});

logoutBtn.addEventListener("click", () => auth.signOut());

// Runs on page load and after every sign-in / sign-out.
auth.onAuthStateChanged(async (user) => {
  if (!user) {
    stopListeners();
    adminEmail.textContent = "";
    showLogin();
    return;
  }

  try {
    // Only uids listed under /admins may use the dashboard (enforced by the rules).
    const isAdmin = (await db.ref("admins/" + user.uid).once("value")).exists();
    if (!isAdmin) {
      await auth.signOut();
      showMsg(loginMsg, "This account is not an admin.", true);
      return;
    }

    adminEmail.textContent = "Signed in as " + user.email;
    showDashboard();
    startUsersListener();
    startConnectionWatcher();
    loadContent();
  } catch (err) {
    showMsg(loginMsg, errorText(err), true);
    await auth.signOut();
  }
});

/* ---------- players table and overview (every user) ---------- */

function startUsersListener() {
  // The listener uses the indexed query (progress/collectedCount is indexed in the
  // Realtime Database rules), so the table is sorted by the database itself and
  // Firebase does not warn about a missing index.
  usersRef = db.ref("users").orderByChild("progress/collectedCount");

  usersRef.on("value", (snapshot) => {
    const users = [];
    // forEach walks players from lowest to highest plants cared for.
    snapshot.forEach((child) => {
      users.push({ uid: child.key, ...(child.val() || {}) });
    });
    users.reverse();  // highest first
    renderOverview(users); // NEW
    renderUsers(users);
  }, (err) => {
    // Show the problem on the dashboard
    usersEmpty.hidden = false;
    usersEmpty.textContent = errorText(err);
  });
}

// Fills the "Players at a glance" card from the same snapshot as the table.
function renderOverview(users) {
  const totalPlayers = users.length;
  const discovered = users.filter(foundGreenhouse).length;
  const completed = users.filter(caredForBoth).length;
  const caredFor = users.reduce((sum, user) => sum + plantsOf(user), 0);
  const possible = totalPlayers * TOTAL_PLANTS;

  statPlayers.textContent = totalPlayers;
  statDiscovered.textContent = discovered;
  statCompleted.textContent = completed;
  overallText.textContent = caredFor + " of " + possible;
  overallFill.style.width = (possible ? Math.round((caredFor / possible) * 100) : 0) + "%";
}

// A progress bar cell that looks like the Plant Log bar in the app.
function progressCell(user) {
  const count = plantsOf(user);
  const wrap = document.createElement("div");
  wrap.className = "progress-cell";

  const bar = document.createElement("div");
  bar.className = "bar";
  const fill = document.createElement("div");
  fill.className = "bar-fill";
  fill.style.width = Math.round((count / TOTAL_PLANTS) * 100) + "%";
  bar.appendChild(fill);

  const text = document.createElement("span");
  text.className = "progress-text";
  text.textContent = count + "/" + TOTAL_PLANTS;

  wrap.append(bar, text);
  return wrap;
}

function renderUsers(users) {
  usersBody.innerHTML = "";
  usersEmpty.textContent = "No players yet.";  // resets any earlier error text
  usersEmpty.hidden = users.length !== 0;
  usersTable.hidden = users.length === 0;

  users.forEach((user) => {
    const profile = user.profile || {};
    const row = document.createElement("tr");

    // Columns now follow the game (see index.html).
    // Each cell is [label for the mobile layout, content].
    const names = plantNames(user);
    const cells = [
      ["Player", usernameOf(user, user.uid) + (profile.email ? "\n" + profile.email : "")],
      ["Greenhouse", foundGreenhouse(user) ? "Found" : "Not yet"],
      ["Progress", progressCell(user)],
      ["Plants", names.length ? names.join(", ") : "—"],
      ["Last login", formatDate(profile.lastLogin)]
    ];

    cells.forEach(([label, value]) => {
      const cell = document.createElement("td");
      cell.dataset.label = label; // shown in the stacked mobile layout

      if (value instanceof Node) {
        cell.appendChild(value);
      } else if (label === "Player") {
        // Name on top, email underneath in a quieter style
        const [name, email] = String(value).split("\n");
        const nameEl = document.createElement("span");
        nameEl.className = "player-name";
        nameEl.textContent = name;
        cell.appendChild(nameEl);
        if (email) {
          const emailEl = document.createElement("span");
          emailEl.className = "player-email";
          emailEl.textContent = email;
          cell.appendChild(emailEl);
        }
      } else {
        cell.textContent = String(value);
      }

      row.appendChild(cell);
    });

    usersBody.appendChild(row);
  });
}

/* ---------- connection state (graceful fallback when the link drops) ---------- */

function startConnectionWatcher() {
  connectionRef = db.ref(".info/connected");

  connectionRef.on("value", (snapshot) => {
    isOnline = snapshot.val() === true;
    connStatus.dataset.state = isOnline ? "online" : "offline";
    connStatus.textContent = isOnline ? "Live" : "Reconnecting…";
    if (!saving) setSwatchesDisabled(!isOnline);
  });
}

function stopListeners() {
  if (usersRef) usersRef.off();
  if (connectionRef) connectionRef.off();
  usersRef = connectionRef = null;
  isOnline = false;
  saving = false;
  setSwatchesDisabled(false);
  usersBody.innerHTML = "";
  renderOverview([]);  // clears the overview numbers on sign-out
}

/* ---------- sign out button colour (content/greenhouse/signOutColor) ---------- */

const DEFAULT_SIGN_OUT_COLOR = "#b33a3a"; // the red the button has in the app
const HEX_COLOR = /^#[0-9a-fA-F]{6}$/;

function setSwatchesDisabled(disabled) {
  swatchButtons.forEach((button) => { button.disabled = disabled; });
}

// Dark text on light colours and white text on dark ones, the same rule the app uses.
function labelColorFor(hex) {
  const r = parseInt(hex.slice(1, 3), 16);
  const g = parseInt(hex.slice(3, 5), 16);
  const b = parseInt(hex.slice(5, 7), 16);
  const brightness = 0.299 * r + 0.587 * g + 0.114 * b;
  return brightness > 153 ? "#2b3527" : "#ffffff";
}

// Updates the preview and the selected swatch to match the colour.
function setColor(hex) {
  const color = hex.toLowerCase();
  previewSignout.style.background = color;
  previewSignout.style.color = labelColorFor(color);
  swatchButtons.forEach((button) => {
    button.classList.toggle("selected", button.dataset.color === color);
  });
}

async function loadContent() {
  try {
    const content = (await db.ref("content/greenhouse").once("value")).val() || {};
    const saved = content.signOutColor;
    setColor(HEX_COLOR.test(saved || "") ? saved : DEFAULT_SIGN_OUT_COLOR);
  } catch (err) {
    showMsg(contentMsg, errorText(err), true);
  }
}

// Clicking a swatch sends that colour to the app straight away.
async function saveColor(button) {
  clearMsg(contentMsg);

  if (!isOnline) {
    showMsg(contentMsg, "You're offline. Reconnecting — try again in a moment.", true);
    return;
  }

  const color = button.dataset.color;

  saving = true;
  setSwatchesDisabled(true);
  try {
    // update() only touches these two fields, so the rest of content/greenhouse is kept
    await db.ref("content/greenhouse").update({
      signOutColor: color,
      updatedAt: Date.now()
    });
    setColor(color);
    showMsg(contentMsg, "Saved. The Sign out button in the app is now " + button.dataset.name + ".", false);
  } catch (err) {
    showMsg(contentMsg, errorText(err), true);
  } finally {
    saving = false;
    setSwatchesDisabled(!isOnline);
  }
}

swatchButtons.forEach((button) => {
  button.addEventListener("click", () => saveColor(button));
});