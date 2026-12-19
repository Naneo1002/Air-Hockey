// Sprite UI komik. Nama file sama dengan sprite lama, jadi builder dan scene tetap menunjuk ke file yang benar.
// Warna dasar putih supaya bisa diwarnai lewat Image.color; garis tinta hitam tidak ikut berubah.
const L = require('./lib'), { INK, PAPER, rnd } = L;
const O = L.ROOT + '/Assets/Art/UI/Menu/';
const defs = L.rough('ink', 4, 0.04) + L.rough('soft', 2.2, 0.06) + L.rough('big', 8, 0.02);
const poly = (p, fill, sw = 0, f = 'ink') => `<polygon points="${p}" fill="${fill}" ${sw ? `stroke="${INK}" stroke-width="${sw}" stroke-linejoin="miter" stroke-miterlimit="6"` : ''} filter="url(#${f})"/>`;
const tone = (clip, body, op = 0.26) => `<clipPath id="t"><polygon points="${clip}"/></clipPath><g clip-path="url(#t)" opacity="${op}">${body}</g>`;
const R = (n, w, h, b) => { L.reseed(n.length * 31 + w); L.render(O + n + '.png', w, h, b, defs); };

// Tombol: kotak miring, bayangan tinta keras di kanan bawah, halftone di pojok kanan.
let q = '8,12 244,7 240,104 13,108';
R('ui_button', 256, 128, poly('18,24 254,18 250,122 22,124', INK) + poly(q, '#fff', 9) +
  tone(q, L.dots(256, 128, 10, (x, y) => (x - 150) / 110 * 0.6 + (y - 60) / 60 * 0.6, INK)) +
  `<path d="M22 20 L120 17 L116 24 L24 27Z" fill="#fff" opacity=".9"/>`);
q = '8,10 243,7 241,240 11,242';
R('ui_card', 256, 256, poly('18,20 253,17 251,252 20,253', INK) + poly(q, '#fff', 9) +
  tone(q, L.dots(256, 256, 10, (x, y) => (x + y - 400) / 90, INK), 0.2));
// Panel: kertas komik dengan bingkai ganda.
q = '9,10 242,8 240,239 11,241';
R('ui_panel', 256, 256, poly('20,22 254,19 252,253 22,254', INK) + poly(q, PAPER, 11) +
  `<polygon points="23,24 228,22 226,225 25,227" fill="none" stroke="${INK}" stroke-width="2.6" filter="url(#soft)"/>` +
  tone(q, L.dots(256, 256, 9, (x, y) => (x + y - 400) / 80, '#8C1B14'), 0.4));
// Kotak narasi (dulu pil).
R('ui_pill', 96, 40, poly('3,4 93,3 91,36 4,37', '#fff', 5, 'soft'));
R('ui_pill_fill', 96, 40, poly('1,2 95,1 94,39 2,38', '#fff', 0, 'soft'));
R('ui_box', 72, 72, poly('12,12 71,11 70,71 13,71', INK, 0, 'soft') + poly('5,6 64,5 63,63 6,64', '#fff', 7, 'soft'));
R('ui_check', 72, 72, `<path d="M8 34 L20 28 L31 44 L60 8 L68 14 L34 64 L26 64Z" fill="#fff" stroke="${INK}" stroke-width="5" stroke-linejoin="round" filter="url(#soft)"/>`);
R('ui_circle', 160, 160, `<circle cx="80" cy="80" r="73" fill="#fff" stroke="${INK}" stroke-width="10" filter="url(#soft)"/>`);
// Glow = halftone memancar.
R('ui_glow', 512, 512, L.dots(512, 512, 20, (x, y) => Math.max(0, 1.12 - Math.hypot(x - 256, y - 256) / 232), '#fff'));
R('ui_gradient', 1024, 300, L.dots(1024, 300, 16, (x, y) => y / 300 * 1.15 - 0.3, INK));
R('ui_vignette', 1280, 720, L.dots(1280, 720, 16, (x, y) => Math.hypot((x - 640) / 640, (y - 360) / 360) * 1.1 - 0.95, INK) + L.speed(640, 360, 720, 1100, 90, 0.016, INK, 0.12));
R('ui_focus', 1280, 720, `<g transform="translate(640 360) scale(1 .62) translate(-640 -360)">${L.speed(640, 360, 560, 1300, 110, 0.02, '#fff', 0.25)}</g>`);
R('ui_rays', 512, 512, L.speed(256, 256, 40, 250, 26, 0.075, '#fff', 0.6));
R('ui_spark', 64, 64, `<path d="M32 2 L38 25 L62 32 L39 38 L32 62 L26 39 L2 32 L25 26Z" fill="#fff" stroke="${INK}" stroke-width="4" stroke-linejoin="miter"/>`);
R('ui_stripes', 64, 64, `<path d="M0 16 L16 0 H32 L0 32Z M0 48 L48 0 H64 L0 64Z M32 64 L64 32 V48 L48 64Z" fill="#fff" opacity=".3"/>`);
R('ui_heart', 96, 96, `<g filter="url(#soft)"><path d="M48 90 C20 66 4 50 6 28 C8 8 34 2 48 22 C62 2 88 8 90 28 C92 50 76 66 48 90Z" fill="#fff" stroke="${INK}" stroke-width="8" stroke-linejoin="round"/>
  <path d="M86 28 C87 48 72 62 48 84 C60 60 74 50 70 16 C80 14 86 20 86 28Z" fill="${INK}" opacity=".42"/><path d="M16 34 C16 22 24 16 32 18 C24 22 22 28 22 38Z" fill="#fff"/></g>`);
// Pita: kertas robek.
R('ui_ribbon', 512, 128, poly('4,38 120,30 120,116 2,122 34,80', '#B9B2A4', 6) + poly('508,38 392,30 392,116 510,122 478,80', '#B9B2A4', 6) +
  poly('66,8 446,5 449,100 63,103', '#fff', 8) + `<path d="M70 106 L120 106 L120 118Z M442 104 L392 106 L392 118Z" fill="${INK}"/>`);
// ---- sprite baru ----
L.reseed(5); const b1 = L.burst(256, 256, 244, 244, 15, 0.66); L.reseed(5); const b2 = L.burst(256, 256, 190, 190, 15, 0.66);
L.render(O + 'ui_burst.png', 512, 512, `<g transform="translate(12 14)"><polygon points="${b1}" fill="${INK}"/></g><polygon points="${b1}" fill="#fff" stroke="${INK}" stroke-width="11" stroke-linejoin="miter"/>
  <clipPath id="b"><polygon points="${b1}"/></clipPath><g clip-path="url(#b)" opacity=".28">${L.dots(512, 512, 15, (x, y) => Math.hypot(x - 256, y - 256) / 240 - 0.42, INK)}</g>`, defs);
R('ui_bubble', 256, 192, `<g filter="url(#soft)"><path d="M26 10 H230 Q248 10 248 30 V120 Q248 140 230 140 H96 L44 186 L58 140 H26 Q8 140 8 120 V30 Q8 10 26 10Z" fill="#fff" stroke="${INK}" stroke-width="9" stroke-linejoin="round"/></g>`);
// Bingkai halaman komik di tepi layar: gutter kertas + garis tinta (tengah kosong).
R('ui_frame', 128, 128, `<g filter="url(#soft)"><path fill-rule="evenodd" d="M-6 -6 H134 V134 H-6Z M14 14 V114 H114 V14Z" fill="${PAPER}"/><rect x="15" y="15" width="98" height="98" fill="none" stroke="${INK}" stroke-width="7"/></g>`);
