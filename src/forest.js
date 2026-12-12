import * as T from 'three';
import { Shapes, tau, rgb, add, mix } from './geometry.js';
import { randomStream, center, width, clearing } from './course.js';

const snow = 0xe5f4ff;
const bark = 0x513535;
const ring = (n, fn) => Array.from({ length: n }, (_, i) => fn((i * tau) / n, i));

function spruce(seed, distant) {
  const rand = randomStream(seed),
    b = new Shapes();
  const pine = [0x155365, 0x176560, 0x207574, 0x0f4c52][seed % 4];
  const levels = distant ? 4 : 5;
  const n = distant ? 7 : 14;
  const spread = 0.2 + 0.06 * rand();
  const low = rand() * 0.12 + 0.09;
  b.cylinder([0, -0.1, 0], [0, 0.92, 0], 0.024, 0.007, bark, 6);
  for (let j = 0; j < levels; j++) {
    const t = j / (levels - 1);
    const y = low + t * (0.79 - low);
    const r = spread * (1 - t * 0.66) * (0.92 + rand() * 0.16);
    const twist = rand();
    const branches = ring(n, (a, i) => ({
      x: Math.cos(a + twist),
      z: Math.sin(a + twist),
      len: (0.83 + rand() * 0.31) * (distant || i % 2 === 0 ? 1 : 0.57),
      drop: (rand() * 0.17 + (i % 2 ? 0 : 0.19)) * r,
    }));
    const points = (radius, h, drape) =>
      branches.map((p) => [p.x * r * radius * p.len, y + h - p.drop * drape, p.z * r * radius * p.len]);
    const top = points(0.01, j === levels - 1 ? 1 - y : 0.3, 0);
    const fringe = points(1, 0, 1);
    const shade = rgb(pine, 0.75 + t * 0.4);
    b.join(points(0.05, 0.045, 0), fringe, rgb(pine, 0.52));
    const cover = 0.78 + rand() * 0.21;
    const edge = points(0.9, 0.038, 0.67);
    b.join(fringe, edge, shade);
    if (!distant) {
      const cap = points(0.93, 0.065, 0.64);
      const fold = points(0.5, 0.156, 0.1);
      b.join(edge, cap, 0xafcde3);
      b.join(cap, fold, () => (rand() < cover ? snow : rgb(pine, 1.25)));
      b.join(fold, top, 0xe6f5ff);
    } else {
      b.join(edge, top, 0xd2e8f2);
    }
  }
  return b.geometry();
}

function birch(seed) {
  const b = new Shapes(),
    rand = randomStream(seed);
  const dx = (rand() - 0.5) * 0.24;
  b.cylinder([0, -0.1, 0], [dx, 1, 0], 0.025, 0.004, 0xd3d8dc);
  for (let i = 0; i < 18; i++) {
    const y = rand() * 0.79;
    b.cylinder(
      [dx * y, y, 0],
      [dx * y, y + 0.012, 0],
      0.026 - y * 0.021,
      0.026 - y * 0.021,
      0x474456,
      5,
    );
  }
  for (let i = 0; i < 10; i++) {
    const y = 0.3 + 0.06 * i,
      a = i * 2.4;
    const x = (1 - y) * 0.42 * Math.cos(a),
      z = (1 - y) * 0.42 * Math.sin(a);
    const joint = [y * dx + x * 0.6, y + 0.09, z * 0.6];
    b.cylinder([dx * y, y, 0], joint, 0.012, 0.007, 0x493e4a, 4);
    b.cylinder(joint, [y * dx + x, y + 0.24, z], 0.008, 0.002, 0x493e4a, 4);
    b.cylinder(joint, [y * dx + x * 0.55, y + 0.18, z * 0.5], 0.005, 0.001, 0x584451, 4);
  }
  return b.geometry();
}

function stone(b, rand, x, y, z, size) {
  const angles = ring(7, (a) => [
    Math.cos(a) * (0.8 + rand() * 0.4),
    Math.sin(a) * (0.8 + rand() * 0.4),
    rand() * 0.16,
  ]);
  const points = (r, h) =>
    angles.map(([dx, dz, dy]) => [x + dx * r * size, y + (h + dy) * size, z + dz * size * 0.8]);
  b.join(points(0.92, -0.25), points(1, 0.22), 0x45556b);
  b.join(points(1, 0.22), points(0.8, 0.5), 0x66768d);
  b.join(points(0.8, 0.5), points(0.86, 0.58), 0xbed6ec);
  b.join(points(0.86, 0.58), points(0.51, 0.74), snow);
  b.join(points(0.51, 0.74), points(0, 0.79), snow);
}

function cabin(b, x, y, z) {
  const wood = 0x9b4932;
  b.box(x, y + 1.15, z, 4.4, 2.6, 3.7, wood);
  for (let i = 0; i < 10; i++) {
    b.box(x, y + i * 0.26, z, 4.47, 0.035, 3.73, 0x71342a);
  }
  for (const side of [-1, 1]) {
    b.box(x + side * 2.13, y + 1.18, z + 1.86, 0.18, 2.55, 0.2, 0x552f2d);
    b.box(x + side * 1.22, y + 1.35, z + 1.9, 1, 1.08, 0.1, 0x4b3032);
    b.box(x + side * 1.22, y + 1.35, z + 1.96, 0.8, 0.88, 0.06, rgb(0xffc65c, 2));
    b.box(x + side * 1.22, y + 1.35, z + 2, 0.06, 0.9, 0.05, 0x693c2f);
    b.box(x + side * 1.22, y + 1.35, z + 2, 0.86, 0.06, 0.05, 0x693c2f);
    b.box(x + side * 1.22, y + 0.86, z + 2, 1.16, 0.12, 0.25, snow);
    b.tri([x, y + 4, z + 1.85], [x, y + 2.44, z + 1.85], [x + side * 2.2, y + 2.44, z + 1.85], wood);
    for (const [thickness, color] of [
      [0, 0x563231],
      [0.24, 0xebf4ff],
    ]) {
      const a = y + 4.12 + thickness,
        h = y + 2.25 + thickness,
        e = x + side * 2.67;
      b.quad([x, a, z - 2.35], [x, a, z + 2.35], [e, h, z + 2.35], [e, h, z - 2.35], color);
      const front = z + 2.35 + thickness * 0.3;
      b.quad([x, a, front], [x, a - 0.25, front], [e, h - 0.25, front], [e, h, front], color);
      b.box(e, h - 0.08, z, 0.06, 0.21, 4.7, color);
    }
  }
  b.cylinder([x, y + 2.98, z + 1.8], [x, y + 2.98, z + 1.96], 0.36, 0.36, 0x58382e, 10);
  b.cylinder([x, y + 2.98, z + 1.96], [x, y + 2.98, z + 1.98], 0.25, 0.25, rgb(0xffbe52, 2), 10);
  b.box(x, y + 2.98, z + 2, 0.056, 0.55, 0.05, 0x58382e);
  b.box(x, y + 2.98, z + 2, 0.55, 0.056, 0.05, 0x58382e);
  b.box(x, y + 0.98, z + 1.89, 0.96, 2.1, 0.15, 0x432d30);
  b.box(x, y + 0.96, z + 1.94, 0.72, 1.95, 0.12, 0x80432d);
  b.box(x + 1.31, y + 3.56, z - 0.64, 0.47, 2.05, 0.54, 0x753f38);
  b.box(x + 1.31, y + 4.55, z - 0.64, 0.66, 0.22, 0.74, 0x543534);
  b.box(x + 1.31, y + 4.7, z - 0.64, 0.69, 0.13, 0.77, snow);
}

const section = 28;
const height = (s, q) =>
  0.51 +
  0.12 * Math.sin(s * 0.37 + q) +
  0.06 * Math.sin(s * 1.2) +
  Math.min(1, q / 14) * (1.8 + 1.65 * Math.sin(s * 0.092 + q * 0.22) + 0.48 * Math.cos(q * 0.34));

function scenery(index, templates, material) {
  const rand = randomStream(5521 + index * 1763);
  const start = index * section,
    sectionGroup = new T.Group(),
    b = new Shapes();
  const batches = new Map();
  const placeTree = (x, y, z, h, type) => {
    if (!batches.has(type)) batches.set(type, []);
    const tree = new T.Matrix4().makeRotationY(rand() * tau);
    tree.scale(new T.Vector3(h, h, h)).setPosition(x, y, z);
    batches.get(type).push(tree);
  };

  for (const side of [-1, 1]) {
    let last;
    for (let s = start; s <= start + section; s++) {
      const shore = center(s) + side * width(s);
      const row = [-0.5, -0.12, 0.1, 0.58, 1.48, 3.5, 6, 9, 13, 18, 25, 36, 52, 75, 105].map((q) => {
        let h = height(s, Math.max(0, q));
        if (q < 0.5) h = q < -0.2 ? -0.4 : q < 0 ? 0.105 : h * 0.64;
        return [shore + side * q, h, -s];
      });
      if (last) {
        for (let k = 1; k < row.length; k++) {
          const color = k === 1 ? 0x6aa6c5 : k === 2 ? 0xc3def0 : 0xd4e6f4;
          b.quad(last[k - 1], row[k - 1], row[k], last[k], color);
        }
      }
      last = row;
      if (s === start + section) break;
      if (rand() < 0.19) {
        const size = 0.26 + rand() * 0.94;
        stone(b, rand, shore + side * rand() * 0.75, 0.16, -s, size);
      }
      if (rand() < 0.24) {
        const q = 0.65 + rand() * 1.34;
        for (let i = 0; i < 10; i++) {
          const x = shore + side * q + (rand() - 0.5) * 0.45;
          const y = height(s, q) - 0.15;
          b.cylinder(
            [x, y, -s],
            [x + rand() * 0.44 - 0.22, y + 0.25 + rand() * 0.56, -s + rand() * 0.37],
            0.022,
            0.005,
            0x9d653c,
            3,
          );
        }
      }
    }

    const sites = side === -1 ? [22] : [];
    const nearSite = 110 + Math.round((start - 110) / 212) * 212;
    if (nearSite >= 110 && side === (nearSite % 424 === 110 ? 1 : -1)) sites.push(nearSite);
    for (const s of sites) {
      if (s < start || s >= start + section) continue;
      const offset = 6.3;
      const x = center(s) + side * (width(s) + offset);
      cabin(b, x, height(s, offset) - 0.3, -s);
      for (let i = -2; i <= 2; i++) {
        const fx = x + i * 1.72;
        const q = (fx - center(s - 3.25)) * side - width(s - 3.25);
        const y = height(s - 3.25, q);
        b.box(fx, y + 0.26, -s + 3.25, 0.15, 1.54, 0.15, 0x82503c);
        b.box(fx, y + 1.04, -s + 3.25, 0.21, 0.14, 0.21, snow);
        if (i < 2 && i !== 0) {
          for (const h of [0.35, 0.77]) b.box(fx + 0.86, y + h, -s + 3.25, 1.76, 0.115, 0.105, 0x90523a);
          b.box(fx + 0.86, y + 0.86, -s + 3.25, 1.76, 0.07, 0.14, snow);
        }
      }
    }
    for (let i = 0; i < 69; i++) {
      const s = start + rand() * section;
      const q = 1.4 + Math.pow(rand(), 1.65) * 39;
      if (q < 27 * clearing(s) + rand() * 2.1) continue;
      if (sites.some((site) => Math.abs(s - site) < 5.2 && q < 10)) continue;
      if (side < 0 && s > 5 && s < 22 && q < 9) continue;
      if (s < 4 && s > -7 && q < 3) continue;
      const h = (2.6 + rand() ** 1.5 * 7.2) * mix(1, 1.17, q / 40);
      const type = q > 13 ? 4 + (i % 2) : rand() < 0.09 ? 6 : i % 4;
      placeTree(center(s) + side * (width(s) + q), height(s, q) - 0.12, -s, h, type);
    }
  }
  add(sectionGroup, b.mesh());
  for (const [type, matrices] of batches) {
    const trees = new T.InstancedMesh(templates[type], material, matrices.length);
    matrices.forEach((m, i) => trees.setMatrixAt(i, m));
    trees.castShadow = type !== 4 && type !== 5;
    trees.receiveShadow = true;
    sectionGroup.add(trees);
  }
  return sectionGroup;
}

export function forest(scene) {
  const material = new T.MeshLambertMaterial({ vertexColors: true, side: T.DoubleSide });
  const templates = [0, 1, 2, 3, 4, 5].map((i) => spruce(343 + i, i >= 4));
  templates.push(birch(101));
  const chunks = new Map();
  return (s) => {
    const i = Math.floor((s - 10) / section);
    for (const [k, group] of chunks) {
      if (k >= i && k <= i + 5) continue;
      scene.remove(group);
      for (const obj of group.children) {
        if (obj.isInstancedMesh) obj.dispose();
        else obj.geometry.dispose();
      }
      chunks.delete(k);
    }
    for (let k = i; k <= i + 5; k++) {
      if (chunks.has(k)) continue;
      const group = scenery(k, templates, material);
      scene.add(group);
      chunks.set(k, group);
    }
  };
}
