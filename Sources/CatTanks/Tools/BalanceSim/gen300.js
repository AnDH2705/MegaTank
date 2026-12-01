// Builds the 300-stage campaign into catalog.json and balances it for "300 stages in ~4 days at 2-3 h/day".
//   node gen300.js          dry run: tune, print the report, write nothing
//   node gen300.js --write  also rewrite stages/unlocks/idle in Assets/CatTanks/Resources/Data/catalog.json
//   --rewards   keep the difficulty already in catalog.json and only recompute rewards (seconds instead of minutes)
//   --quick     skip the per-stage verification table
//   env SHARE / IDLE override REWARD_SHARE / IDLE_STAGE_REWARDS_PER_HOUR; env OUT=<file> writes there instead
// After changing rewards, check the pace with journey.js (a simulated player), not only with the table below.
// Method: every stage is tuned in the battle.js sim so that a team at the target level for that stage
// wins with a set share of fortress HP left; first-clear rewards are then sized from what it costs to
// reach the next stages' target level. Costs mirror Profile.cs / BarracksUI.cs / BarracksSectionsUI.cs.
"use strict";
const fs = require("fs"), path = require("path");
const { Battle, loadCatalog, catStats, skillAI } = require("./battle.js");
const FILE = path.join(__dirname, "../../Assets/CatTanks/Resources/Data/catalog.json");
const D = loadCatalog(FILE), WRITE = process.argv.includes("--write"), REWARDS_ONLY = process.argv.includes("--rewards"), QUICK = process.argv.includes("--quick");
const FLAGS = Object.assign({}, require("./proposal.js").FLAGS, { fortressTakesHits: true, revive: 0, specialty: D.balance.cats.specialtyBonus, healPct: D.S.heal.healPct, dotScale: D.balance.combat.dotScale, antiAir: D.balance.combat.antiAir, captureDaze: D.balance.monsters.capture.dazeSeconds });
const START_ENERGY = Math.round(600 * D.balance.loadoutEnergy.startFrac);
const lp = (s, n) => String(s).padStart(n), f0 = x => Math.round(x).toLocaleString("en-US");

// ---------------- design knobs ----------------
const STAGES = 300, PER_ZONE = 15, BOSS_EVERY = 5;
const targetLevel = s => Math.max(1, Math.round(1 + .25 * (s - 1)));           // L1 at stage 1 -> L76 at stage 300
const accountXp = s => Math.round(20 + 1.3 * s);                                // first-clear account XP
// Battles are close to all-or-nothing around a level threshold, so each stage is tuned by where that threshold sits:
// a team at CLIFF x target level wins about half its fights, which makes an on-target team win reliably.
const CLIFF = s => s % BOSS_EVERY === 0 ? .9 : .85;
const EASY_UNTIL = 12;                                                           // first stages: tuned by fortress HP left instead
const wantHp = s => s <= 1 ? .95 : s <= 4 ? .8 : s % BOSS_EVERY === 0 ? .5 : .68;
// Share of the upgrade cost that first-clear rewards pay. A team needs roughly two thirds of the full cost to stay
// above the win threshold, so a share below that makes the player lean on idle, quest and arena income: that is
// what stops a long session and brings the player back the next day.
const REWARD_SHARE = +process.env.SHARE || .6;   // .6: journey.js finishes stage 300 on day 4 at 2, 2.5 and 3 h/day
const IDLE_STAGE_REWARDS_PER_HOUR = +process.env.IDLE || 1; // one hour idle = this many first-clear rewards of the highest cleared stage
const REPEAT_SHARE = .15;
// The four skills the tuning team uses (heal, barrage, shield, freeze) stay early; the six alternatives are spread
// over the campaign so there is something new to try in every part of it. All by stages cleared.
const SKILL_UNLOCKS = { shield: 2, freeze: 5, rally: 15, drone: 30, orbital: 60, decoy: 100, magnet: 150, kamikaze: 210 };
const UNLOCKS = { afk: 1, book: 1, monsters: 2, skills: 3, quests: 5, town: 5, summon: 5, shop: 8, fortress: 10, arena: 20, presets: 25, nexus: 30, classic: 50 };

// ---------------- templates from the original 20 stages ----------------
// The zone list is stored in balance.campaign.zones on the first run, so re-running works after stages were replaced.
const zones = D.balance.campaign.zones || D.stages.slice(0, 20).map(st => ({ name: st.name, types: st.waves[0].types.filter(t => t !== "beast-8") }));
if (zones.length !== 20) throw new Error("expected 20 zone templates");
const oldGear = { 6: "gun-1", 9: "gear-helm", 12: "gear-chest", 18: "gear-boots", 21: "gun-4" };
const oldModule = { 6: "pack-0", 9: "pack-1", 12: "pack-2", 15: "pack-4", 18: "pack-6", 21: "pack-19" };
// Past the original 21 stages: one piece of gear every 10 stages (33, 43, ... 293), cycling helm / chest / boots / gun,
// with rarity rising every 60 stages; and the 14 remaining birds spread from stage 33 to 269, strongest last.
const GEAR_RARITY = s => ["COMMON", "RARE", "ELITE", "LEGENDARY", "MYTHIC"][Math.min(4, Math.floor(s / 60))];
const gearAt = s => { if (oldGear[s]) return oldGear[s]; if (s < 33 || s % 10 !== 3) return null; const n = (s - 33) / 10; return n % 4 === 3 ? "gun-" + ((n - 3) / 4 * 3 + 2) % 10 : ["gear-helm", "gear-chest", "gear-boots"][n % 4]; };
const NEW_MODULES = { 33: "pack-3", 51: "pack-5", 69: "pack-7", 87: "pack-8", 104: "pack-9", 122: "pack-10", 141: "pack-14", 159: "pack-15", 177: "pack-11", 196: "pack-16", 214: "pack-18", 232: "pack-17", 251: "pack-12", 269: "pack-13" };
const moduleAt = s => oldModule[s] || NEW_MODULES[s] || null;
const RELIC_EVERY = 10, RELIC_STONES = 10;   // relic stones: first clear of every second boss (the only steady source)

// ---------------- costs ----------------
const sum = (L, f) => { let t = 0; for (let l = 1; l < L; l++) t += Math.floor(f(l)); return t; };
const memo = f => { const m = new Map(); return L => { if (!m.has(L)) m.set(L, f(L)); return m.get(L); }; };
const catCoins = memo(L => sum(L, l => 80 * Math.pow(l, 1.45))), catXp = memo(L => sum(L, l => 25 * Math.pow(l, 1.22)));
const turCoins = memo(L => sum(L, l => 60 * Math.pow(l, 1.4))), turDust = memo(L => sum(L, l => 30 * Math.pow(l, 1.3)));
const hpCoins = memo(L => sum(L, l => 400 * Math.pow(l, 1.4)));
const starsFor = L => Math.max(0, Math.min(5, Math.ceil((L - 40) / 8)));       // turret level cap is 40 + 8 per star
const starCoins = n => { let t = 0; for (let i = 0; i < n; i++) t += 200 * (i + 1); return t; };
const accLevelAt = (() => { const lv = [1]; let xp = 0, l = 1; for (let s = 1; s <= STAGES + 20; s++) { xp += accountXp(s); while (xp >= 15 + l * 4) { xp -= 15 + l * 4; l++; } lv[s] = l; } return s => lv[Math.max(0, Math.min(lv.length - 1, s))]; })();
const floorsAt = a => Math.min(5, 1 + Math.floor(a / 20)), squadAt = a => 2 + (a >= 8) + (a >= 15) + (a >= 25);
const TIERS = Object.keys(D.balance.ascension.levelCaps);
const tierFor = (L, base) => TIERS[Math.max(base, TIERS.findIndex(t => D.balance.ascension.levelCaps[t] >= L))];

// The roster a player is expected to field before stage s (account level from stages already cleared).
function setup(s) {
  const a = accLevelAt(s - 1), fl = floorsAt(a), sq = squadAt(a), L = targetLevel(s), tl = Math.min(L, 80);
  const skills = ["heal", "barrage"].concat(s > 2 ? ["shield"] : []).concat(s > 5 ? ["freeze"] : []);
  return { a, fl, sq, L, tl, hp: Math.max(1, Math.round(L / 3)), stars: starsFor(L), skills, skillLevel: Math.min(8, 1 + Math.floor(s / 40)) };
}
function team(u, L = u.L) {
  const cat = (id, base) => ({ id, level: Math.max(1, L), tier: tierFor(L, base) }), tl = Math.max(1, Math.min(L, 80));
  const ops = [cat("cat-0", 1), cat("cat-3", 0), cat("cat-8", 0), cat("cat-6", 0), cat("cat-7", 0)];
  const turrets = ["turret-0", "turret-6", "turret-4", "turret-2", "turret-7"];
  const sq = [cat("cat-1", 0), cat("cat-2", 1), cat("cat-4", 1), cat("cat-5", 0), cat("cat-9", 0)];
  return { floors: Array.from({ length: u.fl }, (_, i) => ({ turret: turrets[i], turretLevel: tl, stars: starsFor(L), cat: ops[i], modules: [] })), squad: sq, squadCount: u.sq, skills: u.skills, hpLevel: Math.max(1, Math.round(L / 3)), skillLevel: u.skillLevel };
}
function cost(s, L) {
  // Once Cộng hưởng is open the player levels five anchors only; the other fielded cats borrow their level for free.
  const u = setup(s), cats = s > UNLOCKS.nexus ? Math.min(5, u.fl + u.sq) : u.fl + u.sq; L = L || u.L; const tl = Math.min(L, 80);
  return { coins: cats * catCoins(L) + u.fl * (turCoins(tl) + starCoins(starsFor(L))) + hpCoins(Math.max(1, Math.round(L / 3))), catXp: cats * catXp(L), spiritDust: u.fl * turDust(tl) };
}
// Highest uniform level the wallet pays for with the roster of stage s.
function affordable(s, w) { let L = 1; while (L < 240) { const c = cost(s, L + 1); if (c.coins > w.coins || c.catXp > w.catXp || c.spiritDust > w.spiritDust) break; L++; } return L; }
function power(u) {
  const T = team(u); let p = 0;
  for (const c of T.floors.map(f => f.cat).concat(T.squad.slice(0, u.sq))) { const st = catStats(D, c, "", FLAGS); p += st.maxHp * .15 + st.atk * 1.6 + st.def * 1.2 + st.speed * 2; }
  return p;
}

// ---------------- stage skeleton ----------------
function skeleton(s) {
  const z = Math.ceil(s / PER_ZONE), zone = zones[z - 1], boss = s % BOSS_EVERY === 0;
  const count = 24 + Math.round(6 * (s - 1) / (STAGES - 1)), b1 = Math.round(count * .26), b2 = Math.round(count * .33);
  const after = boss ? [0, 18, 40] : [0, 14, 30];
  const name = `${zone.name} ${(s - 1) % PER_ZONE + 1}`;
  return {
    id: "stage-" + s, index: s, art: z, name, boss, recommendedPower: 0, fortressHpMult: 1,
    waves: [{ name, types: boss ? zone.types.concat("beast-8") : zone.types.slice(), boss, count,
      bursts: [{ after: after[0], count: b1, spacing: .9 }, { after: after[1], count: b2, spacing: .55 }, { after: after[2], count: count - b1 - b2, spacing: .28 }],
      enemyHpMult: 1, enemyAtkMult: 2, bossHpMult: .0625, enemySpeedMult: D.balance.campaign.speedMult }],
  };
}
// Later stages lean on enemy damage rather than enemy HP, so fights stay short instead of turning into long grinds.
const setK = (st, k) => { const w = st.waves[0]; w.enemyHpMult = +k.toFixed(4); w.enemyAtkMult = +(2 * k * (1 + st.index / 400)).toFixed(4); w.bossHpMult = +(k / 16).toFixed(4); };
function fight(stages, s, T, n, seed0 = 7919) {
  const save = D.stages; D.stages = stages; let w = 0, hp = 0, t = 0;
  for (let k = 1; k <= n; k++) { const b = new Battle(D, T, { flags: FLAGS, energy: START_ENERGY, skillLevel: T.skillLevel, stage: s, seed: k * seed0, ai: skillAI({}) }).run(240); if (b.state === "Won") { w++; hp += b.hp / b.maxHp; } t += b.time; }
  D.stages = save; return { w: w / n, hp: w ? hp / w : 0, t: t / n };
}

// ---------------- 1. tune difficulty ----------------
const stages = Array.from({ length: STAGES }, (_, i) => skeleton(i + 1)), K = [];
// The search takes several minutes; K_CACHE=<file> stores the tuned multipliers so a --write run can reuse a dry run.
const CACHE = process.env.K_CACHE, cached = CACHE && fs.existsSync(CACHE) ? JSON.parse(fs.readFileSync(CACHE, "utf8")) : null;
if (cached) cached.forEach((k, s) => { K[s] = k; });
if (REWARDS_ONLY) { if (D.stages.length !== STAGES) throw new Error("--rewards needs a catalog that already has " + STAGES + " stages"); D.stages.forEach((st, i) => Object.assign(stages[i].waves[0], { enemyHpMult: st.waves[0].enemyHpMult, enemyAtkMult: st.waves[0].enemyAtkMult, bossHpMult: st.waves[0].bossHpMult })); }
for (let s = 1; s <= STAGES && !cached && !REWARDS_ONLY; s++) {
  const u = setup(s), easy = s <= EASY_UNTIL, T = easy ? team(u) : team(u, Math.max(1, Math.floor(u.L * CLIFF(s))));
  // Search near the previous stage's answer; the first stage searches the whole range.
  let lo = s === 1 ? .05 : K[s - 1] / 3, hi = s === 1 ? 50 : K[s - 1] * 3, k = 1;
  for (let i = 0; i < (s === 1 ? 12 : 8); i++) { k = Math.sqrt(lo * hi); setK(stages[s - 1], k); const r = fight(stages, s, T, 12); if (easy ? r.w * r.hp > wantHp(s) : r.w > .5) lo = k; else hi = k; }
  K[s] = Math.sqrt(lo * hi);
  if (s % 50 === 0) console.error("tuned " + s);
}
if (CACHE && !cached) fs.writeFileSync(CACHE, JSON.stringify(K));
// Smooth the noise of the search: average in log space over neighbours of the same kind inside the zone.
for (let s = 1; s <= STAGES && !REWARDS_ONLY; s++) {
  const same = t => t >= 1 && t <= STAGES && Math.ceil(t / PER_ZONE) === Math.ceil(s / PER_ZONE) && (t % BOSS_EVERY === 0) === (s % BOSS_EVERY === 0);
  const near = [s - 2, s - 1, s, s + 1, s + 2].concat(s % BOSS_EVERY === 0 ? [s - 5, s + 5] : []).filter(same);
  setK(stages[s - 1], Math.exp(near.reduce((a, t) => a + Math.log(K[t]), 0) / near.length));
}

// Safety pass: wherever an on-target team still wins fewer than 8 in 10 (checked on fresh seeds), ease the stage in 8% steps.
for (let s = 1; s <= STAGES && !REWARDS_ONLY; s++) {
  const u = setup(s), T = team(u), w = stages[s - 1].waves[0];
  for (let i = 0; i < 10 && fight(stages, s, T, 10, 15485863).w < .8; i++) setK(stages[s - 1], w.enemyHpMult * .92);
}

// ---------------- 2. rewards ----------------
const nice = v => { const step = v < 1000 ? 10 : v < 10000 ? 50 : v < 100000 ? 100 : 1000; return Math.max(step, Math.round(v / step) * step); };
// Base reward per stage = the stage's share of what the next levels cost. That cost jumps when a floor or squad slot
// opens, which used to make a later boss pay less than an earlier one. Pooling neighbours wherever the curve would
// drop (isotonic regression) keeps the total the same and makes rewards never go down.
const base = {};
for (const k of ["coins", "catXp", "spiritDust"]) {
  const blocks = [];
  for (let s = 1; s <= STAGES; s++) {
    const a = Math.max(1, s - 4), b = s + 6, floor = { coins: 100 + 30 * s, catXp: 20 + 5 * s, spiritDust: 30 + 8 * s };
    blocks.push({ sum: Math.max(floor[k], REWARD_SHARE * (cost(b)[k] - cost(a)[k]) / (b - a)), n: 1 });
    while (blocks.length > 1 && blocks[blocks.length - 2].sum / blocks[blocks.length - 2].n > blocks[blocks.length - 1].sum / blocks[blocks.length - 1].n) { const last = blocks.pop(), prev = blocks[blocks.length - 1]; prev.sum += last.sum; prev.n += last.n; }
  }
  base[k] = [0]; for (const bl of blocks) for (let i = 0; i < bl.n; i++) base[k].push(bl.sum / bl.n);
}
for (let s = 1; s <= STAGES; s++) {
  const boss = s % BOSS_EVERY === 0, weight = boss ? 2 : .75, first = { }, repeat = {};
  for (const k of ["coins", "catXp", "spiritDust"]) { first[k] = nice(base[k][s] * weight); repeat[k] = nice(first[k] * REPEAT_SHARE); }
  first.accountXp = accountXp(s); repeat.accountXp = Math.round(accountXp(s) * .3);
  if (boss) { Object.assign(first, { gem: 20, summonScroll: 1, skillCore: 2, soulEssence: 15, forgeStone: 5 }); repeat.skillCore = 1; }
  if (s % RELIC_EVERY === 0) first.relicStone = RELIC_STONES;
  const st = stages[s - 1]; st.firstClearRewards = first; st.repeatRewards = repeat;
  delete st.gearReward; delete st.gearRarity; delete st.moduleReward;
  if (gearAt(s)) { st.gearReward = gearAt(s); st.gearRarity = GEAR_RARITY(s); } if (moduleAt(s)) st.moduleReward = moduleAt(s);
  st.recommendedPower = Math.round(power(setup(s)) * .9 / 10) * 10;
}

// ---------------- 3. verify ----------------
console.log("ải    vùng cấpTK tầng bộbinh cấp | hệ số HP quái | đúng cấp: thắng  HP  giây | thiếu 15% cấp: thắng | thưởng lần đầu (xu / catXp / bụi)");
let time = 0, onWin = 0, lowWin = 0; const worst = [];
for (let s = 1; s <= STAGES && !QUICK; s++) {
  const u = setup(s), r = fight(stages, s, team(u), 10, 104729), low = fight(stages, s, team(u, Math.floor(u.L * .85) - (u.L < 8 ? 1 : 0)), 10, 104729), st = stages[s - 1];
  time += r.t; onWin += r.w; lowWin += low.w; if (r.w < .7) worst.push(s);
  if (s <= 12 || s % 10 === 0 || s % 15 === 1)
    console.log(`${lp(s, 3)}${st.boss ? "B" : " "} ${lp(st.art, 5)} ${lp(u.a, 5)} ${lp(u.fl, 4)} ${lp(u.sq, 6)} ${lp("L" + u.L, 4)} | ${lp(st.waves[0].enemyHpMult.toFixed(2), 13)} | ${lp(Math.round(r.w * 10), 12)}/10 ${lp(Math.round(r.hp * 100), 3)}% ${lp(Math.round(r.t), 4)} | ${lp(Math.round(low.w * 10), 17)}/10 | ${f0(st.firstClearRewards.coins)} / ${f0(st.firstClearRewards.catXp)} / ${f0(st.firstClearRewards.spiritDust)}`);
}
if (!QUICK) console.log(`\nĐội đúng cấp: thắng trung bình ${(onWin / STAGES * 100).toFixed(0)}% số trận; đội thiếu 15% cấp: ${(lowWin / STAGES * 100).toFixed(0)}%.`);
if (!QUICK) console.log(`Ải mà đội đúng cấp thắng dưới 7/10: ${worst.length ? worst.join(", ") : "không có"}`);
if (!QUICK) console.log(`Tổng thời gian trận nếu thắng ngay cả 300 ải: ${(time / 3600).toFixed(1)} giờ (trung bình ${Math.round(time / STAGES)} giây/ải).`);

// Pacing: play perDay stages a day and collect idleHours of idle income each day. Reports how far the
// affordable level falls below the target; staying above the cliff ratio means the player is not blocked.
{
  const total = k => stages.reduce((a, st) => a + st.firstClearRewards[k], 0), end = cost(STAGES);
  console.log("Tổng thưởng lần đầu / chi phí đội ở ải 300: xu " + (total("coins") / end.coins * 100).toFixed(0) + "%, catXp " + (total("catXp") / end.catXp * 100).toFixed(0) + "%, bụi " + (total("spiritDust") / end.spiritDust * 100).toFixed(0) + "%.");
  for (const [label, perDay, idleHours] of [["chơi liền không nghỉ, không treo máy", STAGES, 0], ["75 ải/ngày, nhận 12 giờ treo máy", 75, 12], ["75 ải/ngày, nhận 21 giờ treo máy", 75, 21]]) {
    const w = Object.assign({}, D.balance.startingWallet); let worst = 9, at = 0, blocked = 0;
    for (let s = 1; s <= STAGES; s++) {
      const ratio = affordable(s, w) / targetLevel(s);
      if (s > EASY_UNTIL && ratio < worst) { worst = ratio; at = s; }
      if (s > EASY_UNTIL && ratio < CLIFF(s)) blocked++;
      for (const k of ["coins", "catXp", "spiritDust"]) w[k] += stages[s - 1].firstClearRewards[k];
      if (s % perDay === 0) for (const k of ["coins", "catXp", "spiritDust"]) { let avg = 0; for (let i = s - 4; i <= s; i++) avg += stages[i - 1].firstClearRewards[k] / 5; w[k] += avg * IDLE_STAGE_REWARDS_PER_HOUR * idleHours; }
    }
    console.log("Nhịp " + label + ": cấp mua được thấp nhất = " + (worst * 100).toFixed(0) + "% cấp mục tiêu (ở ải " + at + "); số ải rơi dưới ngưỡng thắng: " + blocked);
  }
}

// ---------------- 4. write ----------------
if (WRITE) {
  const raw = JSON.parse(fs.readFileSync(FILE, "utf8"));
  raw.stages = stages;
  raw.balance.campaign.zones = zones;
  Object.assign(raw.balance.unlocks, UNLOCKS);
  raw.balance.idle.stageRewardsPerHour = IDLE_STAGE_REWARDS_PER_HOUR;
  for (const sk of raw.skills) if (SKILL_UNLOCKS[sk.id]) sk.unlock = { stage: SKILL_UNLOCKS[sk.id] };
  fs.writeFileSync(process.env.OUT || FILE, JSON.stringify(raw, null, 2).replace(/\n/g, "\r\n") + "\r\n");
  console.log("\nĐã ghi " + STAGES + " ải vào " + (process.env.OUT || "catalog.json"));
} else console.log("\n(chạy thử, chưa ghi; thêm --write để ghi vào catalog.json)");
