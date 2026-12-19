// Pembantu: SVG -> PNG transparan lewat Chrome/Edge headless, plus pola komik (halftone, garis kecepatan, arsir).
const fs = require('fs'), path = require('path'), os = require('os'), { execFileSync } = require('child_process');
const BROWSERS = [process.env.CHROME_PATH, 'C:/Program Files/Google/Chrome/Application/chrome.exe',
  'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', '/opt/pw-browsers/chromium'].filter(Boolean);
const browser = BROWSERS.find(p => fs.existsSync(p));
const tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'rift-comic-'));

let seed = 7;
const reseed = s => { seed = s; };
const rnd = (a = 1, b) => { seed = (seed * 1664525 + 1013904223) >>> 0; const r = seed / 4294967296; return b === undefined ? r * a : a + r * (b - a); };

const INK = '#0B0A0C', PAPER = '#F2E8D0';

// rough = garis tinta bergetar; scale = besar getaran dalam piksel.
const rough = (id, scale = 5, freq = 0.03, s = 3) => `<filter id="${id}" x="-10%" y="-10%" width="120%" height="120%">
  <feTurbulence type="fractalNoise" baseFrequency="${freq}" numOctaves="2" seed="${s}"/><feDisplacementMap in="SourceGraphic" scale="${scale}" xChannelSelector="R" yChannelSelector="G"/></filter>`;

function render(out, w, h, body, defs = '') {
  const svg = `<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" width="${w}" height="${h}" viewBox="0 0 ${w} ${h}"><defs>${defs}</defs>${body}</svg>`;
  const html = path.join(tmp, path.basename(out) + '.html');
  fs.writeFileSync(html, `<!doctype html><meta charset="utf8"><style>html,body{margin:0;background:transparent;overflow:hidden}svg{display:block}</style>${svg}`);
  fs.mkdirSync(path.dirname(out), { recursive: true });
  execFileSync(browser, ['--headless=new', '--disable-gpu', '--hide-scrollbars', '--force-device-scale-factor=1', '--allow-file-access-from-files',
    '--default-background-color=00000000', `--user-data-dir=${tmp}/profile`, `--window-size=${Math.max(w, 600)},${Math.max(h, 400) + 200}`,
    `--screenshot=${path.join(tmp, 'shot.png')}`, 'file:///' + html.replace(/\\/g, '/')], { stdio: 'ignore' });
  // Jendela Chrome punya ukuran minimum, jadi potong ke ukuran asli.
  execFileSync('python', ['-c', 'import sys;from PIL import Image;Image.open(sys.argv[1]).convert("RGBA").crop((0,0,int(sys.argv[3]),int(sys.argv[4]))).save(sys.argv[2])',
    path.join(tmp, 'shot.png'), out, String(w), String(h)]);
  console.log('ok', out);
}

// Titik halftone; f(x,y) -> 0..1 menentukan besar titik.
function dots(w, h, step, f, fill = INK, x0 = 0, y0 = 0) {
  let d = '';
  for (let j = 0, y = y0; y <= y0 + h + step; y += step / 2, j++)
    for (let x = x0 + (j % 2 ? step / 2 : 0); x <= x0 + w + step; x += step) {
      const r = Math.max(0, Math.min(1, f(x, y))) * step * 0.52;
      if (r > 0.45) d += `M${(x - r).toFixed(1)} ${y.toFixed(1)}a${r.toFixed(2)} ${r.toFixed(2)} 0 1 0 ${(2 * r).toFixed(2)} 0a${r.toFixed(2)} ${r.toFixed(2)} 0 1 0 ${(-2 * r).toFixed(2)} 0`;
    }
  return `<path d="${d}" fill="${fill}"/>`;
}

// Garis fokus manga: segitiga runcing dari tepi menuju pusat.
function speed(cx, cy, r0, r1, n, width, fill, jitter = 0.35) {
  let d = '';
  for (let i = 0; i < n; i++) {
    const a = (i + rnd(-0.4, 0.4)) / n * Math.PI * 2, w = width * rnd(0.3, 1), ri = r0 * (1 + rnd(-jitter, jitter));
    d += `M${cx + Math.cos(a) * ri} ${cy + Math.sin(a) * ri}L${cx + Math.cos(a - w) * r1} ${cy + Math.sin(a - w) * r1}L${cx + Math.cos(a + w) * r1} ${cy + Math.sin(a + w) * r1}Z`;
  }
  return `<path d="${d}" fill="${fill}"/>`;
}

// Arsir: garis-garis runcing sejajar.
function hatch(x, y, n, len, dx, dy, ang, w = 3, fill = INK) {
  let d = '';
  for (let i = 0; i < n; i++) {
    const px = x + dx * i, py = y + dy * i, l = len * rnd(0.65, 1.1), c = Math.cos(ang), s = Math.sin(ang);
    d += `M${px - s * w / 2} ${py + c * w / 2}L${px + c * l} ${py + s * l}L${px + s * w / 2} ${py - c * w / 2}Z`;
  }
  return `<path d="${d}" fill="${fill}"/>`;
}

// Ledakan "POW": poligon bintang tak beraturan.
function burst(cx, cy, rx, ry, n, inner = 0.68) {
  let p = [];
  for (let i = 0; i < n * 2; i++) {
    const a = i / (n * 2) * Math.PI * 2 - Math.PI / 2, k = i % 2 ? inner * rnd(0.9, 1.08) : rnd(0.82, 1);
    p.push(`${(cx + Math.cos(a) * rx * k).toFixed(1)},${(cy + Math.sin(a) * ry * k).toFixed(1)}`);
  }
  return p.join(' ');
}

function splat(cx, cy, r, n, fill = INK) {
  let s = '';
  for (let i = 0; i < n; i++) { const a = rnd(6.283), d = r * Math.sqrt(rnd(1)), q = rnd(0.6, 3.4) * (1.3 - d / r * 0.8); s += `<circle cx="${cx + Math.cos(a) * d}" cy="${cy + Math.sin(a) * d}" r="${q}" fill="${fill}"/>`; }
  return s;
}
module.exports = { render, dots, speed, hatch, burst, splat, rough, rnd, reseed, INK, PAPER, ROOT: path.resolve(__dirname, '../..') };
