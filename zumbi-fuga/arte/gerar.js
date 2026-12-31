// Desenha os sprites do jogo a partir de SVG: node gerar.js (precisa do Playwright).
// Tamanhos em potência de 2, para o Unity não redimensionar na importação.
// "_cor" é a camada branca que o jogo pinta; "_det" são os detalhes por cima.
const { chromium } = require('playwright');
const path = require('path');
const out = path.join(__dirname, '../unity/Assets/_Game/Resources/Art');

const INK = '#241a1c';
const g = (body, w = 5) => `<g stroke="${INK}" stroke-width="${w}" stroke-linejoin="round" stroke-linecap="round">${body}</g>`;
const rect = (x, y, w, h, r, fill, extra = '') => `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${r}" fill="${fill}" ${extra}/>`;
const circle = (x, y, r, fill, extra = '') => `<circle cx="${x}" cy="${y}" r="${r}" fill="${fill}" ${extra}/>`;
const shape = (d, fill, extra = '') => `<path d="${d}" fill="${fill}" ${extra}/>`;
const line = (d, extra = '') => `<path d="${d}" fill="none" ${extra}/>`;
const wheels = ys => ys.map(y => rect(3, y, 18, 40, 7, '#26272d') + rect(79, y, 18, 40, 7, '#26272d')).join('');
const lamps = (y, c) => circle(27, y, 7, c) + circle(73, y, 7, c);
const GLASS = '#bfe6ff', shine = d => line(d, 'stroke="#fff" stroke-width="4"');

// Veículos vistos de cima, com a frente para cima.
const vehicles = {
  fusca: { w: 100, h: 200, pw: 128, ph: 256,
    cor: g(shape('M50 8 C80 8 88 34 87 62 L89 140 C89 176 74 192 50 192 C26 192 11 176 11 140 L13 62 C12 34 20 8 50 8Z', '#fff')),
    det: g(wheels([34, 128]), 4) + g(
      shape('M24 68 Q50 50 76 68 L72 88 Q50 80 28 88Z', GLASS) + shape('M28 142 Q50 150 72 142 L75 160 Q50 174 25 160Z', GLASS) +
      rect(27, 94, 46, 42, 12, 'none') + lamps(27, '#fff6bd') + circle(27, 182, 5, '#e8453c') + circle(73, 182, 5, '#e8453c') +
      rect(2, 72, 11, 14, 5, '#8a8f99') + rect(87, 72, 11, 14, 5, '#8a8f99'), 4) + shine('M34 70 l10 -7') + line('M50 14 V46 M38 18 Q34 30 36 44 M62 18 Q66 30 64 44', `stroke="${INK}" stroke-width="2"`) },
  van: { w: 100, h: 200, pw: 128, ph: 256,
    cor: g(rect(11, 8, 78, 184, 22, '#fff')),
    det: g(wheels([30, 132]), 4) + g(
      shape('M18 44 Q50 32 82 44 L77 68 Q50 60 23 68Z', GLASS) + rect(22, 76, 56, 92, 8, 'none') +
      rect(17, 176, 66, 10, 4, GLASS) + lamps(22, '#fff6bd') +
      rect(28, 92, 44, 8, 3, '#8a8f99') + rect(28, 144, 44, 8, 3, '#8a8f99') +
      rect(31, 104, 38, 36, 4, '#b98a4e') + line('M31 104 L69 140 M69 104 L31 140') +
      rect(1, 46, 11, 16, 4, '#8a8f99') + rect(88, 46, 11, 16, 4, '#8a8f99'), 4) + shine('M30 46 l12 -5') },
  onibus: { w: 100, h: 300, pw: 256, ph: 512,
    cor: g(rect(9, 6, 82, 288, 16, '#fff')),
    det: g(wheels([32, 214]), 4) + g(
      rect(17, 18, 66, 28, 8, GLASS) + rect(24, 60, 52, 200, 8, 'none') + rect(33, 76, 34, 34, 5, '#8a8f99') +
      rect(33, 190, 34, 52, 5, '#8a8f99') + circle(50, 148, 17, '#d8dce4') +
      [64, 100, 136, 172, 208].map(y => rect(12, y, 8, 28, 3, GLASS) + rect(80, y, 8, 28, 3, GLASS)).join('') +
      rect(18, 274, 64, 10, 4, GLASS) + lamps(13, '#fff6bd') + line('M40 148 H60 M50 138 V158'), 4) + shine('M26 26 l14 -4') },
};

// Sobreviventes de frente. Quatro visuais; o jogo pinta a roupa.
const SKIN = ['#ffd9b3', '#c98d62', '#f2c29a', '#8d5a3b'];
const survivorBody = g(shape('M27 118 Q27 68 64 66 Q101 68 101 118Z', '#fff') +
  rect(40, 112, 20, 16, 6, '#fff') + rect(68, 112, 20, 16, 6, '#fff'));
const face = skin => circle(64, 44, 30, skin) + circle(53, 42, 4, INK, 'stroke="none"') + circle(75, 42, 4, INK, 'stroke="none"') +
  shape('M55 57 Q64 66 73 57', 'none');
const hair = [
  shape('M34 40 Q34 8 66 12 Q96 14 94 44 Q80 24 62 28 Q46 22 34 40Z', '#5b3420'),
  shape('M34 46 Q26 10 64 12 Q102 10 94 46 L86 30 Q64 22 42 30Z', '#241a1c') + circle(96, 30, 13, '#241a1c'),
  shape('M33 36 Q36 8 64 10 Q92 8 95 36Z', '#3f7a4d') + rect(30, 31, 68, 9, 4, '#3f7a4d'),
  [[40, 28], [52, 17], [68, 15], [83, 21], [91, 34]].map(([x, y]) => circle(x, y, 11, '#d88b2c')).join(''),
];
const hands = skin => circle(25, 100, 9, skin) + circle(103, 100, 9, skin);

// Zumbis: três tipos, dois quadros de caminhada.
function zombie(kind, frame) {
  const skin = ['#8fc24a', '#a7b85a', '#6fae7c'][kind], shirt = ['#6b5a8e', '#7a5c46', '#4d6a86'][kind];
  const s = frame ? 1 : -1;
  return `<g transform="rotate(${s * 4} 64 120)">` + g(
    rect(42 - s * 4, 108, 18, 18, 5, '#3b3f48') + rect(68 + s * 4, 108, 18, 18, 5, '#3b3f48') +
    shape('M36 116 L40 74 Q64 62 90 74 L94 116 L82 108 L72 118 L60 108 L48 118Z', shirt) +
    shape(`M42 82 L14 ${70 + s * 7} L10 ${84 + s * 7} L40 96Z`, skin) + shape(`M86 82 L114 ${70 - s * 7} L118 ${84 - s * 7} L88 96Z`, skin) +
    circle(64, 44, kind == 2 ? 34 : 30, skin) +
    circle(52, 40, 11, '#fff6c9') + circle(77, 41, 8, '#fff6c9') +
    circle(54, 42, 3.5, INK, 'stroke="none"') + circle(75, 40, 3, INK, 'stroke="none"') +
    shape('M48 60 Q64 74 82 57 Q70 82 48 60Z', '#3a1f1f') +
    [shape('M48 18 l6 -12 6 10 8 -12 4 15', '#4d5a2a'), shape('M36 30 Q40 6 68 12 Q94 14 92 34 L80 24 L68 30 L56 20Z', '#4a3b2a'),
      line('M70 14 l20 16 M76 10 l-4 12 M86 18 l-5 11')][kind], 4) + `</g>`;
}

const sprites = [];
for (const [name, v] of Object.entries(vehicles))
  for (const layer of ['cor', 'det']) sprites.push([`${name}_${layer}`, v.w, v.h, v.pw, v.ph, v[layer]]);
sprites.push(['sobrevivente_cor', 128, 128, 128, 128, survivorBody]);
SKIN.forEach((skin, i) => sprites.push([`sobrevivente_${i}`, 128, 128, 128, 128, g(face(skin) + hair[i] + hands(skin), 4)]));
for (let k = 0; k < 3; k++) for (let f = 0; f < 2; f++) sprites.push([`zumbi_${k}_${f}`, 128, 128, 128, 128, zombie(k, f)]);

// ---- Construções do refúgio e moeda ----
const WOOD = '#b98a4e', ROOF = '#c4473a', STONE = '#9aa0aa';
const window_ = (x, y) => rect(x, y, 22, 22, 4, '#ffe58a');
const buildings = [
  [15, 45, 80].map(x => shape(`M${x - 8} 108 V48 L${x} 34 L${x + 8} 48 V108Z`, WOOD)).join('') + rect(4, 62, 120, 12, 4, WOOD) + rect(4, 88, 120, 12, 4, WOOD),
  shape('M12 108 L64 28 L116 108Z', '#3f8f6a') + shape('M46 108 L64 62 L82 108Z', '#1f3d33') + line('M64 28 V16'),
  rect(26, 94, 76, 14, 6, WOOD, 'transform="rotate(12 64 101)"') + rect(26, 94, 76, 14, 6, WOOD, 'transform="rotate(-12 64 101)"') +
    shape('M64 22 Q96 56 84 82 Q74 102 52 94 Q32 80 46 56 Q50 70 58 66 Q50 44 64 22Z', '#f68a1c') + shape('M64 56 Q78 74 66 88 Q50 86 56 68Z', '#ffe58a'),
  rect(30, 66, 68, 44, 6, STONE) + line('M36 66 V28 M92 66 V28') + shape('M20 34 L64 10 L108 34Z', ROOF) + rect(52, 44, 24, 18, 3, WOOD) + line('M64 30 V44'),
  rect(10, 74, 108, 38, 8, '#7a5230') + [30, 64, 98].map(x => shape(`M${x} 78 q-18 -10 -12 -28 q14 4 12 18 q-2 -26 8 -34 q10 14 0 34 q6 -16 18 -14 q0 20 -26 24Z`, '#59b84c')).join(''),
  line('M38 112 L48 52 M90 112 L80 52 M44 88 L84 70 M84 88 L44 70') + rect(34, 30, 60, 26, 4, WOOD) + shape('M26 32 L64 6 L102 32Z', ROOF) + window_(53, 32),
  rect(22, 58, 84, 54, 4, '#e8d3a8') + shape('M12 62 L64 20 L116 62Z', ROOF) + rect(54, 80, 22, 32, 3, WOOD) + window_(29, 70) + window_(79, 70),
  rect(18, 50, 92, 56, 10, '#f6b91c') + rect(30, 62, 34, 30, 4, '#3b3f48') + circle(86, 76, 13, '#3b3f48') + line('M24 110 H48 M80 110 H104') + shape('M72 14 L58 40 H70 L62 56 L86 30 H72 L82 14Z', '#ffe58a'),
  rect(18, 44, 92, 68, 6, '#eef1f6') + rect(12, 34, 104, 14, 4, STONE) + shape('M56 58 H72 V70 H84 V86 H72 V98 H56 V86 H44 V70 H56Z', '#e54438'),
  rect(14, 52, 100, 60, 4, '#e9a15b') + shape('M36 54 L64 24 L92 54Z', ROOF) + circle(64, 44, 10, '#fff') + rect(54, 82, 20, 30, 3, WOOD) + window_(22, 70) + window_(84, 70),
  line('M42 114 L64 34 L86 114 M50 86 H78 M46 100 H82 M55 66 H73') + circle(64, 28, 9, '#e54438') + line('M44 14 Q32 28 44 42 M84 14 Q96 28 84 42 M30 6 Q12 28 30 50 M98 6 Q116 28 98 50'),
  rect(10, 86, 108, 24, 12, STONE) + rect(54, 52, 20, 38, 4, STONE) + rect(36, 44, 56, 14, 7, STONE) + line('M64 42 Q64 8 40 28 M64 42 Q64 8 88 28 M64 42 V12', 'stroke="#4fb6f0" stroke-width="7"'),
];
buildings.forEach((body, i) => sprites.push([`construcao_${i}`, 128, 128, 128, 128, g(body, 4)]));
sprites.push(['moeda', 64, 64, 64, 64, g(circle(32, 32, 27, '#f6c51c') + circle(32, 32, 18, '#ffe58a') + line('M32 22 V42'), 4)]);

(async () => {
  require('fs').mkdirSync(out, { recursive: true });
  const browser = await chromium.launch();
  const page = await browser.newPage();
  for (const [name, w, h, pw, ph, body] of sprites) {
    await page.setViewportSize({ width: pw, height: ph });
    await page.setContent(`<style>body{margin:0}svg{display:block}</style><svg xmlns="http://www.w3.org/2000/svg" width="${pw}" height="${ph}" viewBox="0 0 ${w} ${h}" preserveAspectRatio="none">${body}</svg>`);
    await page.screenshot({ path: `${out}/${name}.png`, omitBackground: true });
  }
  await browser.close();
  console.log(sprites.length, 'sprites');
})();
