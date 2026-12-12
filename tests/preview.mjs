import { browser, gameURL } from './browser.mjs';
import assert from 'node:assert/strict';
try {
  const page = await browser.newPage({
    viewport: { width: 1366, height: 768 },
    reducedMotion: 'reduce',
  });
  const errors = [];
  page.on('pageerror', (e) => errors.push(e.message));
  page.on('console', (msg) => {
    if (msg.type() === 'error') errors.push(msg.text());
  });
  const time = new Date('2025-01-01T12:00:00Z');
  await page.clock.install({ time });
  await page.clock.pauseAt(new Date(time.valueOf() + 1000));
  await page.goto(gameURL);
  await page.evaluate(() => document.fonts.ready);
  const click = (selector) => page.locator(selector).click();
  const label = (selector) => page.locator(selector).innerText();
  const mode = () => page.locator('body').getAttribute('data-mode');
  const step = (ms) => page.clock.fastForward(ms);
  async function capture(file) {
    await page.screenshot({ path: 'build/' + file + '.png', timeout: 30000 });
    console.log(file, await mode(), await label('#clock'), await label('#score'));
  }
  assert.equal(await label('#clock'), '1:00');
  assert.equal(await label('#score'), '100');
  await capture('menu');
  for (const [width, height] of [
    [320, 600],
    [667, 375],
    [844, 390],
    [900, 650],
    [1024, 768],
    [1280, 800],
    [1366, 768],
  ]) {
    await page.setViewportSize({ width, height });
    await step(20);
    const overlap = await page.evaluate(() => {
      const rect = (s) => document.querySelector(s).getBoundingClientRect();
      const title = rect('h1'),
        stats = rect('.stats'),
        tools = rect('.tools');
      return (
        (title.top < stats.bottom && (title.left < stats.right || title.right > tools.left)) ||
        stats.right > tools.left ||
        rect('.actions').bottom > innerHeight
      );
    });
    assert.equal(overlap, false, `Controls overlap at ${width}×${height}`);
  }
  await click('#help');
  assert.match(await label('#costs'), /Riverbank/);
  await click('#okay');
  await click('#sound');
  assert.equal(await page.locator('#sound').getAttribute('title'), 'Unmute sound');
  await click('#sound');
  await click('#start');
  await step(1100);
  await capture('play');
  await step(1450);
  assert.equal(await label('#score'), '85');
  await capture('fall');
  await page.keyboard.press('Space');
  assert.equal(await mode(), 'paused');
  const previous = await label('#clock');
  await step(3000);
  assert.equal(await label('#clock'), previous);
  await capture('pause');
  await click('#resume');
  assert.equal(await mode(), 'play');
  await step(9150);
  await capture('course');
  await page.keyboard.press('Escape');
  await click('#restart');
  await page.keyboard.down('ArrowLeft');
  await step(510);
  assert.equal(await label('#score'), '85');
  await page.keyboard.up('ArrowLeft');
  await step(1700);
  await capture('left');
  await click('#stop');
  await click('#restart');
  await step(1050);
  await page.keyboard.down('KeyD');
  await step(850);
  await page.keyboard.up('KeyD');
  assert.match(await label('#penalty'), /Riverbank/);
  await step(61000);
  assert.equal(await mode(), 'ended');
  await capture('finish');
  await click('#replay');
  assert.equal(await label('#score'), '100');
  await click('#stop');
  await click('#break .home');
  await page.setViewportSize({ width: 390, height: 844 });
  await step(20);
  await capture('mobile');
  await click('#duration');
  await click('#choices button:last-child');
  assert.equal(await page.locator('#seconds').inputValue(), '120');
  await page.locator('#seconds').fill('3');
  await capture('duration');
  await click('#length .primary');
  assert.equal(await label('#clock'), '0:03');
  const cdp = await page.context().newCDPSession(page);
  await cdp.send('Emulation.setTouchEmulationEnabled', { enabled: true });
  await click('#start');
  await cdp.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [{ x: 330, y: 725 }] });
  await step(490);
  await cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
  await step(270);
  assert.equal(await label('#score'), '90');
  await capture('touch');
  await step(2300);
  assert.equal(await mode(), 'ended');
  assert.equal(await label('#finalScore span'), '90 / 100');
  assert.deepEqual(errors, []);
  console.log('All browser checks passed.');
} finally {
  await browser.close();
}
