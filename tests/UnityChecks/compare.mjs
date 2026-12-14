// Generate expected results directly from the browser implementation.
import { Run, center, width, clearing } from '../../src/course.js';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

function trace(seconds, seed, steer, dt) {
  const r = new Run(seconds, seed);
  const course = r.course.map(o => [o.kind === 'hole' ? 0 : 1, o.s, o.offset, o.seed]);
  const frames = [];
  for (let i = 0; i <= Math.ceil(seconds / dt) + 1; i++) {
    const direction = steer(i);
    r.advance(dt, direction);
    frames.push([dt, direction, r.remaining, r.s, r.x, r.velocity, center(r.s), width(r.s),
      clearing(r.s), r.points, ...Object.values(r.hits), ...Object.values(r.losses)]);
  }
  return { seconds, seed, course, frames };
}
const cases = [
  trace(1, 0, () => 0, 0.1),
  trace(60, 12, () => 0, 1 / 60),
  trace(60, 4294967295, () => 1, 1 / 30),
  trace(90, 9647, () => -1, .42),
  trace(120, 147, i => Math.round(Math.sin(i / 17)), .032),
  trace(3600, 95, i => i % 3 - 1, 3.2),
];
const result = spawnSync('dotnet', ['run', '--project', fileURLToPath(new URL('.', import.meta.url))], {
  input: JSON.stringify(cases), stdio: ['pipe', 'inherit', 'inherit']
});
if (result.error) throw result.error;
process.exitCode = result.status ?? 1;
