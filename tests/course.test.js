import test from 'node:test';
import assert from 'node:assert/strict';
import { Run, center, width, clearing, obstacles } from '../src/course.js';

test('a timed run starts at 100 and stops exactly at the chosen duration', () => {
  const run = new Run(60);
  assert.equal(run.remaining, 60);
  assert.equal(run.points, 100);
  run.advance(59.99, 0);
  assert.ok(run.remaining > 0);
  run.advance(1, 0);
  assert.equal(run.remaining, 0);
  const final = structuredClone({ ...run });
  run.advance(5, 1);
  assert.deepEqual({ ...run }, final);
});

test('the opening has a safe center and a hole and branch on the sides', () => {
  for (const [x, points] of [
    [0, 100],
    [-2.75, 85],
    [2.67, 90],
  ]) {
    const run = new Run(10);
    run.x = x;
    run.advance(1.15, 0);
    assert.equal(run.points, points);
    if (x === 0) {
      run.advance(1.55, 0);
      assert.equal(run.points, 85);
      assert.equal(run.hits.hole, 1);
    }
  }
});

test('both banks push the skater away and charge once per impact', () => {
  for (const side of [-1, 1]) {
    const run = new Run(5);
    run.course = [];
    run.advance(0.76, side);
    assert.equal(run.points, 95);
    assert.equal(run.hits.bank, 1);
    run.advance(0.5, 0);
    assert.ok(Math.abs(run.x) < width(run.s) - 1);
    assert.equal(run.points, 95);
    run.advance(2, side);
    assert.ok(run.points < 95);
  }
});

test('a frame skip cannot bypass a hazard, overlapping collisions have a grace period', () => {
  const run = new Run(10);
  run.course = [
    { s: 6, offset: 0, kind: 'branch' },
    { s: 7, offset: 0, kind: 'hole' },
    { s: 23, offset: 0, kind: 'hole' },
  ];
  run.advance(3, 0);
  assert.equal(run.points, 75);
  assert.deepEqual(run.hits, { hole: 1, branch: 1, bank: 0 });
});

test('scores and loss totals stay consistent even if time remains at zero points', () => {
  const run = new Run(120);
  run.advance(75, 1);
  assert.equal(run.points, 0);
  assert.equal(
    Object.values(run.losses).reduce((a, b) => a + b),
    100,
  );
  assert.equal(run.remaining, 45);
});

test('a full minute includes multiple bends and both forest and fields', () => {
  const samples = Array.from({ length: 500 }, (_, i) => i);
  assert.ok(samples.filter((s) => clearing(s) === 1).length > 70);
  assert.ok(samples.filter((s) => clearing(s) === 0).length > 270);
  assert.ok(Math.min(...samples.map(center)) < -8);
  assert.ok(Math.max(...samples.map(center)) > 8);
});

test('there is a navigable lane at every set of obstacles', () => {
  for (let seed = 0; seed < 10; seed++) {
    const course = obstacles(seed, 810);
    for (const item of course) {
      const near = course.filter((o) => Math.abs(o.s - item.s) < 3);
      assert.ok([-2.9, 0, 2.9].some((x) => near.every((o) => Math.abs(o.offset - x) > 1.45)));
    }
  }
});
