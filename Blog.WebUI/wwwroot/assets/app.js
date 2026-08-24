/* ==========================================================================
   Blog — istemci uygulamasi
   Derleme adimi olmayan, hash tabanli yonlendirme kullanan tek sayfalik
   arayuz. REST API'yi (/api/...) tuketir; ayri bir sunucuya ihtiyac yoktur.
   ========================================================================== */

(() => {
  "use strict";

  const TOKEN_KEY = "blog.token";
  const THEME_KEY = "blog.theme";

  // ------------------------------------------------------------------ util

  /** Kullanici uretimi metin DOM'a daima buradan gecer (XSS korumasi). */
  const esc = (value) =>
    String(value ?? "").replace(/[&<>"']/g, (ch) =>
      ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[ch]));

  const fmtDate = (iso) => {
    if (!iso) return "";
    const months = ["Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran",
                    "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık"];
    const d = new Date(iso);
    if (Number.isNaN(d.getTime())) return "";
    return `${d.getDate()} ${months[d.getMonth()]} ${d.getFullYear()}`;
  };

  const fmtNumber = (n) => new Intl.NumberFormat("tr-TR").format(n ?? 0);

  /**
   * Yazi icerigine gore tahmini okuma suresi (dakika). Yalnizca tam icerik
   * yuklu oldugunda (yazi detayinda) anlamlidir; liste uclarinda content
   * bos donduruldugu icin orada gosterilmez — yanlis bir tahmin, hic tahmin
   * olmamasindan kotudur.
   */
  const readingTime = (text) => {
    const words = String(text || "").replace(/[#*`]/g, "").trim().split(/\s+/).filter(Boolean).length;
    return Math.max(1, Math.round(words / 200));
  };

  const initials = (name) =>
    String(name || "?")
      .trim()
      .split(/\s+/)
      .slice(0, 2)
      .map((part) => part[0] || "")
      .join("")
      .toUpperCase() || "?";

  const qs = (sel, root = document) => root.querySelector(sel);

  /**
   * Ada gore kararli ton. Serbest 0-360 araligi yerine marka morunun
   * cevresindeki dar bir bant kullanilir: kullanicilar birbirinden ayirt
   * edilir ama palet disina cikan yesil/sari avatarlar olusmaz.
   */
  const BRAND_HUE = 243;
  const hueOfName = (name) => {
    let hash = 0;
    for (const ch of String(name || "?")) hash = (hash * 31 + ch.charCodeAt(0)) % 360;
    return BRAND_HUE - 18 + (hash % 37); // 225..261
  };

  /** Bas harflerden olusan avatar. */
  const avatar = (name, size = "") =>
    `<span class="avatar ${size}" style="--avatar-hue:${hueOfName(name)}">${esc(initials(name))}</span>`;

  // ----------------------------------------------------------------- icons

  const icon = {
    home: '<path d="M3 9l9-7 9 7v11a2 2 0 01-2 2H5a2 2 0 01-2-2z"/><path d="M9 22V12h6v10"/>',
    grid: '<rect x="3" y="3" width="7" height="7" rx="1"/><rect x="14" y="3" width="7" height="7" rx="1"/><rect x="3" y="14" width="7" height="7" rx="1"/><rect x="14" y="14" width="7" height="7" rx="1"/>',
    users: '<path d="M17 21v-2a4 4 0 00-4-4H5a4 4 0 00-4 4v2"/><circle cx="9" cy="7" r="4"/><path d="M23 21v-2a4 4 0 00-3-3.87"/><path d="M16 3.13a4 4 0 010 7.75"/>',
    info: '<circle cx="12" cy="12" r="10"/><path d="M12 16v-4M12 8h.01"/>',
    mail: '<rect x="2" y="4" width="20" height="16" rx="2"/><path d="M22 6l-10 7L2 6"/>',
    eye: '<path d="M1 12s4-8 11-8 11 8 11 8-4 8-11 8-11-8-11-8z"/><circle cx="12" cy="12" r="3"/>',
    calendar: '<rect x="3" y="4" width="18" height="18" rx="2"/><path d="M16 2v4M8 2v4M3 10h18"/>',
    comment: '<path d="M21 11.5a8.38 8.38 0 01-.9 3.8 8.5 8.5 0 01-7.6 4.7 8.38 8.38 0 01-3.8-.9L3 21l1.9-5.7a8.38 8.38 0 01-.9-3.8 8.5 8.5 0 014.7-7.6 8.38 8.38 0 013.8-.9h.5a8.48 8.48 0 018 8z"/>',
    arrow: '<path d="M5 12h14M12 5l7 7-7 7"/>',
    flame: '<path d="M12 2s4 4 4 8a4 4 0 01-8 0c0-1.5.5-2.5.5-2.5S6 10 6 14a6 6 0 0012 0c0-6-6-12-6-12z"/>',
    code: '<path d="M16 18l6-6-6-6"/><path d="M8 6l-6 6 6 6"/>',
    chip: '<rect x="4" y="4" width="16" height="16" rx="2"/><rect x="9" y="9" width="6" height="6"/><path d="M9 1v3M15 1v3M9 20v3M15 20v3M20 9h3M20 14h3M1 9h3M1 14h3"/>',
    database: '<ellipse cx="12" cy="5" rx="9" ry="3"/><path d="M21 12c0 1.66-4 3-9 3s-9-1.34-9-3"/><path d="M3 5v14c0 1.66 4 3 9 3s9-1.34 9-3V5"/>',
    mobile: '<rect x="5" y="2" width="14" height="20" rx="2"/><path d="M12 18h.01"/>',
    briefcase: '<rect x="2" y="7" width="20" height="14" rx="2"/><path d="M16 21V5a2 2 0 00-2-2h-4a2 2 0 00-2 2v16"/>',
    tag: '<path d="M20.59 13.41l-7.17 7.17a2 2 0 01-2.83 0L2 12V2h10l8.59 8.59a2 2 0 010 2.82z"/><circle cx="7" cy="7" r="1.5"/>',
    edit: '<path d="M11 4H4a2 2 0 00-2 2v14a2 2 0 002 2h14a2 2 0 002-2v-7"/><path d="M18.5 2.5a2.12 2.12 0 013 3L12 15l-4 1 1-4z"/>',
    trash: '<path d="M3 6h18M8 6V4a2 2 0 012-2h4a2 2 0 012 2v2M19 6l-1 14a2 2 0 01-2 2H8a2 2 0 01-2-2L5 6"/>',
    pen: '<path d="M12 19l7-7 3 3-7 7-3-3z"/><path d="M18 13l-1.5-7.5L2 2l3.5 14.5L13 18l5-5z"/><path d="M2 2l7.586 7.586"/><circle cx="11" cy="11" r="2"/>',
    logout: '<path d="M9 21H5a2 2 0 01-2-2V5a2 2 0 012-2h4"/><path d="M16 17l5-5-5-5M21 12H9"/>',
    login: '<path d="M15 3h4a2 2 0 012 2v14a2 2 0 01-2 2h-4"/><path d="M10 17l5-5-5-5M15 12H3"/>',
    sun: '<circle cx="12" cy="12" r="5"/><path d="M12 1v2M12 21v2M4.22 4.22l1.42 1.42M18.36 18.36l1.42 1.42M1 12h2M21 12h2M4.22 19.78l1.42-1.42M18.36 5.64l1.42-1.42"/>',
    moon: '<path d="M21 12.79A9 9 0 1111.21 3 7 7 0 0021 12.79z"/>',
    search: '<circle cx="11" cy="11" r="8"/><path d="M21 21l-4.35-4.35"/>',
    empty: '<path d="M21 15v4a2 2 0 01-2 2H5a2 2 0 01-2-2v-4"/><path d="M17 8l-5-5-5 5M12 3v12"/>',
    back: '<path d="M19 12H5M12 19l-7-7 7-7"/>',
    bookmark: '<path d="M19 21l-7-5-7 5V5a2 2 0 012-2h10a2 2 0 012 2z"/>',
    clock: '<circle cx="12" cy="12" r="10"/><path d="M12 6v6l4 2"/>',
    cloud: '<path d="M17.5 19H9a5 5 0 01-1-9.9 6 6 0 0111.5 2.4A4.5 4.5 0 0117.5 19z"/>',
    shield: '<path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z"/>',
    sparkles: '<path d="M12 2l1.8 5.2L19 9l-5.2 1.8L12 16l-1.8-5.2L5 9l5.2-1.8z" fill="currentColor" stroke="none"/><path d="M19 15l.8 2.2L22 18l-2.2.8L19 21l-.8-2.2L16 18l2.2-.8z" fill="currentColor" stroke="none"/>'
  };

  const svg = (name, size = 18) =>
    `<svg width="${size}" height="${size}" viewBox="0 0 24 24" fill="none" stroke="currentColor"
      stroke-width="2" stroke-linecap="round" stroke-linejoin="round">${icon[name] || icon.info}</svg>`;

  // ------------------------------------------------------------------ auth

  const auth = {
    get token() { return localStorage.getItem(TOKEN_KEY); },

    set token(value) {
      if (value) localStorage.setItem(TOKEN_KEY, value);
      else localStorage.removeItem(TOKEN_KEY);
    },

    /** Token'in govdesini cozer. Govde imzali ama sifreli degildir. */
    get user() {
      const token = this.token;
      if (!token) return null;
      try {
        const payload = JSON.parse(
          decodeURIComponent(
            atob(token.split(".")[1].replace(/-/g, "+").replace(/_/g, "/"))
              .split("")
              .map((c) => "%" + ("00" + c.charCodeAt(0).toString(16)).slice(-2))
              .join("")));

        const claim = (suffix) =>
          payload[Object.keys(payload).find((key) => key.endsWith(suffix))];

        if (payload.exp && payload.exp * 1000 < Date.now()) {
          this.token = null;
          return null;
        }

        const roles = claim("/role");
        return {
          id: claim("/nameidentifier"),
          email: claim("/emailaddress"),
          name: claim("/name"),
          roles: Array.isArray(roles) ? roles : roles ? [roles] : []
        };
      } catch {
        this.token = null;
        return null;
      }
    },

    get isAdmin() { return (this.user?.roles || []).includes("Admin"); }
  };

  // ------------------------------------------------------------------- api

  async function api(path, options = {}) {
    const headers = { ...(options.headers || {}) };
    if (options.body) headers["Content-Type"] = "application/json";
    if (auth.token) headers.Authorization = `Bearer ${auth.token}`;

    const response = await fetch(`/api${path}`, { ...options, headers });

    if (response.status === 204) return null;

    const text = await response.text();
    const data = text ? JSON.parse(text) : null;

    if (!response.ok) {
      if (response.status === 401 && auth.token) {
        auth.token = null;
        renderChrome();
      }
      // Sunucu RFC 9457 ProblemDetails doner; detail alani kullaniciya
      // gosterilebilecek acik bir mesaj tasir.
      const message =
        data?.detail ||
        data?.title ||
        (data?.errors && Object.values(data.errors).flat()[0]) ||
        `İstek başarısız (HTTP ${response.status})`;
      const error = new Error(message);
      error.status = response.status;
      throw error;
    }

    return data;
  }

  // ----------------------------------------------------------------- toast

  function toast(message, kind = "ok") {
    const host = qs("#toastHost");
    const el = document.createElement("div");
    el.className = `toast ${kind}`;
    el.textContent = message;
    host.appendChild(el);
    setTimeout(() => {
      el.style.opacity = "0";
      el.style.transition = "opacity .25s";
      setTimeout(() => el.remove(), 250);
    }, 3200);
  }

  // ----------------------------------------------------------------- cover

  /**
   * Kategori adindan kararli bir kapak tonu. Onceki surumde ham hash 0-360
   * araligina yayiliyordu ve "Kariyer" yesil, "Mobil Uygulama" sari bir
   * kapak aliyordu; sayfa palet disina cikiyordu. Ton artik lacivert-indigo
   * bandinda kalir ve kapaklar koyu tonda uretilir.
   */
  function hueOf(seed) {
    let hash = 0;
    for (const ch of String(seed || "blog")) hash = (hash * 31 + ch.charCodeAt(0)) % 360;
    return BRAND_HUE - 22 + (hash % 38); // 221..258
  }

  /**
   * Kategori kartlari icin curated, koyu-doygun renk paleti. hueOf'un dar
   * bandindan (221-258, marka moru) bilerek AYRI tutulur: o bant yazi
   * kapaklarinda "hepsi ayni markadan" hissi vermesi icin dogru, ama bes
   * kategori kartinin YAN YANA hepsi mor-lacivert oldugunda kartlar
   * birbirinden ayrisamiyor, tek bir bulanik kutuya donusuyordu. Burada
   * amac tam tersi: her kategori ilk bakista kendi kimligiyle taninsin.
   * Renkler beyaz metnin okunakli kalacagi kadar koyu tutuldu.
   *
   * Renk, ISME gore hash'lenerek DEGIL, listedeki SIRAYA gore ataniyor
   * (bkz. catColor). Hash tabanli secim dogum gunu paradoksu yuzunden
   * kategori sayisi palet boyutuna yaklastikca (burada 8'e 8) neredeyse
   * kacinilmaz bicimde cakisiyordu — iki kategori ayni renkte kalabiliyordu.
   * Kategori listesi sunucudan hep ayni sirada (isme gore) geldigi icin
   * sira tabanli atama hem cakismasiz hem kararlidir.
   */
  const CAT_PALETTE = ["6D28D9", "BE123C", "0369A1", "047857", "C2410C", "0F766E", "A21CAF", "92400E"];
  const catColor = (index) => CAT_PALETTE[index % CAT_PALETTE.length];

  /**
   * Kapak gorseli. Yazida ImageUrl varsa o kullanilir; yoksa kategoriden
   * turetilmis desenli bir kapak cizilir. Boylece arayuz internet
   * baglantisi olmadan da eksiksiz gorunur ve kirik gorsel hic olusmaz.
   */
  function cover(post, opts = {}) {
    const hue = hueOf(post.categoryName || post.title);
    const key = {
      code: "code", chip: "chip", database: "database", mobile: "mobile", briefcase: "briefcase",
      cloud: "cloud", shield: "shield", sparkles: "sparkles"
    };
    const iconName = key[post.categoryIcon] || "code";
    // Koyu ve derin: fotograftaki fotografik kapaklarla ayni agirlikta okunur.
    const gradient =
      `linear-gradient(145deg, hsl(${hue} 44% 31%), hsl(${hue + 8} 56% 15%))`;

    const fallback =
      `<div class="cover-fallback" style="background:${gradient}">${svg(iconName, 96)}</div>`;

    // Sayfa acilisinda gorunen kapaklar "eager": tembel yukleme, gorseller
    // ekrana girene kadar bekledigi icin ilk izlenimde bos kapak birakiyordu.
    // Kucuk kenar cubugu gorselleri tembel kalir.
    const loading = opts.lazy ? "lazy" : "eager";
    const priority = opts.priority ? ' fetchpriority="high"' : "";
    const image = post.imageUrl
      ? `<img src="${esc(post.imageUrl)}" alt="" loading="${loading}"${priority}
           onerror="this.remove()">`
      : "";

    const meta = opts.meta
      ? `<div class="cover-meta">
           <span>${svg("calendar", 14)}${esc(fmtDate(post.createdAt))}</span>
           <span>${svg("eye", 14)}${fmtNumber(post.viewCount)} görüntülenme</span>
         </div>`
      : "";

    const badge = opts.badge && post.categoryName
      ? `<span class="badge badge-float">${esc(post.categoryName)}</span>`
      : "";

    return `<div class="cover">${fallback}${image}${badge}${meta}</div>`;
  }

  // ------------------------------------------------------------- bilesenler

  function postCard(post) {
    return `
      <article class="card post-card">
        <a href="#/yazi/${encodeURIComponent(post.slug)}" aria-label="${esc(post.title)}">
          ${cover(post, { badge: true })}
        </a>
        <div class="post-card-body">
          <h3 class="post-card-title">
            <a href="#/yazi/${encodeURIComponent(post.slug)}">${esc(post.title)}</a>
          </h3>
          <p class="post-card-excerpt">${esc(post.summary)}</p>
        </div>
        <div class="post-card-foot">
          <span class="who">${avatar(post.authorName, "sm")}${esc(post.authorName)}</span>
          <span class="meta">${svg("calendar", 13)}${esc(fmtDate(post.createdAt))}</span>
          <span class="meta">${svg("eye", 13)}${fmtNumber(post.viewCount)}</span>
        </div>
      </article>`;
  }

  function featuredCard(post) {
    if (!post) return "";
    return `
      <article class="card featured">
        <a href="#/yazi/${encodeURIComponent(post.slug)}" aria-label="${esc(post.title)}">
          ${cover(post, { badge: true, meta: true, priority: true })}
        </a>
        <div class="featured-body">
          <span class="badge badge-soft">Öne Çıkan Yazı</span>
          <h2 class="featured-title">
            <a href="#/yazi/${encodeURIComponent(post.slug)}">${esc(post.title)}</a>
          </h2>
          <p class="featured-excerpt">${esc(post.summary)}</p>
          <div class="featured-foot">
            <span class="byline">
              ${avatar(post.authorName)}
              <b>${esc(post.authorName)}</b>
              <span class="dot">•</span>
              <span class="cat">${esc(post.categoryName)}</span>
            </span>
            <button class="icon-btn bookmark-btn" type="button" title="Daha sonra oku" aria-label="Daha sonra oku">
              ${svg("bookmark", 19)}
            </button>
          </div>
          <a class="btn btn-primary" href="#/yazi/${encodeURIComponent(post.slug)}">
            Devamını Oku ${svg("arrow", 16)}
          </a>
        </div>
      </article>`;
  }

  function sidebar(categories, popular) {
    const catRows = categories.map((c) => `
      <a class="cat-row" href="#/kategori/${encodeURIComponent(c.slug)}">
        <span class="cat-icon">${svg(c.icon || "tag", 18)}</span>
        <span class="cat-name">${esc(c.name)}</span>
        <span class="cat-count">${fmtNumber(c.postCount)}</span>
      </a>`).join("");

    const popRows = popular.map((p) => `
      <a class="pop-row" href="#/yazi/${encodeURIComponent(p.slug)}">
        <span class="pop-thumb">${cover(p, { lazy: true })}</span>
        <span class="pop-body">
          <h4 class="pop-title">${esc(p.title)}</h4>
          <p class="pop-date">${esc(fmtDate(p.createdAt))}</p>
        </span>
      </a>`).join("");

    return `
      <aside class="sidebar">
        <div class="card side-card">
          <form class="side-search" id="sideSearch" role="search">
            ${svg("search", 18)}
            <input type="search" name="q" placeholder="Blog'da ara..." aria-label="Blog'da ara">
          </form>
          <div class="side-head">
            <h3 class="side-title">Kategoriler</h3>
            <a class="link-more" href="#/kategoriler">Tümünü Gör</a>
          </div>
          <div class="cat-list">${catRows || '<p class="pop-date">Kategori yok.</p>'}</div>
        </div>

        <div class="card side-card">
          <div class="side-head">
            <h3 class="side-title" style="color:var(--brand-500)">
              ${svg("flame", 19)}<span style="color:var(--ink)">Popüler Yazılar</span>
            </h3>
          </div>
          <div class="pop-list">${popRows || '<p class="pop-date">Henüz yazı yok.</p>'}</div>
        </div>
      </aside>`;
  }

  const emptyState = (title, text) => `
    <div class="card empty">
      ${svg("empty", 40)}
      <h3>${esc(title)}</h3>
      <p>${esc(text)}</p>
    </div>`;

  /**
   * Icerigi guvenle bicimlendirir: once tumu kacislanir, sonra yalnizca
   * izin verilen sinirli bicimlendirme (baslik, kalin, kod) uygulanir.
   * Ham HTML hicbir kosulda DOM'a girmez.
   */
  function renderProse(raw) {
    // CRLF -> LF once normalize edilir. Aksi halde "\r\n\r\n" ile ayrilmis
    // paragraflar arasindaki \r karakteri /\n{2,}/ desenini bozar ve tum
    // icerik TEK bir paragrafa donusur — basliklar hic render olmaz.
    return esc(raw).replace(/\r\n/g, "\n")
      .split(/\n{2,}/)
      .map((block) => {
        const line = block.trim();
        if (!line) return "";
        const inline = (t) =>
          t.replace(/\*\*(.+?)\*\*/g, "<strong>$1</strong>")
           .replace(/`(.+?)`/g, "<code>$1</code>")
           .replace(/\n/g, "<br>");
        if (line.startsWith("### ")) return `<h3>${inline(line.slice(4))}</h3>`;
        if (line.startsWith("## ")) return `<h2>${inline(line.slice(3))}</h2>`;
        return `<p>${inline(line)}</p>`;
      })
      .join("");
  }

  // ---------------------------------------------------------------- header

  function renderChrome() {
    const user = auth.user;
    const hash = location.hash || "#/";

    const links = [
      ["#/", "Ana Sayfa", "home"],
      ["#/kategoriler", "Kategoriler", null],
      ["#/yazarlar", "Yazarlar", null],
      ["#/hakkinda", "Hakkımızda", null],
      ["#/iletisim", "İletişim", null]
    ];

    qs("#mainNav").innerHTML = links.map(([href, label, ic]) => {
      const active = href === "#/"
        ? hash === "#/" || hash === "" || hash.startsWith("#/yazi") || hash.startsWith("#/yazilar")
        : hash.startsWith(href);
      return `<a class="nav-link${active ? " is-active" : ""}" href="${href}">${ic ? svg(ic, 16) : ""}${label}</a>`;
    }).join("");

    qs("#userMenu").innerHTML = user
      ? `<button class="user-trigger" id="userTrigger" aria-haspopup="true" aria-expanded="false">
           ${avatar(user.name || user.email)}
           <span>${esc(user.name || user.email)}</span>
           <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round"><path d="M6 9l6 6 6-6"/></svg>
         </button>
         <div class="dropdown" id="userDropdown">
           <div class="dropdown-head">
             <strong>${esc(user.name || "Kullanıcı")}</strong>
             <span>${esc(user.email || "")}${auth.isAdmin ? " · Yönetici" : ""}</span>
           </div>
           <a href="#/yaz">${svg("pen", 16)}Yeni Yazı</a>
           <a href="#/yazilarim">${svg("grid", 16)}Yazılarım</a>
           ${auth.isAdmin ? `<a href="#/panel">${svg("chip", 16)}Yönetici Paneli</a>` : ""}
           <button type="button" id="logoutBtn" class="danger">${svg("logout", 16)}Çıkış Yap</button>
         </div>`
      : `<a class="btn btn-primary btn-sm" href="#/giris">${svg("login", 15)}Giriş Yap</a>`;

    qs("#themeToggle").innerHTML =
      document.documentElement.dataset.theme === "dark" ? svg("sun", 19) : svg("moon", 19);
  }

  // ----------------------------------------------------------------- views

  const view = () => qs("#view");
  const setView = (html) => { view().innerHTML = html; };

  function loadingHome() {
    setView(`<div class="shell page"><div class="layout">
      <div>
        <div class="skeleton sk-hero"></div>
        <div class="post-grid" style="margin-top:40px">
          ${'<div class="skeleton sk-card"></div>'.repeat(3)}
        </div>
      </div>
      <div class="skeleton" style="height:520px"></div>
    </div></div>`);
  }

  async function viewHome() {
    loadingHome();

    const [featured, latest, categories, popular] = await Promise.all([
      api("/Post/featured").catch(() => null),
      api("/Post/latest/6"),
      api("/Category"),
      api("/Post/popular/3")
    ]);

    // Kategori ikonu kart kapaklarinda kullaniliyor; kategori listesinden esle.
    const iconByName = Object.fromEntries(categories.map((c) => [c.name, c.icon]));
    const decorate = (p) => ({ ...p, categoryIcon: iconByName[p.categoryName] });

    const rest = latest.filter((p) => !featured || p.id !== featured.id).slice(0, 3);

    setView(`
      <div class="shell page">
        <div class="layout">
          <div>
            ${featured ? featuredCard(decorate(featured)) : emptyState("Henüz yazı yok", "İlk yazıyı sen ekleyebilirsin.")}

            <div class="section-head">
              <h2 class="section-title">Son Yazılar</h2>
              <a class="link-more" href="#/yazilar">Tüm Yazılar ${svg("arrow", 15)}</a>
            </div>
            <div class="post-grid">${rest.map((p) => postCard(decorate(p))).join("")}</div>
          </div>
          ${sidebar(categories, popular.map(decorate))}
        </div>
      </div>`);
  }

  async function viewPosts(params) {
    const page = Number(params.get("page") || 1);
    const search = params.get("q") || "";
    const categoryId = params.get("kategori") || "";

    setView(`<div class="shell page"><div class="post-grid">${'<div class="skeleton sk-card"></div>'.repeat(6)}</div></div>`);

    const query = new URLSearchParams({ page: String(page), pageSize: "9" });
    if (search) query.set("search", search);
    if (categoryId) query.set("categoryId", categoryId);

    const [result, categories] = await Promise.all([
      api(`/Post?${query}`),
      api("/Category")
    ]);

    const iconByName = Object.fromEntries(categories.map((c) => [c.name, c.icon]));
    const decorate = (p) => ({ ...p, categoryIcon: iconByName[p.categoryName] });

    const heading = search
      ? `"${search}" için sonuçlar`
      : categoryId
        ? categories.find((c) => String(c.id) === categoryId)?.name || "Yazılar"
        : "Tüm Yazılar";

    const body = result.items.length
      ? `<div class="post-grid">${result.items.map((p) => postCard(decorate(p))).join("")}</div>
         ${pager(result, params)}`
      : emptyState("Sonuç bulunamadı", search ? "Farklı bir arama deneyin." : "Bu bölümde henüz yazı yok.");

    setView(`
      <div class="shell page">
        <div class="page-head">
          <h1>${esc(heading)}</h1>
          <p>${fmtNumber(result.totalCount)} yazı${result.totalPages > 1 ? ` · sayfa ${result.page}/${result.totalPages}` : ""}</p>
        </div>
        ${body}
      </div>`);
  }

  function pager(result, params) {
    if (result.totalPages <= 1) return "";

    const link = (p) => {
      const next = new URLSearchParams(params);
      next.set("page", String(p));
      return `#/yazilar?${next}`;
    };

    let buttons = "";
    for (let p = 1; p <= result.totalPages; p++) {
      buttons += `<button onclick="location.hash='${link(p)}'" class="${p === result.page ? "active" : ""}">${p}</button>`;
    }

    return `<nav class="pagination" aria-label="Sayfalama">
      <button onclick="location.hash='${link(result.page - 1)}'" ${result.hasPrevious ? "" : "disabled"}>Önceki</button>
      ${buttons}
      <button onclick="location.hash='${link(result.page + 1)}'" ${result.hasNext ? "" : "disabled"}>Sonraki</button>
    </nav>`;
  }

  async function viewPost(slug) {
    setView(`<div class="shell page"><div class="article"><div class="skeleton" style="height:420px"></div></div></div>`);

    const post = await api(`/Post/slug/${encodeURIComponent(slug)}`);
    const [comments, categories] = await Promise.all([
      api(`/Comment/post/${post.id}`),
      api("/Category")
    ]);

    const iconByName = Object.fromEntries(categories.map((c) => [c.name, c.icon]));
    const decorated = { ...post, categoryIcon: iconByName[post.categoryName] };

    const owner = post.canEdit
      ? `<div class="article-actions">
           <a class="btn btn-ghost btn-sm" href="#/duzenle/${post.id}">${svg("edit", 15)}Düzenle</a>
           <button class="btn btn-ghost btn-sm" id="deletePost">${svg("trash", 15)}Sil</button>
         </div>`
      : "";

    setView(`
      <div class="shell page">
        <article class="article">
          <a class="link-more" href="#/yazilar" style="margin-bottom:18px;display:inline-flex">${svg("back", 15)}Yazılara dön</a>

          <div class="card article-hero">${cover(decorated, { badge: true })}</div>

          <a class="badge badge-soft" href="#/kategori/${encodeURIComponent(post.categorySlug)}">${esc(post.categoryName)}</a>
          <h1 class="article-title">${esc(post.title)}</h1>

          <div class="article-meta">
            <span class="who">
              ${avatar(post.authorName, "lg")}
              <span><b>${esc(post.authorName)}</b><br>${esc(fmtDate(post.createdAt))}</span>
            </span>
            <span>${svg("clock", 15)} ${readingTime(post.content)} dk okuma</span>
            <span>${svg("eye", 15)} ${fmtNumber(post.viewCount)}</span>
            <span>${svg("comment", 15)} ${fmtNumber(post.commentCount)}</span>
            ${owner}
          </div>

          <div class="prose">${renderProse(post.content || post.summary)}</div>

          <section class="comments">
            <div class="section-head" style="margin-top:0">
              <h2 class="section-title">Yorumlar (${comments.length})</h2>
            </div>
            ${commentForm(post.id)}
            <div class="card" style="padding:4px 22px">
              ${comments.length
                ? comments.map(commentRow).join("")
                : '<p style="padding:26px 0;text-align:center;color:var(--muted)">İlk yorumu sen yaz.</p>'}
            </div>
          </section>
        </article>
      </div>`);

    wirePostPage(post);
  }

  const commentForm = (postId) =>
    auth.user
      ? `<form class="card comment-form" id="commentForm" data-post="${postId}">
           <textarea name="content" placeholder="Düşüncelerini paylaş..." required minlength="2" maxlength="1000"></textarea>
           <div class="comment-form-foot">
             <button type="submit" class="btn btn-primary btn-sm">Yorum Yap</button>
           </div>
         </form>`
      : `<div class="card comment-form" style="text-align:center">
           <p style="margin:0 0 12px;color:var(--muted)">Yorum yapabilmek için giriş yapmalısın.</p>
           <a class="btn btn-primary btn-sm" href="#/giris">Giriş Yap</a>
         </div>`;

  const commentRow = (c) => `
    <div class="comment">
      ${avatar(c.authorName)}
      <div class="comment-body">
        <div class="comment-head">
          <b>${esc(c.authorName)}</b>
          <time>${esc(fmtDate(c.createdAt))}</time>
          ${c.canEdit ? `<span class="comment-actions">
            <button class="icon-btn" data-del-comment="${c.id}" title="Sil" style="width:30px;height:30px">${svg("trash", 15)}</button>
          </span>` : ""}
        </div>
        <p>${esc(c.content)}</p>
      </div>
    </div>`;

  function wirePostPage(post) {
    const form = qs("#commentForm");
    if (form) {
      form.addEventListener("submit", async (event) => {
        event.preventDefault();
        const content = new FormData(form).get("content");
        try {
          await api("/Comment", { method: "POST", body: JSON.stringify({ content, postId: post.id }) });
          toast("Yorumun eklendi.");
          route();
        } catch (error) {
          toast(error.message, "err");
        }
      });
    }

    qs("#deletePost")?.addEventListener("click", async () => {
      if (!confirm("Bu yazıyı silmek istediğine emin misin?")) return;
      try {
        await api(`/Post/${post.id}`, { method: "DELETE" });
        toast("Yazı silindi.");
        location.hash = "#/yazilar";
      } catch (error) {
        toast(error.message, "err");
      }
    });

    view().querySelectorAll("[data-del-comment]").forEach((button) => {
      button.addEventListener("click", async () => {
        if (!confirm("Yorumu sil?")) return;
        try {
          await api(`/Comment/${button.dataset.delComment}`, { method: "DELETE" });
          toast("Yorum silindi.");
          route();
        } catch (error) {
          toast(error.message, "err");
        }
      });
    });
  }

  async function viewCategories() {
    setView(`<div class="shell page"><div class="post-grid">${'<div class="skeleton" style="height:150px"></div>'.repeat(6)}</div></div>`);

    const categories = await api("/Category/ordered/name");

    setView(`
      <div class="shell page">
        <div class="page-head">
          <h1>Kategoriler</h1>
          <p>${categories.length} kategori</p>
        </div>
        <div class="post-grid">
          ${categories.map((c, i) => `
            <a class="cat-card" href="#/kategori/${encodeURIComponent(c.slug)}" style="background:#${catColor(i)}">
              <span class="cat-card-glyph">${svg(c.icon || "tag", 148)}</span>
              <span class="cat-card-badge">${svg(c.icon || "tag", 22)}</span>
              <div class="cat-card-info">
                <h3 class="cat-card-title">${esc(c.name)}</h3>
                <p class="cat-card-desc">${esc(c.description)}</p>
                <span class="cat-card-count">${fmtNumber(c.postCount)} yazı</span>
              </div>
            </a>`).join("")}
        </div>
      </div>`);
  }

  async function viewCategory(slug) {
    const category = await api(`/Category/slug/${encodeURIComponent(slug)}`);
    const params = new URLSearchParams({ kategori: String(category.id) });
    await viewPosts(params);
  }

  async function viewAuthors() {
    setView(`<div class="shell page"><div class="skeleton" style="height:300px"></div></div>`);
    const result = await api("/Post?page=1&pageSize=50");

    const byAuthor = new Map();
    for (const post of result.items) {
      const entry = byAuthor.get(post.authorId) || { name: post.authorName, posts: 0, views: 0 };
      entry.posts += 1;
      entry.views += post.viewCount;
      byAuthor.set(post.authorId, entry);
    }

    const authors = [...byAuthor.values()].sort((a, b) => b.posts - a.posts);

    setView(`
      <div class="shell page">
        <div class="page-head">
          <h1>Yazarlar</h1>
          <p>${authors.length} yazar · ${fmtNumber(result.totalCount)} yazı</p>
        </div>
        <div class="post-grid">
          ${authors.map((a) => `
            <div class="card side-card" style="text-align:center">
              <span class="avatar lg" style="margin:6px auto 14px;--avatar-hue:${hueOfName(a.name)}">${esc(initials(a.name))}</span>
              <h3 style="margin:0 0 4px;font-size:18px;font-weight:700">${esc(a.name)}</h3>
              <p style="margin:0;color:var(--muted);font-size:14px">
                ${a.posts} yazı · ${fmtNumber(a.views)} görüntülenme
              </p>
            </div>`).join("")}
        </div>
      </div>`);
  }

  async function viewMyPosts() {
    const user = auth.user;
    if (!user) return (location.hash = "#/giris");

    setView(`<div class="shell page"><div class="post-grid">${'<div class="skeleton sk-card"></div>'.repeat(3)}</div></div>`);

    const result = await api("/Post?page=1&pageSize=50");
    const mine = result.items.filter((p) => p.authorId === user.id);

    setView(`
      <div class="shell page">
        <div class="page-head" style="display:flex;justify-content:space-between;align-items:flex-end;gap:16px;flex-wrap:wrap">
          <div>
            <h1>Yazılarım</h1>
            <p>${mine.length} yazı</p>
          </div>
          <a class="btn btn-primary" href="#/yaz">${svg("pen", 16)}Yeni Yazı</a>
        </div>
        ${mine.length
          ? `<div class="post-grid">${mine.map(postCard).join("")}</div>`
          : emptyState("Henüz yazın yok", "İlk yazını oluşturmak için Yeni Yazı'ya tıkla.")}
      </div>`);
  }

  /**
   * Yonetici paneli. Sunucu GET /api/Dashboard'i [Authorize(Roles=Admin)]
   * ile korur; buradaki auth.isAdmin kontrolu yalnizca aninda geri bildirim
   * icindir (uygun bir bos-durum ekrani), gercek yetki karari sunucudadir.
   */
  async function viewDashboard() {
    if (!auth.isAdmin) {
      setView(`<div class="shell page">${emptyState("Yetkin yok", "Bu sayfayı yalnızca yöneticiler görüntüleyebilir.")}</div>`);
      return;
    }

    setView(`<div class="shell page"><div class="stat-grid">${
      '<div class="skeleton" style="height:96px;border-radius:var(--r-lg)"></div>'.repeat(4)
    }</div></div>`);

    const data = await api("/Dashboard");

    const stats = [
      ["grid", fmtNumber(data.totalPosts), "Toplam yazı"],
      ["comment", fmtNumber(data.totalComments), "Toplam yorum"],
      ["tag", fmtNumber(data.totalCategories), "Kategori"],
      ["eye", fmtNumber(data.totalViews), "Toplam görüntülenme"]
    ];
    const statCards = stats.map(([ic, value, label]) => `
      <div class="card stat-card">
        <span class="stat-icon">${svg(ic, 20)}</span>
        <div class="stat-body">
          <p class="stat-value">${value}</p>
          <p class="stat-label">${label}</p>
        </div>
      </div>`).join("");

    const mostRead = data.mostRead.map((p, i) => `
      <a class="dash-post-row" href="#/yazi/${encodeURIComponent(p.slug)}">
        <span class="dash-post-rank">${i + 1}</span>
        <span style="flex:1;min-width:0">
          <p class="dash-post-title">${esc(p.title)}</p>
          <p class="dash-post-meta">${esc(p.categoryName)} · ${esc(p.authorName)}</p>
        </span>
        <span class="dash-post-views">${svg("eye", 14)}${fmtNumber(p.viewCount)}</span>
      </a>`).join("");

    const latestComments = data.latestComments.map((c) => `
      <div class="dash-comment-row">
        ${avatar(c.authorName, "sm")}
        <div class="dash-comment-body">
          <div class="dash-comment-head">
            <span class="dash-comment-author">${esc(c.authorName)}</span>
            <span class="dash-comment-date">${esc(fmtDate(c.createdAt))}</span>
          </div>
          <p class="dash-comment-text">${esc(c.content)}</p>
        </div>
      </div>`).join("");

    const maxCount = Math.max(1, ...data.categoryUsage.map((c) => c.postCount));
    const catBars = data.categoryUsage.map((c) => `
      <div class="cat-bar-row">
        <div class="cat-bar-head">
          <span class="cat-bar-name">${esc(c.name)}</span>
          <span class="cat-bar-count">${fmtNumber(c.postCount)}</span>
        </div>
        <div class="cat-bar-track"><div class="cat-bar-fill" style="width:${Math.round((c.postCount / maxCount) * 100)}%"></div></div>
      </div>`).join("");

    setView(`
      <div class="shell page">
        <div class="page-head">
          <h1>Yönetici Paneli</h1>
          <p>Site genelinde özet — yalnızca yöneticiler görebilir.</p>
        </div>

        <div class="stat-grid">${statCards}</div>

        <div class="layout">
          <div>
            <div class="section-head">
              <h2 class="section-title">En Çok Okunan</h2>
            </div>
            <div class="card">
              <div class="dash-list">${mostRead || `<p class="pop-date" style="padding:14px">Henüz yazı yok.</p>`}</div>
            </div>

            <div class="section-head">
              <h2 class="section-title">Son Yorumlar</h2>
            </div>
            <div class="card">
              <div class="dash-list">${latestComments || `<p class="pop-date" style="padding:14px">Henüz yorum yok.</p>`}</div>
            </div>
          </div>

          <aside class="sidebar">
            <div class="card side-card">
              <h3 class="side-title">Kategori Dağılımı</h3>
              <div style="margin-top:14px">${catBars || `<p class="pop-date">Kategori yok.</p>`}</div>
            </div>
          </aside>
        </div>
      </div>`);
  }

  function viewAbout() {
    setView(`
      <div class="shell page">
        <div class="article">
          <div class="page-head">
            <h1>Hakkımızda</h1>
            <p>Bu proje, .NET 10 üzerinde Clean Architecture ile geliştirilmiş tam yığın bir blog uygulamasıdır.</p>
          </div>
          <div class="card side-card">
            <div class="prose">
              ${renderProse(`## Mimari

Uygulama dört katmandan oluşur ve bağımlılıklar daima içeri doğru bakar. **Domain** katmanı sıfır paket bağımlılığına sahiptir; **Application** katmanı iş kurallarını ve kullanım senaryolarını tanımlar; **Infrastructure** veritabanı ve kimlik doğrulama gibi dış dünyayı karşılar; **WebUI** ise HTTP ve bu arayüzden sorumludur.

## Güvenlik

Kimlik doğrulama JWT ile yapılır. Yetkilendirme kaynak sahipliği üzerinden işler: bir yazıyı veya yorumu yalnızca sahibi ya da yönetici değiştirebilir. Bu kural sunum katmanında değil, uygulama servislerinde uygulanır; böylece hangi uçtan çağrıldığından bağımsız olarak geçerlidir.

## API

Tüm uçlar \`/swagger\` adresinde belgelenmiştir. Hatalar RFC 9457 ProblemDetails biçiminde döner.`)}
            </div>
          </div>
        </div>
      </div>`);
  }

  function viewContact() {
    setView(`
      <div class="shell">
        <div class="form-page">
          <div class="card form-card">
            <h1 class="form-title">İletişim</h1>
            <p class="form-sub">Görüş, öneri ve iş birliği için yazabilirsiniz.</p>
            <div id="formError"></div>
            <form id="contactForm">
              <div class="field">
                <label for="cname">Ad Soyad</label>
                <input id="cname" name="name" required>
              </div>
              <div class="field">
                <label for="cmail">E-posta</label>
                <input id="cmail" name="email" type="email" required>
              </div>
              <div class="field">
                <label for="cmsg">Mesaj</label>
                <textarea id="cmsg" name="message" required minlength="10" style="min-height:150px"></textarea>
              </div>
              <div class="form-foot">
                <button class="btn btn-primary btn-block" type="submit">Gönder</button>
              </div>
            </form>
            <div class="demo-hint">
              <b>Not</b> — Bu form gösterim amaçlıdır; sunucu tarafında bir e-posta
              gönderim ucu bulunmuyor. Mesaj iletme özelliği yol haritasında.
            </div>
          </div>
        </div>
      </div>`);

    qs("#contactForm").addEventListener("submit", (event) => {
      event.preventDefault();
      toast("Mesajın alındı, teşekkürler.");
      event.target.reset();
    });
  }

  // ------------------------------------------------------------ kimlik akisi

  function viewLogin() {
    setView(`
      <div class="shell">
        <div class="form-page">
          <div class="card form-card">
            <h1 class="form-title">Tekrar hoş geldin</h1>
            <p class="form-sub">Yazı yazmak ve yorum yapmak için giriş yap.</p>
            <div id="formError"></div>
            <form id="loginForm">
              <div class="field">
                <label for="email">E-posta</label>
                <input id="email" name="email" type="email" required autocomplete="email" placeholder="ornek@blog.com">
              </div>
              <div class="field">
                <label for="password">Parola</label>
                <input id="password" name="password" type="password" required autocomplete="current-password" placeholder="••••••••">
              </div>
              <div class="form-foot">
                <button class="btn btn-primary btn-block" type="submit">Giriş Yap</button>
              </div>
            </form>
            <p class="form-alt">Hesabın yok mu? <a href="#/kayit">Kayıt ol</a></p>
            <div class="demo-hint">
              <b>Demo hesapları</b><br>
              Yönetici: <code>admin@blog.com</code> / <code>Admin123*</code><br>
              Yazar: <code>emirhan@blog.com</code> / <code>Demo123*</code>
            </div>
          </div>
        </div>
      </div>`);

    qs("#loginForm").addEventListener("submit", async (event) => {
      event.preventDefault();
      const button = qs("#loginForm button");
      button.disabled = true;

      const data = Object.fromEntries(new FormData(event.target));

      try {
        const response = await api("/Auth/login", { method: "POST", body: JSON.stringify(data) });
        auth.token = response.token;
        renderChrome();
        toast(`Hoş geldin, ${response.user?.userName || ""}`.trim());
        location.hash = "#/";
      } catch (error) {
        qs("#formError").innerHTML = `<div class="alert alert-error">${esc(error.message)}</div>`;
        button.disabled = false;
      }
    });
  }

  function viewRegister() {
    setView(`
      <div class="shell">
        <div class="form-page">
          <div class="card form-card">
            <h1 class="form-title">Hesap oluştur</h1>
            <p class="form-sub">Birkaç saniyede kaydol, yazmaya başla.</p>
            <div id="formError"></div>
            <form id="registerForm">
              <div class="field-row">
                <div class="field">
                  <label for="firstName">Ad</label>
                  <input id="firstName" name="firstName" required autocomplete="given-name">
                </div>
                <div class="field">
                  <label for="lastName">Soyad</label>
                  <input id="lastName" name="lastName" required autocomplete="family-name">
                </div>
              </div>
              <div class="field">
                <label for="email">E-posta</label>
                <input id="email" name="email" type="email" required autocomplete="email">
              </div>
              <div class="field">
                <label for="password">Parola</label>
                <input id="password" name="password" type="password" required minlength="8" autocomplete="new-password">
                <p class="field-hint">En az 8 karakter; büyük harf, küçük harf, rakam ve sembol içermeli.</p>
              </div>
              <div class="field">
                <label for="confirmPassword">Parola (tekrar)</label>
                <input id="confirmPassword" name="confirmPassword" type="password" required autocomplete="new-password">
              </div>
              <div class="form-foot">
                <button class="btn btn-primary btn-block" type="submit">Kayıt Ol</button>
              </div>
            </form>
            <p class="form-alt">Zaten hesabın var mı? <a href="#/giris">Giriş yap</a></p>
          </div>
        </div>
      </div>`);

    qs("#registerForm").addEventListener("submit", async (event) => {
      event.preventDefault();
      const button = qs("#registerForm button");
      button.disabled = true;

      const data = Object.fromEntries(new FormData(event.target));
      data.userName = data.email;

      try {
        await api("/Auth/register", { method: "POST", body: JSON.stringify(data) });
        const login = await api("/Auth/login", {
          method: "POST",
          body: JSON.stringify({ email: data.email, password: data.password })
        });
        auth.token = login.token;
        renderChrome();
        toast("Hesabın oluşturuldu.");
        location.hash = "#/";
      } catch (error) {
        qs("#formError").innerHTML = `<div class="alert alert-error">${esc(error.message)}</div>`;
        button.disabled = false;
      }
    });
  }

  async function viewEditor(postId) {
    if (!auth.user) return (location.hash = "#/giris");

    const categories = await api("/Category/ordered/name");
    const post = postId ? await api(`/Post/${postId}`) : null;

    if (post && !post.canEdit) {
      setView(`<div class="shell page">${emptyState("Yetkin yok", "Bu yazıyı yalnızca sahibi veya yönetici düzenleyebilir.")}</div>`);
      return;
    }

    setView(`
      <div class="shell">
        <div class="form-page wide">
          <div class="card form-card">
            <h1 class="form-title">${post ? "Yazıyı düzenle" : "Yeni yazı"}</h1>
            <p class="form-sub">Adres (slug) başlıktan otomatik üretilir.</p>
            <div id="formError"></div>
            <form id="editorForm">
              <div class="field">
                <label for="title">Başlık</label>
                <input id="title" name="title" required minlength="3" maxlength="200" value="${esc(post?.title || "")}">
              </div>
              <div class="field">
                <label for="summary">Özet</label>
                <textarea id="summary" name="summary" required minlength="10" maxlength="400"
                  style="min-height:80px">${esc(post?.summary || "")}</textarea>
                <p class="field-hint">Kart ve liste görünümlerinde gösterilir.</p>
              </div>
              <div class="field-row">
                <div class="field">
                  <label for="categoryId">Kategori</label>
                  <select id="categoryId" name="categoryId" required>
                    ${categories.map((c) =>
                      `<option value="${c.id}" ${post?.categoryId === c.id ? "selected" : ""}>${esc(c.name)}</option>`).join("")}
                  </select>
                </div>
                <div class="field">
                  <label for="imageUrl">Kapak görseli (isteğe bağlı)</label>
                  <input id="imageUrl" name="imageUrl" type="url" placeholder="https://..." value="${esc(post?.imageUrl || "")}">
                  <p class="field-hint">Boş bırakılırsa kategoriye göre kapak üretilir.</p>
                </div>
              </div>
              <div class="field">
                <label for="content">İçerik</label>
                <textarea id="content" name="content" required minlength="20" style="min-height:280px">${esc(post?.content || "")}</textarea>
                <p class="field-hint">Başlık için <code>## </code>, kalın için <code>**metin**</code> kullanabilirsin.</p>
              </div>
              <div class="form-foot" style="display:flex;gap:10px">
                <button class="btn btn-primary" type="submit">${post ? "Kaydet" : "Yayınla"}</button>
                <a class="btn btn-ghost" href="${post ? `#/yazi/${encodeURIComponent(post.slug)}` : "#/"}">Vazgeç</a>
              </div>
            </form>
          </div>
        </div>
      </div>`);

    qs("#editorForm").addEventListener("submit", async (event) => {
      event.preventDefault();
      const button = qs("#editorForm button");
      button.disabled = true;

      const data = Object.fromEntries(new FormData(event.target));
      data.categoryId = Number(data.categoryId);
      if (!data.imageUrl) delete data.imageUrl;

      try {
        if (post) {
          await api(`/Post/${post.id}`, { method: "PUT", body: JSON.stringify(data) });
          toast("Yazı güncellendi.");
          const updated = await api(`/Post/${post.id}`);
          location.hash = `#/yazi/${encodeURIComponent(updated.slug)}`;
        } else {
          const created = await api("/Post", { method: "POST", body: JSON.stringify(data) });
          const fresh = await api(`/Post/${created.id}`);
          toast("Yazı yayınlandı.");
          location.hash = `#/yazi/${encodeURIComponent(fresh.slug)}`;
        }
      } catch (error) {
        qs("#formError").innerHTML = `<div class="alert alert-error">${esc(error.message)}</div>`;
        button.disabled = false;
      }
    });
  }

  // ---------------------------------------------------------------- router

  const routes = [
    [/^\/$/,                      () => viewHome()],
    [/^\/yazilar$/,               (_, params) => viewPosts(params)],
    [/^\/yazi\/(.+)$/,            (m) => viewPost(decodeURIComponent(m[1]))],
    [/^\/kategoriler$/,           () => viewCategories()],
    [/^\/kategori\/(.+)$/,        (m) => viewCategory(decodeURIComponent(m[1]))],
    [/^\/yazarlar$/,              () => viewAuthors()],
    [/^\/yazilarim$/,             () => viewMyPosts()],
    [/^\/panel$/,                 () => viewDashboard()],
    [/^\/hakkinda$/,              () => viewAbout()],
    [/^\/iletisim$/,              () => viewContact()],
    [/^\/giris$/,                 () => viewLogin()],
    [/^\/kayit$/,                 () => viewRegister()],
    [/^\/yaz$/,                   () => viewEditor(null)],
    [/^\/duzenle\/(\d+)$/,        (m) => viewEditor(Number(m[1]))]
  ];

  async function route() {
    const raw = (location.hash || "#/").slice(1);
    const [path, queryString = ""] = raw.split("?");
    const params = new URLSearchParams(queryString);

    renderChrome();
    qs("#mainNav").classList.remove("open");
    window.scrollTo({ top: 0, behavior: "instant" });

    for (const [pattern, handler] of routes) {
      const match = path.match(pattern);
      if (!match) continue;

      try {
        await handler(match, params);
      } catch (error) {
        setView(`<div class="shell page">${emptyState(
          error.status === 404 ? "Sayfa bulunamadı" : "Bir şeyler ters gitti",
          error.message)}</div>`);
      }
      return;
    }

    setView(`<div class="shell page">${emptyState("Sayfa bulunamadı", "Aradığın adres mevcut değil.")}</div>`);
  }

  // ------------------------------------------------------------------ init

  function applyTheme(theme) {
    document.documentElement.dataset.theme = theme;
    localStorage.setItem(THEME_KEY, theme);
    qs("#themeToggle").innerHTML = theme === "dark" ? svg("sun", 19) : svg("moon", 19);
  }

  document.addEventListener("DOMContentLoaded", () => {
    // Varsayilan ACIK tema. Onceki surumde isletim sistemi tercihi takip
    // ediliyordu; koyu sistem ayarina sahip bir makinede urun tasarlandigindan
    // farkli aciliyordu. Kullanici dugmeyle sectiginde tercihi korunur.
    applyTheme(localStorage.getItem(THEME_KEY) || "light");

    qs("#themeToggle").addEventListener("click", () =>
      applyTheme(document.documentElement.dataset.theme === "dark" ? "light" : "dark"));

    qs("#navToggle").addEventListener("click", () => {
      const nav = qs("#mainNav");
      nav.classList.toggle("open");
      qs("#navToggle").setAttribute("aria-expanded", nav.classList.contains("open"));
    });

    qs("#headerSearch").addEventListener("submit", (event) => {
      event.preventDefault();
      const term = new FormData(event.target).get("q").trim();
      if (term) location.hash = `#/yazilar?q=${encodeURIComponent(term)}`;
    });

    // Kenar cubugu aramasi ve kullanici menusu her render'da yeniden
    // olusturuldugu icin olaylar belgeden delege edilir.
    document.addEventListener("submit", (event) => {
      if (event.target.id !== "sideSearch") return;
      event.preventDefault();
      const term = new FormData(event.target).get("q").trim();
      if (term) location.hash = `#/yazilar?q=${encodeURIComponent(term)}`;
    });

    document.addEventListener("click", (event) => {
      const trigger = event.target.closest("#userTrigger");
      const dropdown = qs("#userDropdown");

      if (trigger && dropdown) {
        dropdown.classList.toggle("open");
        trigger.setAttribute("aria-expanded", dropdown.classList.contains("open"));
        return;
      }

      if (dropdown && !event.target.closest("#userDropdown")) dropdown.classList.remove("open");

      if (event.target.closest("#logoutBtn")) {
        auth.token = null;
        renderChrome();
        toast("Çıkış yapıldı.");
        location.hash = "#/";
      }
    });

    window.addEventListener("hashchange", route);
    route();
  });
})();
