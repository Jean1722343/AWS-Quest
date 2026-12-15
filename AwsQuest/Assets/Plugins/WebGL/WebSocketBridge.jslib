// Puente WebSocket para la versión web (WebGL) del multijugador.
mergeInto(LibraryManager.library, {
  WsConnect: function (urlPtr) {
    var url = UTF8ToString(urlPtr);
    if (window.awsQuestWs) { try { window.awsQuestWs.close(); } catch (e) {} }
    window.awsQuestInbox = [];
    window.awsQuestState = 0;
    var ws = new WebSocket(url);
    window.awsQuestWs = ws;
    ws.onopen = function () { window.awsQuestState = 1; };
    ws.onclose = function () { window.awsQuestState = 3; };
    ws.onerror = function () { window.awsQuestState = 3; };
    ws.onmessage = function (e) { if (typeof e.data === "string") window.awsQuestInbox.push(e.data); };
  },
  WsState: function () {
    return window.awsQuestState || 0;
  },
  WsSend: function (ptr) {
    if (window.awsQuestWs && window.awsQuestState === 1) window.awsQuestWs.send(UTF8ToString(ptr));
  },
  WsRecv: function () {
    if (!window.awsQuestInbox || window.awsQuestInbox.length === 0) return null;
    var s = window.awsQuestInbox.shift();
    var size = lengthBytesUTF8(s) + 1;
    var buf = _malloc(size);
    stringToUTF8(s, buf, size);
    return buf;
  },
  // Micrófono del navegador para el chat de voz: lo reduce a 16 kHz (promediando, sin aliasing) y entrega
  // al juego trozos de 4000 muestras (un cuarto de segundo) en PCM de 16 bits, en base64
  VoiceMicStart: function (objPtr, methodPtr) {
    var obj = UTF8ToString(objPtr), method = UTF8ToString(methodPtr);
    var send = function (m) { (Module.SendMessage || SendMessage)(obj, method, m); };
    var S = window.awsQuestMic = window.awsQuestMic || {};
    if (S.active) return 1;
    if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) return 0;
    S.active = true;
    navigator.mediaDevices.getUserMedia({ audio: { echoCancellation: true, noiseSuppression: true, autoGainControl: true, channelCount: 1 } }).then(function (stream) {
      if (!S.active) { stream.getTracks().forEach(function (t) { t.stop(); }); return; }
      S.stream = stream;
      var AC = window.AudioContext || window.webkitAudioContext;
      var ctx = S.ctx = new AC();
      if (ctx.state === "suspended") ctx.resume();
      var src = S.src = ctx.createMediaStreamSource(stream);
      var proc = S.proc = ctx.createScriptProcessor(4096, 1, 1);
      var ratio = ctx.sampleRate / 16000, acc = 0, sum = 0, n = 0, out = new Int16Array(4000), pos = 0;
      proc.onaudioprocess = function (e) {
        if (!S.active) return;
        var d = e.inputBuffer.getChannelData(0);
        for (var i = 0; i < d.length; i++) {
          sum += d[i]; n++; acc += 1;
          if (acc >= ratio) {
            acc -= ratio;
            var v = sum / n; sum = 0; n = 0;
            out[pos++] = Math.max(-1, Math.min(1, v)) * 32767;
            if (pos === 4000) {
              var bytes = new Uint8Array(out.buffer), str = "";
              for (var k = 0; k < bytes.length; k += 2000) str += String.fromCharCode.apply(null, bytes.subarray(k, k + 2000));
              pos = 0;
              try { send(btoa(str)); } catch (err) {}
            }
          }
        }
      };
      var mute = S.mute = ctx.createGain();
      mute.gain.value = 0;
      src.connect(proc); proc.connect(mute); mute.connect(ctx.destination);
      send("OK");
    }).catch(function (err) {
      S.active = false;
      send("ERR:" + ((err && err.name) || "error"));
    });
    return 1;
  },
  VoiceMicStop: function () {
    var S = window.awsQuestMic;
    if (!S) return;
    S.active = false;
    try { if (S.proc) { S.proc.onaudioprocess = null; S.proc.disconnect(); } } catch (e) {}
    try { if (S.src) S.src.disconnect(); } catch (e) {}
    try { if (S.stream) S.stream.getTracks().forEach(function (t) { t.stop(); }); } catch (e) {}
    try { if (S.ctx) S.ctx.close(); } catch (e) {}
    S.proc = S.src = S.stream = S.ctx = S.mute = null;
  }
});
