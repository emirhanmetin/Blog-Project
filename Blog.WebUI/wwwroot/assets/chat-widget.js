/* ==========================================================================
   Sohbet widget'i
   app.js'ten tamamen bagimsizdir: kendi DOM'unu kurar, kendi durumunu tutar
   ve yalnizca /api/chat uclarini konusur. Boylece arayuzun geri kalani
   degistiginde bot etkilenmez.
   ========================================================================== */

(() => {
  "use strict";

  const HISTORY_KEY = "blog.chat.history";

  /** Sunucu da ayni siniri uygular; buradaki kirpma yalnizca gereksiz veri
      gondermemek icindir. */
  const MAX_HISTORY_TURNS = 8;

  /**
   * "Yaziyor" animasyonunun en az gorunecegi sure.
   *
   * Hazir sorular veritabanindan birkac yuz milisaniyede donuyor ve cevap o
   * hizla ekrana dusunce hazir yazilmis bir metin gibi algilaniyor; asistan
   * dusunmus gibi durmuyor. Sabit bir gecikme eklemek yerine taban sure
   * uygulanir: cevap erken gelirse kalan sure beklenir, gec gelirse (model
   * cevaplari ~7 saniye) hicbir ek gecikme olmaz.
   */
  const MIN_THINKING_MS = 800;

  const wait = (ms) => new Promise((resolve) => setTimeout(resolve, ms));

  /** Istek baslangicindan bu yana gecen sureyi tabana tamamlar. */
  async function settle(startedAt) {
    const elapsed = performance.now() - startedAt;

    if (elapsed < MIN_THINKING_MS)
      await wait(MIN_THINKING_MS - elapsed);
  }

  const icon = {
    chat: '<path d="M21 11.5a8.38 8.38 0 01-.9 3.8 8.5 8.5 0 01-7.6 4.7 8.38 8.38 0 01-3.8-.9L3 21l1.9-5.7a8.38 8.38 0 01-.9-3.8 8.5 8.5 0 014.7-7.6 8.38 8.38 0 013.8-.9h.5a8.48 8.48 0 018 8z"/>',
    close: '<path d="M18 6L6 18M6 6l12 12"/>',
    send: '<path d="M22 2L11 13M22 2l-7 20-4-9-9-4 20-7z"/>'
  };

  const svg = (name, size) =>
    `<svg width="${size}" height="${size}" viewBox="0 0 24 24" fill="none" stroke="currentColor"
      stroke-width="2" stroke-linecap="round" stroke-linejoin="round">${icon[name]}</svg>`;

  // ----------------------------------------------------------------- durum

  let presets = [];
  let history = readHistory();
  let busy = false;
  let nodes = null;

  function readHistory() {
    try {
      const raw = sessionStorage.getItem(HISTORY_KEY);
      const parsed = raw ? JSON.parse(raw) : [];
      return Array.isArray(parsed) ? parsed.slice(-MAX_HISTORY_TURNS) : [];
    } catch {
      // Bozuk veya erisilemeyen depolama sohbeti engellememeli.
      return [];
    }
  }

  function writeHistory() {
    try {
      sessionStorage.setItem(HISTORY_KEY, JSON.stringify(history.slice(-MAX_HISTORY_TURNS)));
    } catch {
      /* gizli sekmede kota hatasi olabilir; sohbet bellekte devam eder */
    }
  }

  /** Kullanicinin o an okudugu yazi, varsa bota baglam olarak bildirilir. */
  function currentSlug() {
    const match = (location.hash || "").match(/^#\/yazi\/(.+)$/);
    return match ? decodeURIComponent(match[1]) : null;
  }

  // ------------------------------------------------------------------ DOM

  function mount() {
    const fab = document.createElement("button");
    fab.className = "chat-fab";
    fab.id = "chatFab";
    fab.setAttribute("aria-label", "Sohbet asistanını aç");
    fab.setAttribute("aria-expanded", "false");
    fab.innerHTML =
      `<span class="chat-fab-open">${svg("chat", 24)}</span>` +
      `<span class="chat-fab-close">${svg("close", 24)}</span>`;

    const panel = document.createElement("section");
    panel.className = "chat-panel";
    panel.id = "chatPanel";
    panel.setAttribute("role", "dialog");
    panel.setAttribute("aria-label", "Blog asistanı");
    panel.innerHTML = `
      <header class="chat-head">
        <span class="chat-head-mark">${svg("chat", 17)}</span>
        <div class="chat-head-text">
          <div class="chat-head-title">Blog Asistanı</div>
          <div class="chat-head-sub">Yazılar hakkında soru sor</div>
        </div>
        <button class="chat-head-close" id="chatClose" aria-label="Kapat">${svg("close", 17)}</button>
      </header>

      <div class="chat-log" id="chatLog" role="log" aria-live="polite"></div>
      <div class="chat-chips" id="chatChips"></div>

      <form class="chat-form" id="chatForm">
        <input class="chat-input" id="chatInput" type="text" maxlength="1000" autocomplete="off"
               placeholder="Bir soru yaz..." aria-label="Sorunuz">
        <button class="chat-send" id="chatSend" type="submit" aria-label="Gönder">${svg("send", 17)}</button>
      </form>`;

    document.body.append(fab, panel);

    nodes = {
      fab,
      panel,
      log: panel.querySelector("#chatLog"),
      chips: panel.querySelector("#chatChips"),
      form: panel.querySelector("#chatForm"),
      input: panel.querySelector("#chatInput"),
      send: panel.querySelector("#chatSend")
    };

    fab.addEventListener("click", toggle);
    panel.querySelector("#chatClose").addEventListener("click", () => setOpen(false));

    nodes.form.addEventListener("submit", (event) => {
      event.preventDefault();
      const text = nodes.input.value.trim();
      if (text) ask(text, null);
    });

    document.addEventListener("keydown", (event) => {
      if (event.key === "Escape" && nodes.panel.classList.contains("open")) setOpen(false);
    });
  }

  // ---------------------------------------------------------------- cizim

  function bubble(role, text) {
    const node = document.createElement("div");
    node.className = `chat-msg ${role}`;
    node.textContent = text; // sunucudan ve kullanicidan gelen metin daima duz metin
    nodes.log.append(node);
    return node;
  }

  function renderSources(sources) {
    if (!sources || sources.length === 0) return;

    const wrap = document.createElement("div");
    wrap.className = "chat-sources";

    for (const source of sources) {
      const link = document.createElement("a");
      link.className = "chat-source";
      link.href = source.kind === "Category"
        ? `#/kategori/${encodeURIComponent(source.slug)}`
        : `#/yazi/${encodeURIComponent(source.slug)}`;

      const title = document.createElement("div");
      title.className = "chat-source-title";
      title.textContent = source.title;
      link.append(title);

      const meta = [source.categoryName, source.summary].filter(Boolean).join(" · ");
      if (meta) {
        const metaNode = document.createElement("div");
        metaNode.className = "chat-source-meta";
        metaNode.textContent = meta;
        link.append(metaNode);
      }

      wrap.append(link);
    }

    nodes.log.append(wrap);
  }

  function renderChips(items) {
    nodes.chips.replaceChildren();

    for (const preset of items) {
      const chip = document.createElement("button");
      chip.type = "button";
      chip.className = "chat-chip";
      chip.textContent = preset.question;
      chip.disabled = busy;
      chip.addEventListener("click", () => ask(preset.question, preset.id));
      nodes.chips.append(chip);
    }
  }

  function typing() {
    const node = document.createElement("div");
    node.className = "chat-msg bot chat-typing";
    node.innerHTML = "<span></span><span></span><span></span>";
    nodes.log.append(node);
    scroll();
    return node;
  }

  const scroll = () => { nodes.log.scrollTop = nodes.log.scrollHeight; };

  // ---------------------------------------------------------------- akis

  function setBusy(value) {
    busy = value;
    nodes.send.disabled = value;
    nodes.input.disabled = value;
    for (const chip of nodes.chips.children) chip.disabled = value;
  }

  async function ask(text, presetId) {
    if (busy) return;

    nodes.input.value = "";
    bubble("user", text);
    scroll();

    setBusy(true);
    const indicator = typing();
    const startedAt = performance.now();

    try {
      const response = await fetch("/api/chat", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          message: text,
          presetId: presetId,
          currentSlug: currentSlug(),
          history: history.slice(-MAX_HISTORY_TURNS)
        })
      });

      const body = await response.text();
      const data = body ? JSON.parse(body) : null;

      await settle(startedAt);
      indicator.remove();

      if (!response.ok) {
        // Sunucu RFC 9457 ProblemDetails doner; detail kullaniciya gosterilebilir.
        bubble("bot", data?.detail || data?.title || "Bir sorun oluştu, tekrar dener misin?");
        renderChips(presets);
        return;
      }

      bubble("bot", data.answer);
      renderSources(data.sources);
      renderChips(data.suggestions?.length ? data.suggestions : presets);

      history.push({ role: "user", content: text });
      history.push({ role: "assistant", content: data.answer });
      history = history.slice(-MAX_HISTORY_TURNS);
      writeHistory();
    } catch {
      await settle(startedAt);
      indicator.remove();
      bubble("bot", "Sunucuya ulaşamadım. Bağlantını kontrol edip tekrar dener misin?");
      renderChips(presets);
    } finally {
      setBusy(false);
      scroll();
      nodes.input.focus();
    }
  }

  // ------------------------------------------------------------- ac / kapa

  function setOpen(open) {
    nodes.panel.classList.toggle("open", open);
    nodes.fab.classList.toggle("open", open);
    nodes.fab.setAttribute("aria-expanded", String(open));
    nodes.fab.setAttribute("aria-label", open ? "Sohbet asistanını kapat" : "Sohbet asistanını aç");

    if (!open) return;

    if (nodes.log.children.length === 0) greet();
    nodes.input.focus();
    scroll();
  }

  const toggle = () => setOpen(!nodes.panel.classList.contains("open"));

  function greet() {
    // Onceki sohbet ayni sekmede devam ediyorsa yeniden cizilir; kullanici
    // paneli kapatip actiginda konusmayi kaybetmez.
    if (history.length > 0) {
      for (const turn of history) bubble(turn.role === "user" ? "user" : "bot", turn.content);
      renderChips(presets);
      return;
    }

    bubble("bot",
      "Merhaba! Bu blogdaki yazılar hakkında sorularını yanıtlayabilirim. " +
      "Aşağıdakilerden birini seçebilir ya da kendi sorunu yazabilirsin.");

    renderChips(presets);
  }

  // ------------------------------------------------------------------ acilis

  async function loadPresets() {
    try {
      const response = await fetch("/api/chat/presets");
      if (response.ok) presets = await response.json();
    } catch {
      // Hazir sorular gelmese de serbest soru sormak calisir.
      presets = [];
    }
  }

  document.addEventListener("DOMContentLoaded", async () => {
    mount();
    await loadPresets();

    // Panel acilis sirasinda aciksa (kullanici hizli davrandiysa) cipler
    // gecikmeli gelmis olabilir; bir kez daha cizilir.
    if (nodes.panel.classList.contains("open") && nodes.chips.children.length === 0)
      renderChips(presets);
  });
})();
