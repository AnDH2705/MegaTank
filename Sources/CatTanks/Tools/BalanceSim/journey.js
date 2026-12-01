// Plays the campaign the way a real account would: it starts from Profile.New, earns only what the game pays
// (first clears, repeats, idle, daily quests and chest, arena, boss materials), spends it with a simple greedy
// policy and fights every stage in the battle.js sim with the team it could actually afford.
//   node journey.js [hoursPerDay=2.5] [idleCollectsPerDay=2] [seeds=3]
// env CATALOG=<file> plays another catalog (for trying gen300.js output before writing it).
// Not modelled (all would make the player a little stronger): pets, gear, artifacts, turret modules, kill coins.
"use strict";
const path = require("path");
const { Battle, loadCatalog, skillAI } = require("./battle.js");
const D = loadCatalog(process.env.CATALOG || path.join(__dirname, "../../Assets/CatTanks/Resources/Data/catalog.json")), B = D.balance;
const FLAGS = Object.assign({}, require("./proposal.js").FLAGS, { fortressTakesHits: true, revive: 0, specialty: B.cats.specialtyBonus, healPct: D.S.heal.healPct, dotScale: B.combat.dotScale, antiAir: B.combat.antiAir, captureDaze: B.monsters.capture.dazeSeconds });
const START_ENERGY = Math.round(600 * B.loadoutEnergy.startFrac);
const HOURS = +process.argv[2] || 2.5, COLLECTS = +process.argv[3] || 2, SEEDS = +process.argv[4] || 3;
// TRACE=1 prints the team against the stage's design level as it goes; FREEZE=<stage> stops all upgrading after
// that stage (a check that the sim does lose when the team falls behind); NEXUS=0 plays without Cộng hưởng.
const TRACE = !!process.env.TRACE, FREEZE = +process.env.FREEZE || 0, NO_NEXUS = process.env.NEXUS === "0";
const OVERHEAD = 30;           // seconds of menus and upgrading around every battle
const TIERS = Object.keys(B.ascension.levelCaps), CAP = t => B.ascension.levelCaps[t];
const RANK = { COMMON: 0, RARE: 1, ELITE: 2 }, UN = B.unlocks, N = D.stages.length;
const TURRETS = ["turret-0", "turret-6", "turret-4", "turret-2", "turret-7"];   // same line-up gen300.js tunes against
const f0 = x => Math.round(x).toLocaleString("en-US"), lp = (s, n) => String(s).padStart(n);

function play(seed, log) {
  let rs = seed * 7919 + 13; const rand = () => (rs = (rs * 16807) % 2147483647) / 2147483647;
  const p = { w: Object.assign({}, B.startingWallet), cats: [], tur: TURRETS.map(id => ({ id, level: 1, stars: 0 })), hp: 1, acc: 1, xp: 0, hc: 0, skills: {}, pityE: 0, short: {}, carry: {} };
  const add = (k, n) => { p.w[k] = (p.w[k] || 0) + n; }, has = c => Object.keys(c).every(k => (p.w[k] || 0) >= c[k]);
  const pay = c => { if (!has(c)) { for (const k in c) if ((p.w[k] || 0) < c[k]) p.short[k] = (p.short[k] || 0) + 1; return false; } for (const k in c) p.w[k] -= c[k]; return true; };
  const gain = id => { const c = p.cats.find(c => c.id === id); if (c) c.copies++; else p.cats.push({ id, level: 1, tier: D.C[id].rarity === "ELITE" ? "VETERAN" : "RECRUIT", copies: 0 }); };
  ["cat-0", "cat-1", "cat-2"].forEach(gain);
  const grant = r => { for (const k in r) if (k === "accountXp") { p.xp += r[k]; while (p.xp >= 15 + p.acc * 4) { p.xp -= 15 + p.acc * 4; p.acc++; } } else add(k, r[k]); };
  const floors = () => Math.min(5, 1 + Math.floor(p.acc / 20)), squadN = () => 2 + (p.acc >= 8) + (p.acc >= 15) + (p.acc >= 25);
  const open = f => p.hc >= UN[f];

  function summon() {
    if (!open("summon")) return;
    if (open("shop")) { let n = Math.min(10 - (p.boughtScroll || 0), Math.floor((p.w.gem || 0) / 100)); if (n > 0) { p.w.gem -= n * 100; add("summonScroll", n); p.boughtScroll = (p.boughtScroll || 0) + n; } }
    while ((p.w.summonScroll || 0) >= 1) {
      p.w.summonScroll--; p.pityE++; const roll = rand() * 9700, rar = p.pityE >= 10 || roll >= 8500 ? "ELITE" : roll >= 5000 ? "RARE" : "COMMON";
      const pool = D.cats.filter(c => c.rarity === rar); gain(pool[Math.floor(rand() * pool.length)].id); if (rar === "ELITE") p.pityE = 0;
    }
  }
  // Operators on the floors, infantry in the squad, best rarity first; leftovers fill whatever is still empty.
  function deploy() {
    const by = (a, b) => RANK[D.C[b.id].rarity] - RANK[D.C[a.id].rarity] || b.level - a.level;
    const ops = p.cats.filter(c => D.C[c.id].specialty === "operator").sort(by), inf = p.cats.filter(c => D.C[c.id].specialty !== "operator").sort(by);
    const F = ops.splice(0, floors()), S = inf.splice(0, squadN()), rest = ops.concat(inf).sort(by);
    while (F.length < floors() && rest.length) F.push(rest.shift());
    while (S.length < squadN() && rest.length) S.push(rest.shift());
    return { F, S };
  }
  // With Cộng hưởng open, only five anchors are levelled; every other fielded cat borrows the lowest anchor level.
  function levels() {
    const { F, S } = deploy(), all = F.concat(S), nexus = !NO_NEXUS && open("nexus") && p.cats.length >= 6;
    const anchors = nexus ? p.cats.slice().sort((a, b) => b.level - a.level || all.includes(b) - all.includes(a)).slice(0, 5) : all;
    const floorLv = nexus && anchors.length === 5 ? Math.min(...anchors.map(c => c.level)) : 0;
    const eff = c => anchors.includes(c) || !nexus ? c.level : Math.min(CAP(c.tier), floorLv);
    return { F, S, all, anchors, eff, floorLv };
  }
  function ascend(c) {
    const r = TIERS.indexOf(c.tier), need = B.ascension.needSelf[r] || 0;
    if (r >= TIERS.length - 1) return false;
    if (c.copies < need) { p.short.copies = (p.short.copies || 0) + 1; return false; }
    if (!pay({ soulEssence: 10 + r * 15 })) return false;
    c.copies -= need; c.tier = TIERS[r + 1]; return true;
  }
  function upgrade() {
    summon(); p.short = {};
    // Spare copies beyond one kept for later ascension are recycled into essence.
    for (const c of p.cats) while (c.copies > 2) { c.copies--; add("soulEssence", 20); }
    const order = ["heal", "barrage", "shield", "freeze"].filter(id => { const u = D.S[id].unlock || {}; return u.start || (u.stage != null && p.hc >= u.stage); });
    if (open("skills")) for (let go = true; go;) { go = false; const id = order.slice().sort((a, b) => (p.skills[a] || 1) - (p.skills[b] || 1))[0], lv = p.skills[id] || 1; if (lv < 8 && has({ skillCore: lv })) { pay({ skillCore: lv }); p.skills[id] = lv + 1; go = true; } }
    for (let guard = 0; guard < 5000; guard++) {
      const { all, anchors, eff, floorLv } = levels(), fl = floors(), todo = [];
      for (const c of anchors) if (all.includes(c) || open("nexus")) todo.push({ lv: c.level, buy: () => c.level >= CAP(c.tier) ? ascend(c) : pay({ coins: Math.floor(80 * Math.pow(c.level, 1.45)), catXp: Math.floor(25 * Math.pow(c.level, 1.22)) }) && !!++c.level });
      for (const c of all) if (!anchors.includes(c) && floorLv > CAP(c.tier)) todo.push({ lv: eff(c), buy: () => ascend(c) });
      for (const t of p.tur.slice(0, fl)) todo.push({ lv: t.level, buy: () => t.level >= 40 + 8 * t.stars ? t.stars < 5 && pay({ coins: 200 * (t.stars + 1), forgeStone: 5 + 5 * t.stars }) && !!++t.stars : pay({ coins: Math.floor(60 * Math.pow(t.level, 1.4)), spiritDust: Math.floor(30 * Math.pow(t.level, 1.3)) }) && !!++t.level });
      if (open("fortress")) todo.push({ lv: p.hp * 3, buy: () => pay({ coins: Math.floor(400 * Math.pow(p.hp, 1.4)) }) && !!++p.hp });
      todo.sort((a, b) => a.lv - b.lv); let bought = false;
      for (const t of todo) if (t.buy()) { bought = true; break; }
      if (!bought) break;
    }
    return order;
  }
  function loadout(order) {
    const { F, S, eff } = levels(), cat = c => ({ id: c.id, level: eff(c), tier: c.tier, gun: D.C[c.id].gun });
    const lv = order.length ? Math.min(...order.map(id => p.skills[id] || 1)) : 1;
    return { floors: p.tur.slice(0, floors()).map((t, i) => ({ turret: t.id, turretLevel: t.level, stars: t.stars, cat: F[i] ? cat(F[i]) : null, modules: [] })), squad: S.map(cat).concat([null, null, null, null, null]).slice(0, 5), squadCount: squadN(), skills: order, hpLevel: p.hp, skillLevel: lv, teamLevel: Math.round([...F, ...S].reduce((a, c) => a + eff(c), 0) / Math.max(1, F.length + S.length)) };
  }
  let fights = 0;
  const fight = (s, T) => new Battle(D, T, { flags: FLAGS, energy: START_ENERGY, skillLevel: T.skillLevel, stage: s, seed: seed * 1000003 + (++fights) * 7919, ai: skillAI({}) }).run(240);
  const idle = hours => {
    if (!open("afk")) return; const m = p.hc === 0 ? .5 : 1, top = Math.max(1, Math.min(p.hc, N)), from = Math.max(1, top - 4);
    for (const k of ["coins", "catXp", "spiritDust"]) { let sum = 0; for (let i = from; i <= top; i++) sum += D.stages[i - 1].firstClearRewards[k] || 0; add(k, Math.floor(sum / (top - from + 1) * B.idle.stageRewardsPerHour * m * hours)); }
    // Phần lẻ được giữ sang lần nhận sau (Profile.idleCarry).
    const carry = (k, v) => { v += p.carry[k] || 0; p.carry[k] = v - Math.floor(v); add(k, Math.floor(v)); };
    carry("forgeStone", (.4 + .01 * p.hc) * hours * m); carry("summonScroll", (1 + Math.floor(p.hc / 50)) * hours / 12 * m);
  };
  const scaled = (k, f, min) => Math.max(min, Math.round((D.stages[Math.max(1, Math.min(p.hc, N)) - 1].firstClearRewards[k] || 0) * f / 10) * 10);

  const days = []; let lastWinTime = 60;
  for (let day = 1; day <= 10 && p.hc < N; day++) {
    const start = p.hc, d = { day, losses: 0, farm: 0, stuck: null }; let t = 0; p.boughtScroll = 0;
    if (day > 1) for (let i = 0; i < COLLECTS; i++) idle(i === 0 ? 12 : Math.max(0, Math.min(12, 24 - HOURS - 12)));
    let fails = 0, lastOrder = ["heal", "barrage"];
    while (t < HOURS * 3600 && p.hc < N) {
      const s = p.hc + 1, order = FREEZE && s > FREEZE ? lastOrder : upgrade(), T = loadout(order), b = fight(s, T); t += b.time + OVERHEAD; lastOrder = order;
      if (TRACE && (s <= 12 || s % 25 === 0)) console.log(`    ải ${lp(s, 3)}: cấp đội ${lp(T.teamLevel, 3)} (ải tính cho cấp ${lp(Math.round(1 + .25 * (s - 1)), 2)}) | ${T.floors.length} tầng, pháo ${T.floors[0].turretLevel}, giáp ${T.hpLevel} | ${b.state === "Won" ? "thắng, còn " + Math.round(b.hp / b.maxHp * 100) + "% HP" : "THUA"} ${Math.round(b.time)}s | ví: ${f0(p.w.coins)} xu, ${f0(p.w.catXp)} XP, ${f0(p.w.spiritDust)} bụi`);
      if (b.state === "Won") {
        fails = 0; lastWinTime = b.time; const st = D.stages[s - 1]; grant(st.firstClearRewards); p.hc = s;
      } else {
        d.losses++; fails++;
        // Two losses in a row: replay the best cleared stage three times for repeat rewards, then try again.
        if (fails >= 2 && p.hc > 0) { for (let i = 0; i < 3 && t < HOURS * 3600; i++) { grant(D.stages[p.hc - 1].repeatRewards); t += lastWinTime + OVERHEAD; d.farm++; } }
        if (fails >= 8) { d.stuck = { stage: s, level: T.teamLevel, short: Object.assign({}, p.short) }; break; }
      }
    }
    // End of the session: daily quests, chest, five paid arena wins and the arena shop.
    if (open("quests")) {
      const q = 2 + open("afk") + open("monsters") + open("arena");
      add("coins", q * scaled("coins", .3, 40)); add("catXp", q * scaled("catXp", .3, 10));
      add("coins", scaled("coins", 3, 800)); add("spiritDust", scaled("spiritDust", 3, 200)); add("gem", 20); add("summonScroll", 1);
    }
    if (open("arena")) { const r = D.stages[p.hc - 1].repeatRewards; add("coins", 15 * r.coins); add("spiritDust", 15 * r.spiritDust); add("soulEssence", 60); add("forgeStone", 5); }
    const T = loadout(upgrade());
    Object.assign(d, { from: start, to: p.hc, hours: t / 3600, level: T.teamLevel, floors: floors(), squad: T.squad.filter(Boolean).length, cats: p.cats.length, acc: p.acc, tur: p.tur[0].level + "/" + p.tur[0].stars + "★", skill: T.skillLevel, short: Object.assign({}, p.short), wallet: Object.assign({}, p.w) });
    days.push(d);
    if (log) console.log(`  ngày ${day}: ải ${lp(d.from + 1, 3)}-${lp(d.to, 3)} (${lp(d.to - d.from, 3)} ải, ${d.hours.toFixed(1)} giờ) | thua ${lp(d.losses, 3)}, cày lại ${lp(d.farm, 3)} | cấp đội ${lp(d.level, 2)} (cần ${lp(Math.round(1 + .25 * d.to), 2)}) | ${d.floors} tầng, ${d.squad} bộ binh, ${d.cats} mèo | pháo ${d.tur} | kỹ năng ${d.skill} | thiếu: ${Object.keys(d.short).join(", ") || "-"}${d.stuck ? " | KẸT ở ải " + d.stuck.stage : ""}`);
  }
  return days;
}

console.log(`Người chơi ${HOURS} giờ/ngày, nhận treo máy ${COLLECTS} lần/ngày, ${SEEDS} lượt (khác vận may gacha và trận đấu)`);
const reach = [];
for (let seed = 1; seed <= SEEDS; seed++) { console.log(` Lượt ${seed}`); const days = play(seed, true); reach.push(days); }
console.log("\nẢi đạt được sau ngày 1 / 2 / 3 / 4: " + reach.map(d => [0, 1, 2, 3].map(i => d[i] ? d[i].to : N).join(" / ")).join("   |   "));
const done = reach.map(d => { const i = d.findIndex(x => x.to >= N); return i < 0 ? "chưa xong sau " + d.length + " ngày (ải " + d[d.length - 1].to + ")" : "ngày " + (i + 1); });
console.log("Xong 300 ải: " + done.join("   |   "));
