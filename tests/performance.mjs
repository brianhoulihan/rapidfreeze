import { browser, gameURL } from './browser.mjs';

try {
  const page = await browser.newPage({ viewport: { width: 1280, height: 720 } });
  page.on('pageerror', (e) => console.error('Error:', e.message));
  await page.goto(gameURL);
  await page.click('#start');
  const result = await page.evaluate(async () => {
    const canvas = document.querySelector('canvas');
    const gl = canvas.getContext('webgl2');
    const renderer = gl.getParameter(
      gl.getExtension('WEBGL_debug_renderer_info').UNMASKED_RENDERER_WEBGL,
    );
    const deltas = [];
    const start = performance.now();
    let last = start;
    return new Promise((resolve) => {
      function frame(t) {
        if (t > last) deltas.push(t - last);
        last = t;
        if (t - start < 10000) {
          requestAnimationFrame(frame);
          return;
        }
        deltas.sort((a, b) => a - b);
        resolve({
          renderer,
          fps: Math.round((deltas.length * 1000) / (t - start)),
          median: deltas[Math.floor(deltas.length * 0.5)],
          p95: deltas[Math.floor(deltas.length * 0.95)],
          slowest: deltas.at(-1),
          width: canvas.width,
        });
      }
      requestAnimationFrame(frame);
    });
  });
  console.log(result);
  await page.screenshot({ path: 'build/speed.png' });
} finally {
  await browser.close();
}
