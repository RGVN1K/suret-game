// Reads the web version of the game and writes two things for the C# port:
//   suret-rules.json   every number the rules need (heroes, weapons, items, sets, skill trees)
//   Golden/*.json      questions and the web game's own answers, which the C# code must repeat
// Usage: node tools/export_rules.js <path to the web game's index.html>
const fs = require('fs'), path = require('path');
const page = process.argv[2];
if (!page) { console.error('usage: node tools/export_rules.js <index.html>'); process.exit(1); }
const root = path.join(__dirname, '..', 'packages', 'com.bartuergovan.suret.core');
const core = fs.readFileSync(page, 'utf8').split('/*CORE*/')[1].split('/*UI*/')[0];
const names = 'HEROES,WEAPONS,RARITY,UPGRADES,RUNES,SLOTS,TWO,ITEMS,SETS,POW,WTAG,FAM,WORD,PATHS,innate,roadOf,treeOf,newGame,rebuild,stat,mine,rngFrom,styleOf,FOES,GUARD,SCAPE,step,mod,dist';
const load = turkish => new Function(`const TR_=${turkish};${core};return{${names}}`)();
const en = load(false), tr = load(true);
const both = (a, b) => ({ en: a, tr: b });
const heroIds = Object.keys(en.HEROES).filter(id => en.PATHS[id].length === 3);
const slotOf = s => s;

const rules = {
  heroes: Object.fromEntries(heroIds.map(id => { const h = en.HEROES[id]; return [id, { name: both(h.name, tr.HEROES[id].name), hp: h.hp, speed: h.speed, skillCooldown: h.skillCd, armor: h.armor || 0, damageScale: en.POW[id], family: en.FAM[id], weapons: h.weapons }]; })),
  weapons: Object.fromEntries(Object.entries(en.WEAPONS).filter(([k]) => heroIds.some(h => en.HEROES[h].weapons.includes(k))).map(([k, w]) => [k, { name: both(w.n, tr.WEAPONS[k].n), style: en.styleOf(k), damage: w.dmg, cooldown: w.cd, range: w.range, how: w.how, arc: w.arc || 0, push: w.push || 0, twoHanded: en.TWO.has(k), innateElement: en.innate(k) || null }])),
  // Only what the port already knows how to play. The rest of the crowd and the places come with their own steps.
  foes: Object.fromEntries(['goblin'].map(k => { const f = en.FOES[k]; return [k, { hp: f.hp, speed: f.speed, damage: f.dmg, radius: f.r, gold: f.gold, guard: en.GUARD[k] }]; })),
  arenas: { village: en.SCAPE.village.map((a, i) => ({ name: both(a.name, tr.SCAPE.village[i].name), tip: both(a.tip, tr.SCAPE.village[i].tip), solids: a.solids.map(([x, y, radius]) => ({ x, y, radius })), props: a.props.map(([sheetX, sheetY, width, height, x, y, ground]) => ({ sheetX, sheetY, width, height, x, y, ground })), pad: a.pad, path: a.path || null, wet: a.wet || null, den: a.den ? { x: a.den[0], y: a.den[1], count: a.den[3], every: a.den[4] } : null })) },
  rarities: en.RARITY.map((r, i) => ({ name: both(r.n, tr.RARITY[i].n), weaponPower: r.pow, itemPower: r.up, price: r.cost })),
  upgrades: en.UPGRADES.map((u, i) => ({ id: u.id, name: both(u.n, tr.UPGRADES[i].n), amount: u.v, price: u.c })),
  runes: Object.fromEntries(Object.entries(en.RUNES).map(([k, r]) => [k, { name: both(r.n, tr.RUNES[k].n), mods: r.m }])),
  slots: en.SLOTS.map(s => s[0]),
  items: en.ITEMS.map((i, n) => ({ id: i.id, name: both(i.n, tr.ITEMS[n].n), slot: i.slot, element: i.t, price: i.c, fixedRarity: i.rar === undefined ? null : i.rar, hero: i.hero || null, family: i.fam || null, set: i.set || null, road: en.roadOf(i) || null, mods: i.m })),
  sets: Object.fromEntries(heroIds.map(k => [k, { name: both(en.SETS[k].n, tr.SETS[k].n), steps: en.SETS[k].steps.map(([pieces, mods]) => ({ pieces, mods })) }])),
  trees: Object.fromEntries(heroIds.map(id => { const t = tr.treeOf(id); return [id, en.treeOf(id).map((n, i) => ({ id: n.id, name: both(n.n, t[i].n), branch: n.branch, needs: [n.need, n.need2].filter(Boolean), excludes: n.alt || null, cost: n.cost, mods: n.m }))]; })),
  // Powers that are only on or off. Owning one twice would be wasted, so the second copy becomes damage.
  switches: Object.keys(en.WORD).filter(k => en.WORD[k].length === 0 && !['skulls', 'bell', 'corpse', 'luck', 'revive', 'startRar'].includes(k)),
};
const write = (f, o, pretty) => { fs.mkdirSync(path.dirname(f), { recursive: true }); fs.writeFileSync(f, JSON.stringify(o, null, pretty ? 1 : 0) + '\n'); console.log(path.relative(process.cwd(), f), (fs.statSync(f).size / 1024 | 0) + ' KB'); };
write(path.join(root, 'Runtime/Resources/suret-rules.json'), rules, true);

// ---- golden answers
const rng = en.rngFrom(20261230), int = n => Math.floor(rng() * n), pick = l => l[int(l.length)], maybe = (p, f) => rng() < p ? f() : undefined;
const RND = [0, 1, 7, 21, 2147483647, -5].map(seed => { const r = en.rngFrom(seed); return { seed, draws: Array.from({ length: 24 }, () => r()) }; });
write(path.join(root, 'Tests/Golden/rng.json'), RND);
// Powers with a formula of their own. Left to chance, some of them never came up, and a wrong number there went unseen.
const RARE = ['big', 'glass', 'giant', 'greed', 'still', 'momentum', 'bloodprice', 'porter', 'rage', 'flow'];
const cases = [];
for (const id of heroIds) for (let n = 0; n < 60; n++) {
  const tree = en.treeOf(id), ranks = {};
  if (n > 5) { const road = int(3); for (const t of tree) if (t.branch === 'root' || t.branch === 'p' + road) { if (t.alt && ranks[t.alt]) continue; const r = int(t.cost.length + 1); if (r) ranks[t.id] = r; } }
  const rune = n > 9 && rng() < .5 ? pick(Object.keys(en.RUNES)) : null, runeRarity = int(4), saves = { [id]: { ranks }, runes: rune ? { [rune]: runeRarity } : {}, rune };
  const p = en.newGame([id], 1, saves).players[0];
  p.weapon = pick(en.HEROES[id].weapons); if (n) p.rar = int(4);
  if (n > 2) for (const u of en.UPGRADES) if (rng() < .5) p.wu[u.id] = u.v * (1 + int(3));
  const full = n % 5 === 4, own = en.ITEMS.filter(i => en.mine(i, id));
  if (n > 0) for (const [slot] of en.SLOTS) if (full || rng() < .55) {
    const kind = slot.replace(/\d$/, ''), fits = own.filter(i => i.slot === kind), rare = n >= 50 ? fits.filter(i => RARE.some(k => i.m[k])) : [], wanted = rare.length ? rare : full && rng() < .7 ? fits.filter(i => i.set) : fits; if (!fits.length) continue;
    const i = pick(wanted.length ? wanted : fits), rar = i.rar === undefined ? int(4) : i.rar; p.gear[slot] = { id: i.id, rar };
    if (rng() < .4) p.gear[slot].el = i.t;
  }
  en.rebuild(p);
  // the moment of the fight: half the cases are calm, half are in the middle of everything
  const c = {}, set = (k, v) => { c[k] = v; }; p.hp = en.stat(p).maxHp;
  if (n % 2) { set('hpShare', rng()); set('level', 1 + int(10)); maybe(.4, () => { set('killRushTime', rng()); set('killRush', 1 + int(5)); }); maybe(.3, () => set('frenzyTime', .1 + rng() * 3)); maybe(n >= 50 ? 1 : .3, () => set('stillFor', pick([.49, .5, .51, rng()]))); maybe(n >= 50 ? 1 : .3, () => set('walkingFor', rng() * 4)); maybe(n >= 50 ? 1 : .3, () => set('purse', int(400))); maybe(.2, () => set('wading', rng())); maybe(.2, () => set('gilded', rng()));
    if (id === 'warlock') { maybe(.5, () => set('pactTime', .1 + rng() * 6)); maybe(.5, () => set('debt', rng() < .3 ? .5 : rng() * 220)); }
    if (id === 'barbarian') { maybe(.4, () => set('wildTime', .1 + rng() * 4)); set('fury', rng() * 100); }
    if (id === 'knight') set('vigil', rng()); if (id === 'assassin') set('chain', int(9)); if (id === 'paladin') set('guilty', int(8)); if (id === 'priest') set('faith', int(7)); if (id === 'dwarf') set('pack', int(90));
    if (id === 'mage') maybe(.5, () => set('brew', rng())); if (id === 'battlemage') maybe(.5, () => set('flowTime', .1 + rng() * 3));
    const acts = { ranger: 'gust', samurai: pick(['parry', 'draw']), druid: 'sleep', paladin: 'grace', knight: 'whirl' }; if (acts[id]) maybe(.3, () => set('act', acts[id]));
  }
  const map = { level: 'level', killRushTime: 'rushT', killRush: 'rushN', frenzyTime: 'frenzy', stillFor: 'stay', walkingFor: 'going', purse: 'purseNow', wading: 'wade', gilded: 'gilt', pactTime: 'pact', debt: 'debt', wildTime: 'wild', fury: 'fury', vigil: 'vigil', chain: 'chain', guilty: 'guilty', faith: 'faith', pack: 'pack', brew: 'brew', flowTime: 'flow' };
  for (const k in map) if (c[k] !== undefined) p[map[k]] = c[k]; if (c.act) p.act = { k: c.act };
  if (c.hpShare !== undefined) { p.hp = en.stat(p).maxHp * c.hpShare; c.hp = p.hp; delete c.hpShare; }
  const s = en.stat(p);
  cases.push({ hero: id, weapon: p.weapon, weaponRarity: p.rar, work: p.wu, tree: ranks, rune, runeRarity, gear: Object.fromEntries(Object.entries(p.gear).map(([k, g]) => [k, { id: g.id, rarity: g.rar, element: g.el || null }])), condition: c,
    mods: p.m, elements: p.els, roads: p.roads, lead: p.lead, sets: p.sets, stats: { maxHp: s.maxHp, speed: s.speed, damage: s.dmg, cooldown: s.cd, area: s.area, critical: s.crit, skillCooldown: s.skillCd, magnet: s.magnet } });
}
write(path.join(root, 'Tests/Golden/stats.json'), cases); console.log(cases.length, 'cases');

// ---- golden fights: the whole first round, played by a simple bot. What it pressed is written down too, so the C# fight gets the same hands.
const STEP = 1 / 60, fights = [], round = v => Math.round(v * 1e9) / 1e9;
const wrap = a => Math.atan2(Math.sin(a), Math.cos(a));
for (let seed = 1; seed <= 24; seed++) {
  const G = en.newGame(['knight'], 1, {}), p = G.players[0], weapon = en.HEROES.knight.weapons[0], hand = en.rngFrom(seed * 977);
  G.rng = en.rngFrom(seed);                                         // the port draws no boss and no talk before the fight
  // Usual goblins die in one blow, which would hide a wrong damage number. In the second half they are four times as tough.
  const tough = seed > 12 ? 3 : 0; p.m.foeHp = tough;
  const way = ['calm', 'mouse', 'brave', 'still'][seed % 4], inputs = [], frames = [];
  let input = { x: 0, y: 0 };
  for (let i = 0; G.phase === 'fight'; i++) {
    if (i % 7 === 0) {
      const near = G.foes.filter(e => en.dist(e, p) < 120), e = near.slice().sort((a, b) => en.dist(a, p) - en.dist(b, p))[0];
      let x = 0, y = 0;
      if (way === 'brave' && e) { x = e.x - p.x; y = e.y - p.y; }
      else if (way !== 'still') { for (const q of near) { const d = en.dist(q, p) || 1; x += (p.x - q.x) / d / d; y += (p.y - q.y) / d / d; } x += (320 - p.x) * .0004; y += (180 - p.y) * .0004; }
      if (G.chest && way !== 'still' && near.length < 5) { x = G.chest.x - p.x; y = G.chest.y - p.y; }
      const l = Math.hypot(x, y); if (l > .01) { x = round(x / l); y = round(y / l); } else x = y = 0;
      input = { x, y };
      if (way !== 'calm') input.aim = round(wrap((e ? Math.atan2(e.y - p.y, e.x - p.x) : i * .01) + (hand() - .5) * .8));
      if (hand() < .06 || near.filter(q => en.dist(q, p) < 40).length > 4) input.skill = true;
      if (hand() < .08) input.dash = true;
    }
    inputs.push(i % 7 ? null : { x: input.x, y: input.y, aim: input.aim === undefined ? null : input.aim, skill: !!input.skill, dash: !!input.dash });
    en.step(G, [{ ...input }], STEP); input.skill = input.dash = false;
    if (i % 60 === 59 || G.phase !== 'fight') frames.push({ step: i + 1, x: p.x, y: p.y, hp: p.hp, face: p.face, vigil: p.vigil || 0, gold: G.gold, kills: G.kills, foes: G.foes.length, foeX: G.foes.reduce((n, e) => n + e.x, 0), foeHp: G.foes.reduce((n, e) => n + e.hp, 0), coins: G.coins.length });
  }
  fights.push({ seed, way, weapon, tough, variant: G.way.v, inputs: inputs.filter(Boolean), frames, won: G.phase === 'shop' });
}
write(path.join(root, 'Tests/Golden/fights.json'), fights);
console.log(fights.map(f => `${f.seed}:${f.way} harita${f.variant} ${f.won ? 'won' : 'lost'} ${f.frames.at(-1).kills}`).join(' | '));
