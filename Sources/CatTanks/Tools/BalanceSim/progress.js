// Progression audit: what a real player can afford at each stage vs. what the stage needs.
// Usage: node progress.js [catalogPath]
// Mirrors the costs/incomes in Profile.cs, BarracksUI.cs, BarracksSectionsUI.cs (keep in sync by hand).
"use strict";
const { Battle, loadCatalog, skillAI } = require("./battle.js");
const D = loadCatalog(process.argv[2]);
const FLAGS = Object.assign({}, require("./proposal.js").FLAGS, { fortressTakesHits: true, revive: 0, specialty: D.balance.cats.specialtyBonus, healPct: D.S.heal.healPct, dotScale: D.balance.combat.dotScale, antiAir: D.balance.combat.antiAir, captureDaze: D.balance.monsters.capture.dazeSeconds });
const START_ENERGY = Math.round(600 * D.balance.loadoutEnergy.startFrac);
const lp = (s, n) => String(s).padStart(n), f0 = x => Math.round(x).toLocaleString("en-US");

// ---- costs (cumulative from level 1 to L) ----
const sum = (L, f) => { let t = 0; for (let l = 1; l < L; l++) t += Math.floor(f(l)); return t; };
const catCoins = L => sum(L, l => 80 * Math.pow(l, 1.45)), catXp = L => sum(L, l => 25 * Math.pow(l, 1.22));
const turCoins = L => sum(L, l => 60 * Math.pow(l, 1.4)), turDust = L => sum(L, l => 30 * Math.pow(l, 1.3));
const hpCoins = L => sum(L, l => 400 * Math.pow(l, 1.4));
const xpToLevel = L => { let t = 0; for (let l = 1; l < L; l++) t += 15 + l * 4; return t; };
const accountLevel = xp => { let l = 1; while (xp >= 15 + l * 4) { xp -= 15 + l * 4; l++; } return l; };

// ---- income ----
const idlePerHour = cleared => { const m = cleared === 0 ? .5 : 1, st = Math.max(1, cleared) - 1; return { coins: 7 * Math.pow(1.065, st) * 60 * m, catXp: 5 * Math.pow(1.055, st) * 60 * m, spiritDust: 2.6 * Math.pow(1.06, st) * 60 * m }; };
const start = D.balance.startingWallet;

// What the lab's "expected" curve assumes at stage s.
const expLevel = s => Math.max(1, Math.round(1 + 1.5 * (s - 1)));
const floorsAt = acc => Math.min(5, 1 + Math.floor(acc / 20)), squadAt = acc => 2 + (acc >= 8) + (acc >= 15) + (acc >= 25);

function team(L, floors, squadN, hpLevel, skills, skillLevel) {
  const ops = [{ id: "cat-0", level: L, tier: "VETERAN" }, { id: "cat-3", level: L, tier: "RECRUIT" }, { id: "cat-8", level: L, tier: "RECRUIT" }, { id: "cat-6", level: L, tier: "RECRUIT" }, { id: "cat-7", level: L, tier: "RECRUIT" }];
  const turrets = ["turret-0", "turret-6", "turret-4", "turret-2", "turret-7"];
  const sq = [{ id: "cat-1", level: L, tier: "RECRUIT" }, { id: "cat-2", level: L, tier: "VETERAN" }, { id: "cat-4", level: L, tier: "VETERAN" }, { id: "cat-5", level: L, tier: "RECRUIT" }, { id: "cat-9", level: L, tier: "RECRUIT" }];
  return { floors: Array.from({ length: floors }, (_, i) => ({ turret: turrets[i], turretLevel: L, cat: ops[i], modules: [] })), squad: sq, squadCount: squadN, skills, hpLevel, skillLevel };
}
function fight(s, T, n = 10) {
  let w = 0, hp = 0, t = 0;
  for (let k = 1; k <= n; k++) { const b = new Battle(D, T, { flags: FLAGS, energy: START_ENERGY, skillLevel: T.skillLevel, stage: s, seed: k * 7919, ai: skillAI({}) }).run(240); if (b.state === "Won") { w++; hp += b.hp / b.maxHp; } t += b.time; }
  return { w, hp: w ? hp / w : 0, t: t / n };
}
// Highest uniform level affordable for `cats` cats + `floors` turrets (+ fortress armour at L/3).
function afford(wallet, cats, floors) {
  let L = 1;
  for (; L < 240; L++) {
    const n = L + 1, coins = cats * catCoins(n) + floors * turCoins(n) + hpCoins(Math.max(1, Math.round(n / 3)));
    if (coins > wallet.coins || cats * catXp(n) > wallet.catXp || floors * turDust(n) > wallet.spiritDust) break;
  }
  return L;
}
function bottleneck(wallet, cats, floors, L) {
  const n = L + 1, r = { coins: (cats * catCoins(n) + floors * turCoins(n) + hpCoins(Math.max(1, Math.round(n / 3)))) / Math.max(1, wallet.coins), catXp: cats * catXp(n) / Math.max(1, wallet.catXp), dust: floors * turDust(n) / Math.max(1, wallet.spiritDust) };
  return Object.entries(r).sort((a, b) => b[1] - a[1])[0][0];
}

console.log("### 1. Chi phí để đạt mức 'tiến độ dự kiến' so với thưởng vượt ải lần đầu");
console.log("ải  cấpTK tầng bộbinh | cấp dự kiến | cần catXp   có catXp(thưởng) | cần xu     có xu(thưởng) | giờ treo để đủ catXp");
{
  let w = { coins: start.coins, catXp: start.catXp, spiritDust: start.spiritDust }, acc = 0;
  for (let s = 1; s <= 20; s++) {
    const aLv = accountLevel(acc), fl = floorsAt(aLv), sq = squadAt(aLv), cats = fl + sq, L = expLevel(s);
    const needXp = cats * catXp(L), needCoins = cats * catCoins(L) + fl * turCoins(L) + hpCoins(Math.max(1, Math.round(L / 3)));
    const hours = Math.max(0, needXp - w.catXp) / idlePerHour(s - 1).catXp;
    console.log(`${lp(s, 2)}${D.stages[s - 1].boss ? "B" : " "} ${lp(aLv, 5)} ${lp(fl, 4)} ${lp(sq, 6)} | ${lp("L" + L, 11)} | ${lp(f0(needXp), 9)} ${lp(f0(w.catXp), 16)} | ${lp(f0(needCoins), 9)} ${lp(f0(w.coins), 13)} | ${lp(hours.toFixed(1), 8)}`);
    const r = D.stages[s - 1].firstClearRewards; w.coins += r.coins || 0; w.catXp += r.catXp || 0; w.spiritDust += r.spiritDust || 0; acc += r.accountXp || 0;
  }
}

// Scenario: hours of idle income collected between stages (plus first-clear rewards). Spending: uniform levels.
function scenario(name, hoursPerStage, farmPerStage = 0) {
  console.log(`\n### ${name}`);
  console.log("ải   cấp dự kiến | cấp mua được  nghẽn ở  | thắng  HP còn  thời gian | tổng giờ đã qua");
  let w = { coins: start.coins, catXp: start.catXp, spiritDust: start.spiritDust }, acc = 0, hours = 0, wall = null;
  for (let s = 1; s <= 20; s++) {
    const aLv = accountLevel(acc), fl = floorsAt(aLv), sq = squadAt(aLv), cats = fl + sq;
    const L = afford(w, cats, fl), skills = ["heal", "barrage"].concat(s > 2 ? ["shield"] : []).concat(s > 5 ? ["freeze"] : []).slice(0, 4);
    const T = team(L, fl, sq, Math.max(1, Math.round(L / 3)), skills, Math.max(1, Math.round(s / 5)));
    const r = fight(s, T);
    console.log(`${lp(s, 2)}${D.stages[s - 1].boss ? "B" : " "} ${lp("L" + expLevel(s), 12)} | ${lp("L" + L, 12)} ${lp(bottleneck(w, cats, fl, L), 8)} | ${lp(r.w, 3)}/10 ${lp(Math.round(r.hp * 100), 5)}% ${lp(Math.round(r.t), 7)}s | ${lp(hours.toFixed(1), 8)}`);
    if (r.w < 5 && wall == null) wall = s;
    const fc = D.stages[s - 1].firstClearRewards, rp = D.stages[s - 1].repeatRewards, idle = idlePerHour(s);
    for (const k of ["coins", "catXp", "spiritDust"]) w[k] += (fc[k] || 0) + idle[k] * hoursPerStage + (rp[k] || 0) * farmPerStage;
    acc += (fc.accountXp || 0) + (rp.accountXp || 0) * farmPerStage; hours += hoursPerStage;
  }
  console.log(wall ? `=> thắng dưới 50% từ ải ${wall}` : "=> thắng mọi ải");
}
scenario("2. Chơi liền một mạch (4 phút mỗi ải, không chờ, không cày lại)", 4 / 60);
scenario("3. Chơi liền + cày lại mỗi ải 5 lần", 14 / 60, 5);
scenario("4. Mỗi ải cách nhau 2 giờ treo máy", 2);
scenario("5. Mỗi ải cách nhau 12 giờ treo máy (đầy rương)", 12);

console.log("\n### 6. Giờ treo máy cần để đủ catXp nâng 1 mèo thêm 1 cấp (ở tiến độ ải tương ứng)");
for (const [s, L] of [[3, 4], [5, 7], [10, 15], [15, 22], [20, 30], [20, 40], [20, 60]])
  console.log(`ải ${lp(s, 2)}  L${L}→L${L + 1}: ${lp(f0(25 * Math.pow(L, 1.22)), 6)} catXp, ${lp(f0(80 * Math.pow(L, 1.45)), 7)} xu  = ${(25 * Math.pow(L, 1.22) / idlePerHour(s).catXp).toFixed(2)} giờ treo (catXp), ${(80 * Math.pow(L, 1.45) / idlePerHour(s).coins).toFixed(2)} giờ (xu)`);

// Lowest uniform level that wins a stage 8/10, and what that level costs in idle time.
console.log("\n### 7. Cấp thấp nhất để thắng 8/10 và thời gian treo máy để mua được cấp đó (thưởng vượt ải + treo máy, không cày)");
console.log("ải   cấp cần | catXp cần   xu cần     | giờ treo cộng dồn (nghẽn) | HP còn khi vừa đủ cấp");
{
  let w = { coins: start.coins, catXp: start.catXp, spiritDust: start.spiritDust }, acc = 0, hours = 0, prev = 1;
  for (let s = 1; s <= 20; s++) {
    const aLv = accountLevel(acc), fl = floorsAt(aLv), sq = squadAt(aLv), cats = fl + sq;
    const skills = ["heal", "barrage"].concat(s > 2 ? ["shield"] : []).concat(s > 5 ? ["freeze"] : []).slice(0, 4);
    const mk = L => team(L, fl, sq, Math.max(1, Math.round(L / 3)), skills, Math.max(1, Math.round(s / 5)));
    let L = prev, r = fight(s, mk(L));
    while (r.w < 8 && L < 60) { L++; r = fight(s, mk(L)); }
    prev = L;
    const needXp = cats * catXp(L), needCoins = cats * catCoins(L) + fl * turCoins(L) + hpCoins(Math.max(1, Math.round(L / 3)));
    const idle = idlePerHour(Math.max(0, s - 1));
    const hXp = Math.max(0, needXp - w.catXp) / idle.catXp, hCo = Math.max(0, needCoins - w.coins) / idle.coins, wait = Math.max(hXp, hCo);
    for (const k of ["coins", "catXp", "spiritDust"]) w[k] += idle[k] * wait;
    hours += wait;
    console.log(`${lp(s, 2)}${D.stages[s - 1].boss ? "B" : " "} ${lp("L" + L, 8)} | ${lp(f0(needXp), 9)} ${lp(f0(needCoins), 10)} | ${lp(hours.toFixed(1), 10)} giờ (${hCo > hXp ? "xu" : "catXp"}) | ${lp(Math.round(r.hp * 100), 4)}%  ${r.w}/10`);
    const fc = D.stages[s - 1].firstClearRewards; for (const k of ["coins", "catXp", "spiritDust"]) w[k] += fc[k] || 0; acc += fc.accountXp || 0;
  }
}
console.log("\n### 8. Nguồn xu mỗi giờ (ở tiến độ ải 10)");
{
  const i = idlePerHour(10), rp = D.stages[9].repeatRewards;
  console.log(`treo máy: ${f0(i.coins)} xu, ${f0(i.catXp)} catXp`);
  console.log(`cày lại ải 10 (~90 giây/trận, 40 trận/giờ): ${f0((rp.coins || 0) * 40)} xu, ${f0((rp.catXp || 0) * 40)} catXp`);
  console.log(`đấu trường thắng liên tục (~60 giây/trận, không giới hạn lượt): ${f0(200 * 60)} xu, ${f0(80 * 60)} bụi, ${25 * 60} XP tài khoản`);
  console.log(`nhiệm vụ ngày + rương ngày: ${5 * 40 + 800} xu, ${5 * 10} catXp mỗi ngày`);
}

// ---- 9. Proposal: retune each stage to a smooth "required level" curve, then size rewards to it ----
// Nothing here is written to catalog.json; the tables are a starting point for a balance pass.
console.log("\n### 9. Phương án: chỉnh từng ải theo đường cấp mục tiêu, rồi tính thưởng theo chi phí");
{
  const target = s => Math.max(1, Math.round(1 + 1.25 * (s - 1)));
  const wantHp = s => s === 1 ? .95 : D.stages[s - 1].boss ? .5 : .68;           // HP pháo đài còn lại khi đội đúng cấp mục tiêu
  const share = s => s <= 4 ? 1 : s <= 10 ? .7 : .55;                            // phần chi phí do thưởng vượt ải lần đầu trả
  const waitH = s => s <= 4 ? 0 : s <= 10 ? 1.5 : s <= 15 ? 5 : 10;              // giờ treo máy mong muốn trước ải kế tiếp
  let acc = 0; const rows = [], orig = D.stages.map(st => st.waves.map(w => ({ h: w.enemyHpMult, a: w.enemyAtkMult })));
  const scale = (s, k) => D.stages[s - 1].waves.forEach((w, i) => { w.enemyHpMult = orig[s - 1][i].h * k; w.enemyAtkMult = orig[s - 1][i].a * k; });
  const setup = s => { const aLv = accountLevel(acc), fl = floorsAt(aLv), sq = squadAt(aLv); return { aLv, fl, sq, cats: fl + sq, skills: ["heal", "barrage"].concat(s > 2 ? ["shield"] : []).concat(s > 5 ? ["freeze"] : []).slice(0, 4) }; };
  console.log("ải   cấp mục tiêu | hệ số × hiện tại | đúng cấp: thắng HP | thiếu 3 cấp: thắng HP | thưởng lần đầu đề xuất (xu / catXp / bụi)  hiện tại | treo máy cần mỗi giờ (xu / catXp)  hiện tại");
  for (let s = 1; s <= 20; s++) {
    const u = setup(s), L = target(s), mk = l => team(Math.max(1, l), u.fl, u.sq, Math.max(1, Math.round(l / 3)), u.skills, Math.max(1, Math.round(s / 5)));
    let lo = .15, hi = 4, k = 1, r;
    for (let i = 0; i < 9; i++) { k = Math.sqrt(lo * hi); scale(s, k); r = fight(s, mk(L), 8); const hp = r.w / 8 * r.hp; if (hp > wantHp(s)) lo = k; else hi = k; }
    scale(s, k); r = fight(s, mk(L)); const low = fight(s, mk(L - 3));
    const fc = D.stages[s - 1].firstClearRewards; acc += fc.accountXp || 0;
    // Cost of going from this stage's target level to the next one's, with next stage's team size.
    const n = s < 20 ? setup(s + 1) : u, L2 = target(Math.min(20, s + 1) + (s === 20 ? 1 : 0));
    const dCoins = n.cats * catCoins(L2) + n.fl * turCoins(L2) + hpCoins(Math.max(1, Math.round(L2 / 3))) - (u.cats * catCoins(L) + u.fl * turCoins(L) + hpCoins(Math.max(1, Math.round(L / 3))));
    const dXp = n.cats * catXp(L2) - u.cats * catXp(L), dDust = n.fl * turDust(L2) - u.fl * turDust(L);
    const f = share(s), h = waitH(s), idle = idlePerHour(s);
    rows.push({ s, k });
    console.log(`${lp(s, 2)}${D.stages[s - 1].boss ? "B" : " "} ${lp("L" + L, 12)} | ${lp("×" + k.toFixed(2), 16)} | ${lp(r.w, 8)}/10 ${lp(Math.round(r.hp * 100), 3)}% | ${lp(low.w, 11)}/10 ${lp(Math.round(low.hp * 100), 3)}% | ${lp(f0(dCoins * f), 9)} / ${lp(f0(dXp * f), 7)} / ${lp(f0(dDust * f), 6)}   ${lp(fc.coins, 4)}/${lp(fc.catXp, 3)}/${lp(fc.spiritDust, 3)} | ${h ? lp(f0(dCoins * (1 - f) / h), 8) + " / " + lp(f0(dXp * (1 - f) / h), 6) : lp("—", 17)}   ${lp(f0(idle.coins), 5)}/${lp(f0(idle.catXp), 4)}`);
  }
  console.log("hệ số áp cho enemyHpMult và enemyAtkMult của ải: " + rows.map(r => r.s + ":" + r.k.toFixed(2)).join(" "));
}
