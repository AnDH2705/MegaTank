(function (host) {
  'use strict';
  const W = 1280, H = 720;
  const clamp = (x, a = 0, b = 1) => Math.max(a, Math.min(b, x));
  const ease = x => 1 - Math.pow(1 - clamp(x), 3);
  const smooth = x => { x = clamp(x); return x * x * (3 - 2 * x); };
  const mix = (a, b, t) => a + (b - a) * t;
  const rand = n => { const v = Math.sin(n * 78.233 + 12.9898) * 43758.5453; return v - Math.floor(v); };
  function create(options) {
    const canvas = options.canvas, ctx = canvas.getContext('2d');
    const assets = {}, urls = Object.assign({
      closed: 'parts/chest_closed.png', body: 'parts/chest_body.png', lid: 'parts/chest_lid_open.png', badge: 'parts/win_badge.png',
      coin: 'reference-assets/coin.png', gear: 'reference-assets/gear.png'
    }, options.assets);
    if (options.background) ['00_sky_static', '01_far_factories', '02_mid_industry', '03_road', '04_street_buildings', '05_rubble_weeds'].forEach((n, i) => { if (!urls['bg' + i]) urls['bg' + i] = 'reference-assets/' + n + '.png'; });
    let raf = 0, startTime = 0, elapsed = 0, stopped = true;
    const rewards = Object.assign({ money: 300, gears: 30 }, options.rewards);
    const stage = options.stage || 1;
    const ready = Promise.all(Object.entries(urls).map(([key, file]) => new Promise((resolve, reject) => {
      const img = new Image(); img.onload = () => { assets[key] = img; resolve(); };
      img.onerror = () => reject(new Error('Cannot load victory asset: ' + file));
      img.src = /^(data:|https?:|file:)/.test(file) ? file : new URL(file, options.baseUrl || document.baseURI).href;
    })));
    const image = (key, x, y, w, h, alpha = 1) => {
      if (alpha <= 0 || !assets[key]) return;
      ctx.save(); ctx.globalAlpha *= clamp(alpha); ctx.drawImage(assets[key], x, y, w, h); ctx.restore();
    };
    function text(value, x, y, size, fill = '#fff', alpha = 1, stroke = 6) {
      ctx.save(); ctx.globalAlpha *= clamp(alpha); ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
      ctx.font = '900 italic ' + size + 'px Arial, sans-serif'; ctx.lineJoin = 'round'; ctx.lineWidth = stroke;
      ctx.strokeStyle = '#101723'; ctx.shadowColor = '#080f1ccc'; ctx.shadowOffsetY = 3;
      if (stroke) ctx.strokeText(value, x, y); ctx.shadowOffsetY = 0; ctx.fillStyle = fill; ctx.fillText(value, x, y); ctx.restore();
    }
    function star(x, y, radius, a, color = '#fff6bd', rotation = 0) {
      ctx.save(); ctx.translate(x, y); ctx.rotate(rotation); ctx.globalAlpha *= clamp(a); ctx.fillStyle = color;
      ctx.beginPath(); for (let k = 0; k < 8; k++) { const r = k % 2 ? radius * .2 : radius; const angle = k * Math.PI / 4; const px = Math.cos(angle) * r, py = Math.sin(angle) * r; if (!k) ctx.moveTo(px, py); else ctx.lineTo(px, py); } ctx.closePath(); ctx.fill(); ctx.restore();
    }
    function glow(x, y, radius, alpha, color = '255,214,80') {
      if (alpha <= 0) return; ctx.save(); ctx.globalCompositeOperation = 'screen';
      const g = ctx.createRadialGradient(x, y, 0, x, y, radius);
      g.addColorStop(0, 'rgba(' + color + ',' + clamp(alpha) + ')'); g.addColorStop(.32, 'rgba(' + color + ',' + clamp(alpha * .5) + ')'); g.addColorStop(1, 'rgba(' + color + ',0)');
      ctx.fillStyle = g; ctx.fillRect(x - radius, y - radius, radius * 2, radius * 2); ctx.restore();
    }
    function rewardPanel(key, x, t, amount, label, index) {
      const a = ease((t - 3.05 - index * .13) / .48); if (!a) return;
      ctx.save(); ctx.translate(x, 352 + (1 - a) * 25); ctx.scale(.9 + .1 * a, .9 + .1 * a); ctx.globalAlpha = a;
      ctx.beginPath(); ctx.moveTo(-90, -47); ctx.lineTo(95, -47); ctx.lineTo(87, 88); ctx.lineTo(-97, 88); ctx.closePath();
      ctx.fillStyle = '#101b32b8'; ctx.fill(); ctx.strokeStyle = key === 'coin' ? '#ebc765' : '#c5e2f1'; ctx.lineWidth = 2; ctx.stroke();
      image(key, -34, -37, 68, 68); text('+' + Math.floor(amount * ease((t - 3.28) / .72)).toLocaleString('en-US'), 0, 54, 29, key === 'coin' ? '#ffe899' : '#e0f3ff', 1, 4);
      text(label, 0, 106, 13, '#c5d5e7', 1, 3); ctx.restore();
    }
    function draw(t) {
      elapsed = Math.max(0, t); t = elapsed;
      ctx.setTransform(canvas.width / W, 0, 0, canvas.height / H, 0, 0); ctx.clearRect(0, 0, W, H);
      if (options.background) for (let i = 0; i < 6; i++) image('bg' + i, 0, 0, W, H);
      ctx.fillStyle = 'rgba(8,20,32,' + (.76 * ease(t / .38)) + ')'; ctx.fillRect(0, 0, W, H);
      const open = ease((t - 1.68) / .38), impactAge = t - 1.76;
      const shake = impactAge > 0 && impactAge < .24 ? (1 - impactAge / .24) * 6 : 0;
      ctx.save(); ctx.translate(Math.sin(t * 180) * shake, Math.cos(t * 143) * shake * .6);
      // Light fans sit behind the reward sprites and the chest.
      if (open > 0) {
        glow(640, 495, 220 + 12 * Math.sin(t * 2), open * .57);
        ctx.save(); ctx.globalCompositeOperation = 'screen';
        for (let i = 0; i < 9; i++) {
          const angle = -.98 + i * .245 + Math.sin(t * .55 + i) * .035;
          const length = 260 + (i % 3) * 32, x = 640 + Math.sin(angle) * length, y = 492 - Math.cos(angle) * length;
          const g = ctx.createLinearGradient(640, 495, x, y); g.addColorStop(0, '#fff6c8aa'); g.addColorStop(1, '#ffd36a00');
          ctx.globalAlpha = open * (.14 + .05 * Math.sin(t + i)); ctx.fillStyle = g;
          ctx.beginPath(); ctx.moveTo(625, 492); ctx.lineTo(x - 29, y); ctx.lineTo(x + 29, y); ctx.lineTo(655, 492); ctx.closePath(); ctx.fill();
        }
        ctx.restore();
      }
      // Reward panels are behind the flying coins, allowing a visible landing.
      rewardPanel('coin', 420, t, rewards.money, 'COINS', 0);
      rewardPanel('gear', 860, t, rewards.gears, 'PARTS', 1);
      // Anticipation: elastic arrival, then short alternating shakes and squash.
      const arrive = ease((t - .3) / .55);
      let bx = 640, by = 650 + (1 - arrive) * 95, sx = arrive, sy = arrive, tilt = 0;
      if (t > .95 && t < 1.68) { const p = (t - .95) / .73; const wiggle = Math.sin(p * Math.PI * 7); tilt = wiggle * .045 * p; bx += wiggle * 4; sx *= 1 + .035 * Math.sin(p * Math.PI); sy *= 1 - .055 * Math.sin(p * Math.PI); }
      if (t >= 1.68 && t < 2.15) { const p = (t - 1.68) / .47; sx *= 1 + Math.sin(p * Math.PI * 2) * .045 * (1 - p); sy *= 1 - Math.sin(p * Math.PI * 2) * .04 * (1 - p); }
      ctx.save(); ctx.translate(bx, by); ctx.rotate(tilt); ctx.scale(sx, sy); ctx.translate(-640, -650);
      ctx.save(); ctx.globalAlpha = arrive * .4; ctx.fillStyle = '#000'; ctx.beginPath(); ctx.ellipse(640, 613, 133, 17, 0, 0, Math.PI * 2); ctx.fill(); ctx.restore();
      const x = 480, y = 340, size = 320;
      if (open < .001) image('closed', x, y, size, size);
      else {
        // The raised lid hinge is aligned to the body's rear rim at y~485.
        ctx.save(); ctx.translate(640, 485); ctx.scale(1, .45 + .55 * open); ctx.translate(-640, -485); image('lid', x, y - 24, size, size, open); ctx.restore();
        glow(640, 493, 86, open * .7);
        image('body', x, y, size, size);
        if (open < .99) {
          ctx.save(); ctx.translate(640, 500); ctx.rotate(-open * .13); ctx.translate(-640, -500 - open * 23);
          ctx.beginPath(); ctx.rect(x, y, size, size * .555); ctx.clip(); image('closed', x, y, size, size, 1 - open); ctx.restore();
        }
        // Emission originates at the opening, not at the chest's center.
        ctx.save(); ctx.globalCompositeOperation = 'screen'; ctx.globalAlpha = open * (.67 + .08 * Math.sin(t * 3));
        const rim = ctx.createRadialGradient(640, 496, 2, 640, 496, 95); rim.addColorStop(0, '#ffffe8'); rim.addColorStop(.35, '#ffe28baa'); rim.addColorStop(1, '#ffbd4b00');
        ctx.fillStyle = rim; ctx.fillRect(540, 465, 200, 43); ctx.restore();
      }
      ctx.restore();
      // Single impact flash. It never covers the whole screen in white.
      if (impactAge >= 0 && impactAge < .22) { const p = impactAge / .22; glow(640, 493, 65 + 195 * p, Math.pow(1 - p, 2) * .98, '255,245,208'); }
      // Ballistic-looking reward arcs, all from the chest opening into two piles.
      for (let i = 0; i < 28; i++) {
        const key = i % 4 === 0 ? 'gear' : 'coin', isGear = key === 'gear';
        const start = 1.81 + (i % 14) * .042 + Math.floor(i / 14) * .16;
        const duration = .84 + rand(i + 8) * .42, p = (t - start) / duration;
        if (p < 0 || p > 1) continue;
        const endX = isGear ? 860 : 420, endY = 344;
        const cx = 640 + (isGear ? 1 : -1) * (110 + rand(i) * 180);
        const cy = 130 + rand(i + 3) * 105, u = 1 - p;
        const px = u * u * 640 + 2 * u * p * cx + p * p * endX;
        const py = u * u * 492 + 2 * u * p * cy + p * p * endY;
        const sizeNow = 27 + 10 * Math.sin(p * Math.PI);
        ctx.save(); ctx.translate(px, py); ctx.rotate((i % 2 ? 1 : -1) * p * Math.PI * (isGear ? 2 : .5));
        if (!isGear) ctx.scale(.45 + .55 * Math.abs(Math.cos(p * Math.PI * 3 + i)), 1);
        image(key, -sizeNow / 2, -sizeNow / 2, sizeNow, sizeNow, Math.min(1, p * 12, (1 - p) * 12)); ctx.restore();
      }
      // Loose embers, four-point sparkles and short confetti strips.
      for (let i = 0; i < 60; i++) {
        const age = t - 1.78 - rand(i + 60) * .6, life = 1.35 + rand(i + 31) * 2.2;
        if (age < 0 || age > life) continue;
        const a = .88 * Math.sin(Math.PI * age / life), vx = (rand(i + 9) - .5) * 370, vy = -170 - rand(i + 21) * 230;
        const px = 640 + vx * age, py = 492 + vy * age + 105 * age * age;
        if (i % 3) star(px, py, 3 + rand(i) * 6, a, i % 5 ? '#ffeaa2' : '#a2eaff', age + i);
        else { ctx.save(); ctx.translate(px, py); ctx.rotate(age * 4 + i); ctx.globalAlpha = a; ctx.fillStyle = ['#ffd665', '#7bdbff', '#fff3d1'][i % 3]; ctx.fillRect(-3, -6, 6, 12); ctx.restore(); }
      }
      if (t > 2.8) for (let i = 0; i < 10; i++) {
        const a = .22 + .5 * Math.max(0, Math.sin(t * 2.4 + i * 2.1));
        star(510 + rand(i + 92) * 260, 385 + rand(i + 81) * 206, 3 + rand(i + 73) * 5, a, '#fff1b8', i);
      }
      // Large ribbon entrance and crisp code-rendered text.
      const bp = ease((t - .12) / .55), bs = 1.18 - .18 * bp + Math.sin(t * 1.7) * .003;
      ctx.save(); ctx.translate(640, 139 + (1 - bp) * -42); ctx.scale(bs, bs); ctx.globalAlpha = bp;
      image('badge', -255, -128, 510, 255); text('WIN', 0, 10, 72, '#fff', 1, 8); ctx.restore();
      text('STAGE ' + String(stage).padStart(2, '0') + ' COMPLETE', 640, 267, 18, '#ffdf86', bp, 4);
      if (options.xp) text('TANK EXP +' + options.xp, 640, 631, 15, '#b5e9fb', ease((t - 3.5) / .5), 3);
      const ca = ease((t - 4.05) / .45);
      if (options.drawContinue !== false) text('TAP TO CONTINUE', 640, 681, 25, '#fff', ca * (.86 + Math.sin(t * 3) * .14), 5);
      ctx.restore();
      if (options.onTime) options.onTime(t, t >= 4.05);
    }
    function stop() { stopped = true; if (raf) cancelAnimationFrame(raf); raf = 0; }
    function play(from = 0) {
      stop(); stopped = false; startTime = performance.now() - from * 1000;
      const tick = now => { if (stopped) return; draw((now - startTime) / 1000); raf = requestAnimationFrame(tick); }; raf = requestAnimationFrame(tick);
    }
    return { ready, draw, play, stop, get time() { return elapsed; }, get canContinue() { return elapsed >= 4.05; }, rewards };
  }
  host.MegaTankWinScene = { create, referenceSize: [W, H] };
})(globalThis);
