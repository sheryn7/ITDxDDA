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
const topList = document.getElementById("top-list");
const contentTitle = document.getElementById("content-title");
const contentDescription = document.getElementById("content-description");
const saveContentBtn = document.getElementById("save-content-btn");
const contentMsg = document.getElementById("content-msg");

/* ---------- live database listeners (cleared on sign-out) ---------- */
let usersRef = null;
let leaderboardRef = null;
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

// Leaderboard name: display name, else the part before "@", else the uid.
function usernameOf(user, uid) {
  const profile = user.profile || {};
  if (profile.displayName && String(profile.displayName).trim()) {
    return String(profile.displayName).trim();
  }
  if (profile.email) return profile.email.split("@")[0];
  return uid;
}

function plantsOf(user) {
  return (user.progress && user.progress.collectedCount) || 0;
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
    startLeaderboard();
    startConnectionWatcher();
    loadContent();
  } catch (err) {
    showMsg(loginMsg, errorText(err), true);
    await auth.signOut();
  }
});

/* ---------- players table (every user) ---------- */

function startUsersListener() {
  usersRef = db.ref("users");

  usersRef.on("value", (snapshot) => {
    const users = Object.entries(snapshot.val() || {}).map(([uid, data]) => ({ uid, ...data }));
    users.sort((a, b) => plantsOf(b) - plantsOf(a));
    renderUsers(users);
  }, (err) => showMsg(loginMsg, errorText(err), true));
}

function renderUsers(users) {
  usersBody.innerHTML = "";
  usersEmpty.hidden = users.length !== 0;
  usersTable.hidden = users.length === 0;

  users.forEach((user) => {
    const profile = user.profile || {};
    const progress = user.progress || {};
    const row = document.createElement("tr");

    const cells = [
      ["Email", profile.email || "—"],
      ["Plants", progress.collectedCount ?? 0],
      ["Scanned", progress.scannedCount ?? 0],
      ["Completed", progress.completed ? "Yes" : "No"],
      ["Last login", formatDate(profile.lastLogin)]
    ];

    cells.forEach(([label, value]) => {
      const cell = document.createElement("td");
      cell.textContent = String(value);
      cell.dataset.label = label; // shown in the stacked mobile layout
      row.appendChild(cell);
    });

    usersBody.appendChild(row);
  });
}

/* ---------- leaderboard (top 10) ---------- */

function startLeaderboard() {
  // progress/collectedCount is indexed in the Realtime Database rules, so this
  // ordered query stays fast and Firebase does not warn about a missing index.
  leaderboardRef = db.ref("users").orderByChild("progress/collectedCount").limitToLast(10);

  leaderboardRef.on("value", (snapshot) => {
    const rows = [];
    snapshot.forEach((child) => {
      const user = child.val() || {};
      rows.push({ name: usernameOf(user, child.key), plants: plantsOf(user) });
    });
    rows.sort((a, b) => b.plants - a.plants);
    renderLeaderboard(rows);
  }, (err) => console.error("[leaderboard] read failed:", errorText(err)));
}

function renderLeaderboard(rows) {
  topList.innerHTML = "";

  if (rows.length === 0) {
    const empty = document.createElement("li");
    empty.className = "lb-empty";
    empty.textContent = "No players yet.";
    topList.appendChild(empty);
    return;
  }

  rows.forEach((row, index) => {
    const rank = index + 1;

    const item = document.createElement("li");
    item.className = "lb-row";
    item.dataset.rank = rank; // styles the top three

    const rankBadge = document.createElement("span");
    rankBadge.className = "lb-rank";
    rankBadge.textContent = rank;

    const name = document.createElement("span");
    name.className = "lb-name";
    name.textContent = row.name;
    name.title = row.name;

    const points = document.createElement("span");
    points.className = "lb-points";
    points.textContent = row.plants.toLocaleString() + " plants";

    item.append(rankBadge, name, points);
    topList.appendChild(item);
  });
}

/* ---------- connection state (graceful fallback when the link drops) ---------- */

function startConnectionWatcher() {
  connectionRef = db.ref(".info/connected");

  connectionRef.on("value", (snapshot) => {
    isOnline = snapshot.val() === true;
    connStatus.dataset.state = isOnline ? "online" : "offline";
    connStatus.textContent = isOnline ? "Live" : "Reconnecting…";
    if (!saving) saveContentBtn.disabled = !isOnline;
  });
}

function stopListeners() {
  if (usersRef) usersRef.off();
  if (leaderboardRef) leaderboardRef.off();
  if (connectionRef) connectionRef.off();
  usersRef = leaderboardRef = connectionRef = null;
  isOnline = false;
  saving = false;
  saveContentBtn.disabled = false;
  usersBody.innerHTML = "";
  topList.innerHTML = "";
}

/* ---------- content editor (content/greenhouse) ---------- */

async function loadContent() {
  try {
    const content = (await db.ref("content/greenhouse").once("value")).val() || {};
    contentTitle.value = content.title || "";
    contentDescription.value = content.description || "";
  } catch (err) {
    showMsg(contentMsg, errorText(err), true);
  }
}

saveContentBtn.addEventListener("click", async () => {
  clearMsg(contentMsg);

  if (!isOnline) {
    showMsg(contentMsg, "You're offline. Reconnecting — try again in a moment.", true);
    return;
  }

  const title = contentTitle.value.trim();
  if (!title) {
    showMsg(contentMsg, "Title cannot be empty.", true);
    return;
  }

  saving = true;
  saveContentBtn.disabled = true;
  try {
    await db.ref("content/greenhouse").update({
      title,
      description: contentDescription.value.trim(),
      reward: null, // removes the obsolete score-reward field on the next save
      updatedAt: Date.now()
    });
    showMsg(contentMsg, "Saved.", false);
  } catch (err) {
    showMsg(contentMsg, errorText(err), true);
  } finally {
    saving = false;
    saveContentBtn.disabled = !isOnline;
  }
});
