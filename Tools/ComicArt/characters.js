// Potret karakter Volt, Phantom, Bastion (gambar vektor orisinal, gaya komik hitam pekat + aksen warna).
const L = require('./lib'), { INK, PAPER } = L;
const OUT = L.ROOT + '/Assets/Art/Characters/';
const W = 512, H = 640;
const defs = L.rough('ink', 5, 0.035) + L.rough('ink2', 9, 0.02, 9) + `<clipPath id="box"><rect width="${W}" height="${H}"/></clipPath>`;
const P = (d, fill, sw = 0, extra = '') => `<path d="${d}" fill="${fill}" ${sw ? `stroke="${INK}" stroke-width="${sw}" stroke-linejoin="round" stroke-linecap="round"` : ''} ${extra}/>`;

function backdrop(c, dark) {
  return `<rect width="${W}" height="${H}" fill="${c}"/>` + L.dots(W, H, 17, (x, y) => (y / H) * 1.05 - 0.18 + Math.abs(x - W / 2) / W * 0.35, dark) +
    L.speed(256, 270, 250, 620, 46, 0.035, INK);
}

// ---------------------------------------------------------------- VOLT
function volt() {
  const skin = '#E8BE93', sh = '#A8693F', hair = '#F2B91F', hairD = '#B57708', coat = '#34404A', coatD = '#171C22';
  return `<g filter="url(#ink)">` +
    // jaket
    P('M40 640 L62 520 L150 470 L206 436 L306 436 L362 470 L450 520 L472 640Z', coat, 10) +
    P('M306 436 L362 470 L450 520 L472 640 L330 640 L300 520Z', coatD) +
    P('M206 436 L256 560 L306 436 L300 400 L212 400Z', '#C9C2B0', 8) + P('M256 560 L306 436 L300 400 L262 420Z', INK) +
    P('M206 400 L148 452 L206 580 L256 566Z', '#E9B12C', 9) + P('M306 400 L364 452 L306 580 L256 566Z', '#8F5F0A', 9) +
    P('M96 560 L132 534 L120 572 L150 566 L100 626 L112 584 L86 590Z', '#F2B91F', 6) +
    // leher + bayangan dagu
    P('M214 350 L214 412 L256 440 L298 412 L298 350Z', sh, 8) + P('M214 372 Q256 420 298 366 L298 412 L256 440 L222 418Z', INK) +
    // kepala
    P('M164 236 Q146 232 150 262 Q154 296 174 300Z', skin, 8) + P('M348 236 Q366 232 362 262 Q358 296 338 300Z', sh, 8) +
    P('M170 190 C166 262 172 306 190 342 L236 388 Q256 398 276 388 L322 342 C340 306 346 262 342 190Z', skin, 10) +
    P('M276 190 L270 246 L284 262 L272 306 L282 322 L262 346 L270 391 L322 342 C340 306 346 262 342 190Z', sh) +
    P('M334 276 L304 322 L312 350 L322 342 C332 322 336 300 334 276Z', INK) +
    L.hatch(292, 300, 6, 30, 5, 7, 0.6, 4) + L.hatch(184, 306, 5, 20, 4, 8, -0.5, 3.4) +
    // mata
    P('M188 262 L242 272 L238 290 Q216 298 198 284Z', '#fff') + P('M324 262 L270 272 L274 290 Q296 298 314 284Z', '#EFE3C8') +
    `<circle cx="222" cy="279" r="10" fill="#2F8F9D" stroke="${INK}" stroke-width="4"/><circle cx="222" cy="279" r="3.6" fill="${INK}"/><circle cx="218" cy="274" r="3" fill="#fff"/>` +
    `<circle cx="290" cy="279" r="10" fill="#2F8F9D" stroke="${INK}" stroke-width="4"/><circle cx="290" cy="279" r="3.6" fill="${INK}"/><circle cx="286" cy="274" r="3" fill="#fff"/>` +
    P('M180 254 L246 268 L244 278 L190 266Z', INK) + P('M332 254 L266 268 L268 278 L322 266Z', INK) +
    P('M200 290 Q216 300 238 292', 'none', 4) + P('M312 290 Q296 300 274 292', 'none', 4) +
    P('M178 230 L244 250 L246 262 L180 244Z', INK) + P('M334 222 L268 250 L266 262 L332 238Z', INK) +
    // hidung, mulut menyeringai
    P('M256 276 L246 320 L262 324', 'none', 5) + P('M262 276 L270 318 L256 326Z', INK) +
    P('M212 344 Q252 356 304 332 Q296 366 254 370 Q224 368 212 344Z', '#F7F1E2', 6) + P('M232 350 V366 M254 352 V369 M276 347 V364', 'none', 3) + P('M304 332 L312 324', 'none', 6) +
    // plester di pipi + luka
    P('M184 312 L214 326 L208 340 L180 326Z', '#EFE3C8', 5) + P('M300 226 L318 300', 'none', 4) +
    // kacamata goggles di dahi
    P('M160 196 Q256 168 352 196 L350 226 Q256 200 162 226Z', '#4A2E20', 8) +
    P('M176 178 Q212 162 246 176 L246 220 Q210 232 178 222Z', '#2F8F9D', 9) + P('M266 176 Q300 162 336 178 L334 222 Q302 232 266 220Z', '#1D5B68', 9) +
    P('M188 212 L210 178 L222 178 L198 216Z', '#DDF6F4') + P('M280 212 L300 178 L308 178 L290 214Z', '#9FD3D6') +
    // rambut berduri
    P('M150 236 L128 196 L150 200 L102 138 L148 150 L112 76 L172 112 L170 40 L222 92 L252 18 L276 92 L336 36 L332 108 L402 78 L362 148 L410 146 L360 200 L384 204 L356 240 L346 190 Q300 160 256 168 Q206 162 166 190Z', hair, 11) +
    P('M276 92 L336 36 L332 108 L402 78 L362 148 L410 146 L360 200 L384 204 L356 240 L346 190 Q312 166 286 166 L300 120 L284 130Z', hairD) +
    P('M330 190 L372 132 L352 190 L366 206 L354 226Z', INK) + P('M172 190 L150 160 L196 172 L170 112 L224 162 L222 92 L252 160 L276 92 L284 160 L332 108 L312 166', 'none', 5) +
    P('M140 148 L176 168 M196 100 L216 140', 'none', 5) +
    `</g>` + bolt(70, 250, 1.1, '#FFE680') + bolt(440, 300, -1, '#FFE680');
}
const bolt = (x, y, s, c) => `<g transform="translate(${x} ${y}) scale(${s} ${Math.abs(s)})" filter="url(#ink)">` + P('M0 -90 L34 -78 L12 -30 L44 -34 L-22 70 L-2 4 L-34 10Z', c, 8) + `</g>`;

// ---------------------------------------------------------------- PHANTOM
function phantom() {
  const cloak = '#3A2A55', cloakD = '#17101F', bone = '#E9E0C9', boneD = '#9D8FA8', eye = '#C79BFF';
  return `<g filter="url(#ink)">` +
    // kabut
    P('M0 640 V470 Q50 440 70 480 Q100 430 140 470 Q180 440 200 500 L320 500 Q350 430 390 476 Q420 426 460 470 Q490 450 512 480 V640Z', INK) +
    P('M18 640 Q10 520 120 478 L200 440 L312 440 L392 478 Q502 520 494 640Z', cloak, 11) +
    P('M312 440 L392 478 Q502 520 494 640 L300 640 L286 520Z', cloakD) +
    P('M120 640 Q130 560 176 510 M176 640 Q180 580 206 530 M70 620 Q84 560 130 516', 'none', 6) +
    // tudung luar
    P('M256 30 C128 46 92 190 104 318 C110 388 146 448 206 486 L256 516 L306 486 C366 448 402 388 408 318 C420 190 384 46 256 30Z', cloak, 12) +
    P('M256 30 C384 46 420 190 408 318 C402 388 366 448 306 486 L256 516 L290 440 C360 380 372 260 340 160 C324 100 292 50 256 30Z', cloakD) +
    P('M150 130 Q116 210 122 300 M176 96 Q134 170 136 280 M150 400 Q130 350 130 320', 'none', 6) +
    // rongga hitam
    P('M256 92 C176 110 150 214 160 312 C168 386 210 446 256 470 C302 446 344 386 352 312 C362 214 336 110 256 92Z', INK, 6) +
    // topeng tengkorak
    P('M256 158 C206 160 180 204 182 260 C183 290 194 304 198 322 L204 350 L224 356 L226 400 Q256 418 286 400 L288 356 L308 350 L314 322 C318 304 329 290 330 260 C332 204 306 160 256 158Z', bone, 8) +
    P('M268 160 C306 164 332 204 330 260 C329 290 318 304 314 322 L308 350 L288 356 L286 400 Q274 408 262 409 L270 340 L284 300 L272 250 L286 206Z', boneD) +
    // rongga mata
    P('M190 262 L242 282 L238 314 Q208 326 196 300Z', INK, 5) + P('M322 262 L270 282 L274 314 Q304 326 316 300Z', INK, 5) +
    P('M202 284 L234 293 L230 304 Q212 308 204 296Z', eye) + P('M310 284 L278 293 L282 304 Q300 308 308 296Z', eye) +
    `<circle cx="220" cy="297" r="4" fill="#fff"/><circle cx="292" cy="297" r="4" fill="#fff"/>` +
    P('M256 308 L244 340 L256 334 L268 340Z', INK) +
    // gigi dan retakan
    P('M214 362 Q256 376 298 362 M226 366 V398 M241 370 V406 M256 372 V410 M271 370 V406 M286 366 V398', 'none', 5) +
    P('M232 162 L240 190 L228 206 L242 230 M300 190 L290 214 L304 232', 'none', 5) + P('M228 206 L214 214', 'none', 4) +
    L.hatch(192, 226, 6, 20, 3, 7, 0.3, 3.4) + L.hatch(300, 320, 5, -24, 1, 8, -0.4, 4) +
    // gesper jubah
    P('M256 486 L282 516 L256 552 L230 516Z', '#9B6BFF', 8) + P('M256 486 L282 516 L256 552Z', '#5A33A8') + `</g>` +
    `<g filter="url(#ink2)">` + P('M192 286 Q168 262 166 214 Q184 240 214 282Z M320 286 Q344 262 346 214 Q328 240 298 282Z', eye, 0, 'opacity=".85"') + `</g>`;
}

// ---------------------------------------------------------------- BASTION
function bastion() {
  const skin = '#C98F68', sh = '#7E4B30', steel = '#9FB0BF', steelD = '#4C5964', beard = '#5A2A18';
  const rivet = (x, y) => `<circle cx="${x}" cy="${y}" r="7" fill="#D9E2E8" stroke="${INK}" stroke-width="4"/>`;
  return `<g filter="url(#ink)">` +
    // badan + pelat bahu
    P('M30 640 L60 540 L190 450 L322 450 L452 540 L482 640Z', '#4A3B33', 10) +
    P('M4 640 C-4 540 50 470 150 458 L196 520 L170 640Z', steel, 11) + P('M508 640 C516 540 462 470 362 458 L316 520 L342 640Z', steelD, 11) +
    P('M20 566 Q90 500 176 510 M34 622 Q100 560 172 572', 'none', 7) + P('M492 566 Q422 500 336 510 M478 622 Q412 560 340 572', 'none', 7) +
    P('M60 500 L104 478 L70 540Z', '#E8EFF3') + rivet(52, 596) + rivet(148, 540) + rivet(364, 540) + rivet(460, 596) +
    P('M196 470 L256 520 L316 470 L326 640 L186 640Z', '#7A1F19', 9) + P('M256 520 L316 470 L326 640 L262 640Z', '#3D0E0B') +
    // leher
    P('M184 360 L176 462 L256 518 L336 462 L328 360Z', sh, 9) + P('M184 400 Q256 470 330 396 L336 462 L256 518 L190 470Z', INK) +
    // kepala kotak
    P('M152 180 L150 300 L172 386 L222 432 L290 432 L340 386 L362 300 L360 180Z', skin, 11) +
    P('M280 180 L276 250 L296 270 L282 320 L300 350 L290 432 L340 386 L362 300 L360 180Z', sh) +
    // janggut
    P('M150 286 L172 318 L196 330 L222 322 L256 330 L290 322 L316 330 L340 318 L362 286 L358 350 L344 400 L322 426 L306 462 L286 446 L262 486 L244 450 L216 464 L200 428 L168 400 L154 350Z', beard, 9) +
    P('M290 322 L316 330 L340 318 L362 286 L358 350 L344 400 L322 426 L306 462 L286 446 L262 486 L270 400Z', '#24100A') +
    P('M184 350 L196 396 M206 350 L214 410 M172 336 L178 376 M236 396 L240 436', 'none', 5) +
    P('M212 358 Q256 340 300 358 L290 374 Q256 364 222 374Z', INK) + P('M224 364 Q256 356 288 364', 'none', 3, 'style="stroke:#E9DCC4"') +
    P('M204 344 Q230 322 256 334 Q282 322 308 344 Q280 346 256 344 Q230 346 204 344Z', beard, 6) +
    // mata
    P('M182 254 L238 264 L234 280 Q208 284 190 274Z', '#F4ECD9') + P('M330 254 L274 264 L278 280 Q304 284 322 274Z', '#DCCDB2') +
    `<circle cx="216" cy="270" r="8" fill="${INK}"/><circle cx="296" cy="270" r="8" fill="${INK}"/><circle cx="213" cy="266" r="2.6" fill="#fff"/><circle cx="293" cy="266" r="2.6" fill="#fff"/>` +
    P('M168 232 L244 254 L242 270 L176 254Z', INK) + P('M344 232 L268 254 L270 270 L336 254Z', INK) +
    P('M192 284 Q212 294 234 286 M320 284 Q300 294 278 286', 'none', 5) +
    // hidung patah + luka
    P('M248 262 L240 304 L230 316 L256 326 L282 316 L272 300 L266 262', sh, 6) + P('M262 264 L284 316 L256 326Z', INK) +
    P('M302 222 L322 312 M300 246 L318 240 M306 270 L326 264 M312 296 L328 290', 'none', 5) + L.hatch(164, 278, 4, 20, 2, 8, 0.2, 4) +
    // helm baja
    P('M138 236 L134 168 C138 84 190 38 256 36 C322 38 374 84 378 168 L374 236 L336 222 L318 208 L194 208 L176 222Z', steel, 12) +
    P('M268 36 C322 38 374 84 378 168 L374 236 L336 222 L318 208 L276 208 L288 150Z', steelD) +
    P('M236 36 L276 36 L284 214 L270 262 L242 262 L228 214Z', '#C9D4DC', 9) + P('M258 36 L276 36 L284 214 L270 262 L258 262Z', '#5F6D79') +
    P('M140 184 Q256 158 372 184', 'none', 8) + rivet(160, 204) + rivet(206, 190) + rivet(306, 190) + rivet(352, 204) + rivet(256, 66) +
    P('M166 150 Q170 96 210 70 L214 84 Q184 106 182 148Z', '#EEF4F7') + P('M190 120 L206 150 M196 112 L204 126 M330 96 L344 140 L334 160', 'none', 5) +
    L.hatch(330, 110, 6, 34, 5, 14, 2.6, 5) + `</g>`;
}

// ---------------------------------------------------------------- RANDOM
function random() {
  return `<g filter="url(#ink)">` + P('M60 640 L90 530 L200 460 L312 460 L422 530 L452 640Z', INK, 8) +
    P('M256 60 C150 60 130 170 140 270 C146 360 196 430 256 436 C316 430 366 360 372 270 C382 170 362 60 256 60Z', INK, 10) +
    P('M196 190 Q196 120 262 120 Q326 122 324 188 Q322 226 284 250 Q274 258 274 290 L232 290 Q230 244 250 226 Q278 206 278 188 Q276 164 260 164 Q240 164 240 190Z', PAPER) +
    P('M230 312 H278 V358 H230Z', PAPER) + `</g>`;
}

const chars = { volt: [volt, '#F0B62B', '#A8410F', '#F7D36B'], phantom: [phantom, '#8E6BC9', '#2B1A4A', '#B79AE6'], bastion: [bastion, '#8FA3B3', '#33414D', '#C3D0D9'], random: [random, '#B8321F', '#4F0D0A', '#E8593F'] };
let s = 11;
for (const [name, [fn, c, dark, light]] of Object.entries(chars)) {
  L.reseed(s += 5);
  const art = fn();
  // Potret penuh untuk panel komik di HUD.
  L.render(OUT + `char_${name}.png`, W, H, `<g clip-path="url(#box)">${backdrop(c, dark)}${art}${L.splat(256, 560, 260, 70)}</g>`, defs);
  // Wajah dalam lingkaran untuk kartu, preview, dan indikator skill.
  const zoom = 'translate(128 128) scale(.64) translate(-256 -258)';
  L.render(OUT + `face_${name}.png`, 256, 256, `<g clip-path="url(#c)"><circle cx="128" cy="128" r="120" fill="${light}"/>${L.dots(256, 256, 13, (x, y) => (x + y) / 512 - 0.15, dark)}<g transform="${zoom}">${art}</g></g>
    <circle cx="128" cy="128" r="119" fill="none" stroke="${INK}" stroke-width="13" filter="url(#ink)"/>`, defs + '<clipPath id="c"><circle cx="128" cy="128" r="122"/></clipPath>');
}
