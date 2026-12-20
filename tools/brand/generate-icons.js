/*
 * Builds every app icon from the Dokan logo.
 *
 *   npm install sharp
 *   node tools/brand/generate-icons.js
 *
 * Source: docs/brand/dokan-logo.png — the "Bengali Cart Name" tile, an orange trolley of
 * groceries over দোকান on a teal gradient. The teal is replaced by the app's green (GROUND_FROM/TO).
 * Replace that file with a higher-resolution
 * export of the same artwork and re-run; nothing else needs to change.
 *
 * The tile is not simply resized. The artwork is lifted off its background and the teal
 * is re-derived as a gradient, so every icon is rebuilt at its native size instead of
 * inheriting the source's compression and the soft light glow around its edge.
 *
 * Writes:
 *   mobile/android/.../mipmap-<density>/ic_launcher.png              legacy square icon
 *   mobile/android/.../mipmap-<density>/ic_launcher_background.png   adaptive background layer
 *   mobile/android/.../mipmap-<density>/ic_launcher_foreground.png   adaptive foreground layer
 *   mobile/android/.../mipmap-<density>/ic_launcher_monochrome.png   Android 13 themed icon
 *   mobile/android/.../mipmap-anydpi-v26/ic_launcher.xml
 *   mobile/ios/.../AppIcon.appiconset/Icon-App-<size>.png
 *   mobile/web/icons/<name>.png, mobile/web/favicon.png
 *   mobile/assets/brand/dokan-logo.png                              the in-app mark (trolley, no name)
 *   docs/brand/dokan-logo-art.png, dokan-logo-1024.png
 */
const sharp = require('sharp');
const fs = require('fs');
const path = require('path');

const ROOT = path.resolve(__dirname, '..', '..');
const SRC = path.join(ROOT, 'docs', 'brand', 'dokan-logo.png');
const ANDROID = path.join(ROOT, 'mobile', 'android', 'app', 'src', 'main', 'res');
const IOS = path.join(ROOT, 'mobile', 'ios', 'Runner', 'Assets.xcassets', 'AppIcon.appiconset');
const WEB = path.join(ROOT, 'mobile', 'web');
const BRAND = path.join(ROOT, 'docs', 'brand');

const CORNER_RADIUS = 22 / 156;   // of the tile's width
const EDGE_INSET = 7 / 156;       // the tile's lit rim, which is not artwork

// Adaptive icons are drawn on a 108dp grid and only the middle is ever visible, so the
// artwork is scaled until its furthest pixel sits this far from centre.
const ANDROID_SAFE_RADIUS = 35 / 108;
const MASKABLE_SAFE_RADIUS = 0.38;   // a PWA maskable safe circle is 40% of the icon

const DENSITIES = { mdpi: 1, hdpi: 1.5, xhdpi: 2, xxhdpi: 3, xxxhdpi: 4 };
const IOS_SIZES = {
  'Icon-App-20x20@1x': 20, 'Icon-App-20x20@2x': 40, 'Icon-App-20x20@3x': 60,
  'Icon-App-29x29@1x': 29, 'Icon-App-29x29@2x': 58, 'Icon-App-29x29@3x': 87,
  'Icon-App-40x40@1x': 40, 'Icon-App-40x40@2x': 80, 'Icon-App-40x40@3x': 120,
  'Icon-App-60x60@2x': 120, 'Icon-App-60x60@3x': 180,
  'Icon-App-76x76@1x': 76, 'Icon-App-76x76@2x': 152,
  'Icon-App-83.5x83.5@2x': 167, 'Icon-App-1024x1024@1x': 1024,
};

// --- lifting the artwork off its background ---------------------------------

/**
 * Unmistakable teal. Used only to choose pixels to fit the gradient against — never to
 * cut the artwork, because the broccoli is a dark green that sits very close to it.
 */
const seedGround = (r, g, b) => g > r + 40 && Math.abs(g - b) < 26 && b > r + 20 && g < 180;

/** Outside the tile's rounded edge, plus the few pixels of lit rim just inside it. */
const outsideTile = (x, y, size, inset) => {
  const r = Math.round(CORNER_RADIUS * size) - inset;
  const lo = inset, hi = size - 1 - inset;
  if (x < lo || x > hi || y < lo || y > hi) return true;
  const cx = Math.min(Math.max(x, lo + r), hi - r);
  const cy = Math.min(Math.max(y, lo + r), hi - r);
  return (x - cx) ** 2 + (y - cy) ** 2 > r * r;
};

/** Least squares fit of `channel = a*x + b*y + c` over the pixels `pick` accepts. */
function fitPlane(data, w, h, channel, pick) {
  let sxx = 0, sxy = 0, syy = 0, sx = 0, sy = 0, n = 0, sxz = 0, syz = 0, sz = 0;
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    if (!pick(x, y)) continue;
    const z = data[(y * w + x) * 4 + channel];
    sxx += x * x; sxy += x * y; syy += y * y; sx += x; sy += y; n++;
    sxz += x * z; syz += y * z; sz += z;
  }
  if (n < 12) throw new Error('not enough background pixels to fit the gradient');
  const M = [[sxx, sxy, sx], [sxy, syy, sy], [sx, sy, n]], v = [sxz, syz, sz];
  for (let c = 0; c < 3; c++) {                 // Gauss-Jordan with partial pivoting
    let p = c;
    for (let r = c + 1; r < 3; r++) if (Math.abs(M[r][c]) > Math.abs(M[p][c])) p = r;
    [M[c], M[p]] = [M[p], M[c]]; [v[c], v[p]] = [v[p], v[c]];
    for (let r = 0; r < 3; r++) {
      if (r === c) continue;
      const f = M[r][c] / M[c][c];
      for (let q = c; q < 3; q++) M[r][q] -= f * M[c][q];
      v[r] -= f * v[c];
    }
  }
  return [v[0] / M[0][0], v[1] / M[1][1], v[2] / M[2][2]];
}

/** Drop stray islands left behind by the tile's corner highlight. */
function dropSpecks(data, w, h, minArea) {
  const seen = new Uint8Array(w * h);
  for (let p = 0; p < w * h; p++) {
    if (seen[p] || data[p * 4 + 3] < 40) continue;
    const island = [p]; seen[p] = 1;
    for (let k = 0; k < island.length; k++) {
      const q = island[k], qx = q % w, qy = (q / w) | 0;
      for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) {
        const nx = qx + dx, ny = qy + dy;
        if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
        const n = ny * w + nx;
        if (!seen[n] && data[n * 4 + 3] >= 40) { seen[n] = 1; island.push(n); }
      }
    }
    if (island.length < minArea) for (const q of island) data[q * 4 + 3] = 0;
  }
}

/** How far a pixel may sit from the fitted gradient and still count as background. */
const GROUND_TOLERANCE = 34;

async function liftArtwork() {
  const { data, info } = await sharp(SRC).ensureAlpha().raw()
    .toBuffer({ resolveWithObject: true });
  const { width: w, height: h } = info;
  const inset = Math.max(2, Math.round(EDGE_INSET * w));

  const isSeed = (x, y) => {
    const i = (y * w + x) * 4;
    return !outsideTile(x, y, w, inset) && seedGround(data[i], data[i + 1], data[i + 2]);
  };
  const plane = [0, 1, 2].map((k) => fitPlane(data, w, h, k, isSeed));
  const ground = (x, y) => plane.map(([a, b, c]) => a * x + b * y + c);

  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    const i = (y * w + x) * 4;
    if (outsideTile(x, y, w, inset)) { data[i + 3] = 0; continue; }
    const g = ground(x, y);
    const d = Math.hypot(data[i] - g[0], data[i + 1] - g[1], data[i + 2] - g[2]);
    if (d < GROUND_TOLERANCE) data[i + 3] = 0;
  }
  dropSpecks(data, w, h, Math.max(24, Math.round(w * h / 900)));

  let minX = w, maxX = -1, minY = h, maxY = -1;
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    if (data[(y * w + x) * 4 + 3] > 200) {
      if (x < minX) minX = x; if (x > maxX) maxX = x;
      if (y < minY) minY = y; if (y > maxY) maxY = y;
    }
  }
  const box = { left: minX, top: minY, width: maxX - minX + 1, height: maxY - minY + 1 };
  const cx = (minX + maxX) / 2, cy = (minY + maxY) / 2;
  let radius = 0;
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    if (data[(y * w + x) * 4 + 3] > 40) {
      const r = Math.hypot(x - cx, y - cy);
      if (r > radius) radius = r;
    }
  }
  const png = await sharp(data, { raw: { width: w, height: h, channels: 4 } })
    .extract(box).png().toBuffer();
  return { png, box, radius, plane, source: w };
}

// --- the pieces every platform is cut from -----------------------------------

const clamp = (n) => (n < 0 ? 0 : n > 255 ? 255 : Math.round(n));

/**
 * The ground is the app's own green, not the logo's teal, so the icon on the phone matches the
 * app it opens: forestLight in the top-left corner to forest in the bottom-right, the same
 * diagonal as the bottom bar (mobile/lib/core/theme.dart). Change both together.
 */
const GROUND_FROM = [0x2A, 0x6B, 0x4F];   // AppColors.forestLight
const GROUND_TO = [0x14, 0x38, 0x2C];     // AppColors.forest

/** The green ground at whatever size is asked. (The teal plane is only used to lift the artwork.) */
function gradient(_artwork, size) {
  const buf = Buffer.alloc(size * size * 3);
  const span = Math.max(1, 2 * (size - 1));
  for (let Y = 0; Y < size; Y++) for (let X = 0; X < size; X++) {
    const t = (X + Y) / span, p = (Y * size + X) * 3;
    for (let k = 0; k < 3; k++) buf[p + k] = clamp(GROUND_FROM[k] + (GROUND_TO[k] - GROUND_FROM[k]) * t);
  }
  return sharp(buf, { raw: { width: size, height: size, channels: 3 } });
}

const roundedMask = (size) => Buffer.from(
  `<svg xmlns="http://www.w3.org/2000/svg" width="${size}" height="${size}">
     <rect width="${size}" height="${size}" rx="${Math.round(CORNER_RADIUS * size)}" fill="#fff"/></svg>`);

/** The tile as designed: the gradient, with the artwork placed back where it sat. */
async function square(artwork, size) {
  const scale = size / artwork.source;
  const art = await sharp(artwork.png)
    .resize(Math.max(1, Math.round(artwork.box.width * scale)),
            Math.max(1, Math.round(artwork.box.height * scale)), { kernel: 'lanczos3' })
    .png().toBuffer();
  return gradient(artwork, size).composite([{
    input: art,
    left: Math.round(artwork.box.left * scale),
    top: Math.round(artwork.box.top * scale),
  }]).png().toBuffer();
}

/** The same tile with its corners rounded away, for the legacy launcher icon. */
async function tile(artwork, size) {
  return sharp(await square(artwork, size))
    .composite([{ input: roundedMask(size), blend: 'dest-in' }])
    .png().toBuffer();
}

/** Artwork alone, centred and scaled so its furthest pixel lands on `safeRadius`. */
async function centred(artwork, size, safeRadius, withGround) {
  const scale = (safeRadius * size) / artwork.radius;
  const w = Math.max(1, Math.round(artwork.box.width * scale));
  const h = Math.max(1, Math.round(artwork.box.height * scale));
  const art = await sharp(artwork.png).resize(w, h, { kernel: 'lanczos3' }).png().toBuffer();
  const base = withGround
    ? gradient(artwork, size)
    : sharp({ create: { width: size, height: size, channels: 4,
              background: { r: 0, g: 0, b: 0, alpha: 0 } } });
  return base.composite([{
    input: art,
    left: Math.round((size - w) / 2),
    top: Math.round((size - h) / 2),
  }]).png().toBuffer();
}

/**
 * Flat white layer for Android 13 themed icons.
 *
 * Keying on alpha alone fills the trolley in and the mark becomes a lump. Keying on
 * brightness keeps only the pale parts — the trolley's cream outline, the milk carton
 * and the lettering — which reads as a drawing of a trolley instead.
 */
const MONOCHROME_CUTOFF = 0.62 * 255;

async function silhouette(artwork, size) {
  const layer = await centred(artwork, size, ANDROID_SAFE_RADIUS, false);
  const { data, info } = await sharp(layer).raw().toBuffer({ resolveWithObject: true });
  for (let p = 0; p < info.width * info.height; p++) {
    const i = p * 4;
    const lum = 0.2126 * data[i] + 0.7152 * data[i + 1] + 0.0722 * data[i + 2];
    const on = data[i + 3] > 110 && lum >= MONOCHROME_CUTOFF;
    data[i] = data[i + 1] = data[i + 2] = 255;
    data[i + 3] = on ? 255 : 0;
  }
  return sharp(data, { raw: { width: info.width, height: info.height, channels: 4 } })
    .png().toBuffer();
}

/**
 * The trolley without দোকান under it, for inside the app, where the shop's name is already
 * written beside the mark. The artwork is cut at the widest empty band in its lower half,
 * which is the gap between the wheels and the lettering.
 */
async function trolleyOnly(artwork) {
  const { data, info } = await sharp(artwork.png).raw().toBuffer({ resolveWithObject: true });
  const { width: w, height: h } = info;
  const empty = (y) => {
    for (let x = 0; x < w; x++) if (data[(y * w + x) * 4 + 3] > 40) return false;
    return true;
  };
  let best = null, run = null;
  for (let y = Math.floor(h / 2); y < h; y++) {
    if (empty(y)) { if (!run) run = { top: y, len: 0 }; run.len++; if (!best || run.len > best.len) best = { ...run }; }
    else run = null;
  }
  if (!best) throw new Error('could not find the gap between the trolley and the name');
  const png = await sharp(artwork.png).extract({ left: 0, top: 0, width: w, height: best.top }).trim().png().toBuffer();
  const meta = await sharp(png).metadata();
  return { ...artwork, png, box: { left: 0, top: 0, width: meta.width, height: meta.height },
    radius: Math.hypot(meta.width, meta.height) / 2 };
}

/** The in-app mark: the trolley alone, centred on the green tile with its corners rounded. */
async function mark(artwork, size) {
  const trolley = await trolleyOnly(artwork);
  return sharp(await centred(trolley, size, 0.40, true))
    .composite([{ input: roundedMask(size), blend: 'dest-in' }])
    .png().toBuffer();
}

// --- writing ------------------------------------------------------------------

const write = (file, buf) => {
  fs.mkdirSync(path.dirname(file), { recursive: true });
  fs.writeFileSync(file, buf);
  return path.relative(ROOT, file).replace(/\\/g, '/');
};

const ADAPTIVE_XML = `<?xml version="1.0" encoding="utf-8"?>
<adaptive-icon xmlns:android="http://schemas.android.com/apk/res/android">
    <background android:drawable="@mipmap/ic_launcher_background" />
    <foreground android:drawable="@mipmap/ic_launcher_foreground" />
    <monochrome android:drawable="@mipmap/ic_launcher_monochrome" />
</adaptive-icon>
`;

async function main() {
  if (!fs.existsSync(SRC)) throw new Error(`missing source logo: ${SRC}`);
  const meta = await sharp(SRC).metadata();
  const artwork = await liftArtwork();
  let count = 0;

  for (const [density, factor] of Object.entries(DENSITIES)) {
    const dir = path.join(ANDROID, `mipmap-${density}`);
    const legacy = Math.round(48 * factor);    // the launcher icon is 48dp
    const layer = Math.round(108 * factor);    // adaptive layers are 108dp
    write(path.join(dir, 'ic_launcher.png'), await tile(artwork, legacy));
    write(path.join(dir, 'ic_launcher_background.png'),
      await gradient(artwork, layer).png().toBuffer());
    write(path.join(dir, 'ic_launcher_foreground.png'),
      await centred(artwork, layer, ANDROID_SAFE_RADIUS, false));
    write(path.join(dir, 'ic_launcher_monochrome.png'), await silhouette(artwork, layer));
    count += 4;
  }
  write(path.join(ANDROID, 'mipmap-anydpi-v26', 'ic_launcher.xml'), ADAPTIVE_XML);
  count++;

  for (const [name, size] of Object.entries(IOS_SIZES)) {
    // iOS applies its own mask and rejects alpha, so these stay square and opaque
    write(path.join(IOS, `${name}.png`),
      await sharp(await square(artwork, size)).removeAlpha().png().toBuffer());
    count++;
  }

  for (const size of [192, 512]) {
    write(path.join(WEB, 'icons', `Icon-${size}.png`), await square(artwork, size));
    write(path.join(WEB, 'icons', `Icon-maskable-${size}.png`),
      await centred(artwork, size, MASKABLE_SAFE_RADIUS, true));
    count += 2;
  }
  write(path.join(WEB, 'icons', 'apple-touch-icon.png'), await square(artwork, 180));
  write(path.join(WEB, 'favicon.png'), await square(artwork, 32));
  // The mark inside the app (home header, top-left): the trolley alone, the name sits beside it.
  write(path.join(ROOT, 'mobile', 'assets', 'brand', 'dokan-logo.png'), await mark(artwork, 192));
  write(path.join(BRAND, 'dokan-logo-art.png'), artwork.png);
  write(path.join(BRAND, 'dokan-logo-1024.png'), await square(artwork, 1024));
  count += 5;

  const corner = (x, y) => '#' + [0, 1, 2]
    .map((k) => clamp(GROUND_FROM[k] + (GROUND_TO[k] - GROUND_FROM[k]) * ((x + y) / Math.max(1, 2 * (meta.width - 1)))).toString(16).padStart(2, '0')).join('').toUpperCase();
  console.log(`source ${meta.width}x${meta.height} · artwork ${artwork.box.width}x${artwork.box.height}` +
    ` · ground ${corner(0, 0)} → ${corner(meta.width - 1, meta.height - 1)} · ${count} files written`);
  if (meta.width < 512) {
    console.warn(`\n  NOTE: the source is only ${meta.width}px wide. Android is fine, but the ` +
      `1024px iOS\n  icon is upscaled and will look soft. Drop a larger export at\n  ` +
      `docs/brand/dokan-logo.png and re-run to fix it.`);
  }
}

main().catch((err) => { console.error(err.message); process.exit(1); });
