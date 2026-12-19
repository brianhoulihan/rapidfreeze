// Generate expected results directly from the browser implementation.
import { Run, center, width, clearing } from '../../src/course.js';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

function trace(seconds, seed, steer, dt, endless = false) {
  const r = new Run(seconds, seed, endless);
  const course = r.course.map(o => [o.kind === 'hole' ? 0 : 1, o.s, o.offset, o.seed]);
  const frames = [];
  for (let i = 0; i <= Math.ceil((endless ? 120 : seconds) / dt) + 1; i++) {
    const direction = steer(i);
    r.advance(dt, direction);
    frames.push([dt, direction, endless ? r.time : r.remaining, r.s, r.x, r.velocity, center(r.s), width(r.s),
      clearing(r.s), r.points, ...Object.values(r.hits), ...Object.values(r.losses),
      r.speed, r.finished ?? r.remaining === 0, r.first, r.course.length, r.course.at(-1).seed]);
    if (endless && r.finished && i > 0 && frames[i - 1][17]) break;
  }
  return { seconds, seed, endless, course, frames };
}
const cases = [
  trace(1, 0, () => 0, 0.1),
  trace(60, 12, () => 0, 1 / 60),
  trace(60, 4294967295, () => 1, 1 / 30),
  trace(90, 9647, () => -1, .42),
  trace(120, 147, i => Math.round(Math.sin(i / 17)), .032),
  trace(3600, 95, i => i % 3 - 1, 3.2),
];
// The published browser game is timed only. Unity's own Endless checks always run.
if (new Run(1, 12, true).endless) {
  cases.push(
    trace(1, 77, () => 0, 1 / 60, true),
    trace(60, 12, () => 1, .43, true),
    trace(30, 9647, i => i % 3 - 1, 10, true),
  );
}
const result = spawnSync('dotnet', ['run', '--project', fileURLToPath(new URL('.', import.meta.url))], {
  input: JSON.stringify(cases), stdio: ['pipe', 'inherit', 'inherit']
});
if (result.error) throw result.error;
process.exitCode = result.status ?? 1;
