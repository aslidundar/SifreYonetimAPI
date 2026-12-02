// ============================================================
// Şifre Yönetim Sistemi - Panel JS 
// ============================================================
const API_BASE = "";
let currentToken = null;
let currentUser = null;
let cache = { companies: [], devices: [], credentials: [], users: [] };

// ---------- Yardımcılar ----------
function esc(s) {
    return String(s ?? "").replace(/[&<>"']/g, ch => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[ch]));
}
function initials(name) {
    return String(name || "?").trim().split(/\s+/).slice(0, 2).map(w => w[0]).join("").toLocaleUpperCase("tr-TR");
}
const COLORS = ["#3b82f6", "#10b981", "#f59e0b", "#8b5cf6", "#ef4444", "#06b6d4", "#ec4899", "#64748b"];
function colorFor(name) {
    let h = 0; for (const c of String(name)) h = (h * 31 + c.charCodeAt(0)) >>> 0;
    return COLORS[h % COLORS.length];
}
function logo(name) { return `<div class="logo" style="background:${colorFor(name)}">${esc(initials(name))}</div>`; }
function isAdmin() { return currentUser && currentUser.role === "SuperAdmin"; }
function canEdit() { return currentUser && (currentUser.role === "SuperAdmin" || currentUser.role === "Supervisor"); }

let toastTimer;
function toast(msg, type) {
    const t = document.getElementById("toast");
    t.textContent = msg; t.className = "toast show " + (type || "");
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => t.classList.remove("show"), 3000);
}

function filterTable(tbodyId, q) {
    q = q.toLocaleLowerCase("tr-TR");
    document.querySelectorAll(`#${tbodyId} tr`).forEach(tr => {
        tr.style.display = tr.textContent.toLocaleLowerCase("tr-TR").includes(q) ? "" : "none";
    });
}

async function apiCall(method, path, body, skipAuthRedirect) {
    const headers = { "Content-Type": "application/json" };
    if (currentToken) headers["Authorization"] = "Bearer " + currentToken;
    const res = await fetch(API_BASE + path, { method, headers, body: body ? JSON.stringify(body) : undefined });

    if (res.status === 401 && !skipAuthRedirect) {
        toast("Oturumunuz sona erdi. Tekrar giriş yapın.", "error");
        doLogout();
        throw new Error("401 Unauthorized");
    }
    if (!res.ok) {
        const errText = await res.text();
        let msg = errText;
        try { msg = JSON.parse(errText).message || errText; } catch { }
        throw new Error(msg || ("Hata: " + res.status));
    }
    if (res.status === 204) return null;
    return await res.json();
}

// ---------- GİRİŞ / ÇIKIŞ ----------
async function doLogin() {
    const email = document.getElementById("loginEmail").value.trim();
    const password = document.getElementById("loginPassword").value;
    const errorBox = document.getElementById("loginError");
    errorBox.textContent = "";
    if (!email || !password) { errorBox.textContent = "E-posta ve şifre gerekli."; return; }
    try {
        const data = await apiCall("POST", "/api/Users/login", { email, password }, true);
        currentToken = data.token;
        currentUser = { fullName: data.fullName, role: data.role, userId: data.userId };
        document.getElementById("loginScreen").classList.add("hidden");
        document.getElementById("dashboard").classList.remove("hidden");
        document.getElementById("userLabel").textContent = data.fullName + " (" + data.role + ")";
        document.getElementById("userAvatar").textContent = initials(data.fullName);
        document.getElementById("btnNewCompany").style.display = isAdmin() ? "" : "none";
        document.getElementById("btnNewUser").style.display = isAdmin() ? "" : "none";
        // Genel özet ve kullanıcı yönetimi yalnızca SuperAdmin içindir (Rapor 2.2).
        const admin = isAdmin();
        document.querySelector('.tab-btn[data-tab="home"]').classList.toggle("hidden", !admin);
        document.querySelector('.tab-btn[data-tab="users"]').classList.toggle("hidden", !admin);
        switchTab(admin ? "home" : "companies");
        await loadAllData();
    } catch (err) {
        errorBox.textContent = "Giriş başarısız: e-posta veya şifre hatalı.";
    }
}

function doLogout() {
    currentToken = null; currentUser = null;
    cache = { companies: [], devices: [], credentials: [], users: [] };
    closeCompanyForm(); closeDeviceForm(); closeCredentialForm(); closeUserForm();
    document.getElementById("revealModal").classList.add("hidden");
    document.getElementById("credUpdateModal").classList.add("hidden");
    document.getElementById("dashboard").classList.add("hidden");
    document.getElementById("loginScreen").classList.remove("hidden");
    document.getElementById("loginEmail").value = "";
    document.getElementById("loginPassword").value = "";
}

function switchTab(tabName) {
    document.querySelectorAll(".tab-btn").forEach(b => b.classList.remove("active"));
    document.querySelectorAll(".tab-panel").forEach(p => p.classList.add("hidden"));
    document.querySelector(`.tab-btn[data-tab="${tabName}"]`).classList.add("active");
    document.getElementById("tab-" + tabName).classList.remove("hidden");
    if (tabName === "home" && currentToken && isAdmin()) loadDashboard();
}

async function loadAllData() {
    await Promise.all([loadCompanies(), loadDevices(), loadCredentials(), isAdmin() ? loadUsers() : Promise.resolve(), loadPlatformTypes(), loadRoles()]);
    renderHome();
}

// ============================================================
// DASHBOARD
// ============================================================
function renderHome() { if (isAdmin()) loadDashboard(); }

function actionBadge(a) {
    const cls = { REVEAL: "act-reveal", VIEW: "act-reveal", CREATE: "act-create", UPDATE: "act-update", DELETE: "act-delete" }[a] || "";
    return `<span class="act ${cls}">${esc(a)}</span>`;
}

async function loadDashboard() {
    try {
        const d = await apiCall("GET", "/api/Dashboard");
        document.getElementById("statCompanies").textContent = d.totalCompanies;
        document.getElementById("statUsers").textContent = d.totalUsers;
        document.getElementById("statDevices").textContent = d.totalDevices;
        document.getElementById("statCreds").textContent = d.totalCredentials;
        document.getElementById("statToday").textContent = d.todayLogs;
        document.getElementById("recentLogsBody").innerHTML = d.lastLogs.length
            ? d.lastLogs.map(l => `<tr>
                <td>${esc(l.user)}</td><td>${actionBadge(l.actionType)}</td><td>${esc(l.entityType)}</td>
                <td>${esc(l.reason)}</td><td>${new Date(l.actionAt).toLocaleString("tr-TR")}</td></tr>`).join("")
            : `<tr><td colspan="5" class="empty">Henüz işlem yok.</td></tr>`;
    } catch (err) { console.error(err); }

    const counts = {};
    cache.devices.forEach(d => counts[d.platformName] = (counts[d.platformName] || 0) + 1);
    const max = Math.max(1, ...Object.values(counts));
    document.getElementById("platformChart").innerHTML = Object.keys(counts).length
        ? Object.entries(counts).sort((a, b) => b[1] - a[1]).map(([name, n]) =>
            `<div class="bar-row"><div class="bar-label">${esc(name)}</div>
             <div class="bar-track"><div class="bar-fill" style="width:${n / max * 100}%"></div></div><b>${n}</b></div>`).join("")
        : "<p class='empty'>Henüz cihaz yok.</p>";
}

// ============================================================
// FİRMALAR
// ============================================================
function openCompanyForm(c) {
    document.getElementById("companyForm").classList.remove("hidden");
    document.getElementById("companyEditId").value = c ? c.companyId : "";
    document.getElementById("companyName").value = c ? c.companyName : "";
    document.getElementById("companyEmail").value = c ? (c.contactEmail || "") : "";
    document.getElementById("companyPhone").value = c ? (c.contactPhone || "") : "";
}
function closeCompanyForm() {
    document.getElementById("companyForm").classList.add("hidden");
    ["companyEditId", "companyName", "companyEmail", "companyPhone"].forEach(id => document.getElementById(id).value = "");
}
function editCompany(id) { openCompanyForm(cache.companies.find(c => c.companyId === id)); window.scrollTo({ top: 0, behavior: "smooth" }); }

async function loadCompanies() {
    try {
        const companies = await apiCall("GET", "/api/Companies");
        cache.companies = companies;
        const tbody = document.getElementById("companiesTableBody");
        tbody.innerHTML = companies.length ? companies.map(c => `
            <tr>
              <td>${c.companyId}</td>

<td>
    <div class="cell-name">
        ${logo(c.companyName)}
        <button type="button" class="company-detail-link"
        onclick="showCompanyDetails(Number(this.dataset.companyId))"
        data-company-id="${c.companyId}">
            ${esc(c.companyName)}
        </button>
    </div>
</td>

              <td>${esc(c.contactEmail || "-")}</td>
              <td>${esc(c.contactPhone || "-")}</td>
              <td><div class="row-actions">
                ${canEdit() ? `<button class="btn btn-warn btn-sm" onclick="editCompany(${c.companyId})">Düzenle</button>` : ""}
                ${isAdmin() ? `<button class="btn btn-danger btn-sm" onclick="deleteCompany(${c.companyId})">Sil</button>` : ""}
              </div></td>
            </tr>`).join("") : `<tr><td colspan="5" class="empty">Kayıtlı firma yok.</td></tr>`;
        document.getElementById("deviceCompany").innerHTML =
            companies.map(c => `<option value="${c.companyId}">${esc(c.companyName)}</option>`).join("");
    } catch (err) { console.error(err); }
}

async function saveCompany() {
    const editId = document.getElementById("companyEditId").value;
    const dto = {
        companyName: document.getElementById("companyName").value.trim(),
        contactEmail: document.getElementById("companyEmail").value.trim(),
        contactPhone: document.getElementById("companyPhone").value.trim()
    };
    if (!dto.companyName) { toast("Firma adı gerekli.", "error"); return; }
    const dup = cache.companies.some(c => c.companyName.toLocaleLowerCase("tr-TR") === dto.companyName.toLocaleLowerCase("tr-TR") && String(c.companyId) !== editId);
    if (dup) { toast("Bu isimde bir firma zaten kayıtlı.", "error"); return; }
    try {
        if (editId) await apiCall("PUT", "/api/Companies/" + editId, dto);
        else await apiCall("POST", "/api/Companies", dto);
        closeCompanyForm();
        await loadCompanies(); renderHome();
        toast(editId ? "Firma güncellendi." : "Firma eklendi.", "ok");
    } catch (err) { toast("İşlem başarısız: " + err.message, "error"); }
}

async function deleteCompany(id) {
    if (!confirm("Bu firmayı silmek istediğinize emin misiniz?")) return;
    try {
        await apiCall("DELETE", "/api/Companies/" + id);
        await loadCompanies(); renderHome();
        toast("Firma silindi.", "ok");
    } catch (err) { toast("Silinemedi: " + err.message, "error"); }
}

// ============================================================
// PLATFORM TÜRLERİ
// ============================================================
async function loadPlatformTypes() {
    try {
        const types = await apiCall("GET", "/api/PlatformTypes");
        document.getElementById("devicePlatform").innerHTML =
            types.map(t => `<option value="${t.platformTypeId}">${esc(t.platformName)}</option>`).join("");
    } catch (err) { console.error(err); }
}

// ============================================================
// CİHAZLAR
// ============================================================
function openDeviceForm(d) {
    document.getElementById("deviceForm").classList.remove("hidden");
    document.getElementById("deviceEditId").value = d ? d.deviceId : "";
    document.getElementById("deviceName").value = d ? d.deviceName : "";
    document.getElementById("deviceIp").value = d ? (d.ipAddress || "") : "";
    document.getElementById("deviceNotes").value = d ? (d.notes || "") : "";
    if (d) {
        document.getElementById("deviceCompany").value = d.companyId;
        const opt = Array.from(document.getElementById("devicePlatform").options).find(o => o.text === d.platformName);
        if (opt) document.getElementById("devicePlatform").value = opt.value;
    }
}
function closeDeviceForm() {
    document.getElementById("deviceForm").classList.add("hidden");
    ["deviceEditId", "deviceName", "deviceIp", "deviceNotes"].forEach(id => document.getElementById(id).value = "");
}
function editDevice(id) { openDeviceForm(cache.devices.find(d => d.deviceId === id)); window.scrollTo({ top: 0, behavior: "smooth" }); }

async function loadDevices() {
    try {
        const devices = await apiCall("GET", "/api/Devices");
        cache.devices = devices;
        const tbody = document.getElementById("devicesTableBody");
        tbody.innerHTML = devices.length ? devices.map(d => `
            <tr>
              <td>${d.deviceId}</td>
              <td><div class="cell-name">${logo(d.deviceName)}${esc(d.deviceName)}</div></td>
              <td>${esc(d.companyName)}</td>
              <td><span class="badge">${esc(d.platformName)}</span></td>
              <td>${esc(d.ipAddress || "-")}</td>
              <td><div class="row-actions">
                <button class="btn btn-warn btn-sm" onclick="editDevice(${d.deviceId})">Düzenle</button>
                <button class="btn btn-danger btn-sm" onclick="deleteDevice(${d.deviceId})">Sil</button>
              </div></td>
            </tr>`).join("") : `<tr><td colspan="6" class="empty">Kayıtlı cihaz yok.</td></tr>`;
        document.getElementById("credDevice").innerHTML =
            devices.map(d => `<option value="${d.deviceId}">${esc(d.deviceName)} (${esc(d.companyName)}) - ${esc(d.platformName)}</option>`).join("");
    } catch (err) { console.error(err); }
}

async function saveDevice() {
    const editId = document.getElementById("deviceEditId").value;
    const dto = {
        companyId: parseInt(document.getElementById("deviceCompany").value),
        platformTypeId: parseInt(document.getElementById("devicePlatform").value),
        deviceName: document.getElementById("deviceName").value.trim(),
        ipAddress: document.getElementById("deviceIp").value.trim(),
        notes: document.getElementById("deviceNotes").value.trim()
    };
    if (!dto.deviceName) { toast("Cihaz adı gerekli.", "error"); return; }
    try {
        if (editId) await apiCall("PUT", "/api/Devices/" + editId, dto);
        else await apiCall("POST", "/api/Devices", dto);
        closeDeviceForm();
        await loadDevices(); await loadCredentials(); renderHome();
        toast(editId ? "Cihaz güncellendi." : "Cihaz eklendi.", "ok");
    } catch (err) { toast("İşlem başarısız: " + err.message, "error"); }
}

async function deleteDevice(id) {
    if (!confirm("Bu cihazı silmek istediğinize emin misiniz?")) return;
    try {
        await apiCall("DELETE", "/api/Devices/" + id);
        await loadDevices(); renderHome();
        toast("Cihaz silindi.", "ok");
    } catch (err) { toast("Silinemedi: " + err.message, "error"); }
}

// ============================================================
// ŞİFRE KAYITLARI
// ============================================================
function openCredentialForm() {
    document.getElementById("credentialForm").classList.remove("hidden");
    onCredDeviceChange();
}
function closeCredentialForm() {
    document.getElementById("credentialForm").classList.add("hidden");
    document.getElementById("credUsername").value = "";
    document.getElementById("credPassword").value = "";
    document.getElementById("credSuggestions").innerHTML = "";
    updateStrength();
}

async function onCredDeviceChange() {
    const deviceId = document.getElementById("credDevice").value;
    const box = document.getElementById("credSuggestions");
    box.innerHTML = "";
    if (!deviceId) return;
    try {
        const suggestions = await apiCall("GET", `/api/Credentials/suggestions?deviceId=${deviceId}`);
        if (suggestions.length === 0) return;
        box.innerHTML = "<div class='suggestions-label'>Daha önce kullandıkların:</div>";
        suggestions.forEach(s => {
            const b = document.createElement("button");
            b.type = "button"; b.className = "suggestion-chip";
            b.textContent = (s.username || "(kullanıcı adı yok)") + " - " + s.deviceName;
            b.onclick = () => { document.getElementById("credUsername").value = s.username || ""; };
            box.appendChild(b);
        });
    } catch (err) { console.error(err); }
}

function generatePassword(targetId) {
    const id = targetId || "credPassword";
    const chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789!@#$%&*?";
    const arr = new Uint32Array(16); crypto.getRandomValues(arr);
    document.getElementById(id).value = Array.from(arr, n => chars[n % chars.length]).join("");
    if (id === "credPassword") updateStrength();
}

function updateStrength() {
    const p = document.getElementById("credPassword").value;
    let score = 0;
    if (p.length >= 8) score++; if (p.length >= 12) score++;
    if (/[a-z]/.test(p) && /[A-Z]/.test(p)) score++;
    if (/\d/.test(p)) score++; if (/[^A-Za-z0-9]/.test(p)) score++;
    const bar = document.getElementById("strengthBar");
    bar.style.width = (p ? score / 5 * 100 : 0) + "%";
    bar.style.background = score <= 2 ? "#ef4444" : score <= 3 ? "#f59e0b" : "#10b981";
}

async function loadCredentials() {
    try {
        const creds = await apiCall("GET", "/api/Credentials");
        cache.credentials = creds;
        const tbody = document.getElementById("credentialsTableBody");
        tbody.innerHTML = creds.length ? creds.map(c => `
            <tr>
              <td>${c.credentialId}</td>
              <td>${esc(c.username || "-")}</td>
              <td>${esc(c.deviceName)}</td>
              <td><span class="mask">••••••••</span></td>
              <td>${new Date(c.lastChangedAt).toLocaleString("tr-TR")}</td>
              <td><div class="row-actions">
                <button class="btn btn-primary btn-sm" onclick="openRevealModal(${c.credentialId})">Göster</button>
                <button class="btn btn-warn btn-sm" onclick="openCredUpdateModal(${c.credentialId})">Güncelle</button>
              </div></td>
            </tr>`).join("") : `<tr><td colspan="6" class="empty">Kayıtlı şifre yok.</td></tr>`;
    } catch (err) { console.error(err); }
}

async function saveCredential() {
    const dto = {
        deviceId: parseInt(document.getElementById("credDevice").value),
        username: document.getElementById("credUsername").value.trim(),
        password: document.getElementById("credPassword").value
    };
    if (!dto.password) { toast("Şifre gerekli.", "error"); return; }
    try {
        await apiCall("POST", "/api/Credentials", dto);
        closeCredentialForm();
        await loadCredentials(); renderHome();
        toast("Şifre kaydı eklendi.", "ok");
    } catch (err) { toast("Şifre kaydı eklenemedi: " + err.message, "error"); }
}

// ---- Şifre güncelleme ve geçmiş ----
let credUpdateId = null;
async function openCredUpdateModal(id) {
    credUpdateId = id;
    const c = cache.credentials.find(x => x.credentialId === id);
    document.getElementById("credUpdateLabel").textContent = c ? `${c.deviceName}` : "";
    document.getElementById("credUpdateUsername").value = c ? (c.username || "") : "";
    document.getElementById("credUpdatePassword").value = "";
    document.getElementById("credUpdateReason").value = "";
    document.getElementById("credUpdateModal").classList.remove("hidden");
}
function closeCredUpdateModal() { document.getElementById("credUpdateModal").classList.add("hidden"); credUpdateId = null; }
async function confirmCredUpdate() {
    const pw = document.getElementById("credUpdatePassword").value;
    if (!pw) { toast("Yeni şifre gerekli.", "error"); return; }
    const dto = {
        username: document.getElementById("credUpdateUsername").value.trim() || null,
        newPassword: pw,
        reason: document.getElementById("credUpdateReason").value.trim() || null
    };
    try {
        await apiCall("PUT", "/api/Credentials/" + credUpdateId, dto);
        closeCredUpdateModal();
        await loadCredentials(); renderHome();
        toast("Şifre güncellendi.", "ok");
    } catch (err) { toast("Güncellenemedi: " + err.message, "error"); }
}

// ---- Şifre görüntüleme modalı ----
let revealTargetId = null;
let revealedPassword = "";

function openRevealModal(credentialId) {
    revealTargetId = credentialId; revealedPassword = "";
    document.getElementById("revealReason").value = "";
    const r = document.getElementById("revealResult");
    r.classList.add("hidden"); r.textContent = "";
    document.getElementById("btnCopy").style.display = "none";
    document.getElementById("revealModal").classList.remove("hidden");
}
function closeRevealModal() {
    document.getElementById("revealModal").classList.add("hidden");
    revealTargetId = null; revealedPassword = "";
}
async function confirmReveal() {
    const reason = document.getElementById("revealReason").value.trim();
    if (!reason) { toast("Erişim gerekçesi girmelisiniz (denetim kaydı için zorunlu).", "error"); return; }
    try {
        const url = `/api/Credentials/${revealTargetId}/reveal?reason=${encodeURIComponent(reason)}`;
        const data = await apiCall("GET", url);
        revealedPassword = data.password;
        const box = document.getElementById("revealResult");
        box.textContent = "Kullanıcı: " + (data.username || "-") + " | Şifre: " + data.password;
        box.classList.remove("hidden");
        document.getElementById("btnCopy").style.display = "";
    } catch (err) { toast("Şifre görüntülenemedi: " + err.message, "error"); }
}
async function copyRevealed() {
    try { await navigator.clipboard.writeText(revealedPassword); toast("Şifre panoya kopyalandı.", "ok"); }
    catch { toast("Kopyalanamadı.", "error"); }
}

// ============================================================
// KULLANICILAR
// ============================================================
function openUserForm() { document.getElementById("userForm").classList.remove("hidden"); }
function closeUserForm() {
    document.getElementById("userForm").classList.add("hidden");
    ["userFullName", "userEmail", "userPassword"].forEach(id => document.getElementById(id).value = "");
}

async function loadUsers() {
    try {
        const users = await apiCall("GET", "/api/Users");
        cache.users = users;
        document.getElementById("usersTableBody").innerHTML = users.map(u => `
            <tr>
              <td>${u.userId}</td>
              <td><div class="cell-name">${logo(u.fullName)}${esc(u.fullName)}</div></td>
              <td>${esc(u.email)}</td>
              <td><span class="badge role-${esc(u.roleName)}">${esc(u.roleName)}</span></td>
            </tr>`).join("");
    } catch (err) { console.error(err); }
}

async function loadRoles() {
    document.getElementById("userRole").innerHTML = `
    <option value="1">SuperAdmin</option>
    <option value="2">Supervisor</option>
    <option value="3">Technician</option>`;
}

async function saveUser() {
    const dto = {
        fullName: document.getElementById("userFullName").value.trim(),
        email: document.getElementById("userEmail").value.trim(),
        password: document.getElementById("userPassword").value,
        roleId: parseInt(document.getElementById("userRole").value)
    };
    if (!dto.fullName || !dto.email || !dto.password) { toast("Tüm alanları doldurun.", "error"); return; }
    try {
        await apiCall("POST", "/api/Users", dto);
        closeUserForm();
        await loadUsers(); renderHome();
        toast("Kullanıcı eklendi.", "ok");
    } catch (err) { toast("Kullanıcı eklenemedi (SuperAdmin yetkisi gerekir): " + err.message, "error"); }
}


async function showCompanyDetails(companyId) {
    const modal = document.getElementById("companyDetailsModal");
    const title = document.getElementById("companyDetailsTitle");
    const info = document.getElementById("companyDetailsInfo");
    const devicesContainer = document.getElementById("companyDetailsDevices");

    // Kullanıcının erişebildiği firmalar arasından bul.
    const company = cache.companies.find(
        c => Number(c.companyId) === Number(companyId)
    );

    if (!company) {
        alert("Firma bilgisi bulunamadı veya bu firmaya erişiminiz yok.");
        return;
    }

    title.textContent = "🏢 " + (company.companyName || "Firma Detayları");

    info.innerHTML = `
        <p><strong>Firma adı:</strong> ${esc(company.companyName || "-")}</p>
        <p><strong>E-posta:</strong> ${esc(company.contactEmail || "-")}</p>
        <p><strong>Telefon:</strong> ${esc(company.contactPhone || "-")}</p>
    `;

    devicesContainer.innerHTML = "<p>Cihazlar yükleniyor...</p>";
    modal.classList.remove("hidden");

    try {
        const devices = await apiCall(
            "GET",
            "/api/Devices?companyId=" + encodeURIComponent(companyId)
        );

        if (!Array.isArray(devices) || devices.length === 0) {
            devicesContainer.innerHTML =
                '<p class="empty">Bu firmaya kayıtlı cihaz bulunmuyor.</p>';
            return;
        }

        devicesContainer.innerHTML = devices.map(device => `
            <div class="company-device-card">
                <h4>💻 ${esc(device.deviceName || "İsimsiz cihaz")}</h4>
                <p><strong>Platform:</strong> ${esc(device.platformName || "-")}</p>
                <p><strong>IP adresi:</strong> ${esc(device.ipAddress || "-")}</p>
                <p><strong>Not:</strong> ${esc(device.notes || "-")}</p>
            </div>
        `).join("");
    } catch (error) {
        console.error("Firma cihazları yüklenemedi:", error);
        devicesContainer.innerHTML =
            '<p class="empty">Cihazlar yüklenemedi. Lütfen tekrar deneyin.</p>';
    }
}

function closeCompanyDetails() {
    document.getElementById("companyDetailsModal").classList.add("hidden");
}
