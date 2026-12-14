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
  }
});
