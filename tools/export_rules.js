// Reads the web version of the game and writes two things for the C# port:
//   suret-rules.json   every number the rules need (heroes, weapons, items, sets, skill trees)
//   Golden/*.json      questions and the web game's own answers, which the C# code must repeat
// Usage: node tools/export_rules.js <path to the web game's index.html> [--rules]
const fs = require('fs'), path = require('path');
const page = process.argv[2];
if (!page) { console.error('usage: node tools/export_rules.js <index.html>'); process.exit(1); }
const root = path.join(__dirname, '..', 'packages', 'com.bartuergovan.suret.core');
const core = fs.readFileSync(page, 'utf8').split('/*CORE*/')[1].split('/*UI*/')[0];
const names = 'LAIR,SIN,STEP,SECOND,learn,canLearn,forget,settle,capOf,heldBy,gain,soulsOf,CROWD,GATE,BOSSN,setBosses,planTalks,HEROES,WEAPONS,RARITY,UPGRADES,RUNES,SLOTS,TWO,ITEMS,SETS,POW,WTAG,FAM,WORD,PATHS,innate,roadOf,treeOf,newGame,rebuild,stat,mine,rngFrom,styleOf,FOES,GUARD,SCAPE,step,mod,dist,TAGS,ODDS,MIX,share,PLACES,MAPS,TASKS,GIFTS,PENS,RISKS,TALKS,LAST,tell,words,SETS_:SETS,buy,sell,fits,costNow,reroll,rerollPrice,forge,answer,meets,nextRound,places,BY_ID,elText,WEAPONS_:WEAPONS';
// Math.hypot rounds the last digit in its own way. In a crowd that grows for a minute until foes stand elsewhere, so both sides take the plain root.
Math.hypot = (x, y) => Math.sqrt(x * x + y * y);
const load = turkish => new Function(`const TR_=${turkish};${core};return{${names}}`)();
const en = load(false), tr = load(true);
// The five bars on the home screen: health, defense, speed, damage, mastery. Each is 1 to 5, as in the web game.
const MASTERY = { knight: 1, dwarf: 2, paladin: 1, mage: 3, ranger: 3, samurai: 4, assassin: 5, battlemage: 3, warlock: 4, barbarian: 2, priest: 2, druid: 4 };
function meters(id, h) {
  const five = (v, low, high) => Math.max(1, Math.min(5, Math.round((v - low) / (high - low) * 4) + 1)), w = en.WEAPONS[h.weapons[0]];
  return [five(h.hp, 58, 150), five((h.armor || 0) * 9 + h.hp * .2 + (h.dodge || 0) * 50 + (id === 'knight' ? 25 : 0), 12, 62), five(h.speed, 50, 92), five(w.dmg / w.cd, 18, 44), MASTERY[id]];
}
// The last words of a climb stand on a page of the web game, not in its rules, so they are read out of its text.
const lastWords = {};
{ const text = fs.readFileSync(page, 'utf8'), from = text.indexOf('const EPI={'); for (const [, k, t, e] of text.slice(from, text.indexOf('};', from)).matchAll(/(\w+):\(TR_\?("(?:[^"\\]|\\.)*"):("(?:[^"\\]|\\.)*")\)/g)) lastWords[k] = both(JSON.parse(e), JSON.parse(t)); }
function both(a, b) { return { en: a, tr: b }; }
// What a wounded boss says stands in the middle of the rules of the web game.
const lua = fs.readFileSync(page, 'utf8'), angers = lua.slice(lua.indexOf('function turnPhase('), lua.indexOf('const alone=G=>'));
function rageOf(id) {
  const at = angers.indexOf(`if(e.kind==="${id}")`); if (at < 0) return [];
  const rest = angers.slice(at, angers.indexOf('\n', at)), pairs = [...rest.matchAll(/\(TR_\?("(?:[^"\\]|\\.)*"):("(?:[^"\\]|\\.)*")\)/g)].map(m => both(JSON.parse(m[2]), JSON.parse(m[1])));
  return pairs.length > 1 ? [pairs[1], pairs[0]] : [pairs[0]];   // the last act is written first
}
const BEATEN = {
  mirror: null, hush: ['You fooled it!', 'Kandırdın!'], glass: ['The glass cracked!', 'Cam çatladı!'], mole: ['You closed every hole!', 'Bütün delikleri kapattın!'],
  arms: ['It has no arms left!', 'Kolsuz kaldı!'], paper: ['It came open at the fold!', 'Kat yerinden açıldı!'],
  mask: ['You found the real one!', 'Gerçeğini buldun!'], second: ['You met the blow!', 'Karşıladın!'], lone: ['It lost its pieces, its inside is open!', 'Parçaları eksildi, içi açıldı!'],
  fists: ['It raised the wrong hand!', 'Yanlış elini kaldırdı!'], client: ['You broke its balance!', 'Dengesini bozdun!'],
  daughter: ['Her bear is down, her disguise is slipping!', 'Ayısı düştü, kılığı kayıyor!'], jars: ['His shelves are empty!', 'Rafları boşaldı!'], unpaid: ['The account is closed, it shrank!', 'Hesap kapandı, küçüldü!'],
  tribe: ['The chief knew you!', 'Reis seni tanıdı!'], winter: ['The heart of winter melted!', 'Kışın içi eridi!'], redself: ['Its rage is spent, it is out of breath!', 'Öfkesi bitti, nefes nefese!'],
  hangman: ['His axe is stuck in the stone!', 'Baltası taşa saplandı!'], oathless: ['All the black grounds are broken!', 'Bütün kara zeminler kırıldı!'], blind: ['Its sword came down on nothing!', 'Kılıcı boşa indi!'],
  waiter: ['The light has turned away from him!', 'Işık ondan yüz çevirdi!'], flood: ['You saved three, the waters fell back!', 'Üçünü kurtardın, sular çekildi!'], lampless: ['All the lamps are lit!', 'Bütün kandiller yandı!'],
  sewn: ['All its parts came apart!', 'Bütün parçaları söküldü!'], cleaner: ['Rot got on it!', 'Üstüne çürük bulaştı!'], evergreen: ['Autumn is free! The leaves are falling', 'Sonbahar serbest! Yapraklar düşüyor'],
};
const NOTES = {
  weakspot: ['Its weak spot is open! Hits land 60% harder', 'Zayıf noktası açık! %60 fazla işler'], hushed: ['It hushed you! Your skill is delayed', 'Susturdu! Yeteneğin gecikti'],
  disarmed: ['It took your weapon!', 'Silahını elinden aldı!'], awed: ['Its voice stopped you', 'Sesi seni durdurdu'], thawed: ['Your kin has thawed and stands beside you!', 'Akraban çözüldü, yanında!'],
  frozen: ["You are frozen! Don't stop hitting", 'Dondun! Vurmayı bırakma'], executed: ['He executed, he grew stronger', 'İnfaz etti, güçlendi'], doomed: ['He is going to execute: kill the marked one before he does', 'İnfaz edecek: damgalıyı ondan önce öldür'],
  scales: ['The scales have tipped, move!', 'Terazi ağır bastı, kıpırda!'], light: ['The light came down on you, his shield fell', 'Işık sana indi, kalkanı düştü'], flooded: ['The waters rose!', 'Sular bastı!'],
  saved: ['Aboard the boat', 'Kayığa bindi'], drowned: ['The water took one of them', 'Birini su aldı'], jar: ['A memory came back: you hit 30% harder for 4 seconds', 'Bir anın geri geldi: 4 saniye %30 sert vur'],
  torn: ['A part came apart, kill it before it is sewn back', 'Bir parçası söküldü, dikilmeden öldür'], joins: ['Its two hands are joining, get away!', 'İki eli birleşiyor, uzaklaş!'], rages: ['Your Red Self went into a frenzy!', 'Kızıl Hâlin çılgına döndü!'],
  father: ['Father!', 'Baba!'], paid: ['PAID', 'ÖDENDİ'],
};
const about = (n, t, nTr, tTr) => ({ name: both(n, nTr), text: both(t, tTr) });
const heroIds = Object.keys(en.HEROES).filter(id => en.PATHS[id].length === 3);
// What the port already knows how to play. The rest of the crowd and the places come with their own steps.
const KINDS = ['goblin', 'wolf', 'orc', 'bomber', 'wraith', 'archer', 'ghoul', 'ram', 'totem', 'shield', 'gargoyle', 'spider', 'digger', 'shaman'], GATE_ = en.GATE, PLACES_ = ['village', 'forest', 'mine', 'ruins', 'circle', 'glacier', 'lavas', 'ash'];
// Who waits on the summit for each hero.
const SUMMIT = Object.fromEntries(heroIds.map(id => [id, en.LAIR[id]])), HELPERS = ['guest', 'crumb', 'elder', 'teddy', 'jar', 'recall', 'scrap', 'peg'], BOSSES = [...GATE_, ...Object.values(SUMMIT).flat()];

// The web game knows a second skill by its place in a list. Here each has a name.
const SECONDS = {
  knight: ['wall', 'whirl', 'spear'], mage: ['firewall', 'freeze', 'flood'], ranger: ['sharpshot', 'gust', 'arrowrain'], dwarf: ['boulder', 'bloodfrenzy', 'keg'],
  samurai: ['parry', 'draw', 'spirits'], assassin: ['smoke', 'blades', 'toxin'], battlemage: ['dome', 'beamcut', 'runerain'], warlock: ['bloodspear', 'handover', 'drain'],
  barbarian: ['leap', 'roar', 'axes'], paladin: ['oath', 'sunhammer', 'column'], priest: ['holyshield', 'judgment', 'lightring'], druid: ['sleep', 'hunt', 'roots'],
};

const arenaOf = (k, a, i) => ({ name: both(a.name, tr.SCAPE[k][i].name), tip: both(a.tip, tr.SCAPE[k][i].tip), solids: a.solids.map(([x, y, radius]) => ({ x, y, radius })), props: a.props.map(([sheetX, sheetY, width, height, x, y, ground]) => ({ sheetX, sheetY, width, height, x, y, ground })), pad: a.pad, path: a.path || null, wet: a.wet || null, hot: a.hot || null, den: a.den ? { x: a.den[0], y: a.den[1], kind: a.den[2], count: a.den[3], every: a.den[4] } : null, ring: a.ring ? { x: a.ring[0], y: a.ring[1], width: a.ring[2], height: a.ring[3] } : null, leafColors: a.leafc || [], leaves: a.leaf || 0 });

const rules = {
  heroes: Object.fromEntries(heroIds.map(id => { const h = en.HEROES[id]; return [id, { name: both(h.name, tr.HEROES[id].name), hp: h.hp, speed: h.speed, skillCooldown: h.skillCd, armor: h.armor || 0, dodge: h.dodge || 0, damageScale: en.POW[id], family: en.FAM[id], weapons: h.weapons, meters: meters(id, h), text: both(h.text, tr.HEROES[id].text), essence: both(h.passive, tr.HEROES[id].passive), sin: about(en.SIN[id].n, en.SIN[id].d, tr.SIN[id].n, tr.SIN[id].d), skill: about(h.skill, h.skillText, tr.HEROES[id].skill, tr.HEROES[id].skillText), step: { ...about(en.STEP[id].n, en.STEP[id].t, tr.STEP[id].n, tr.STEP[id].t), length: en.STEP[id].d, lasts: en.STEP[id].T, rests: en.STEP[id].cd, push: en.STEP[id].push || 0, look: en.STEP[id].how, color: en.STEP[id].c } }]; })),
  weapons: Object.fromEntries(Object.entries(en.WEAPONS).filter(([k]) => heroIds.some(h => en.HEROES[h].weapons.includes(k))).map(([k, w]) => [k, { name: both(w.n, tr.WEAPONS[k].n), style: en.styleOf(k), damage: w.dmg, cooldown: w.cd, range: w.range, how: w.how, arc: w.arc || 0, push: w.push || 0, size: w.size || 0, jumps: w.jumps || w.bolt || 0, metal: !!w.metal, pierces: w.del || 0, radius: w.r || 0, arrowPierces: w.pierce || 0, arrows: w.shots || 0, wide: w.wide || 0, ice: !!w.ice, slow: !!w.slowBall, stun: w.stun || 0, drain: w.drain || 0, holy: !!w.holy, near: w.near || 0, text: both(w.d, tr.WEAPONS[k].d), twoHanded: en.TWO.has(k), innateElement: en.innate(k) || null }])),
  foes: Object.fromEntries([...KINDS, ...BOSSES, ...HELPERS].map(k => { const f = en.FOES[k]; return [k, { hp: f.hp, speed: f.speed, damage: f.dmg, radius: f.r, gold: f.gold, shootsEvery: f.shoot || 0, guard: en.GUARD[k] || {}, ...(BOSSES.includes(k) ? { boss: true } : {}) }]; })),
  // Who comes from which round on, and how often: weight = base + growth x round, times what the place likes.
  crowd: en.MIX.filter(([k]) => KINDS.includes(k)).map(([kind, from, weight]) => ({ kind, fromRound: from, base: weight(0), growth: Math.round((weight(1) - weight(0)) * 1e6) / 1e6 })),
  crowdScale: { count: en.CROWD.n, health: en.CROWD.hp, damage: en.CROWD.dmg, gold: en.CROWD.gold },
  roundLengths: en.LAST.slice(1),
  roads: en.MAPS.peak.slice(1),
  places: Object.fromEntries([...PLACES_, 'pass', 'summit'].map(k => [k, { name: both(en.PLACES[k].n, tr.PLACES[k].n), danger: both(en.PLACES[k].danger, tr.PLACES[k].danger), story: both(en.PLACES[k].story, tr.PLACES[k].story), likes: Object.fromEntries(KINDS.filter(x => x !== 'totem').map(x => [x, en.share(x, k)]).filter(([, v]) => v !== 1)) }])),
  arenas: Object.fromEntries(PLACES_.map(k => [k, en.SCAPE[k].map((a, i) => arenaOf(k, a, i))])),
  notes: Object.fromEntries(Object.entries(NOTES).map(([k, v]) => [k, both(...v)])),
  gateBosses: GATE_, summitBosses: SUMMIT,
  bosses: BOSSES.map(id => { const b = en.BOSSN[id], t = tr.BOSSN[id]; return { id, name: both(b.n, t.n), tip: both(b.tip, t.tip), place: both(b.place, t.place), story: both(b.story, t.story), epitaph: lastWords[id] || null, rage: rageOf(id), beaten: BEATEN[id] ? both(...BEATEN[id]) : null, arena: arenaOf('lair' + id, en.SCAPE['lair' + id][0], 0) }; }),
  farewells: [0, 3, 6, 10].map(from => ({ fromRound: from, text: lastWords[from] })),
  elements: Object.entries(en.TAGS).map(([id, t]) => ({ id, name: both(t.n, tr.TAGS[id].n), color: t.c, power: t.v, text: [1, 2, 3].map(n => both(en.elText(id, n), tr.elText(id, n))) })),
  weaponElementOdds: en.ODDS.weapon, ringElementOdds: en.ODDS.ring,
  risks: Object.fromEntries(Object.entries(en.RISKS).map(([k, x]) => [k, { name: both(x.n, tr.RISKS[k].n), gift: x.m, curse: x.x, giftText: both(en.words(x.m), tr.words(x.m)), curseText: both(en.words(x.x), tr.words(x.x)) }])),
  tasks: Object.fromEntries(Object.entries(en.TASKS).map(([k, x]) => [k, { name: both(x.n, tr.TASKS[k].n), text: both(x.d, tr.TASKS[k].d) }])),
  penalties: Object.fromEntries(Object.entries(en.PENS).map(([k, x]) => [k, { name: both(x.n, tr.PENS[k].n), text: both(x.d, tr.PENS[k].d) }])),
  talks: en.TALKS.map((t, i) => ({ t, i })).filter(({ t }) => t.map !== 'deep').map(({ t, i }) => ({ id: t.id, name: both(t.n, tr.TALKS[i].n), text: both(t.x, tr.TALKS[i].x), answers: t.o.map((o, j) => both(o[0], tr.TALKS[i].o[j][0])) })),
  rarities: en.RARITY.map((r, i) => ({ name: both(r.n, tr.RARITY[i].n), weaponPower: r.pow, itemPower: r.up, price: r.cost })),
  upgrades: en.UPGRADES.map((u, i) => ({ id: u.id, name: both(u.n, tr.UPGRADES[i].n), amount: u.v, price: u.c })),
  runes: Object.fromEntries(Object.entries(en.RUNES).map(([k, r]) => [k, { name: both(r.n, tr.RUNES[k].n), mods: r.m }])),
  slots: en.SLOTS.map(s => s[0]),
  items: en.ITEMS.map((i, n) => ({ id: i.id, name: both(i.n, tr.ITEMS[n].n), slot: i.slot, element: i.t, price: i.c, fixedRarity: i.rar === undefined ? null : i.rar, hero: i.hero || null, family: i.fam || null, set: i.set || null, road: en.roadOf(i) || null, mods: i.m, text: (i.rar === undefined ? [0, 1, 2, 3] : [i.rar]).map(q => both(en.tell(i, q), tr.tell(tr.ITEMS[n], q))) })),
  sets: Object.fromEntries(heroIds.map(k => [k, { name: both(en.SETS[k].n, tr.SETS[k].n), steps: en.SETS[k].steps.map(([pieces, mods, text], n) => ({ pieces, mods, text: both(text, tr.SETS[k].steps[n][2]) })) }])),
  paths: Object.fromEntries(heroIds.map(id => [id, en.PATHS[id].map((q, i) => { const S = en.SECOND[id][i], T = tr.SECOND[id][i]; return { name: both(q.n, tr.PATHS[id][i].n), text: both(q.d, tr.PATHS[id][i].d), road: q.r, second: { id: SECONDS[id][i], name: both(S[0], T[0]), text: both(S[2], T[2]), cooldown: S[1] } }; })])),
  trees: Object.fromEntries(heroIds.map(id => { const t = tr.treeOf(id); return [id, en.treeOf(id).map((n, i) => ({ id: n.id, name: both(n.n, t[i].n), branch: n.branch, needs: [n.need, n.need2].filter(Boolean), excludes: n.alt || null, opens: n.path ?? null, text: both(n.d, t[i].d), cost: n.cost, mods: n.m }))]; })),
  // Powers that are only on or off. Owning one twice would be wasted, so the second copy becomes damage.
  switches: Object.keys(en.WORD).filter(k => en.WORD[k].length === 0 && !['skulls', 'bell', 'corpse', 'luck', 'revive', 'startRar'].includes(k)),
};
const write = (f, o, pretty) => { fs.mkdirSync(path.dirname(f), { recursive: true }); fs.writeFileSync(f, JSON.stringify(o, null, pretty ? 1 : 0) + '\n'); console.log(path.relative(process.cwd(), f), (fs.statSync(f).size / 1024 | 0) + ' KB'); };
write(path.join(root, 'Runtime/Resources/suret-rules.json'), rules, true);
if (process.argv.includes('--rules')) process.exit(0);   // the golden answers take some minutes
const ONLY_HEROES = process.argv.includes('--heroes'), ONLY_KEEPERS = process.argv.includes('--keepers');   // and those of the twelve heroes alone take one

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

// ---- how well each way of striking does against the crowd of a place
write(path.join(root, 'Tests/Golden/effects.json'), ['cut', 'stab', 'crush', 'reap', 'spell:fire', 'spell:light'].flatMap(blow => PLACES_.flatMap(place => [1, 2, 3, 4].map(round => ({ blow, place, round, effect: en.meets(blow, place, round) })))));

// ---- golden climbs: the first five rounds, up to the boss at the gate, with the shops between them, played by a bot with full pockets.
// What it pressed and what it bought is written down too, so the C# climb gets the same hands.
const STEP = 1 / 60, STOPS = 5, climbs = [], round4 = v => Math.round(v * 1e4) / 1e4, wrap = a => Math.atan2(Math.sin(a), Math.cos(a)), had = {};
const see = (k, n = 1) => { had[k] = (had[k] || 0) + n; };
// One round, played by the bot. Every seventh step it decides again, and every second a frame is kept.
function playRound(G, p, way, hand) {
  const inputs = [], frames = [], R = { round: G.round, inputs, frames, actions: [] };
  let input = { x: 0, y: 0 }, holds = 0;
  for (let i = 0; G.phase === 'fight'; i++) {
    if (i % 7 === 0) {
      const near = G.foes.filter(e => en.dist(e, p) < 120), e = near.slice().sort((a, b) => en.dist(a, p) - en.dist(b, p))[0], g = G.goal;
      let x = 0, y = 0, go = null;
      if (way === 'brave' && e) go = e;
      else if (way !== 'still') { for (const q of near) { const d = en.dist(q, p) || 1; x += (p.x - q.x) / d / d; y += (p.y - q.y) / d / d; } x += (320 - p.x) * .0004; y += (180 - p.y) * .0004; }
      if (near.length < 5 && way !== 'still') go = G.chest || (g && g.stones && g.stones.find(q => q.v < 4)) || (g && g.k === 'totems' && G.foes.find(q => q.still)) || G.foes.find(q => q.prize) || go;
      if (G.errand && G.boss) go = G.errand(G, p) || go;
      if (go) { x = go.x - p.x; y = go.y - p.y; if (Math.hypot(x, y) < (G.errand ? 8 : 24) && !G.chest) x = y = 0; }
      const l = Math.hypot(x, y); if (l > .01) { x = round4(x / l); y = round4(y / l); } else x = y = 0;
      input = { x, y };
      if (way !== 'calm') input.aim = round4(wrap((e ? Math.atan2(e.y - p.y, e.x - p.x) : i * .01) + (hand() - .5) * .8));
      if (hand() < .06 || near.filter(q => en.dist(q, p) < 40).length > 4) input.skill = true;
      if (hand() < .08) input.dash = true;
      if (p.path !== undefined && hand() < .15) input.skill2 = true;
      // The others have habits of their own: the mage holds his spell, the priest runs to a soul, the druid to a ripe bud.
      if (p.id !== 'knight') {
        if (p.id === 'mage' && input.skill) holds = Math.floor(hand() * 18);
        input.hold = holds-- > 0;
        const soul = p.id === 'priest' && G.pleas && G.pleas[0], bud = p.id === 'druid' && (p.buds || []).find(q => q.age > 6.5), goal = way !== 'still' && (soul || bud);
        if (goal) { const a = goal.x - p.x, b = goal.y - p.y, d = Math.hypot(a, b); input.x = d > 12 ? round4(a / d) : 0; input.y = d > 12 ? round4(b / d) : 0; }
        if (input.aim !== undefined) input.aimD = round4(e ? en.dist(e, p) : 40 + hand() * 200);
      }
      inputs.push([input.x, input.y, input.aim === undefined ? null : input.aim, input.skill ? 1 : 0, input.dash ? 1 : 0, ...(p.path !== undefined || p.id !== 'knight' ? [input.skill2 ? 1 : 0] : []), ...(p.id !== 'knight' ? [input.hold ? 1 : 0, input.aimD ?? null] : [])]);
    }
    en.step(G, [{ ...input }], STEP); input.skill = input.skill2 = input.dash = false;
    if (p.act) see('act ' + p.act.k); if (p.revived) see('revived'); for (const z of G.zones) see('zone ' + z.k); if (p.frenzy > 0) see('frenzy');
    for (const e of G.foes) { if (e.champ) see('champion'); if (e.steel) see('steel'); if (e.seal) see('seal'); if (e.split) see('split'); if (e.rage) see('rage'); if (e.flank !== undefined) see('flank'); if (e.fed) see('fed'); see(e.kind); }
    if (G.boss && (G.round === 5 || G.round === 10)) { const B = G.boss, n = B.kind + ' '; if (B.act && B.act.t < STEP * 1.5) see(n + B.act.k + (B.phase || 0)); if (B.open > 0) see(n + 'open' + (B.phase || 0)); if (B.hp <= 0 && !B.told) { B.told = true; see(n + 'dead'); } }
    if (i % 120 === 119 || G.phase !== 'fight') frames.push({ step: i + 1, x: p.x, y: p.y, hp: p.hp, face: p.face, sin: en.SIN[p.id].v(p), shell: p.shell || 0, gold: G.gold, kills: G.kills, foes: G.foes.length, foeX: G.foes.reduce((n, e) => n + e.x, 0), foeHp: G.foes.reduce((n, e) => n + e.hp, 0), coins: G.coins.length, shots: G.shots.length + G.bad.length, done: G.phase === 'fight' && !!G.goal.done, have: G.goal.have });
  }
  return R;
}
// Fights, rests and shops one stop after the other, and writes down what the hands did.
function climbOn(G, p, way, hand, C, last) {
  while (G.phase === 'fight' && G.round <= last) {
    const R = playRound(G, p, way, hand); C.rounds.push(R);
    see('place ' + G.way.place + G.way.v); see('task ' + G.way.task + (G.goal.done ? ' done' : ' missed'));
    if (G.phase !== 'shop') break;
    const act = (...a) => { R.actions.push(a.map(String)); see(a[0]); }, sight = () => ({ gold: G.gold, penalty: G.penNext, talk: G.talk, smith: G.smith ? G.smith.offer : null, roads: G.roads.map(q => ({ place: q.place, task: q.task, gift: q.gift, variant: q.v ?? 0 })), shop: G.shop.map(c => c && { key: c.key, rarity: c.rar, element: c.el || null, price: c.price, cost: en.costNow(G, c) }) });
    R.after = sight(); R.gift = Math.floor(80 + 90 * G.round * hand()); G.gold += R.gift;
    for (let k = 0; k < 3; k++) {
      for (const n of [0, 1, 2, 3]) {
        const c = G.shop[n]; if (!c || c.type === 'risk' && hand() < .5) continue;
        const f = en.fits(p, c);
        if (f.full && hand() < .6) { const q = f.full[Math.floor(hand() * f.full.length)]; act('sell', q); en.sell(G, q); }
        if (hand() < .85) { act('buy', n); if (!en.buy(G, n) && hand() < .3) { act('lock', n); c.locked = !c.locked; } }
      }
      if (G.smith) { const q = ['main', 'ring1', 'ring2'][Math.floor(hand() * 3)], el = G.smith.offer[Math.floor(hand() * 3)]; act('forge', q, el); en.forge(G, q, el); }
      if (hand() < .8) { act('reroll'); en.reroll(G); }
    }
    if (G.talk) { const n = Math.floor(hand() * 3), who = G.talk; act('answer', n); en.answer(G, n); see('talk ' + who + n); }
    R.end = { ...sight(), weapon: p.weapon, weaponRarity: p.rar, element: p.wel || null, work: { ...p.wu }, gear: Object.entries(p.gear).map(([slot, g]) => ({ slot, id: g.id, rarity: g.rar, element: g.el || null, paid: g.paid })), elements: p.els, risks: [...(p.risks || [])], maxHp: en.stat(p).maxHp, souls: G.bonus || 0 };
    for (const k in p.els) see('element ' + k);
    if (G.round >= last) break;
    const n = Math.floor(hand() * G.roads.length); act('go', n); en.nextRound(G, G.roads[n]);
  }
}
// In these climbs a tight crowd blows up a difference in the last digit (1e-5 px, then doubling), so two correct engines part ways. They prove nothing.
const SHAKY = [5, 16, 52, 63];
function pushed(play, by = 4e-16) {
  const { sin, cos } = Math;
  Math.sin = x => sin(x) * (1 + by); Math.cos = x => cos(x) * (1 - by);
  try { return play(); } finally { Object.assign(Math, { sin, cos }); }
}
const alike = (a, b, near = 1e-5) => a.length === b.length && a.every((v, i) => typeof v === 'number' ? Math.abs(v - b[i]) < near : v === b[i]);

// ---- golden heroes: each of the other eleven on every road of his tree, with every weapon, bare and in full dress.
// Kept up to the moment where the last digit of a sine starts to matter, like the slopes.
function heroRound(id, n) {
  const seed = 2100 + n + id.charCodeAt(0) * 100 + id.length, road = n % 3, gift = (n >> 1) % 2 ? 'B' : 'A', way = ['mouse', 'brave', 'calm', 'mouse'][n % 4], weapon = en.HEROES[id].weapons[n % 5], hand = en.rngFrom(seed * 31), round = 1 + (n * 2) % 5;
  const ranks = {}; if (n % 5 !== 4) for (const q of en.treeOf(id)) if (q.branch === 'root' || q.branch === 'p' + road && !(q.alt && !q.id.endsWith(gift))) ranks[q.id] = q.cost.length;
  const G = en.newGame([id], 1, { [id]: { ranks }, runes: {} }), p = G.players[0], health = n % 3 ? 300 : 60;
  G.rng = en.rngFrom(seed); G.talkAt = []; en.setBosses('troll', 'bell'); G.bosses = ['troll', 'bell']; p.weapon = weapon; p.rar = Math.max(p.rar, n % 4); p.base.hp = (p.base.hp || 0) + health;
  const gear = [];
  if (n % 2) for (const [slot] of en.SLOTS) {
    const fits = en.ITEMS.filter(i => en.mine(i, id) && i.slot === slot.replace(/\d$/, '') && !(i.slot === 'off' && en.TWO.has(weapon))), own = n % 4 === 1 ? fits.filter(i => i.set === id || i.hero === id) : fits.filter(i => i.fam || i.hero === id);
    const i = (own.length ? own : fits)[Math.floor(hand() * (own.length || fits.length))]; if (!i) continue;
    const g = { id: i.id, rar: i.rar === undefined ? Math.floor(hand() * 4) : i.rar }; if (hand() < .4) g.el = i.t; p.gear[slot] = g; gear.push({ slot, id: g.id, rarity: g.rar, element: g.el || null, paid: 0 });
  }
  en.rebuild(p); const place = PLACES_[n % 8]; if (round > 1) { G.round = round - 1; if (round === 5) { G.round = 5; } en.nextRound(G, { place, task: 'survive', gift: null, v: 0 }); } else p.hp = en.stat(p).maxHp;
  const C = { hero: id, seed, way, tree: ranks, weapon, rarity: p.rar, health, gear, place: round > 1 ? place : null, start: G.round, round: playRound(G, p, way, hand) };
  for (const k in p.m) if (p.m[k]) see('power ' + k); return C;
}
// ---- golden keepers: every hero in front of his own three. Half of the time the hands know what that keeper cannot bear, so its weak side is seen too.
const helper = kind => G => G.foes.find(e => e.kind === kind && e.hp > 0), besideBoss = G => G.boss && G.t % 20 < 12 && G.boss;
const ERRANDS = {
  mole: G => (G.holes || []).find(h => !h.shut), tax: G => G.coins.find(c => !c.got),
  mirror: G => G.boss && { x: G.boss.x - Math.cos(G.boss.look || 0) * 40, y: G.boss.y - Math.sin(G.boss.look || 0) * 40 },
  arms: besideBoss, puppet: besideBoss, paper: besideBoss, mask: besideBoss, second: G => G.t % 9 < 5 && G.boss, lone: helper('crumb'),
  masters: besideBoss, fists: besideBoss, client: besideBoss, daughter: helper('teddy'), jars: helper('jar'), unpaid: besideBoss,
  tribe: G => G.kin.find(k => !(k.free > 0)), winter: besideBoss, redself: besideBoss, hangman: G => G.foes.find(e => e.doomed && e.hp > 0), oathless: G => G.vows[0],
  waiter: G => G.grace, flood: G => G.lost.some(o => o.with) ? G.raft : G.lost[0], lampless: G => G.lamps.find(l => !l.on),
  sewn: G => helper('scrap')(G) || besideBoss(G), cleaner: G => G.rots.find(o => o.age >= 5), evergreen: helper('peg'),
};
function keeperFight(id, boss, n) {
  const seed = 5100 + n * 7 + boss.charCodeAt(0) * 31 + boss.charCodeAt(1), way = ['mouse', 'brave', 'calm', 'mouse', 'brave', 'mouse'][n % 6], weapon = en.HEROES[id].weapons[n % 5], hand = en.rngFrom(seed * 31), road = n % 3;
  const ranks = {}; if (n % 2) for (const q of en.treeOf(id)) if (q.branch === 'root' || q.branch === 'p' + road && !(q.alt && !q.id.endsWith('A'))) ranks[q.id] = q.cost.length;
  const G = en.newGame([id], 1, { [id]: { ranks }, runes: {} }), p = G.players[0], damage = [24, 12, 40, 6, 24, 60][n % 6], health = 2500;
  G.rng = en.rngFrom(seed); G.talkAt = []; en.setBosses('troll', boss); G.bosses = ['troll', boss]; p.weapon = weapon;
  p.base.hp = (p.base.hp || 0) + health; p.base.dmg = (p.base.dmg || 0) + damage; en.rebuild(p); if (n > 1) G.errand = ERRANDS[boss];
  G.round = 9; en.nextRound(G, { place: 'summit', task: 'survive', gift: null, v: 0 });
  return { hero: id, boss, seed, way, tree: ranks, weapon, rarity: p.rar, health, damage, round: playRound(G, p, way, hand) };
}
function exportKeepers() {
  const all = []; let seconds = 0;
  for (const id in SUMMIT) if (id !== 'knight') for (const boss of SUMMIT[id]) for (let n = 0; n < 6; n++) {
    const C = keeperFight(id, boss, n), twin = pushed(() => keeperFight(id, boss, n), 1e-14).round.frames, frames = C.round.frames;
    const parts = frames.findIndex((f, i) => !twin[i] || !alike(Object.values(f), Object.values(twin[i]), 1e-7));
    if (parts >= 0) { C.round.frames = frames.slice(0, parts); C.round.inputs.length = Math.ceil((parts ? frames[parts - 1].step : 0) / 7); }
    seconds += C.round.frames.at(-1)?.step / 60 || 0; all.push(C);
  }
  const file = path.join(root, 'Tests/Golden/keepers.json'); fs.writeFileSync(file, '[\n' + all.map(c => JSON.stringify(c)).join(',\n') + '\n]\n');
  console.log('keepers:', all.length, 'fights,', Math.round(seconds), 'seconds in all,', fs.statSync(file).size >> 10, 'KB');
  for (const boss of BOSSES) console.log(' ', Object.entries(had).filter(q => q[0].startsWith(boss + ' ')).map(q => q.join(':')).join('  '));
}
function exportHeroes() {
  const all = []; let seconds = 0;
  for (const id of heroIds.filter(id => id !== 'knight')) for (let n = 0; n < 20; n++) {
    const C = heroRound(id, n), twin = pushed(() => heroRound(id, n), 1e-14).round.frames, frames = C.round.frames;
    const parts = frames.findIndex((f, i) => !twin[i] || !alike(Object.values(f), Object.values(twin[i]), 1e-7));
    if (parts >= 0) { C.round.frames = frames.slice(0, parts); C.round.inputs.length = Math.ceil((parts ? frames[parts - 1].step : 0) / 7); }
    seconds += C.round.frames.at(-1)?.step / 60 || 0; all.push(C);
  }
  fs.writeFileSync(path.join(root, 'Tests/Golden/heroes.json'), '[\n' + all.map(c => JSON.stringify(c)).join(',\n') + '\n]\n');
  console.log('heroes:', all.length, 'rounds,', Math.round(seconds), 'seconds in all,', fs.statSync(path.join(root, 'Tests/Golden/heroes.json')).size >> 10, 'KB');
  console.log(Object.entries(had).filter(q => /^(act|zone|revived|frenzy|power)/.test(q[0])).map(q => q.join(':')).join('  '));
}
if (ONLY_HEROES) { exportHeroes(); process.exit(0); }
if (ONLY_KEEPERS) { exportKeepers(); process.exit(0); }
exportHeroes();
exportKeepers();
for (let seed = 1; seed <= 60 + SHAKY.length; seed++) {
  if (SHAKY.includes(seed)) continue;
  const G = en.newGame(['knight'], 1, {}), p = G.players[0], hand = en.rngFrom(seed * 977), weapon = en.HEROES.knight.weapons[seed % 5];
  G.rng = en.rngFrom(seed); p.weapon = weapon; en.rebuild(p);
  const boss = GATE_[seed % 3]; en.setBosses(boss, 'demon'); G.bosses = [boss, 'demon'];
  G.talkAt = [2, 3, 4].filter(() => hand() < .7); G.talked = [];     // who stands on the road, and before which stop
  const way = ['calm', 'mouse', 'brave', 'still'][seed % 4], C = { seed, way, weapon, talkAt: G.talkAt, boss, rounds: [] };
  if (seed > 30) p.base.hp = 400;                                    // half of the climbs are made to last, or few would see the fourth round
  C.extraHealth = p.base.hp || 0; en.rebuild(p); p.hp = en.stat(p).maxHp;
  climbOn(G, p, way, hand, C, STOPS);
  C.lost = G.phase === 'lost'; climbs.push(C);
}
// One line for each climb: small enough to open, and a change in one climb touches one line.
fs.writeFileSync(path.join(root, 'Tests/Golden/climbs.json'), '[\n' + climbs.map(c => JSON.stringify(c)).join(',\n') + '\n]\n');
console.log('rounds reached', [1, 2, 3, 4, 5].map(n => climbs.filter(c => c.rounds.length >= n).length).join(' '), '| lost', climbs.filter(c => c.lost).length, '|', fs.statSync(path.join(root, 'Tests/Golden/climbs.json')).size >> 10, 'KB');
console.log(Object.entries(had).sort((a, b) => a[1] - b[1]).map(q => q.join(':')).join('  '));

// ---- golden encounters: every stranger, every answer, with a full and an almost empty purse, many throws of the dice.
const meetings = [], plans = [];
for (let seed = 1; seed <= 60; seed++) plans.push({ seed, at: (G => (G.rng = en.rngFrom(seed), en.planTalks(G), G.talkAt))(en.newGame(['knight'], 1, {})) });
for (const talk of en.TALKS.filter(t => t.map !== 'deep')) for (const choice of [0, 1, 2]) for (let seed = 1; seed <= 12; seed++) {
  const G = en.newGame(['knight'], 1, {}), p = G.players[0], start = [100, 30, 29, 25, 24, 15, 14, 10, 9][seed % 9];
  p.weapon = en.HEROES.knight.weapons[seed % 5]; p.rar = seed % 4; en.rebuild(p);
  Object.assign(G, { rng: en.rngFrom(seed * 131), gold: start, round: 1, talk: talk.id, phase: 'shop' });
  const says = en.answer(G, choice);
  meetings.push({ talk: talk.id, choice, seed, start, weapon: p.weapon, rarity: seed % 4, says, gold: G.gold, souls: G.bonus || 0, penalty: G.penNext || null, smith: !!G.smithNext, treat: !!G.treat, ambush: G.trap || null, weaponRarity: p.rar, blessings: p.base, gear: Object.entries(p.gear).map(([slot, g]) => slot + ' ' + g.id + ' ' + g.rar), risks: p.risks || [], next: G.rng() });
}
fs.writeFileSync(path.join(root, 'Tests/Golden/encounters.json'), JSON.stringify({ plans }).slice(0, -1) + ',"meetings":[\n' + meetings.map(m => JSON.stringify(m)).join(',\n') + '\n]}\n');

// ---- golden gates: a knight strong enough to see all a boss can do, straight in front of each of them.
const gates = [];
for (let n = 0; n < 18; n++) {
  const seed = 740 + n, boss = GATE_[n % 3], way = ['calm', 'mouse', 'brave'][(n / 3 | 0) % 3], weapon = en.HEROES.knight.weapons[n % 5], hand = en.rngFrom(seed * 31);
  const G = en.newGame(['knight'], 1, {}), p = G.players[0];
  G.rng = en.rngFrom(seed); G.talkAt = []; en.setBosses(boss, 'demon'); G.bosses = [boss, 'demon']; p.weapon = weapon;
  const damage = boss === 'bull' ? 7 : 2;   // the bull wears the most iron
  Object.assign(p.base, { hp: 900, dmg: damage, leech: n % 2 * 60 }); en.rebuild(p);
  G.round = 4; en.nextRound(G, { place: 'pass', task: 'survive', gift: null, v: 0 });
  gates.push({ seed, boss, way, weapon, damage, leech: n % 2 * 60, round: playRound(G, p, way, hand) });
}
fs.writeFileSync(path.join(root, 'Tests/Golden/gates.json'), '[\n' + gates.map(c => JSON.stringify(c)).join(',\n') + '\n]\n');
console.log(Object.entries(had).filter(q => GATE_.includes(q[0].split(' ')[0])).map(q => q.join(':')).join('  '));

// ---- golden heights: the upper half of the mountain, from the sixth stop to the summit, with a knight who was made strong enough for it.
// Up here the crowd is so thick that in some climbs a difference in the last digit doubles until foes stand elsewhere. Two correct engines part
// ways there, so each climb is played twice, the second time with the last digit of every sine and cosine pushed. Only those that stay the same are kept.
function climbHigh(n) {
  const seed = 1300 + n, boss = SUMMIT.knight[n % 3], way = ['calm', 'mouse', 'brave', 'mouse'][n % 4], weapon = en.HEROES.knight.weapons[n % 5], hand = en.rngFrom(seed * 31);
  const G = en.newGame(['knight'], 1, {}), p = G.players[0], place = en.MAPS.peak[6][n % 4], task = ['hunt', 'stones', 'guard', 'totems', 'curse'][n % 5], road = { place, task, gift: null, v: n % 3 };
  G.rng = en.rngFrom(seed); G.talkAt = [7, 8, 9, 10].filter(() => hand() < .5); G.talked = []; en.setBosses('troll', boss); G.bosses = ['troll', boss]; p.weapon = weapon;
  const C = { seed, way, weapon, talkAt: G.talkAt, boss: 'troll', summit: boss, start: 6, road: { ...road, variant: road.v }, extraHealth: 1500, extraDamage: 9, rounds: [] };
  Object.assign(p.base, { hp: C.extraHealth, dmg: C.extraDamage }); en.rebuild(p); G.round = 5; en.nextRound(G, road);
  climbOn(G, p, way, hand, C, 10); C.lost = G.phase === 'lost'; C.won = G.phase === 'won'; C.souls = en.soulsOf(G); return C;
}
const heights = [];
let thrown = 0;
for (let n = 0; n < 48 && heights.length < 24; n++) {
  const C = climbHigh(n), twin = pushed(() => climbHigh(n)), all = c => c.rounds.flatMap(r => r.frames.flatMap(f => Object.values(f)));
  if (alike(all(C), all(twin))) heights.push(C); else thrown++;
}
console.log('heights thrown away because they depend on the last digit:', thrown);
fs.writeFileSync(path.join(root, 'Tests/Golden/heights.json'), '[\n' + heights.map(c => JSON.stringify(c)).join(',\n') + '\n]\n');
console.log('heights: rounds', [6, 7, 8, 9, 10].map(n => heights.filter(c => c.rounds.length >= n - 5).length).join(' '), '| won', heights.filter(c => c.won).length, '|', fs.statSync(path.join(root, 'Tests/Golden/heights.json')).size >> 10, 'KB');

// ---- golden slopes: single rounds from the sixth stop to the ninth, in every place, with every task. Each is kept up to the moment where the last digit starts to matter.
const slopes = [];
function climbSlope(n) {
  const seed = 1700 + n, round = 6 + n % 4, place = en.MAPS.peak[round][(n >> 2) % en.MAPS.peak[round].length], task = ['hunt', 'stones', 'guard', 'totems', 'curse'][n % 5], way = ['mouse', 'brave', 'calm'][n % 3];
  const weapon = en.HEROES.knight.weapons[(n >> 1) % 5], hand = en.rngFrom(seed * 31), road = { place, task, gift: null, v: (n >> 3) % 3 }, damage = n % 2 ? 9 : 3;
  const G = en.newGame(['knight'], 1, {}), p = G.players[0];
  G.rng = en.rngFrom(seed); G.talkAt = []; en.setBosses('troll', 'bell'); G.bosses = ['troll', 'bell']; p.weapon = weapon;
  Object.assign(p.base, { hp: 2500, dmg: damage }); en.rebuild(p); G.round = round - 1; en.nextRound(G, road);
  return { seed, way, weapon, damage, start: round, road: { ...road, variant: road.v }, round: playRound(G, p, way, hand) };
}
let seconds = 0;
for (let n = 0; n < 48; n++) {
  const C = climbSlope(n), twin = pushed(() => climbSlope(n), 1e-14).round.frames, frames = C.round.frames;
  const parts = frames.findIndex((f, i) => !twin[i] || !alike(Object.values(f), Object.values(twin[i]), 1e-7));
  if (parts >= 0) { C.round.frames = frames.slice(0, parts); C.round.inputs.length = Math.ceil((parts ? frames[parts - 1].step : 0) / 7); }
  seconds += C.round.frames.at(-1)?.step / 60 || 0; slopes.push(C);
}
fs.writeFileSync(path.join(root, 'Tests/Golden/slopes.json'), '[\n' + slopes.map(c => JSON.stringify(c)).join(',\n') + '\n]\n');
console.log('slopes:', slopes.length, 'rounds,', Math.round(seconds), 'seconds in all');

// ---- golden summits: straight in front of each of the three who can wait up there.
const summits = [];
for (let n = 0; n < 18; n++) {
  const seed = 1500 + n, boss = SUMMIT.knight[n % 3], way = ['calm', 'mouse', 'brave'][(n / 3 | 0) % 3], weapon = en.HEROES.knight.weapons[n % 5], hand = en.rngFrom(seed * 31);
  const G = en.newGame(['knight'], 1, {}), p = G.players[0], damage = [24, 40, 9][(n / 6 | 0)];
  G.rng = en.rngFrom(seed); G.talkAt = []; en.setBosses('troll', boss); G.bosses = ['troll', boss]; p.weapon = weapon;
  Object.assign(p.base, { hp: 2500, dmg: damage, leech: n % 2 * 60 }); en.rebuild(p);
  G.round = 9; en.nextRound(G, { place: 'summit', task: 'survive', gift: null, v: 0 });
  summits.push({ seed, boss, way, weapon, damage, leech: n % 2 * 60, round: playRound(G, p, way, hand), won: G.phase === 'won' });
}
fs.writeFileSync(path.join(root, 'Tests/Golden/summits.json'), '[\n' + summits.map(c => JSON.stringify(c)).join(',\n') + '\n]\n');
console.log('summits won', summits.filter(c => c.won).length, Object.entries(had).filter(q => SUMMIT.knight.includes(q[0].split(' ')[0])).map(q => q.join(':')).join('  '));

// ---- golden powers: knights who walked each road of the tree to the end, with both gifts, and with the two runes that touch every blow.
const powers = [];
for (let n = 0; n < 36; n++) {
  const seed = 900 + n, road = n % 3, gift = n % 2 ? 'B' : 'A', way = ['calm', 'mouse', 'brave'][(n / 6 | 0) % 3], weapon = en.HEROES.knight.weapons[n % 5], hand = en.rngFrom(seed * 31), round = 1 + n % 4;
  const ranks = {}; for (const q of en.treeOf('knight')) if (q.branch === 'root' || q.branch === 'p' + road && !(q.alt && !q.id.endsWith(gift))) ranks[q.id] = q.cost.length;
  const rune = [null, 'ember', 'frost'][(n / 12 | 0)], saves = { knight: { ranks }, runes: rune ? { [rune]: n % 4 } : {}, rune };
  const G = en.newGame(['knight'], 1, saves), p = G.players[0], gold = G.gold, rarity = p.rar;
  G.rng = en.rngFrom(seed); G.talkAt = []; en.setBosses('troll', 'demon'); G.bosses = ['troll', 'demon']; p.weapon = weapon; p.base.hp = (p.base.hp || 0) + (n % 7 ? 250 : 0); en.rebuild(p);
  const place = PLACES_[n % 6]; if (round > 1) { G.round = round - 1; en.nextRound(G, { place, task: 'survive', gift: null, v: 0 }); } else { p.hp = en.stat(p).maxHp; }
  powers.push({ seed, tree: ranks, rune, runeRarity: n % 4, weapon, gold, rarity, place: round > 1 ? place : null, start: round, health: n % 7 ? 250 : 0, round: playRound(G, p, way, hand), souls: en.soulsOf(G) + (G.phase === 'lost' ? 0 : round), revived: !!p.revived });
}
fs.writeFileSync(path.join(root, 'Tests/Golden/powers.json'), '[\n' + powers.map(c => JSON.stringify(c)).join(',\n') + '\n]\n');
console.log(Object.entries(had).filter(q => /^(act|zone|revived|frenzy)/.test(q[0])).map(q => q.join(':')).join('  '));

// ---- golden trees: hands that grab at anything in the tree of every hero, and what the web game answers.
const trees = heroIds.map(id => {
  const tree = en.treeOf(id), r = en.rngFrom(id.length * 77 + id.charCodeAt(0)), walks = [];
  for (let n = 0; n < 6; n++) {
    const save = { souls: 0, ranks: {}, v: 2 }, saves = { [id]: save }, steps = [];
    for (let k = 0; k < 90; k++) {
      const x = r(), q = tree[r() * tree.length | 0];
      if (x < .2) { const given = 5 + (r() * 30 | 0); steps.push(['gain', String(given), String(en.gain(saves, id, given)), save.souls]); }
      else if (x < .22) { en.forget(tree, save); steps.push(['forget', '', '', save.souls]); }
      else { const state = en.canLearn(tree, save, q); en.learn(tree, save, q.id); steps.push(['learn', q.id, state, save.souls]); }
    }
    walks.push({ steps, ranks: save.ranks, held: en.heldBy(saves, id) });
  }
  const broken = { souls: 3, ranks: { [tree.at(-1).id]: 1, hp: 2 }, v: 2 }; en.settle(tree, broken);
  return { hero: id, most: en.capOf(id), walks, settled: broken.souls };
});
write(path.join(root, 'Tests/Golden/trees.json'), trees);
