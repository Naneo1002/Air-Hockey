// Arena, striker, puck, dan splash. Bentuk (alpha) arena diambil dari file yang ada supaya cocok dengan collider.
const L = require('./lib'), { INK, PAPER } = L, { execFileSync } = require('child_process'), fs = require('fs'), os = require('os'), path = require('path');
const A = L.ROOT + '/Assets/Art/', T = fs.mkdtempSync(path.join(os.tmpdir(), 'rift-arena-'));
const defs = L.rough('ink', 7, 0.02) + L.rough('soft', 4, 0.03);
const py = (code, ...a) => execFileSync('python', ['-c', code, ...a], { stdio: 'inherit' });

// Es: kertas dingin, garis tinta, goresan, halftone di sudut. Lingkaran & busur gawang di posisi yang sama.
L.reseed(21);
let scr = ''; for (let i = 0; i < 46; i++) { const x = L.rnd(60, 1020), y = L.rnd(260, 2070), a = L.rnd(3.14), l = L.rnd(40, 170); scr += L.hatch(x, y, 1 + (L.rnd(3) | 0), l, 9, 12, a, 3.2, '#9FA9AC'); }
const line = (d, c, w) => `<path d="${d}" fill="none" stroke="${INK}" stroke-width="${w + 14}"/><path d="${d}" fill="none" stroke="${c}" stroke-width="${w}"/>`;
const gT = 'M192 190 V204 A348 273 0 0 0 888 204 V190', gB = 'M192 2138 V2124 A348 273 0 0 1 888 2124 V2138', circ = 'M302 1164 a238 238 0 1 0 476 0 a238 238 0 1 0 -476 0';
L.render(T + '/bg.png', 1080, 2328, `<rect width="1080" height="2328" fill="#EDE7D6"/>` +
  L.dots(1080, 2328, 22, (x, y) => (Math.abs(x - 540) / 540) ** 2 * 0.45 + (Math.abs(y - 1164) / 1164) ** 2 * 0.5 - 0.22, '#C9C6BA') +
  `<path d="${gT}" fill="#8FB6C4" opacity=".75"/><path d="${gB}" fill="#D98A78" opacity=".75"/><rect y="0" width="1080" height="204" fill="#8FB6C4"/><rect y="2124" width="1080" height="204" fill="#D98A78"/>` +
  L.dots(1080, 480, 20, (x, y) => 0.75 - y / 480, '#1F5A73') + `<g transform="translate(0 1848)">${L.dots(1080, 480, 20, (x, y) => y / 480 - 0.25, '#8C1B14')}</g>` + scr +
  `<g filter="url(#ink)">${line('M-20 1164 H302 M778 1164 H1100', '#2F7F98', 22)}${line(circ, '#2F7F98', 22)}${line(gT, '#C2261D', 22)}${line(gB, '#C2261D', 22)}<circle cx="540" cy="1164" r="40" fill="#C2261D" stroke="${INK}" stroke-width="9"/></g>` +
  L.splat(250, 700, 130, 26, '#5B5A58') + L.splat(850, 1640, 150, 30, '#5B5A58'), defs);
py(`import sys
from PIL import Image
a=Image.open(sys.argv[1]).convert('RGBA').split()[3];i=Image.open(sys.argv[2]).convert('RGBA');i.putalpha(a);i.save(sys.argv[1])`, A + 'Bg.png', T + '/bg.png');

// Dinding: baja gelap, tepi tinta tebal, garis biru di sisi AI dan merah di sisi pemain.
let pl = ''; for (let y = 0; y < 2542; y += 182) pl += `<path d="M-10 ${y} H1860" stroke="${INK}" stroke-width="9"/>` + [60, 300, 1540, 1780].map(x => `<circle cx="${x}" cy="${y + 90}" r="13" fill="#7C8890" stroke="${INK}" stroke-width="7"/>`).join('') + L.hatch(L.rnd(80, 260), y + 40, 5, 70, 10, 20, 0.5, 7) + L.hatch(L.rnd(1500, 1640), y + 60, 5, 70, 10, 18, 0.5, 7);
L.render(T + '/bd.png', 1842, 2542, `<rect width="1842" height="2542" fill="#3C464D"/>` + L.dots(1842, 2542, 26, (x) => Math.abs(x - 921) / 921 * 1.3 - 0.45, '#1B2024') + `<g filter="url(#ink)">${pl}</g>`, defs);
py(`import sys
from PIL import Image,ImageFilter,ImageChops,ImageDraw
for n in sys.argv[2:]:
    a=Image.open(n).convert('RGBA').split()[3]; i=Image.open(sys.argv[1]).convert('RGB'); W,H=i.size
    pad=Image.new('L',(W+160,H+160),255); pad.paste(a,(80,80))
    def band(r):
        # piksel dinding sejauh < r dari lubang arena
        s=4; p=pad.resize((pad.width//s,pad.height//s)).point(lambda v:0 if v<128 else 255)
        k=max(1,r//s); p=p.filter(ImageFilter.MinFilter(2*k+1)).resize(pad.size,Image.BICUBIC).crop((80,80,80+W,80+H))
        return p.point(lambda v:255 if v<128 else 0)
    team=Image.new('RGB',(W,H),(194,38,29)); ImageDraw.Draw(team).rectangle((0,0,W,H//2),fill=(47,127,152))
    ink=Image.new('RGB',(W,H),(11,10,12))
    i.paste(ink,(0,0),band(72)); i.paste(team,(0,0),band(58)); i.paste(ink,(0,0),band(22))
    i=i.convert('RGBA'); i.putalpha(a); i.save(n); print('ok',n)`, T + '/bd.png', A + 'BgBorder.png', A + 'BgBorderPU.png');

// Striker dilihat dari atas: pinggiran, cekungan, gagang, bayangan tinta, halftone.
function striker(name, light, base, dark, deep) {
  L.reseed(9);
  L.render(A + name + '.png', 1024, 1024, `<clipPath id="o"><circle cx="512" cy="512" r="490"/></clipPath><clipPath id="i"><circle cx="512" cy="512" r="356"/></clipPath><clipPath id="k"><circle cx="512" cy="512" r="186"/></clipPath><g filter="url(#soft)">` +
    `<circle cx="512" cy="512" r="484" fill="${base}"/><g clip-path="url(#o)"><path d="M1024 200 V1024 H200 Q760 900 1024 200Z" fill="${dark}"/>${L.dots(1024, 1024, 34, (x, y) => (x + y) / 2048 * 1.7 - 0.72, deep)}<path d="M110 470 A410 410 0 0 1 440 108 L448 150 A366 366 0 0 0 152 478Z" fill="#fff"/></g><circle cx="512" cy="512" r="482" fill="none" stroke="${INK}" stroke-width="44"/>` +
    `<circle cx="512" cy="512" r="356" fill="${deep}"/><g clip-path="url(#i)"><circle cx="560" cy="570" r="330" fill="${dark}"/><path d="M512 512 L900 620 L900 900 L620 900Z" fill="${INK}"/>${L.hatch(250, 560, 7, 120, 22, 34, 0.75, 16)}</g><circle cx="512" cy="512" r="356" fill="none" stroke="${INK}" stroke-width="26"/>` +
    `<circle cx="512" cy="512" r="186" fill="${light}"/><g clip-path="url(#k)"><path d="M720 380 V720 H380 Q640 660 720 380Z" fill="${base}"/>${L.dots(1024, 1024, 26, (x, y) => (x + y - 900) / 420, dark)}<path d="M380 500 Q390 390 500 372 L504 408 Q424 426 414 506Z" fill="#fff"/></g><circle cx="512" cy="512" r="186" fill="none" stroke="${INK}" stroke-width="30"/></g>`, defs);
}
striker('PlayerRed', '#FF8A6B', '#D5301F', '#8C1B14', '#4F0D0A');
striker('PlayerBlue', '#8ED3E6', '#2F8FB3', '#1B566F', '#0C2C3B');
L.reseed(4);
L.render(A + 'Puck.png', 700, 700, `<clipPath id="o"><circle cx="350" cy="350" r="330"/></clipPath><g filter="url(#soft)"><circle cx="350" cy="350" r="326" fill="#34343A"/><g clip-path="url(#o)">${L.dots(700, 700, 30, (x, y) => (x + y) / 1400 * 1.6 - 0.6, INK)}<path d="M70 330 A285 285 0 0 1 300 72 L306 108 A250 250 0 0 0 106 336Z" fill="#fff"/></g>
  <circle cx="350" cy="350" r="322" fill="none" stroke="${INK}" stroke-width="44"/><circle cx="350" cy="350" r="214" fill="#E9B12C" stroke="${INK}" stroke-width="22"/><path d="M392 170 L262 372 L346 366 L300 530 L446 308 L360 316Z" fill="${INK}"/></g>`, defs);

// Splash: gambar tim yang sama, dicetak ulang ala komik (warna kusam, halftone, noda tinta, bingkai).
L.reseed(33);
const src = 'file:///' + (L.ROOT + '/Assets/Art/UI/SplashScreen.jpg').replace(/\\/g, '/').replace(/ /g, '%20');
L.render(T + '/sp.png', 1920, 1080, `<image href="${src}" width="1920" height="1080" style="filter:saturate(.85) contrast(1.15) brightness(1.4) sepia(.14)"/>` +
  `<g style="mix-blend-mode:multiply">${L.dots(1920, 1080, 16, (x, y) => 0.5 - y / 620, '#16222E')}${L.dots(1920, 1080, 16, (x, y) => (y - 620) / 620 + Math.abs(x - 960) / 2600 - 0.1, '#16222E')}<rect width="1920" height="1080" fill="#F8EED6"/></g>` +
  L.speed(960, 560, 1010, 1500, 80, 0.012, INK, 0.1) + L.splat(330, 560, 260, 60) + L.splat(1600, 560, 260, 60), defs);
py(`import sys
from PIL import Image
Image.open(sys.argv[1]).convert('RGB').save(sys.argv[2],quality=92)`, T + '/sp.png', L.ROOT + '/Assets/Art/UI/SplashScreenComic.jpg');
