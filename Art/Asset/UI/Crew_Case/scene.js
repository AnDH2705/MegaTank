'use strict';

const canvas = document.querySelector('canvas');
const ctx = canvas.getContext('2d');
const replay = document.querySelector('button');
const statusText = document.querySelector('output');
const sprites = {};
const spriteFiles = {
  crate: 'military-case.png',
  scout: '../Avatars/cat_driver.png',
  chonk: '../Avatars/cat_melee.png',
  fragment: '../Crew/decor/hero_fragment.png'
};
const cards = [
  { art: 'scout', count: 5 },
  { art: 'chonk', count: 3 },
  { art: 'fragment', count: 8 }
];
const impact = 1.33;
const end = 3.12;
const tau = Math.PI * 2;
const clamp = x => Math.min(1, Math.max(0, x));
const out = x => 1 - (1 - clamp(x)) ** 3;
const mix = (a, b, u) => a + (b - a) * u;
function polygon(points, fill) {
  ctx.beginPath();
  points.forEach(([x, y], i) => i ? ctx.lineTo(x, y) : ctx.moveTo(x, y));
  ctx.closePath();
  ctx.fillStyle = fill;
  ctx.fill();
}
function label(value, x, y, size, color = '#fff9e9', align = 'center') {
  ctx.font = 'italic 900 ' + size + 'px Arial, sans-serif';
  ctx.textAlign = align;
  ctx.textBaseline = 'middle';
  ctx.fillStyle = color;
  ctx.fillText(value, x, y);
}
function sprite(id, x, y, w, h = w) {
  ctx.drawImage(sprites[id], x, y, w, h);
}
function glow(x, y, radius, alpha) {
  if (alpha <= 0) return;
  const fill = ctx.createRadialGradient(x, y, 0, x, y, radius);
  fill.addColorStop(0, 'rgba(255,255,232,' + alpha + ')');
  fill.addColorStop(.28, 'rgba(255,219,99,' + alpha * .77 + ')');
  fill.addColorStop(1, 'rgba(255,185,60,0)');
  ctx.fillStyle = fill;
  ctx.fillRect(x-radius, y-radius, radius*2, radius*2);
}
function backdrop(result) {
  const g = ctx.createLinearGradient(0, 0, 190, 720);
  g.addColorStop(0, '#052956'); g.addColorStop(.55, '#095b9e'); g.addColorStop(1, '#118df1');
  ctx.fillStyle = g; ctx.fillRect(0, 0, 1280, 720);
  if (!result) return;
  polygon([[0,198],[1280,105],[1280,524],[0,615]], '#104e77');
  for (let row = 0; row < 34; row++) {
    for (let col = 0; col < 18; col++) {
      const r = Math.max(0, 3.7 - col * .21 - Math.abs(row - 17) * .068);
      ctx.fillStyle = '#16456b';
      ctx.beginPath();
      ctx.arc(col*14+(row%2)*7, row*14+107, r, 0, tau);
      ctx.moveTo(1280-col*14-(row%2)*7+r, row*14+38);
      ctx.arc(1280-col*14-(row%2)*7, row*14+38, r, 0, tau);
      ctx.fill();
    }
  }
}
// The head climbs a helix from the floor. Its tail follows the same path so the
// ribbon winds up the walls instead of moving upward as a horizontal ring.
function vortex(t, front) {
  const p = clamp((t - .20) / .98);
  if (p === 0 || p === 1) return;
  ctx.save();
  ctx.globalAlpha = clamp(p * 12) * clamp((1 - p) * 8);
  if (!front) {
    const halo = ctx.createRadialGradient(640, 394, 8, 640, 394, 260);
    halo.addColorStop(0, 'rgba(100,248,255,.46)');
    halo.addColorStop(1, 'rgba(50,188,255,0)');
    ctx.fillStyle = halo;
    ctx.fillRect(380, 134, 520, 520);
    const ring = out(p / .33);
    ctx.lineWidth = 3 + 4 * (1 - p);
    ctx.strokeStyle = p < .25 ? '#ffed73' : '#a6f5ff';
    ctx.beginPath();
    ctx.ellipse(640, 501, 35 + 95 * ring, 6 + 14 * ring, 0, 0, tau);
    ctx.stroke();
  }
  for (let lane = 0; lane < 2; lane++) {
    const head = (p - lane * .11) * 1.47;
    if (head <= 0) continue;
    const tail = Math.max(0, head - .62);
    const top = [], bottom = [], edge = [];
    const fill = front ? (p < .62 ? '#78f3ff' : '#f2ffff') : '#46c7e8';
    function flush() {
      if (top.length > 1) {
        polygon(top.concat(bottom.slice().reverse()), fill);
        if (front) polygon(top.concat(edge.slice().reverse()), '#daffff');
      }
      top.length = bottom.length = edge.length = 0;
    }
    for (let j = 0; j <= 80; j++) {
      const u = j / 80;
      const h = mix(tail, head, u);
      const angle = h * tau * 1.66 + lane * Math.PI + .55;
      const depth = Math.sin(angle);
      if ((depth >= 0) !== front) { flush(); continue; }
      const radius = 128 + 25 * Math.sin(Math.PI * clamp(h)) + lane * 12;
      const x = 640 + Math.cos(angle) * radius;
      const y = 503 - 199 * h + 30 * depth - (x - 640) * .12;
      const width = (lane ? 14 : 27) * Math.sin(Math.PI * u) ** .72
        * clamp(head * 8) * (.77 + .23 * depth);
      top.push([x, y - width * .65]);
      edge.push([x, y - width * .41]);
      bottom.push([x, y + width * .35]);
    }
    flush();
  }
  ctx.restore();
}
function crateMask() {
  const size=384;
  const mask=document.createElement('canvas');
  mask.width=mask.height=size;
  const brush=mask.getContext('2d');
  const cell=sprites.crate.naturalHeight;
  brush.drawImage(sprites.crate,0,0,cell,cell,0,0,size,size);
  brush.globalCompositeOperation='source-in';
  brush.fillStyle='white'; brush.fillRect(0,0,size,size);
  return mask;
}
function impactFlash(age) {
  if (age < 0 || age > .34) return;
  const reach = out(age/.085);
  const fade = 1-out((age-.12)/.095);
  ctx.save();
  ctx.translate(640,349);
  ctx.globalAlpha = fade;
  // The broad white sectors form a single graphic flash, with blue gaps like the reference.
  const gaps = [[-.018,.19],[.88,.14],[1.98,.12],[3.06,.23],[4.24,.135],[5.08,.075]];
  ctx.fillStyle = '#fff';
  ctx.beginPath();
  for (let i=0;i<gaps.length;i++) {
    const [angle,width] = gaps[i];
    const next = gaps[(i+1)%gaps.length];
    const a=angle+width, b=next[0]-next[1]+(i===gaps.length-1 ? tau : 0);
    const outer=1100*reach, inner=(138+15*Math.cos(i))*reach;
    ctx.moveTo(Math.cos(a)*inner,Math.sin(a)*inner);
    ctx.arc(0,0,outer,a,b); ctx.lineTo(Math.cos(b)*inner,Math.sin(b)*inner);
    ctx.lineTo(0,0); ctx.closePath();
  }
  ctx.fill();
  ctx.beginPath(); ctx.arc(0,0,144*reach,0,tau); ctx.fill(); ctx.restore();
}
function revealRing(age) {
  const p=clamp((age-.11)/.32);
  if(!p || p===1) return;
  ctx.save(); ctx.translate(640,349);
  ctx.strokeStyle='#e4faff'; ctx.lineWidth=9*(1-p)+2; ctx.globalAlpha=(1-p)*.75;
  const radius=85+600*out(p);
  for(let i=0;i<2;i++){
    const start=i*Math.PI+.10;
    ctx.beginPath(); ctx.arc(0,0,radius,start,start+2.82); ctx.stroke();
  }
  ctx.restore();
}
function chest(t) {
  const age = t-impact;
  const wind = clamp((t-.35)/.93);
  const wobble = age<0 ? Math.sin(10*wind+39*wind*wind)*wind : 0;
  const vanish = clamp((age-.10)/.13);
  if (vanish===1) return;
  ctx.save();
  ctx.globalAlpha = 1-out(vanish);
  ctx.translate(640+wobble*9,430+vanish*48);
  ctx.rotate(wobble*.081);
  const entry = 1-out(t/.31);
  const scale = .82 + 1.45*entry + .035*Math.abs(wobble) - .16*vanish;
  ctx.translate(0,-55); ctx.scale(scale,scale); ctx.translate(0,55);
  ctx.fillStyle = '#072b5077';
  ctx.beginPath(); ctx.ellipse(0,68,117,11,0,0,tau); ctx.fill();
  const atlas = sprites.crate;
  const cell = atlas.naturalHeight;
  const size = 324;
  if (age<0) {
    ctx.drawImage(atlas,0,0,cell,cell,-162,-247,size,size);
    if(age<-.14){
      ctx.save(); ctx.rotate(.034); ctx.scale(1,.17); glow(-9,-47/.17,117,wind*wind*.98); ctx.restore();
    }
    // A rising white wipe catches the silhouette; the last beat holds its solid shape.
    const white=clamp((age+.39)/.22);
    if(white>0){
      ctx.save(); ctx.beginPath(); ctx.rect(-163,80-218*white,326,219*white); ctx.clip();
      ctx.drawImage(sprites.mask,-162,-247,size,size); ctx.restore();
    }
  } else {
    ctx.drawImage(atlas,cell,0,cell,cell,-162,-247,size,size);
    ctx.save(); ctx.scale(1,.44); glow(-4,-81/.44,128,.94); ctx.restore();
  }
  ctx.restore();
}
// Hero shard tiles use the full square for the portrait. Quantity sits outside the frame.
const puzzleMark = new Path2D('M1 5H8C6 0 15 -2 14 5H20V12C25 10 26 19 20 18V24H13C15 17 6 17 8 24H1V17C7 19 7 10 1 12Z');
function cardFront(card, sweepProgress) {
  const half = 93;
  ctx.save();
  ctx.fillStyle='#182037'; ctx.fillRect(-half-2,-half-2,190,191);
  ctx.fillStyle='#c49ae9'; ctx.fillRect(-half,-half,186,186);
  ctx.fillStyle='#613f80'; ctx.fillRect(-half+4,-half+4,178,179);
  ctx.save();
  ctx.beginPath(); ctx.rect(-86,-86,172,172); ctx.clip();
  const field=ctx.createLinearGradient(-70,86,68,-86);
  field.addColorStop(0,'#73337e'); field.addColorStop(.50,'#ae60c8'); field.addColorStop(1,'#d799ec');
  ctx.fillStyle=field; ctx.fillRect(-86,-86,172,172);
  polygon([[-86,50],[50,-86],[80,-86],[-86,80]],'#f8dcff29');
  if(card.art==='fragment') sprite(card.art,-68,-71,139,139);
  else sprite(card.art,-97,-91,194);
  ctx.restore();

  // Two clipped corner tabs identify the shard and its role at icon size.
  polygon([[-93,-93],[-43,-93],[-53,-54],[-93,-54]],'#f2d9fc');
  ctx.save(); ctx.translate(-88,-90); ctx.scale(1.34,1.34);
  ctx.fillStyle='#382740'; ctx.fill(puzzleMark); ctx.restore();
  polygon([[57,53],[93,53],[93,93],[43,93]],'#833a9e');
  ctx.save(); ctx.translate(72,73);
  ctx.lineWidth=3.8; ctx.strokeStyle='#fff8ff'; ctx.fillStyle='#fff8ff';
  if(card.art==='scout'){
    ctx.beginPath(); ctx.arc(0,0,11,0,tau); ctx.stroke();
    for(let i=0;i<3;i++){
      ctx.beginPath(); ctx.moveTo(0,0); ctx.lineTo(0,10); ctx.stroke(); ctx.rotate(tau/3);
    }
  } else if(card.art==='chonk'){
    for(const tilt of [-.75,.75]){
      ctx.save(); ctx.rotate(tilt);
      polygon([[-2,12],[2,12],[2,4],[6,4],[6,1],[2,1],[2,-10],[0,-14],[-2,-10],[-2,1],[-6,1],[-6,4],[-2,4]],'#fff8ff');
      ctx.restore();
    }
  } else {
    ctx.scale(.85,.85); ctx.translate(-11,-12); ctx.fill(puzzleMark);
  }
  ctx.restore();
  if(sweepProgress>0 && sweepProgress<1){
    ctx.save(); ctx.beginPath(); ctx.rect(-93,-93,186,186); ctx.clip();
    const x=mix(-210,105,sweepProgress);
    polygon([[x,-93],[x+37,-93],[x+131,93],[x+94,93]],'#ffffffbb'); ctx.restore();
  }
  ctx.font='900 32px Arial, sans-serif'; ctx.textAlign='center'; ctx.textBaseline='middle';
  ctx.lineJoin='round'; ctx.lineWidth=6; ctx.strokeStyle='#172239'; ctx.fillStyle='white';
  ctx.strokeText(String(card.count),0,101); ctx.fillText(String(card.count),0,101);
  ctx.restore();
}
function cardFlight(card, index, age) {
  // Launch on three separate beats after the impact flash has cleared.
  const flightAge = age - [.32, .64, 1.01][index];
  const p = clamp(flightAge/.60);
  if (!p) return;
  const u = out(p);
  const targetX = 640+(index-1)*258;
  const x = mix(640,targetX,u);
  const y = mix(349,365,u) - (92+index*13)*Math.sin(Math.PI*p);
  const scale = .08 + .92*u + .13*Math.sin(Math.PI*p);
  ctx.save(); ctx.translate(x,y); ctx.rotate((index-1.3)*.64*(1-u));
  ctx.scale(scale*(.18+.82*u),scale);
  cardFront(card,clamp((flightAge-.48)/.24));
  ctx.restore();
}
function cacheBackdrop(result) {
  backdrop(result);
  const layer = document.createElement('canvas');
  layer.width = canvas.width;
  layer.height = canvas.height;
  layer.getContext('2d').drawImage(canvas,0,0);
  return layer;
}
const background = cacheBackdrop(false);
const resultBackground = cacheBackdrop(true);
function draw(t) {
  ctx.setTransform(canvas.width/1280,0,0,canvas.height/720,0,0);
  ctx.drawImage(background,0,0,1280,720);
  const age=t-impact;
  ctx.save(); ctx.globalAlpha=out((age-.19)/.4);
  ctx.drawImage(resultBackground,0,0,1280,720); ctx.restore();
  if(age>=-.14 && age<-.045){
    ctx.fillStyle='#030407';ctx.fillRect(0,0,1280,720);
  }
  vortex(t,false); chest(t); vortex(t,true); revealRing(age);
  if(age>=0 && age<.31) glow(640,349,110+560*out(age/.31),(1-age/.31)**1.5);
  cards.forEach((card,i)=>cardFlight(card,i,age));
  impactFlash(age);
  ctx.save(); ctx.globalAlpha=out((age-.68)/.33);
  label('REWARDS',640,167,42); ctx.restore();
}
let animation;
function play() {
  cancelAnimationFrame(animation);
  replay.hidden = true;
  const start = performance.now();
  function tick(now) {
    const t = Math.max(0,(now-start)/1000);
    draw(t);
    if (t < end) animation = requestAnimationFrame(tick);
    else replay.hidden = false;
  }
  animation = requestAnimationFrame(tick);
}
replay.addEventListener('click',play);
Promise.all(Object.entries(spriteFiles).map(async ([id,url])=>{
  const art = new Image(); art.src=url; await art.decode(); sprites[id]=art;
})).then(()=>{
  sprites.mask=crateMask();
  play();
}).catch(()=>{ statusText.textContent='Could not load the crate or shard artwork. Open this scene from the project folder.'; });
