// Heroes are not drawn in one piece: body, arms, legs, weapon and everything that can be worn are cut-outs on one sheet, and a list for
// each frame says where every cut-out lies and how far it is turned. This takes the sheet and the lists out of the web game, and then
// asks the web game to dress some heroes at random, so the C# tailor can be checked pixel by pixel.
// Usage: node tools/export_wardrobe.js <path to the web game's index.html>      (needs playwright, because the web game draws on a canvas)
const fs = require('fs'), os = require('os'), path = require('path'), { chromium } = require('playwright');
const page = process.argv[2];
if (!page) { console.error('usage: node tools/export_wardrobe.js <index.html>'); process.exit(1); }
const root = path.join(__dirname, '..', 'packages', 'com.bartuergovan.suret.core');

(async () => {
  const open = path.join(os.tmpdir(), 'suret-wardrobe.html');   // the same page, with a door into its closed script
  fs.writeFileSync(open, fs.readFileSync(page, 'utf8').replace(/^/, '<!doctype html><meta charset=utf8>').replace(/\}\s*<\/script>\s*$/, 'window.__ev=s=>eval(s);}</script>'));
  const browser = await chromium.launch(), tab = await browser.newPage();
  await tab.goto('file://' + open); await tab.waitForFunction(() => window.__ev); await tab.waitForTimeout(3000);
  const ask = code => tab.evaluate(code => window.__ev(code), code);

  const sheet = await ask('MODEL.wear.img.src');
  fs.writeFileSync(path.join(root, 'Runtime/Resources/suret-wardrobe.png.bytes'), Buffer.from(sheet.split(',')[1], 'base64'));
  const wardrobe = JSON.parse(await ask(`(()=>{
    const ORDER="cbltsohwWag*",ops=l=>l.map(q=>[ORDER.indexOf(q[0]),...q.slice(1)].map(v=>Math.round(v*1e6)/1e6)),heroes={};
    for(const id of Object.keys(HEROES)){const H=MODEL.wear.hero[id],P={};
      for(const n in H.A)P[n]=H.A[n][1].map(ops);
      for(const s of new Set(Object.values(H.sty)))for(const v of[0,1,2])P[s+v]=v&&BLOWS[s]?BLOWS[s][v].map(f=>ops(opsOf(id,f))):H.atk[s][1].map(ops);
      for(const n of new Set([...MAINP[id],...NEXTP[id]]))if(n)P[n]=CASTS[n].map(f=>ops(opsOf(id,f)));
      heroes[id]={pivots:H.p,styles:H.sty,hip:FRAME_[id][3],stance:FRAME_[id][6],firstSkill:MAINP[id],secondSkill:NEXTP[id],poses:P}}
    return JSON.stringify({parts:MODEL.wear.at,grips:MODEL.wear.grip,heroes})})()`));
  fs.writeFileSync(path.join(root, 'Runtime/Resources/suret-wardrobe.json'), JSON.stringify(wardrobe) + '\n');

  const outfits = JSON.parse(await ask(`(()=>{
    const r=rngFrom(4711),any=l=>l[r()*l.length|0],out=[],cv=document.createElement("canvas");cv.width=NOW;cv.height=NOH;const x=cv.getContext("2d",{willReadFrequently:true});
    const W=${JSON.stringify(Object.fromEntries(Object.entries(wardrobe.heroes).map(([id, h]) => [id, Object.fromEntries(Object.entries(h.poses).map(([n, p]) => [n, p.length]))])))};
    for(let n=0;n<240;n++){const id=Object.keys(HEROES)[n%12],weapon=any(HEROES[id].weapons),gear={},H=MODEL.wear.hero[id],s=H.sty[weapon];
      if(n>11)for(const slot of["head","neck","shoulder","chest","legs","feet","off","ring1","ring2"]){if(r()<.3||slot==="off"&&TWO.has(weapon))continue;const i=any(ITEMS.filter(i=>i.slot===slot.replace(/\\d/,"")&&mine(i,id)));if(!i)continue;gear[slot]={id:i.id,rar:i.rar??(r()*4|0)};if(slot[0]==="r"&&r()<.5)gear[slot].el=any(Object.keys(TAGS))}
      const pose=any(Object.keys(W[id]).filter(k=>!/\\d$/.test(k)||k.slice(0,-1)===s)),frame=r()*W[id][pose]|0,leg=pose==="death"||r()<.5?-1:r()*12|0;
      const K=outfit(id,weapon,gear),v=+pose.at(-1),name=pose.slice(0,-1);let ops=H.A[pose]?H.A[pose][1][frame]:CASTS[pose]?opsOf(id,CASTS[pose][frame]):v?opsOf(id,BLOWS[name][v][frame]):H.atk[name][1][frame];
      if(leg>=0)ops=onFoot(ops,id,leg);x.clearRect(0,0,NOW,NOH);bake(x,K.L,ops);
      const D=new Uint32Array(x.getImageData(0,0,NOW,NOH).data.buffer);let h=2166136261,full=0;for(const c of D){h=Math.imul(h^c,16777619)>>>0;if(c)full++}
      out.push({hero:id,weapon,gear:Object.entries(gear).map(([slot,g])=>({slot,id:g.id,rarity:g.rar,element:g.el||null})),pose,frame,leg,pixels:full,hash:h})}
    return JSON.stringify(out)})()`));
  fs.writeFileSync(path.join(root, 'Tests/Golden/outfits.json'), '[\n' + outfits.map(o => JSON.stringify(o)).join(',\n') + '\n]\n');
  await browser.close();
  console.log(Object.keys(wardrobe.parts).length, 'parts,', outfits.length, 'outfits,', ['Runtime/Resources/suret-wardrobe.json', 'Runtime/Resources/suret-wardrobe.png.bytes'].map(f => (fs.statSync(path.join(root, f)).size >> 10) + ' KB').join(', '));
})();
