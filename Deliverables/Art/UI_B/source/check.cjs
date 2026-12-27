'use strict';

// node Deliverables/Art/UI_B/source/check.cjs [--require-meta]
// Read-only, no editor required. Set NODE_PATH to a node_modules containing sharp.
const fs = require('node:fs');
const path = require('node:path');
const sharp = require('sharp');

const root = path.resolve(__dirname, '..');
const dir = path.resolve(process.env.UI_PROJECT || path.resolve(root, '../../..'), 'Assets/Workshop/Art/UI');
const kinds = new Set(['panel', 'button', 'hint', 'floor', 'ornament']);
const entries = new Map(), guids = new Map(), missingMeta = [], errors = [];
const read = file => fs.readFileSync(file, 'utf8').replace(/^\uFEFF/, '');
const fail = (name, why) => errors.push(name + '  ' + why);

function checkImporter(item, file) {
  const { name, border } = item;
  if (!fs.existsSync(file)) {
    missingMeta.push(name);
    return;
  }
  const yaml = read(file);
  const field = key => yaml.match(new RegExp('^[ \\t]*' + key + ':[ \\t]*([^\\r\\n#]*)', 'm'))?.[1].trim();
  const guid = field('guid');
  if (!/^[0-9a-f]{32}$/i.test(guid)) fail(name, '.meta 缺少有效 GUID');
  else if (guids.has(guid)) fail(name, '与 ' + guids.get(guid) + ' 共用 GUID');
  else guids.set(guid, name);
  if (!/^TextureImporter:/m.test(yaml)) fail(name, '.meta 缺少 TextureImporter');
  const required = {
    textureType: 8, spriteMode: 1, sRGBTexture: 1, nPOTScale: 0,
    alphaUsage: 1, alphaIsTransparency: 1
  };
  for (const [key, expected] of Object.entries(required)) {
    const value = field(key);
    if (!value || Number(value) !== expected)
      fail(name, key + ' 应为 ' + expected + '，实际为 ' + (value || '缺失'));
  }
  const raw = field('spriteBorder') || '';
  const actual = [...'xyzw'].map(k => Number(raw.match(new RegExp(k + ':\\s*([-+.\\deE]+)'))?.[1]));
  if (actual.some((n, i) => n !== border[i]))
    fail(name, 'spriteBorder 与清单不符，期望 ' + border.join('/') + '，读取到 ' + raw);
  // Unity 6 also serializes an unused legacy maxTextureSize before platformSettings.
  const active = yaml.match(/buildTarget: DefaultTexturePlatform\s+maxTextureSize: (\d+)/);
  const max = Number(active?.[1] || field('maxTextureSize'));
  if (max > 0 && max < Math.max(item.width, item.height)) fail(name, '导入尺寸上限过小 ' + max);
  if (border.some(Boolean) && field('spriteMeshType') === '1')
    console.warn(name + '  九宫格建议使用 Full Rect，请确认四角显示完整');
}

// The white label floats over the central 40% × 30%. Alpha is composited
// over white, the least favorable backdrop for this test. Ignore 5% outliers.
const linear = Array.from({ length: 256 }, (_, v) => {
  const s = v / 255;
  return s <= 0.04045 ? s / 12.92 : ((s + 0.055) / 1.055) ** 2.4;
});
function checkLabel({ name, width, height }, bytes) {
  const ratios = [];
  for (let y = Math.floor(.35 * height); y < .65 * height; y++) {
    for (let x = Math.floor(.3 * width); x < .7 * width; x++) {
      const p = 4 * (y * width + x), alpha = bytes[p + 3] / 255;
      const l = .2126 * linear[bytes[p]] + .7152 * linear[bytes[p + 1]] + .0722 * linear[bytes[p + 2]];
      ratios.push(1.05 / (1.05 - alpha * (1 - l)));
    }
  }
  ratios.sort((a, b) => a - b);
  const p05 = ratios[Math.floor(ratios.length * .05)];
  console.log(name + '  白字对比度 P05 ' + p05.toFixed(2) + '∶1');
  if (p05 < 4.5) fail(name, '中心区域白字对比度低于本脚本的 4.5∶1 检查值');
}

async function checkSprite(item) {
  const { name, width, height, border, kind } = item;
  if (!kinds.has(kind)) fail(name, '未知类型 ' + kind);
  if (![width, height].every(n => Number.isSafeInteger(n) && n > 0))
    return fail(name, '尺寸应为正整数');
  if (!Array.isArray(border) || border.length !== 4 ||
      !border.every(n => Number.isSafeInteger(n) && n >= 0))
    return fail(name, 'border 应为左、下、右、上四个非负整数');
  if (border[0] + border[2] >= width || border[1] + border[3] >= height)
    fail(name, '边距占满图片，没有可拉伸的中心区域');
  if (['panel', 'button'].includes(kind) && !border.every(Boolean))
    fail(name, '面板或按钮的九宫格边距应保留四边');
  const file = path.join(dir, name + '.png');
  checkImporter(item, file + '.meta');
  const png = sharp(file, { failOn: 'warning' });
  const meta = await png.metadata();
  if (meta.format !== 'png' || !meta.hasAlpha) fail(name, '需要带 Alpha 的 PNG');
  if (meta.width !== width || meta.height !== height)
    return fail(name, '期望 ' + width + '×' + height + '，实际 ' + meta.width + '×' + meta.height);
  const bytes = await png.toColourspace('srgb').ensureAlpha().raw().toBuffer();
  let min = 255, max = 0;
  for (let i = 3; i < bytes.length; i += 4) {
    min = Math.min(min, bytes[i]);
    max = Math.max(max, bytes[i]);
  }
  if (min !== 0 || max === 0) fail(name, '需同时包含透明像素与可见像素');
  if (kind === 'button') checkLabel(item, bytes);
  if (kind === 'button' || kind === 'floor') item.pixels = bytes;
}

function checkStates(prefix, kind) {
  const states = [];
  for (const state of ['Normal', 'Highlighted', 'Pressed']) {
    const name = prefix + '_' + state;
    const item = entries.get(name);
    if (!item) { fail(name, '清单缺少状态'); continue; }
    if (item.kind !== kind) fail(name, '状态类型应为 ' + kind);
    for (const other of states) {
      if (item.width !== other.width || item.height !== other.height ||
          JSON.stringify(item.border) !== JSON.stringify(other.border))
        fail(name, '与 ' + other.name + ' 的尺寸或边距不一致');
      if (item.pixels && other.pixels && item.pixels.equals(other.pixels))
        fail(name, '与 ' + other.name + ' 的像素完全相同');
    }
    states.push(item);
  }
}

async function main() {
  const list = JSON.parse(read(path.join(root, 'sprites.json')));
  if (!Array.isArray(list) || !list.length) throw Error('sprites.json 必须是非空数组');
  const keys = new Set();
  for (const item of list) {
    const name = item?.name;
    if (typeof name !== 'string' || !name.trim() || /[\\/:*?"<>|.]/.test(name) || keys.has(name.toLowerCase())) {
      fail(String(name), '名称无效或重复');
      continue;
    }
    keys.add(name.toLowerCase());
    entries.set(name, item);
    try { await checkSprite(item); } catch (e) { fail(name, e.message); }
  }
  for (const file of fs.readdirSync(dir)) {
    const match = file.match(/^(.+)\.png(\.meta)?$/i);
    if (match && !entries.has(match[1])) fail(file, '清单未登记');
  }
  checkStates('ButtonRed', 'button');
  checkStates('ButtonJade', 'button');
  checkStates('Floor', 'floor');
  if (missingMeta.length) {
    const msg = '尚无 .meta  ' + missingMeta.join(', ');
    if (process.argv.includes('--require-meta')) errors.push(msg);
    else console.warn(msg);
  }
  for (const error of errors) console.error('× ' + error);
  console.log('清单 ' + list.length + ' 项，已检查导入配置 ' + guids.size + ' 份，错误 ' + errors.length + ' 项');
  if (errors.length) process.exitCode = 1;
}

main().catch(e => { console.error(e.message); process.exitCode = 1; });
