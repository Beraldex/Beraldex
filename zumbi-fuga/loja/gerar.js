// Gera o ícone e o gráfico de destaque a partir de SVG: node gerar.js (precisa do Playwright)
const { chromium } = require('playwright');
const fs = require('fs');

const zombie = (x, y, s, r = 0) => `
<g transform="translate(${x} ${y}) rotate(${r}) scale(${s})" stroke="#1d2b14" stroke-width="12" stroke-linejoin="round">
  <ellipse cx="0" cy="0" rx="150" ry="140" fill="#8fc24a"/>
  <path d="M-60 -132 l20 -42 14 34 26 -40 8 44" fill="#4d5a2a"/>
  <circle cx="-55" cy="-25" r="46" fill="#fff6c9"/><circle cx="62" cy="-20" r="34" fill="#fff6c9"/>
  <circle cx="-45" cy="-18" r="14" fill="#1d2b14" stroke="none"/><circle cx="56" cy="-24" r="10" fill="#1d2b14" stroke="none"/>
  <path d="M-75 58 Q0 112 80 48 Q45 130 -75 58Z" fill="#3a1f1f"/>
  <path d="M-30 80 l12 24 18 -18 M30 80 l8 22 16 -30" fill="#fff6c9" stroke-width="7"/>
  <path d="M60 -105 l55 40 M75 -112 l-8 28 M100 -95 l-10 28" fill="none" stroke-width="9"/>
</g>`;

const hand = (x, y, r) => `
<path transform="translate(${x} ${y}) rotate(${r})" fill="#8fc24a" stroke="#1d2b14" stroke-width="12" stroke-linejoin="round"
 d="M-45 70 L-55 -10 Q-52 -35 -32 -20 L-22 5 L-20 -55 Q-5 -80 8 -55 L10 0 L25 -45 Q45 -62 48 -35 L35 25 L60 5 Q78 8 65 30 L35 75Z"/>`;

// carro visto de frente, lotado de sobreviventes
const car = (x, y, s) => `
<g transform="translate(${x} ${y}) scale(${s})" stroke="#2a1410" stroke-width="16" stroke-linejoin="round">
  <rect x="-300" y="150" width="120" height="130" rx="40" fill="#23252b"/><rect x="180" y="150" width="120" height="130" rx="40" fill="#23252b"/>
  <path d="M-255 -10 L-190 -190 Q-175 -225 -135 -225 L135 -225 Q175 -225 190 -190 L255 -10Z" fill="#f6b91c"/>
  <path d="M-205 -15 L-157 -165 Q-150 -183 -130 -183 L130 -183 Q150 -183 157 -165 L205 -15Z" fill="#bfe6ff"/>
  ${[[-105, '#e54438'], [0, '#338cf2'], [105, '#40bf59']].map(([cx, c]) => `
    <path d="M${cx - 48} -20 Q${cx} -95 ${cx + 48} -20Z" fill="${c}" stroke-width="10"/>
    <circle cx="${cx}" cy="-90" r="42" fill="#ffd9b3" stroke-width="10"/>
    <circle cx="${cx - 14}" cy="-95" r="7" fill="#2a1410" stroke="none"/><circle cx="${cx + 14}" cy="-95" r="7" fill="#2a1410" stroke="none"/>
    <ellipse cx="${cx}" cy="-70" rx="12" ry="10" fill="#2a1410" stroke="none"/>`).join('')}
  <rect x="-310" y="-25" width="620" height="220" rx="70" fill="#f6b91c"/>
  <circle cx="-215" cy="75" r="55" fill="#fff8c4"/><circle cx="215" cy="75" r="55" fill="#fff8c4"/>
  <rect x="-110" y="50" width="220" height="70" rx="20" fill="#3b3f48"/>
  <path d="M-60 50 v70 M0 50 v70 M60 50 v70" stroke-width="10"/>
  <rect x="-300" y="175" width="600" height="55" rx="25" fill="#c9ced8"/>
</g>`;

const sky = `<defs><radialGradient id="g" cx="50%" cy="45%" r="75%">
<stop offset="0" stop-color="#ff9a3c"/><stop offset=".55" stop-color="#8c2f5a"/><stop offset="1" stop-color="#1b1533"/></radialGradient></defs>`;

const icon = `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1024 1024">${sky}
<rect width="1024" height="1024" fill="url(#g)"/>
${zombie(512, 270, 1.35, -6)}${car(512, 660, 1.2)}${hand(150, 560, -28)}${hand(880, 545, 30)}</svg>`;

// A mesma letra do título dentro do jogo.
const font = fs.readFileSync('../unity/Assets/_Game/Resources/Fonte/BebasNeue-Regular.ttf').toString('base64');
const feature = title => `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1024 500">${sky}
<rect width="1024" height="500" fill="url(#g)"/>
${zombie(800, 140, .7, 8)}${zombie(955, 205, .5, 18)}${zombie(645, 200, .5, -14)}${car(800, 290, .65)}
<style>@font-face{font-family:Bebas;src:url(data:font/ttf;base64,${font})}</style>
<g font-family="Bebas" font-size="150" fill="#fff" stroke="#1b1533" stroke-width="14" paint-order="stroke">
${title.map((t, i) => `<text x="55" y="${240 + i * 135}">${t}</text>`).join('')}</g></svg>`;

(async () => {
  const browser = await chromium.launch();
  const page = await browser.newPage();
  async function shot(svg, w, h, file) {
    await page.setViewportSize({ width: w, height: h });
    await page.setContent(`<style>body{margin:0}svg{display:block;width:${w}px;height:${h}px}</style>${svg}`);
    await page.evaluate(() => document.fonts.ready);
    await page.screenshot({ path: file });
  }
  fs.writeFileSync('icone.svg', icon);
  await shot(icon, 1024, 1024, 'icone-1024.png');
  await shot(icon, 512, 512, 'icone-512.png');
  await shot(feature(['OUTBREAK', 'LOT']), 1024, 500, 'destaque-en.png');
  await shot(feature(['OUTBREAK', 'LOT']), 1024, 500, 'destaque-pt-BR.png');
  await shot(feature(['OUTBREAK', 'LOT']), 1024, 500, 'destaque-es.png');
  await browser.close();
})();
