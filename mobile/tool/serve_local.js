// Serves the built website from backend/.../wwwroot on this PC and forwards /api and /health to the
// live Azure API, so a change can be checked in a browser (or a phone on the same Wi-Fi) before it
// is merged. Build first: mobile\publish-to-api.ps1. Then:  node mobile/tool/serve_local.js
const http = require('http');
const https = require('https');
const fs = require('fs');
const path = require('path');

const root = path.resolve(__dirname, '..', '..', 'backend', 'src', 'ECommerceSaaS.Api', 'wwwroot');
const upstream = process.env.DOKAN_API || 'https://dokan-service.azurewebsites.net';
const port = Number(process.env.PORT || 8088);

const types = { '.html': 'text/html; charset=utf-8', '.js': 'text/javascript', '.mjs': 'text/javascript', '.css': 'text/css', '.json': 'application/json', '.png': 'image/png', '.jpg': 'image/jpeg', '.svg': 'image/svg+xml', '.ico': 'image/x-icon', '.wasm': 'application/wasm', '.ttf': 'font/ttf', '.otf': 'font/otf', '.mp3': 'audio/mpeg', '.wav': 'audio/wav', '.frag': 'text/plain', '.txt': 'text/plain' };

http.createServer((req, res) => {
  const url = new URL(req.url, 'http://localhost');

  if (url.pathname.startsWith('/api') || url.pathname.startsWith('/health')) {
    const target = new URL(url.pathname + url.search, upstream);
    const headers = { ...req.headers, host: target.host };
    delete headers['accept-encoding'];
    const started = Date.now();
    const proxy = https.request(target, { method: req.method, headers }, (up) => {
      console.log(new Date().toISOString().slice(11, 19), req.method, url.pathname + url.search, '->', up.statusCode, (Date.now() - started) + 'ms');
      res.writeHead(up.statusCode, up.headers);
      up.pipe(res);
    });
    proxy.on('error', (e) => { res.writeHead(502); res.end('upstream: ' + e.message); });
    req.pipe(proxy);
    return;
  }

  let file = path.join(root, decodeURIComponent(url.pathname));
  if (!file.startsWith(root)) { res.writeHead(403); return res.end(); }
  if (!fs.existsSync(file) || fs.statSync(file).isDirectory()) file = path.join(root, 'index.html');
  res.writeHead(200, { 'content-type': types[path.extname(file)] || 'application/octet-stream', 'cache-control': 'no-cache' });
  fs.createReadStream(file).pipe(res);
}).listen(port, '0.0.0.0', () => {
  console.log(`Dokan site: http://localhost:${port}  (API -> ${upstream})`);
});
