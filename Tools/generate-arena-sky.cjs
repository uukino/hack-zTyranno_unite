// Bake a seamless, equirectangular panorama of the arena surrounding the stage.
// Run with: node Tools/generate-arena-sky.cjs
const fs = require('fs');
const path = require('path');
const zlib = require('zlib');
const W = 3072, H = W / 2, TAU = Math.PI * 2;
const clamp = x => Math.max(0, Math.min(1, x));
const mix = (a, b, t) => [a[0] + (b[0]-a[0])*t, a[1] + (b[1]-a[1])*t, a[2] + (b[2]-a[2])*t];
const add = (a, b, t) => [a[0]+b[0]*t, a[1]+b[1]*t, a[2]+b[2]*t];
const frac = x => x - Math.floor(x);
const smooth = (a, b, x) => { const t = clamp((x-a)/(b-a)); return t*t*(3-2*t); };
function hash(x, y) {
  let n = Math.imul(x|0, 374761393) + Math.imul(y|0, 668265263);
  n = Math.imul(n ^ (n >>> 13), 1274126177);
  return ((n ^ (n >>> 16)) >>> 0) / 4294967296;
}
function crown(x, y) {
  if (Math.abs(x) > .52 || y < -.34 || y > .45) return false;
  if (y < -.18) return true;
  const peaks = Math.max(0, 1-Math.abs(x)*3.7, .76-Math.abs(Math.abs(x)-.39)*5.8);
  return y < -.17 + peaks * .64;
}
function panorama(theta, elevation) {
  const slope = Math.tan(elevation);
  const turn = frac(theta / TAU + .5);
  let col = mix([31, 17, 61], [74, 49, 139], smooth(-.12, .82, elevation));
  col = mix(col, [24, 24, 73], smooth(.85, 1.55, elevation));
  // A fine constellation and broad violet atmosphere above the canopy.
  const starX = Math.floor(turn*1400), starY = Math.floor((elevation+1.6)*400);
  if (hash(starX, starY) > .994 && elevation > .45)
    col = add(col, [125, 155, 255], .55);
  const haze = .5 + .5*Math.sin(theta*7 + elevation*11);
  col = add(col, [25, 10, 58], haze * smooth(.3, 1.2, elevation));
  // Glass canopy panels and the steel ribs visible overhead.
  if (elevation > .50) {
    const u=turn*32, v=(elevation-.5)*8;
    const fu=frac(u), fv=frac(v);
    const panel=hash(Math.floor(u)%32,Math.floor(v));
    let canopy=mix([31,25,79],[89,55,161],.25+panel*.38);
    canopy=add(canopy,[35,20,72],Math.sin(fu*Math.PI)*Math.sin(fv*Math.PI));
    if (Math.min(fu,1-fu)<.035 || Math.min(fv,1-fv)<.028)
      canopy=[92,67,147];
    if (Math.abs(fu-fv)<.018 || Math.abs(1-fu-fv)<.012)
      canopy=mix(canopy,[131,88,177],.65);
    if (fv>.91 && fv<.93 && fu>.14 && fu<.86) canopy=[114,113,230];
    col=mix(col,canopy,smooth(.50,.70,elevation));
  }
  let nearest = Infinity;
  function surface(r, y, type, tier = 0) {
    if (!(r > 0) || r >= nearest) return;
    nearest = r;
    const sector = frac(turn*32), seam = Math.min(sector, 1-sector);
    const big = frac(turn*8), bigSeam = Math.min(big, 1-big);
    if (type === 'front') {
      col = mix([45, 32, 73], [99, 68, 120], smooth(-4, 4, y));
      const panel = frac(turn*96);
      if (panel < .035 || frac((y+4)*.65) < .04) col = [32, 24, 59];
      if (y > 3.12 || (y > .8 && y < 1.05)) col = [175, 117, 160];
      // Repeating gold-trimmed banners.
      if (big > .39 && big < .61 && y > -.9 && y < 2.8) {
        const bx = (big-.5)/.11, by = (y-.95)/1.85;
        col = Math.abs(bx) > .91 ? [230, 163, 99] : [128, 39, 95];
        if (crown(bx*.82, by*.75)) col = [250, 185, 100];
      }
    } else if (type === 'seat') {
      const r0 = 38 + tier*4.6;
      const row = (r-r0)*1.32;
      const rf = frac(row);
      col = mix([55, 32, 91], [99, 64, 137], .35 + .45*rf);
      if (rf < .10) col = [38, 27, 73];
      const cell = turn*480, ix = Math.floor(cell), iy = Math.floor(row);
      const rnd = hash(ix, iy + tier*19);
      const dx = frac(cell)-.5 + (rnd-.5)*.36;
      const dy = rf + (hash(ix+91,iy+7)-.5)*.14;
      const body = (dx/.33)**2 + ((dy-.39)/.28)**2;
      const head = (dx/.20)**2 + ((dy-.73)/.19)**2;
      if (body < 1) {
        const shirts = [[176,75,138],[101,91,166],[194,119,100],[75,137,176],[148,76,153]];
        col = shirts[Math.min(4, Math.floor(rnd*5))];
      }
      if (head < 1) col = mix([136,89,111],[207,155,124],rnd);
      // Radial aisles separate groups of spectators.
      if (seam < .035) {
        col=seam<.009 ? [156,100,168] : [54,36,94];
        if (rf<.12) col=[94,70,140];
      }
      // Dark balcony edges with a luminous strip between seating tiers.
      const edge=r-r0;
      if (edge<.13) col=[43,28,81];
      else if (edge<.22) col=[213,103,189];
      // Large broadcast displays are visible above the nearer seats.
      const screenX=(frac(turn*4+.5)-.5)/.145;
      const screenY=(Math.atan2(y,r)-.205)/.045;
      if (Math.abs(screenX)<1 && Math.abs(screenY)<1) {
        const rim=Math.max(Math.abs(screenX),Math.abs(screenY));
        if (rim>.94) col=[218,143,184];
        else if (rim>.88) col=[47,31,88];
        else {
          col=mix([47,39,116],[112,58,165],clamp(.55-screenY*.35));
          col=add(col,[18,28,62],.5+.5*Math.sin(screenX*8+screenY*4));
          if (crown(screenX*1.35,screenY*1.35)) col=[242,182,104];
          if (frac((screenY+1)*24)<.05) col=mix(col,[72,58,132],.25);
        }
      }
    } else if (type === 'riser') {
      col = mix([48,32,89],[99,59,144],frac(turn*48));
      if (seam < .06) col = [129, 83, 158];
      if (y - (3.6 + tier*3.1) < .15) col = [226, 112, 202];
    } else if (type === 'wall') {
      col = mix([43, 29, 86], [91, 56, 139], smooth(16, 32, y));
      if (seam < .065) col = [105, 77, 145];
      if (frac((y-16)*.45) < .055) col = [36, 25, 77];
      // Recessed architectural panels and diagonal braces.
      const py=frac((y-16)*.22), px=frac(turn*32);
      if (px>.09 && px<.91 && py>.12 && py<.90) {
        col=add(col,[12,8,24],Math.sin(px*Math.PI)*Math.sin(py*Math.PI));
        if (Math.abs(px-py)<.018 || Math.abs(px+py-1)<.012)
          col=mix(col,[128,83,160],.48);
      }
      // Large luminous screens at four cardinal directions.
      const sx = (frac(turn*4 + .5)-.5) / .25;
      const sy = (y-23.5)/4.2;
      if (Math.abs(sx) < .96 && Math.abs(sy) < 1) {
        const edge = Math.max(Math.abs(sx)/.96, Math.abs(sy));
        if (edge > .93) col = [246, 150, 213];
        else if (edge > .86) col = [66, 38, 111];
        else {
          col = mix([63, 38, 139], [152, 71, 198], clamp(.6-sy*.45));
          col = add(col, [25, 30, 85], .5+.5*Math.sin(sx*9+sy*5));
          if (crown(sx*1.22, sy*1.15)) col = [255, 206, 125];
          if (frac((sy+1)*35) < .055) col = mix(col, [104, 76, 164], .24);
        }
      }
    } else if (type === 'roof') {
      col = mix([34, 25, 78], [77, 49, 117], frac((r-39)*.22));
      if (seam < .07 || frac((r-39)*.40) < .06) col = [105, 73, 144];
      if (Math.abs(r-42) < .18 || Math.abs(r-59) < .19) col = [177, 103, 185];
    }
  }
  function cylinder(radius, bottom, top, type, tier = 0) {
    const y = radius*slope;
    if (y >= bottom && y <= top) surface(radius, y, type, tier);
  }
  cylinder(37, -7, 3.6, 'front');
  for (let tier=0; tier<5; tier++) {
    const r0=38+tier*4.6, r1=r0+4.6, y0=3.6+tier*3.1;
    cylinder(r0, y0-.75, y0, 'riser', tier);
    const gradient=3.1/4.6, denom=slope-gradient;
    const r=(y0-gradient*r0)/denom;
    if (r >= r0 && r <= r1) surface(r, r*slope, 'seat', tier);
  }
  cylinder(61.2, 18.3, 33, 'wall');
  const roofR=32/slope;
  if (roofR >= 40 && roofR <= 65) surface(roofR, 32, 'roof');
  // Soft beams and lamp bloom live in angular space and wrap at the seam.
  for (let i=0; i<16; i++) {
    const lampTurn=(i+.5)/16;
    let d=turn-lampTurn; d-=Math.round(d);
    const lampY=.42 + (i%2)*.035;
    const dx=d*TAU, dy=elevation-lampY;
    const glow=Math.exp(-Math.abs(dx)*35-Math.abs(dy)*43);
    if (glow > .002) col=add(col, i%2 ? [115,82,155] : [70,117,155], glow);
    const box=Math.max(Math.abs(dx)/.022, Math.abs(dy)/.014);
    if (box < 1) col=box > .76 ? [255,190,139] : [255,243,208];
    const rise=elevation-lampY;
    if (rise > 0 && rise < .85) {
      const beamX=dx - (i%2 ? -.32 : .32)*rise;
      const beam=Math.exp(-Math.pow(beamX/(.008+rise*.055),2)*2) *
        (1-smooth(.38,.85,rise)) * .32;
      col=add(col, i%2 ? [157,61,174] : [57,137,190], beam);
    }
  }
  // Distant lower hemisphere stays subdued behind the actual stage geometry.
  if (elevation < -.22) col=mix(col, [25,19,49], smooth(.22,1.25,-elevation));
  return col;
}
const raw = Buffer.alloc((W*3+1)*H);
for (let y=0; y<H; y++) {
  const elevation=(.5-(y+.5)/H)*Math.PI;
  const row=y*(W*3+1);
  for (let x=0; x<W; x++) {
    const theta=((x+.5)/W-.5)*TAU;
    const rgb=panorama(theta,elevation);
    const grain=(hash(x,y)-.5)*2;
    for (let c=0; c<3; c++) raw[row+1+x*3+c]=Math.round(Math.max(0,Math.min(255,rgb[c]+grain)));
  }
}
const crcTable = new Uint32Array(256);
for (let i=0;i<256;i++) {
  let c=i; for(let j=0;j<8;j++) c=c&1 ? 0xedb88320^(c>>>1) : c>>>1;
  crcTable[i]=c>>>0;
}
function chunk(type, data) {
  const name=Buffer.from(type), body=Buffer.concat([name,data]);
  let crc=0xffffffff;
  for (const b of body) crc=crcTable[(crc^b)&255]^(crc>>>8);
  const out=Buffer.alloc(data.length+12);
  out.writeUInt32BE(data.length,0); body.copy(out,4);
  out.writeUInt32BE((crc^0xffffffff)>>>0,out.length-4);
  return out;
}
const header=Buffer.alloc(13);
header.writeUInt32BE(W,0); header.writeUInt32BE(H,4); header[8]=8; header[9]=2;
const png=Buffer.concat([Buffer.from([137,80,78,71,13,10,26,10]),chunk('IHDR',header),
  chunk('IDAT',zlib.deflateSync(raw,{level:9})),chunk('IEND',Buffer.alloc(0))]);
const out=path.join(__dirname,'..','Assets','ArenaSkybox','ArenaPanorama.png');
fs.mkdirSync(path.dirname(out),{recursive:true}); fs.writeFileSync(out,png);
console.log(`Wrote ${out} (${W}x${H}, ${png.length} bytes)`);
