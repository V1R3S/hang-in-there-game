// Tuning panel for test builds. Open the page with ?tune=1. Never part of the final build.
(function () {
  if (!/[?&]tune=1/.test(location.search)) return;
  var F = [['gravity', 'Gravity', 500, 1400, 10, 900], ['throwFull', 'Throw speed', 250, 600, 5, 400], ['dragFull', 'Drag for full', 20, 80, 1, 40],
    ['catchEarly', 'Catch early', .04, .35, .01, .15], ['catchLate', 'Catch late', .02, .35, .01, .12], ['catchPerfect', 'Perfect', .02, .12, .005, .05],
    ['spikeTime', 'Spike time', 1.5, 6, .1, 3], ['fuse', 'Fuse time', .8, 3, .1, 1.5], ['startSeconds', 'Start seconds', 5, 30, 1, 10]];
  var DEF = window.SLAP_DEFAULTS || {}, V = { dragToward: 0 };
  var P = document.createElement('div'); P.setAttribute('data-panel', '1');
  P.style.cssText = 'position:fixed;right:6px;bottom:6px;z-index:9;background:#faf9f6ee;border:2px solid #1b1a3e;font:12px monospace;color:#1b1a3e;padding:6px;width:230px;touch-action:auto;user-select:text;-webkit-user-select:text';
  var head = document.createElement('button'), body = document.createElement('div'); head.textContent = 'TUNE'; head.style.cssText = 'width:100%;font:bold 14px monospace;padding:6px';
  head.onclick = function () { body.style.display = body.style.display === 'none' ? '' : 'none'; };
  body.style.display = 'none'; P.appendChild(head); P.appendChild(body); document.body.appendChild(P);
  function send(k) { if (window.unityInstance) window.unityInstance.SendMessage('Game', 'Tune', k + '=' + V[k]); }
  F.forEach(function (f) {
    V[f[0]] = DEF[f[0]] !== undefined ? DEF[f[0]] : f[5];
    var l = document.createElement('label'), t = document.createElement('div'), r = document.createElement('input');
    r.type = 'range'; r.min = f[2]; r.max = f[3]; r.step = f[4]; r.value = V[f[0]]; r.style.cssText = 'width:100%;height:22px;touch-action:none';
    function show() { t.textContent = f[1] + ': ' + V[f[0]]; } show();
    r.oninput = function () { V[f[0]] = +r.value; show(); send(f[0]); };
    l.appendChild(t); l.appendChild(r); body.appendChild(l);
  });
  var a = document.createElement('button'); a.style.cssText = 'width:100%;padding:6px;margin:4px 0;font:12px monospace';
  function an() { a.textContent = 'Aim: ' + (V.dragToward ? 'DRAG TOWARD' : 'PULL BACK'); } an();
  a.onclick = function () { V.dragToward = V.dragToward ? 0 : 1; an(); send('dragToward'); }; body.appendChild(a);
  var c = document.createElement('button'), o = document.createElement('textarea'); c.textContent = 'SHOW VALUES AS TEXT'; c.style.cssText = a.style.cssText; o.style.cssText = 'width:100%;height:90px;display:none;box-sizing:border-box;font:12px monospace';
  c.onclick = function () { o.style.display = ''; o.value = Object.keys(V).map(function (k) { return k + ': ' + V[k]; }).join('\n'); o.select(); try { navigator.clipboard.writeText(o.value); } catch (e) {} };
  body.appendChild(c); body.appendChild(o);
})();
