// Pontes com o navegador: compartilhar, copiar e digitar.
mergeInto(LibraryManager.library, {
  $Honk: {
    state: 0, // 0 esperando, 1 aberto, 2 copiado, 3 cancelado, 4 falhou
    copy: function (text) {
      function old() {
        var t = document.createElement("textarea");
        t.value = text; t.style.position = "fixed"; t.style.opacity = "0";
        document.body.appendChild(t); t.select();
        var ok = false;
        try { ok = document.execCommand("copy"); } catch (e) { }
        document.body.removeChild(t);
        Honk.state = ok ? 2 : 4;
      }
      if (navigator.clipboard && window.isSecureContext) navigator.clipboard.writeText(text).then(function () { Honk.state = 2; }, old);
      else old();
    }
  },
  HonkShare__deps: ["$Honk"],
  HonkShare: function (text) {
    text = UTF8ToString(text);
    Honk.state = 0;
    if (!navigator.share) { Honk.copy(text); return; }
    navigator.share({ text: text }).then(function () { Honk.state = 1; }, function (e) {
      if (e && e.name === "AbortError") Honk.state = 3; else Honk.copy(text);
    });
  },
  HonkCopy__deps: ["$Honk"],
  HonkCopy: function (text) { Honk.state = 0; Honk.copy(UTF8ToString(text)); },
  HonkShareState__deps: ["$Honk"],
  HonkShareState: function () { return Honk.state; },
  $HonkBox: { state: 0, node: null, close: function (state) {
    if (HonkBox.node) HonkBox.node.remove();
    HonkBox.node = null; HonkBox.state = state;
    window.scrollTo(0, 0); // o teclado do iPhone pode deixar a página deslocada
  } },
  // Caixa de texto da própria página, para o teclado do celular, os acentos e o colar funcionarem.
  HonkForm__deps: ["$HonkBox"],
  HonkForm: function (texts, address, field, limit) {
    var t = JSON.parse(UTF8ToString(texts)), draft = "honk-opiniao", busy = false;
    address = UTF8ToString(address); field = UTF8ToString(field);
    HonkBox.close(0);
    function make(tag, style, text, parent) {
      var e = document.createElement(tag); e.style.cssText = style; if (text) e.textContent = text; parent.appendChild(e); return e;
    }
    var back = make("div", "position:fixed;inset:0;z-index:10;box-sizing:border-box;overflow:auto;padding:max(16px,env(safe-area-inset-top)) 16px 16px;background:rgba(5,8,10,.8);touch-action:auto", "", document.body);
    // A página trava rolagem, toque longo e zoom por causa do jogo; dentro da caixa eles precisam funcionar.
    ["touchmove", "contextmenu", "dblclick", "keydown", "keyup", "keypress"].forEach(function (n) { back.addEventListener(n, function (e) { e.stopPropagation(); }); });
    var box = make("form", "max-width:440px;margin:0 auto;box-sizing:border-box;padding:18px;border-radius:16px;border:1px solid #3a434d;background:#12171c;color:#fff;text-align:center", "", back);
    box.setAttribute("role", "dialog"); box.setAttribute("aria-label", t.title);
    make("div", "font-size:24px;font-weight:700", t.title, box);
    make("p", "margin:8px 0 12px;font-size:16px;line-height:1.35;color:#c7ced9", t.ask, box);
    var area = make("textarea", "display:block;box-sizing:border-box;width:100%;height:140px;padding:12px;border:1px solid #46505c;border-radius:10px;background:#05080a;color:#fff;font-size:16px;line-height:1.4;font-family:inherit;resize:none;touch-action:auto;-webkit-user-select:text;user-select:text", "", box);
    area.maxLength = limit; area.setAttribute("aria-label", t.ask);
    try { area.value = localStorage.getItem(draft) || ""; } catch (e) { }
    var note = make("p", "margin:10px 0;font-size:14px;line-height:1.35;color:#97a1ad;min-height:19px", t.info, box);
    note.setAttribute("role", "status");
    var row = make("div", "display:flex;gap:10px", "", box), look = "flex:1;padding:14px;border:0;border-radius:10px;font-weight:600;font-size:18px;font-family:inherit;color:#fff;cursor:pointer;background:";
    var cancel = make("button", look + "#29313a", t.cancel, row), send = make("button", look + "#c4640f", t.send, row);
    cancel.type = "button"; send.type = "submit";
    function keep() { try { if (area.value) localStorage.setItem(draft, area.value); else localStorage.removeItem(draft); } catch (e) { } }
    function ready() { send.disabled = busy || !area.value.trim(); send.style.opacity = send.disabled ? .5 : 1; cancel.disabled = area.readOnly = busy; cancel.style.opacity = busy ? .5 : 1; }
    area.oninput = function () { keep(); ready(); };
    cancel.onclick = function () { keep(); HonkBox.close(2); };
    back.addEventListener("keydown", function (e) { if (e.key === "Escape" && !busy) cancel.onclick(); });
    box.onsubmit = function (e) {
      e.preventDefault();
      if (busy || !area.value.trim()) return;
      busy = true; ready(); note.textContent = t.sending; note.style.color = "#97a1ad";
      var stop = window.AbortController ? new AbortController() : null, timer = setTimeout(function () { if (stop) stop.abort(); }, 20000);
      // O Google não deixa a página ler a resposta (no-cors): sabemos que o pedido saiu e chegou ao servidor, não se o formulário aceitou.
      fetch(address, { method: "POST", mode: "no-cors", credentials: "omit", signal: stop ? stop.signal : undefined, body: new URLSearchParams([[field, area.value.trim()]]) }).then(function () {
        clearTimeout(timer); area.value = ""; keep(); HonkBox.close(1);
      }, function () {
        clearTimeout(timer); busy = false; ready(); note.textContent = t.failed; note.style.color = "#ffb366";
      });
    };
    ready(); HonkBox.node = back;
    area.focus({ preventScroll: true });
  },
  HonkFormState__deps: ["$HonkBox"],
  HonkFormState: function () { return HonkBox.state; },
  HonkFormClose__deps: ["$HonkBox"],
  HonkFormClose: function () { HonkBox.close(2); },
  // Erros e uso: quem guarda e envia é a página (index.html), que também vê as falhas antes de o jogo abrir.
  // Pontos desenhados para cada ponto da página: menos deles, menos trabalho. Nunca acima do que o aparelho tem.
  HonkDensity: function (most) { Module.devicePixelRatio = Math.min(window.devicePixelRatio || 1, most); },
  HonkDataState: function () { return window.honkDados ? window.honkDados.estado() : -1; },
  HonkDataChoose: function (yes) { if (window.honkDados) window.honkDados.escolher(yes); },
  HonkDataEvent: function (text) { if (window.honkDados) window.honkDados.evento(UTF8ToString(text)); },
  HonkDataError: function (text) { if (window.honkDados) window.honkDados.erro("jogo", UTF8ToString(text)); },
  HonkAsk: function (title, value) {
    var answer = window.prompt(UTF8ToString(title), UTF8ToString(value)) || "";
    var size = lengthBytesUTF8(answer) + 1, buffer = _malloc(size);
    stringToUTF8(answer, buffer, size);
    return buffer;
  }
});
