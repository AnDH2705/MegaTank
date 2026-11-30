(function (host) {
  'use strict';
  const sessions = new WeakMap();
  const style = document.createElement('style');
  style.textContent = '.mt-win-screen{position:absolute;inset:0;z-index:90;overflow:hidden}.mt-win-screen canvas{display:block;width:100%;height:100%;object-fit:contain}.mt-win-continue{position:absolute;bottom:1.5%;left:25%;width:50%;height:8%;background:transparent;border:0;color:transparent;cursor:pointer}.mt-win-continue:disabled{cursor:default}.mt-win-continue:focus-visible{outline:2px solid #ffe799;outline-offset:-4px}.mt-win-accessible{position:absolute;width:1px;height:1px;overflow:hidden;clip-path:inset(50%)}';
  document.head.append(style);
  function hide(root) {
    const old = sessions.get(root); if (!old) return;
    old.cancelled = true; old.scene.stop(); old.el.remove(); sessions.delete(root);
  }
  function show(root, options) {
    hide(root);
    const el = document.createElement('section'); el.className = 'mt-win-screen'; el.setAttribute('role', 'dialog'); el.setAttribute('aria-modal', 'true'); el.setAttribute('aria-label', 'Victory and boss rewards');
    el.innerHTML = '<canvas width="1280" height="720" aria-hidden="true"></canvas><div class="mt-win-accessible" aria-live="polite"></div><button class="mt-win-continue" disabled>TAP TO CONTINUE</button>';
    root.append(el);
    const button = el.querySelector('button'), s = options.state, reward = s.chestOpening || { money: 0, gears: 0 };
    const base = new URL(host.__MEGATANK_WIN_ASSET_BASE__ || 'Asset/UI/Win_Scene/', document.baseURI);
    let focused = false;
    const scene = host.MegaTankWinScene.create({ canvas: el.querySelector('canvas'), baseUrl: base, rewards: { money: reward.money, gears: reward.gears }, stage: s.config.index + 1, xp: s.tankProgressReward?.xp || 0,
      assets: Object.assign({ coin: '../Resource_Counters/coin.png', gear: '../Resource_Counters/gear.png' }, host.__MEGATANK_WIN_ASSETS__),
      onTime: (t, ready) => { button.disabled = !ready; if (ready && !focused) { focused = true; button.focus({ preventScroll: true }); el.querySelector('.mt-win-accessible').textContent = 'Victory. Coins ' + reward.money + '. Parts ' + reward.gears + '. ' + (options.continueLabel || 'Continue'); } }
    });
    // Existing battle code has already awarded these rewards. Rendering never grants them.
    const session = { scene, el, accepted: false, cancelled: false }; sessions.set(root, session);
    button.addEventListener('click', () => { if (!scene.canContinue || session.accepted || session.cancelled) return; session.accepted = true; hide(root); options.onContinue?.(); });
    el.addEventListener('keydown', event => { if (event.key === 'Tab') { event.preventDefault(); if (!button.disabled) button.focus(); } });
    scene.ready.then(() => { if (!session.cancelled) scene.play(); }).catch(error => { if (!session.cancelled) { hide(root); console.error(error); options.onError?.(error); } });
    return scene;
  }
  host.TankWinScreen = { show, hide, getScene: root => sessions.get(root)?.scene };
})(globalThis);
