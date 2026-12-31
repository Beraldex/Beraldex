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
  HonkAsk: function (title, value) {
    var answer = window.prompt(UTF8ToString(title), UTF8ToString(value)) || "";
    var size = lengthBytesUTF8(answer) + 1, buffer = _malloc(size);
    stringToUTF8(answer, buffer, size);
    return buffer;
  }
});
