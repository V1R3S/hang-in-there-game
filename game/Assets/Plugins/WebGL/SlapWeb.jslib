// Finger input with exact times, straight from the browser. Unity's own input only knows the frame, not the moment.
var SlapWeb = {
  $slap: { q: [], id: null, hidden: 0, ready: false },
  $slapPush__deps: ['$slap'],
  $slapPush: function (type, e) {
    var c = document.getElementById('unity-canvas'), r = c.getBoundingClientRect();
    if (type === 1 && slap.q.length && slap.q[slap.q.length - 1][0] === 1) slap.q.pop();   // only the newest move counts
    slap.q.push([type, (e.clientX - r.left) / r.width, 1 - (e.clientY - r.top) / r.height, e.timeStamp || performance.now()]);
  },
  SlapInputInit__deps: ['$slap', '$slapPush'],
  SlapInputInit: function () {
    if (slap.ready) return; slap.ready = true;
    var o = { passive: false };
    window.addEventListener('pointerdown', function (e) {
      if (e.target && e.target.closest && e.target.closest('[data-panel]')) return;
      if (e.pointerType === 'mouse' && e.button !== 0) return;
      try { if (typeof WEBAudio !== 'undefined' && WEBAudio.audioContext && WEBAudio.audioContext.state !== 'running') WEBAudio.audioContext.resume(); } catch (x) {}
      if (slap.id !== null) return;                       // only the first finger counts
      slap.id = e.pointerId; slapPush(0, e); e.preventDefault();
    }, o);
    window.addEventListener('pointermove', function (e) { if (e.pointerId === slap.id) slapPush(1, e); }, o);
    var up = function (e) { if (e.pointerId === slap.id) { slapPush(2, e); slap.id = null; } };
    window.addEventListener('pointerup', up, o);
    window.addEventListener('pointercancel', up, o);
    var hide = function () { slap.hidden = 1; if (slap.id !== null) { slap.q.push([2, 0.5, 0.5, performance.now()]); slap.id = null; } };
    document.addEventListener('visibilitychange', function () { if (document.hidden) hide(); });
    window.addEventListener('pagehide', hide);
  },
  // Writes type, x, y, age in seconds for every event. Returns how many.
  SlapInputPoll: function (ptr, max) {
    var now = performance.now(), n = Math.min(max, slap.q.length);
    for (var i = 0; i < n; i++) {
      var e = slap.q[i];
      HEAPF32[(ptr >> 2) + i * 4] = e[0]; HEAPF32[(ptr >> 2) + i * 4 + 1] = e[1];
      HEAPF32[(ptr >> 2) + i * 4 + 2] = e[2]; HEAPF32[(ptr >> 2) + i * 4 + 3] = Math.max(0, (now - e[3]) / 1000);
    }
    slap.q.splice(0, n);
    return n;
  },
  SlapInputPoll__deps: ['$slap'],
  // 1 once after the tab was hidden
  SlapWasHidden__deps: ['$slap'],
  SlapWasHidden: function () { var h = slap.hidden; slap.hidden = 0; return h; },
  SlapSave: function (key, value) { try { localStorage.setItem(UTF8ToString(key), UTF8ToString(value)); return 1; } catch (e) { return 0; } },
  SlapLoad: function (key) {
    var v = ''; try { v = localStorage.getItem(UTF8ToString(key)) || ''; } catch (e) {}
    var n = lengthBytesUTF8(v) + 1, p = _malloc(n); stringToUTF8(v, p, n); return p;
  },
  SlapQuery: function () {
    var v = window.location.search || '', n = lengthBytesUTF8(v) + 1, p = _malloc(n); stringToUTF8(v, p, n); return p;
  }
};
mergeInto(LibraryManager.library, SlapWeb);
