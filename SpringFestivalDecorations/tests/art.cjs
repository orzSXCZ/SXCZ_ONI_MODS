const fs = require('fs');
const assert = require('node:assert/strict');
const root = 'ChineseNewYear/anim/assets';
assert.match(fs.readFileSync('ChineseNewYear/mod_info.yaml','utf8'), /^supportedContent: ALL$/m);
const cuts = ['hatch','drecko','pacu','pokeshell','shove_vole','cuddle_pip','gassy_moo'];
const framed = ['frame_blank','frame_red','frame_gold'];
const ids = [...framed, ...cuts, 'window_paper', 'grubgrub', 'atmo_helmet_lion', 'atmo_helmet_white_lion', 'atmosuit_lion', 'atmosuit_white_lion'];
assert.deepEqual(fs.readdirSync(root).sort(), ids.map(id => 'sxcz_cny_' + id).sort());
for (const id of ids) {
  const name = 'sxcz_cny_' + id;
  const dir = root + '/' + name;
  const prefix = dir + '/' + name;
  assert.equal(fs.readdirSync(dir).length, 3);
  const design = cuts.includes(id) || id === 'grubgrub';
  if (framed.includes(id)) {
    assert.deepEqual(fs.readFileSync(prefix + '_0.png'),require('../tools/build/paper-atlas.cjs').framed(id.slice(6)));
  } else {
  const source = fs.readFileSync(cuts.includes(id) ? 'art/papercuts/' + id + '.png' :
    id === 'window_paper' ? 'art/window_paper_v3.png' : id === 'grubgrub' ? 'art/grubgrub.png' : 'art/wardrobe/' + id + '.png');
  assert.deepEqual(fs.readFileSync(prefix + '_0.png'), design ? require('../tools/build/paper-atlas.cjs')(source) : source);
  }
  for (const [suffix, magic, version] of [['_build.bytes','BILD',10], ['_anim.bytes','ANIM',5]]) {
    const data = fs.readFileSync(prefix + suffix);
    assert.equal(data.toString('ascii',0,4),magic);
    assert.equal(data.readInt32LE(4), version);
    assert.ok(data.includes(Buffer.from('ui')));
  }
}
console.log('PASS: eight paper cuts, four wardrobe assets, original textures and KAnim headers');

for (const id of [...cuts, ...framed, 'window_paper', 'grubgrub']) {
  const name = 'sxcz_cny_' + id;
  const prefix = root + '/' + name + '/' + name;
  const large = framed.includes(id);
  const blank = large || id === 'window_paper';
  const units = large ? Math.fround(381.6) : blank ? 216 : 219;
  const build = fs.readFileSync(prefix + '_build.bytes');
  const anim = fs.readFileSync(prefix + '_anim.bytes');
  const floats = (buffer, start, count) =>
    Array.from({length:count}, (_, i) => buffer.readFloatLE(start + 4*i) || 0);
  assert.equal(build.toString('ascii', 20, 20 + build.readInt32LE(16)), name);
  const count = blank ? 1 : 2;
  assert.equal(build.readInt32LE(8), count);
  assert.equal(build.readInt32LE(12), count);
  const ui = 20 + name.length;
  const cut = ui + 64;
  assert.deepEqual(floats(build, ui+32, 8), [0,0,units,units,0,0,1/count,1]);
  if (!blank) assert.deepEqual(floats(build, cut+32, 8), [0,0,212,212,0.5,0,1,1]);
  assert.equal(anim.readInt32LE(16), 4);
  let pos = 20;
  for (const state of (large ? ['ui','place','off','on'] : ['ui','place','on','off'])) {
    const length = anim.readInt32LE(pos);
    assert.equal(anim.toString('ascii', pos + 4, pos + 4 + length), state);
    pos += 4 + length + 12;
    assert.equal(anim.readInt32LE(pos+20),build.readInt32LE(blank || state==='ui' ? ui : cut));
    const y = state === 'ui' ? 0 : large ? -200 : -100;
    assert.equal(anim.readInt32LE(pos - 4), 1);
    const extent = blank || state==='ui' ? units : 212;
    assert.deepEqual(floats(anim, pos, 4), [0,y,extent,extent]);
    assert.equal(anim.readInt32LE(pos + 16), 1);
    assert.deepEqual(floats(anim, pos + 52, 6), [1,0,0,1,0,y]);
    pos += 80;
  }
}
console.log('PASS: preview and world UVs, paper and design sizes, four states, placement and scale');
