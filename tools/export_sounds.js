// No sound of the game is a recording. Each is a recipe: some tones and some noise, how loud, how long, through which filter. The music
// is written down note by note. This takes the recipes out of the web game, and lets its browser play some of them, so the C# synthesizer
// can be compared with it.
// Usage: node tools/export_sounds.js <path to the web game's index.html>      (needs playwright)
const fs = require('fs'), os = require('os'), path = require('path'), { chromium } = require('playwright');
const page = process.argv[2];
if (!page) { console.error('usage: node tools/export_sounds.js <index.html>'); process.exit(1); }
const root = path.join(__dirname, '..', 'packages', 'com.bartuergovan.suret.core');
const source = fs.readFileSync(page, 'utf8');

/** The code from a bracket to the one that closes it. */
function closed(text, from) {
  let depth = 0, quote = null;
  for (let i = from; i < text.length; i++) {
    const c = text[i];
    if (quote) { if (c === '\\') i++; else if (c === quote) quote = null; continue; }
    if (c === '"' || c === "'" || c === '`') quote = c;
    else if ('([{'.includes(c)) depth++;
    else if (')]}'.includes(c) && --depth === 0) return text.slice(from, i + 1);
  }
}

(async () => {
  const open = path.join(os.tmpdir(), 'suret-sounds.html');
  fs.writeFileSync(open, source.replace(/^/, '<!doctype html><meta charset=utf8>').replace(/\}\s*<\/script>\s*$/, 'window.__ev=s=>eval(s);}</script>'));
  const browser = await chromium.launch(), tab = await browser.newPage();
  await tab.goto('file://' + open); await tab.waitForFunction(() => window.__ev); await tab.waitForTimeout(2000);
  const ask = code => tab.evaluate(code => window.__ev(code), code);

  // Effects are written where they happen: play("name", gap, [layers]) and the older snd("name", gap, {one tone, one noise}).
  const effects = {};
  for (const m of source.matchAll(/\b(play|snd)\("(\w+)",([\d.]+),(?=[\[{])/g)) {
    const text = closed(source, m.index + m[0].length); if (effects[m[2]]) continue;
    const made = await ask(`(()=>{const f={T:.5},c={rar:0};try{return JSON.stringify(${text})}catch{return null}})()`); if (!made) continue;
    const o = JSON.parse(made);
    effects[m[2]] = { gap: +m[3], layers: m[1] === 'play' ? o : [...(o.f ? [{ w: o.type || 'square', f: o.f, to: o.to || o.f, len: o.len || .1, v: o.vol ?? .2 }] : []), ...(o.noise ? [{ len: o.len || .1, v: o.noise, ft: 'lowpass', cut: o.cut || 1200 }] : [])] };
  }
  // These two are put together while the game runs, so they cannot be read off the page.
  effects.aside = { gap: .05, layers: [{ len: .17, v: .22, atk: .03, ft: 'bandpass', cut: 700, cutTo: 2400 }] };
  effects.burst = { gap: .05, layers: [{ w: 'sine', f: 120, to: 40, len: .2, v: .22 }, { len: .2, v: .22, ft: 'lowpass', cut: 900 }] };
  const from = name => ask(`JSON.stringify(${name})`).then(JSON.parse);
  const small = Object.fromEntries(Object.entries(await from('SMALL_')).map(([k, o]) => [k, [...(o.f ? [{ w: o.type || 'square', f: o.f, to: o.to || o.f, len: o.len, v: o.vol ?? .2 }] : []), ...(o.noise ? [{ len: o.len, v: o.noise, ft: 'lowpass', cut: o.cut || 1200 }] : [])]]));
  const book = {
    weapons: await from('SOUND'), effects, touch: await from('TOUCH'), magic: await ask('JSON.stringify([...MAGIC])').then(JSON.parse), blades: await ask('JSON.stringify([...BLADE])').then(JSON.parse), heavy: await ask('JSON.stringify([...HEAVY])').then(JSON.parse),
    air: Object.fromEntries(Object.entries(await from('AIR')).map(([k, [cut, loud, hum, now]]) => [k, { cut, loud, hum, now }])), now: small,
    chords: await from('CH'), songs: Object.fromEntries(Object.entries(await from('SONG')).map(([k, s]) => [k, { bpm: s.bpm, root: s.root, chords: s.ch, pad: s.pad, broken: s.arp, brokenLoud: s.av, bass: s.bass, bassLoud: s.bv, tuneLoud: s.lv, drums: s.drum || null, tune: s.tune }])),
  };
  fs.writeFileSync(path.join(root, 'Runtime/Resources/suret-sounds.json'), JSON.stringify(book, null, 1) + '\n');

  // How loud is it, every fiftieth of a second?
  const tests = [...['sword', 'spear', 'hammer', 'flail', 'shield', 'fire', 'ice', 'storm', 'poison', 'beam', 'bow', 'bomb', 'maul', 'handbell', 'hunthorn'].flatMap(w => ['cast', 'boom'].map(k => [w + ' ' + k, book.weapons[w][k]])), ...Object.entries(effects).map(([k, e]) => [k, e.layers])].filter(q => q[1]);
  const heard = [];
  for (const [name, layers] of tests) {
    const loud = JSON.parse(await ask(`(async()=>{const R=44100,A=new OfflineAudioContext(1,R*2.2,R),n=A.createBuffer(1,R*.5,R),d=n.getChannelData(0);for(let i=0;i<d.length;i++)d[i]=Math.random()*2-1;
      for(const l of ${JSON.stringify(layers)})layer(A,A.destination,n,0,l,1);const b=(await A.startRendering()).getChannelData(0),o=[];for(let i=0;i+882<=b.length;i+=882){let s=0;for(let j=0;j<882;j++)s+=b[i+j]**2;o.push(+Math.sqrt(s/882).toFixed(5))}while(o.length&&o.at(-1)<.0005)o.pop();return JSON.stringify(o)})()`));
    heard.push({ name, layers, loud });
  }
  fs.writeFileSync(path.join(root, 'Tests/Golden/sounds.json'), '[\n' + heard.map(h => JSON.stringify(h)).join(',\n') + '\n]\n');
  const songs = [];
  for (const name of Object.keys(book.songs)) {
    const loud = JSON.parse(await ask(`(async()=>{const R=44100,A=new OfflineAudioContext(1,R*24,R),was=[au,noiseBuf,G];au=A;noiseBuf=A.createBuffer(1,R*.5,R);{const d=noiseBuf.getChannelData(0);for(let i=0;i<d.length;i++)d[i]=Math.random()*2-1}G={round:5};
      const B={k:"${name}",g:A.destination,n:0,at:0};while(B.at<24){strum(B);B.at+=30/SONG[B.k].bpm;B.n++}[au,noiseBuf,G]=was;const b=(await A.startRendering()).getChannelData(0),o=[];for(let i=0;i+8820<=b.length;i+=8820){let s=0;for(let j=0;j<8820;j++)s+=b[i+j]**2;o.push(+Math.sqrt(s/8820).toFixed(5))}return JSON.stringify(o)})()`));
    songs.push({ name, layers: [], loud });
  }
  fs.writeFileSync(path.join(root, 'Tests/Golden/songs.json'), '[\n' + songs.map(h => JSON.stringify(h)).join(',\n') + '\n]\n');
  const chain = await ask(`(async()=>{const R=44100,go=async c=>{const A=new OfflineAudioContext(1,R*1,R),n=A.createBuffer(1,R*.5,R),d=n.getChannelData(0);let s=1;for(let i=0;i<d.length;i++){s=s*16807%2147483647;d[i]=s/1073741823-1}let to=A.destination;if(c){const q=A.createDynamicsCompressor();q.connect(to);to=q}for(const l of [...SOUND.sword.cast,...TOUCH.blade])layer(A,to,n,0,l,1);const b=(await A.startRendering()).getChannelData(0);return Math.sqrt(b.reduce((a,v)=>a+v*v,0)/b.length)};return [await go(0),await go(1)].join(" ")})()`);
  await browser.close();
  console.log(Object.keys(book.weapons).length, 'weapons,', Object.keys(effects).length, 'effects:', Object.keys(effects).join(' '), '| with and without the web compressor', chain);
})();
