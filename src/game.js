import './style.css';
import { Run, penalties } from './course.js';
import { createScene } from './scene.js';
import { soundEffects } from './audio.js';

const $ = (id) => document.getElementById(id);
const panel = $('panel'),
  sound = soundEffects(),
  down = new Set(),
  pointers = new Map();
const reduced = matchMedia('(prefers-reduced-motion: reduce)');
const names = { hole: 'Ice hole', branch: 'Branch', bank: 'Riverbank' };
let seconds = 60,
  run = new Run(seconds),
  mode = 'menu',
  muted = false,
  last = performance.now();
let paint, setDusk, previousImpact, clearHit;
try {
  ({ paint, setDusk } = createScene($('arena')));
} catch (err) {
  $('error').hidden = false;
  throw err;
}

function clock(value) {
  const time = Math.ceil(value);
  return Math.floor(time / 60) + ':' + String(time % 60).padStart(2, '0');
}

function updateStats() {
  $('score').textContent = run.points;
  $('clock').textContent = clock(run.remaining);
}

function setMode(next) {
  mode = document.body.dataset.mode = next;
  $('duration').disabled = next !== 'menu';
  $('duration').title = next === 'menu' ? 'Set run duration' : 'Time remaining';
  $('duration').setAttribute('aria-label', $('duration').title);
  down.clear();
  pointers.clear();
  document.querySelectorAll('.pushed').forEach((b) => b.classList.remove('pushed'));
  if (next !== 'play') sound.skate(null);
  last = performance.now();
}

function openPanel(title, section) {
  $('panelTitle').textContent = title;
  for (const id of ['guide', 'length', 'break', 'result']) $(id).hidden = id !== section;
  panel.querySelector('.close').hidden = section === 'result';
  panel.showModal();
  $(section).querySelector('.primary').focus();
}

function start() {
  panel.close();
  document.activeElement.blur();
  run = new Run(seconds, Math.floor(Math.random() * 4294967296));
  previousImpact = null;
  $('penalty').classList.remove('hit');
  setMode('play');
  updateStats();
  sound.enable();
  sound.start();
}

function home() {
  panel.close();
  run = new Run(seconds);
  setMode('menu');
  updateStats();
  paint(run, 0, true, false);
}

function pause() {
  if (mode !== 'play') return;
  setMode('paused');
  openPanel('Paused', 'break');
}
function dismiss() {
  if (mode === 'ended') return home();
  panel.close();
  if (mode === 'paused') setMode('play');
}

function breakdown(summary) {
  return Object.keys(penalties)
    .map((kind) => {
      const count = summary ? run.hits[kind] : 1;
      const loss = summary ? run.losses[kind] : penalties[kind];
      return (
        '<li>' +
        names[kind] +
        (summary ? ' × ' + count : '') +
        '<span>' +
        (loss ? '−' + loss : '0') +
        '</span></li>'
      );
    })
    .join('');
}

function end() {
  setMode('ended');
  $('finalScore').querySelector('span').textContent = run.points + ' / 100';
  $('summary').textContent = Math.round(run.s) + ' m skated in ' + clock(seconds);
  $('totals').innerHTML = breakdown(true);
  openPanel(run.points === 100 ? 'Perfect run!' : 'Run complete', 'result');
  sound.finish();
}

function selectLighting(light) {
  if (document.body.dataset.light === light) return;
  const dusk = light === 'dusk';
  document.body.dataset.light = light;
  $('day').setAttribute('aria-pressed', String(!dusk));
  $('dusk').setAttribute('aria-pressed', String(dusk));
  setDusk(dusk);
  paint(run, 0, true, false);
}

for (const button of $('lighting').children) {
  button.onclick = () => selectLighting(button.id);
}

$('start').onclick = $('restart').onclick = $('replay').onclick = start;
$('stop').onclick = pause;
$('okay').onclick = $('resume').onclick = panel.querySelector('.close').onclick = dismiss;
panel.addEventListener('cancel', (e) => {
  e.preventDefault();
  dismiss();
});
panel.querySelectorAll('.home').forEach((button) => (button.onclick = home));
$('help').onclick = () => {
  $('costs').innerHTML = breakdown(false);
  openPanel('How to play', 'guide');
};
function highlightTime() {
  for (const button of $('choices').children)
    button.classList.toggle('selected', Number(button.textContent) === Number($('seconds').value));
}
$('duration').onclick = () => {
  $('seconds').value = seconds;
  highlightTime();
  openPanel('Run duration', 'length');
};
$('seconds').oninput = highlightTime;
for (const button of $('choices').children)
  button.onclick = () => {
    $('seconds').value = button.textContent;
    highlightTime();
  };
$('length').onsubmit = (e) => {
  e.preventDefault();
  seconds = Number($('seconds').value);
  home();
};

function icon(button, href, label) {
  button.title = label;
  button.setAttribute('aria-label', label);
  button.querySelector('use').setAttribute('href', '#' + href);
}
$('sound').onclick = () => {
  muted = !muted;
  sound.enable();
  sound.mute(muted);
  icon($('sound'), muted ? 'muted' : 'speaker', muted ? 'Unmute sound' : 'Mute sound');
  $('sound').blur();
};
if (!document.fullscreenEnabled) $('screen').hidden = true;
$('screen').onclick = async () => {
  $('screen').blur();
  if (document.fullscreenElement) await document.exitFullscreen();
  else await document.documentElement.requestFullscreen();
};
document.onfullscreenchange = () =>
  icon(
    $('screen'),
    document.fullscreenElement ? 'shrink' : 'expand',
    document.fullscreenElement ? 'Exit full screen' : 'Full screen',
  );

window.addEventListener('keydown', (e) => {
  if (e.repeat || e.ctrlKey || e.metaKey || e.altKey) return;
  if (panel.open) {
    if (e.code === 'Space' && mode === 'paused' && document.activeElement === $('resume')) {
      e.preventDefault();
      dismiss();
    }
    return;
  }
  if (e.code === 'Space' || e.code === 'Enter' || e.code === 'Escape') {
    if (document.activeElement.tagName === 'BUTTON' && e.code !== 'Escape') return;
    e.preventDefault();
    if (mode === 'menu' && e.code !== 'Escape') start();
    else if (mode === 'play' && e.code !== 'Enter') pause();
    return;
  }
  if (mode === 'play') down.add(e.code);
});
window.addEventListener('keyup', (e) => down.delete(e.code));
window.addEventListener('blur', pause);
document.addEventListener('visibilitychange', () => {
  if (document.hidden) pause();
});
function press(e) {
  if (mode !== 'play' || e.button !== 0) return;
  const node = e.currentTarget;
  const side = Number(node.dataset.dir) || (e.clientX < innerWidth * 0.5 ? -1 : 1);
  node.setPointerCapture(e.pointerId);
  pointers.set(e.pointerId, side);
  document.querySelector('[data-dir="' + side + '"]').classList.add('pushed');
}
function release(e) {
  const side = pointers.get(e.pointerId);
  pointers.delete(e.pointerId);
  if (side && ![...pointers.values()].includes(side))
    document.querySelector('[data-dir="' + side + '"]').classList.remove('pushed');
}
for (const node of document.querySelectorAll('#steer button,canvas')) {
  node.addEventListener('pointerdown', press);
  node.addEventListener('lostpointercapture', release);
}
function direction() {
  const sides = [...pointers.values()];
  const left = down.has('KeyA') || down.has('ArrowLeft') || sides.includes(-1);
  const right = down.has('KeyD') || down.has('ArrowRight') || sides.includes(1);
  return Number(right) - Number(left);
}

function frame(t) {
  requestAnimationFrame(frame);
  const dt = Math.max(0, (t - last) / 1000);
  if (mode === 'play') {
    run.advance(dt, direction());
    if (run.impact && previousImpact !== run.impact) {
      previousImpact = run.impact;
      const { kind, loss } = run.impact;
      sound.hit(kind);
      const tag = $('penalty');
      tag.textContent = names[kind] + (loss ? '  −' + loss : '');
      tag.classList.remove('hit');
      void tag.offsetWidth;
      tag.classList.add('hit');
      clearTimeout(clearHit);
      clearHit = setTimeout(() => tag.classList.remove('hit'), 1150);
    }
    updateStats();
    sound.skate(run);
    paint(run, dt, false, true);
    if (run.remaining <= 0) end();
  } else if (mode === 'menu' && !reduced.matches && !panel.open) {
    if (dt < 1 / 32) return;
    paint(run, Math.min(dt, 0.1), true, false);
  }
  last = t;
}
window.addEventListener('resize', () => paint(run, 0, mode === 'menu', false));
selectLighting('dusk');
requestAnimationFrame(frame);
