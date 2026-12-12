import * as T from 'three';
import { add, clamp, tau } from './geometry.js';
import { center, heading } from './course.js';

const navy = 0x132844,
  blue = 0x22476f,
  red = 0xf53721,
  redShadow = 0xac1f18;
const cream = 0xfff1ce,
  gold = 0xffb326,
  black = 0x111827,
  leather = 0x5e3025;
const colors = new Map();
function paint(color) {
  if (!colors.has(color))
    colors.set(color, new T.MeshStandardMaterial({ color, roughness: 0.84, flatShading: true }));
  return colors.get(color);
}
function part(parent, geo, c, x, y, z) {
  const mesh = add(parent, new T.Mesh(geo, paint(c)), x, y, z);
  mesh.castShadow = mesh.receiveShadow = true;
  return mesh;
}
const round = new T.SphereGeometry(1, 14, 10);
function oval(parent, c, x, y, z, w, h, d) {
  const mesh = part(parent, round, c, x, y, z);
  mesh.scale.set(w, h, d);
  return mesh;
}
function tube(parent, c, x, y, z, r1, r2, h, n = 14) {
  return part(parent, new T.CylinderGeometry(r1, r2, h, n), c, x, y, z);
}
function block(parent, c, x, y, z, w, h, d) {
  return part(parent, new T.BoxGeometry(w, h, d), c, x, y, z);
}
function between(obj, a, b) {
  const axis = new T.Vector3().subVectors(b, a);
  obj.position.lerpVectors(a, b, 0.5);
  obj.scale.y = axis.length();
  obj.quaternion.setFromUnitVectors(new T.Vector3(0, 1, 0), axis.normalize());
}
function point(x, y, z) {
  return new T.Vector3(x, y, z);
}

function arm(body, side) {
  const root = add(body, new T.Group(), side * 0.273, 0.447, 0);
  oval(root, red, 0, -0.04, 0, 0.134, 0.15, 0.145);
  tube(root, red, 0, -0.17, 0, 0.132, 0.115, 0.265);
  tube(root, redShadow, 0, -0.245, 0, 0.123, 0.12, 0.018);
  const fore = add(root, new T.Group(), 0, -0.325, 0);
  oval(fore, red, 0, 0.02, 0, 0.12, 0.115, 0.125);
  tube(fore, red, 0, -0.103, 0, 0.122, 0.095, 0.25);
  tube(fore, cream, 0, -0.17, 0, 0.112, 0.109, 0.045);
  tube(fore, navy, 0, -0.238, 0, 0.096, 0.092, 0.073);
  oval(fore, navy, 0, -0.334, 0, 0.094, 0.126, 0.106);
  oval(fore, blue, -side * 0.068, -0.31, -0.064, 0.05, 0.079, 0.055);
  return (wave, lean, fall) => {
    root.rotation.z = side * (0.91 + wave * side * 0.13 + fall * 0.77) - lean;
    root.rotation.x = -wave * side * 1.05 - 0.18;
    fore.rotation.x = 0.67 - 0.34 * wave * side;
    fore.rotation.z = side * 0.09;
  };
}

function leg(root, side) {
  const thigh = tube(root, navy, 0, 0, 0, 0.148, 0.12, 1);
  const shin = tube(root, blue, 0, 0, 0, 0.119, 0.098, 1);
  const knee = oval(root, blue, 0, 0, 0, 0.12, 0.135, 0.122);
  const boot = add(root, new T.Group());
  tube(boot, cream, 0, 0.293, 0, 0.108, 0.105, 0.11);
  tube(boot, red, 0, 0.313, 0, 0.11, 0.11, 0.026);
  tube(boot, black, 0, 0.205, 0, 0.118, 0.106, 0.144);
  oval(boot, black, 0, 0.14, -0.064, 0.118, 0.101, 0.212);
  block(boot, 0x344658, 0, 0.095, -0.048, 0.207, 0.051, 0.352);
  block(boot, cream, 0, 0.055, -0.048, 0.048, 0.067, 0.3);
  block(boot, 0x688198, 0, 0.021, -0.055, 0.023, 0.038, 0.411);
  block(boot, 0xd8edf7, 0, 0.213, 0.112, 0.128, 0.026, 0.019);
  for (let i = 0; i < 3; i++)
    block(boot, cream, 0, 0.238 - i * 0.019, -0.115 - i * 0.039, 0.135, 0.015, 0.019);
  return (hip, phase, lean, stumble) => {
    const stroke = Math.max(0, Math.sin(phase));
    const recover = stroke * Math.max(0, -Math.cos(phase) * 2);
    const lift = 0.27 * recover + 0.11 * stroke ** 3;
    const foot = point(
      side * (0.14 + stroke * 0.59) - lean * 0.11,
      lift + Math.max(0, stumble * side) * 0.3,
      stroke * 0.63 - 0.12 + side * stumble * 0.21,
    );
    boot.position.copy(foot);
    boot.rotation.set(-lift * 1.32, -side * (0.08 + stroke * 0.45), -side * stroke * 0.25, 'YXZ');
    const socket = hip.clone().add(point(side * 0.125, 0, 0));
    const ankle = point(0, 0.28, 0).applyQuaternion(boot.quaternion).add(foot);
    const length = socket.distanceTo(ankle);
    const bend = Math.sqrt(Math.max(0.012, 0.405 ** 2 - (length * 0.5) ** 2));
    const middle = point(0, 0, 0).lerpVectors(socket, ankle, 0.5);
    const axis = socket.clone().sub(ankle).normalize();
    const forward = point(side * 0.27, 0, -1);
    forward.addScaledVector(axis, -forward.dot(axis)).normalize();
    middle.addScaledVector(forward, bend);
    knee.position.copy(middle);
    between(thigh, socket, middle);
    between(shin, middle, ankle);
    return foot;
  };
}

function hat(head) {
  oval(head, 0xf4a576, 0, 0, -0.01, 0.227, 0.229, 0.221);
  oval(head, leather, 0, 0.017, 0.037, 0.241, 0.238, 0.221);
  for (const side of [-1, 1]) {
    oval(head, 0xea956a, side * 0.226, -0.043, 0, 0.046, 0.064, 0.047);
    oval(head, leather, side * 0.189, -0.057, 0.117, 0.066, 0.101, 0.069);
  }
  for (let i = -2; i <= 2; i++)
    oval(head, leather, i * 0.066, -0.074, 0.188 - Math.abs(i) * 0.012, 0.074, 0.096, 0.061);
  oval(head, blue, 0, 0.11, 0, 0.27, 0.265, 0.269);
  tube(head, navy, 0, 0.055, 0, 0.282, 0.281, 0.108, 24);
  for (let i = 0; i < 32; i++) {
    const a = (i * tau) / 32;
    oval(head, 0x23466d, Math.sin(a) * 0.279, 0.052, Math.cos(a) * 0.279, 0.014, 0.054, 0.013);
  }
  tube(head, cream, 0, 0.144, 0, 0.267, 0.278, 0.072, 24);
  tube(head, red, 0, 0.195, 0, 0.254, 0.268, 0.043, 24);
  tube(head, cream, 0, 0.227, 0, 0.239, 0.257, 0.025, 24);
  oval(head, gold, 0, 0.389, 0.014, 0.113, 0.107, 0.113);
  for (let i = 0; i < 11; i++) {
    const a = i * 2.4;
    oval(
      head,
      gold,
      Math.cos(a) * 0.081,
      0.389 + 0.047 * Math.cos(i),
      Math.sin(a) * 0.081,
      0.039,
      0.056,
      0.045,
    );
  }
}

function scarf(body) {
  const start = add(body, new T.Group(), -0.19, 0.592, 0.158);
  const segments = [];
  let joint = start;
  for (let i = 0; i < 13; i++) {
    const c = i === 9 || i === 11 ? cream : 0xe2251b;
    block(joint, c, -0.043, 0, 0, 0.091, 0.122, 0.037);
    segments.push(joint);
    joint = add(joint, new T.Group(), -0.085, 0, 0);
  }
  for (let i = -2; i <= 2; i++) block(joint, red, -0.035, i * 0.025, 0, 0.075, 0.015, 0.024);
  return (t, lean) => {
    segments.forEach((seg, i) => {
      seg.rotation.y = i === 0 ? 0.92 + lean * 0.4 : 0.075 * Math.sin(i * 0.5 - t * 4.5) - 0.042;
      seg.rotation.z = i === 0 ? 0.03 : Math.sin(i * 0.74 - t * 6) * 0.127 + 0.008;
      seg.rotation.x = i === 0 ? -0.35 : 0.08 * Math.sin(i * 0.43 - t * 4);
    });
  };
}

function contact(root) {
  const mesh = add(
    root,
    new T.Mesh(
      new T.PlaneGeometry(1.65, 0.87),
      new T.ShaderMaterial({
        transparent: true,
        depthWrite: false,
        vertexShader: `varying vec2 tex;
      void main(){ tex=uv; gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.); }`,
        fragmentShader: `varying vec2 tex;
      void main(){ gl_FragColor=vec4(.02,.16,.31,.38*(1.-smoothstep(.04,.5,length(tex-.5)))); }`,
      }),
    ),
    0,
    0.016,
    0,
  );
  mesh.rotation.x = -Math.PI / 2;
  mesh.layers.set(1);
}

function trails(scene) {
  const length = 80,
    points = new Float32Array(length * 2 * 3);
  const geo = new T.BufferGeometry();
  geo.setAttribute('position', new T.BufferAttribute(points, 3));
  const lines = add(
    scene,
    new T.LineSegments(
      geo,
      new T.LineBasicMaterial({ color: 0xf6ffff, transparent: true, opacity: 0.83 }),
    ),
  );
  lines.layers.set(1);
  lines.frustumCulled = false;
  const flakes = new Float32Array(180 * 3),
    velocities = new Float32Array(flakes.length);
  const particles = new T.BufferGeometry();
  particles.setAttribute('position', new T.BufferAttribute(flakes, 3));
  const spray = add(
    scene,
    new T.Points(particles, new T.PointsMaterial({ color: 0xffffff, size: 0.041 })),
  );
  spray.layers.set(1);
  spray.frustumCulled = false;
  let cursor = 0,
    snow = 0,
    prev = [],
    lastS = -99,
    lastImpact;
  return (run, feet, dt) => {
    if (run.s < lastS || (run.s === 0 && lastS !== 0)) {
      points.fill(0);
      flakes.fill(-4);
      prev = [];
      for (let i = 0; i < length; i++) {
        const side = i % 2 ? 1 : -1,
          d = Math.floor(i / 2) * 0.14;
        for (let j = 0; j < 2; j++) {
          const z = d + j * 0.14;
          points.set(
            [(side === 1 ? 0.17 : -0.77) - z * 0.22 + Math.sin(z * 1.16) * 0.22, 0.018, z],
            i * 6 + j * 3,
          );
        }
      }
      geo.attributes.position.needsUpdate = true;
      lastS = run.s;
    }
    const splash = run.impact && run.impact !== lastImpact && run.impact.kind === 'hole';
    lastImpact = run.impact;
    for (let i = 0; i < flakes.length; i += 3) {
      if (flakes[i + 1] < 0) continue;
      velocities[i + 1] -= dt * 5.6;
      for (let j = 0; j < 3; j++) flakes[i + j] += velocities[i + j] * dt;
    }
    if (run.s > lastS + 0.055) {
      for (const [index, p] of feet.entries()) {
        if (p.y < 0.12 && prev[index]?.y < 0.12) {
          const start = (cursor++ % length) * 6;
          points.set([prev[index].x, 0.018, prev[index].z, p.x, 0.018, p.z], start);
        }
        for (let k = 0; k < (splash ? 65 : p.y < 0.06 ? 3 : 0); k++) {
          const i = (snow++ % 180) * 3;
          flakes.set([p.x, 0.035, p.z], i);
          const speed = splash ? 4 : 1.05;
          velocities.set(
            [(Math.random() - 0.5) * speed * 1.7, Math.random() * speed, Math.random() * speed],
            i,
          );
        }
      }
      geo.attributes.position.needsUpdate = true;
      lastS = run.s;
      prev = feet;
    }
    particles.attributes.position.needsUpdate = true;
  };
}

export function skater(scene) {
  const root = add(scene, new T.Group()),
    body = add(root, new T.Group());
  const drawTrails = trails(scene);
  contact(root);
  const legs = [leg(root, -1), leg(root, 1)];
  oval(body, navy, 0, 0, 0, 0.26, 0.166, 0.193);
  tube(body, redShadow, 0, 0.065, 0, 0.298, 0.306, 0.115);
  for (let i = 0; i < 4; i++) {
    const level = oval(body, red, 0, 0.135 + i * 0.112, 0, 0.311 - i * 0.005, 0.152, 0.234 - i * 0.003);
    level.scale.z += 0.006 * Math.cos(i * 2);
  }
  const arms = [arm(body, -1), arm(body, 1)];
  oval(body, redShadow, 0, 0.495, 0.128, 0.318, 0.136, 0.198);
  oval(body, red, 0, 0.531, 0.148, 0.325, 0.134, 0.194);
  for (let i = -6; i <= 6; i++) {
    const a = i * 0.214;
    oval(
      body,
      cream,
      0.285 * Math.sin(a),
      0.616 - 0.052 * Math.cos(a),
      0.282 * Math.cos(a),
      0.062,
      0.061,
      0.059,
    );
  }
  tube(body, 0xd7231c, 0, 0.626, 0, 0.254, 0.244, 0.125);
  const head = add(body, new T.Group(), 0, 0.808, -0.029);
  hat(head);
  const flutter = scarf(body);
  return (run, t, dt, menu) => {
    const phase = menu ? 1.12 + 0.07 * Math.sin(t * 2) : 1.12 + run.s * 0.91;
    const wave = Math.sin(phase);
    const steer = run.velocity / 7.6;
    const age = run.impact ? run.time - run.impact.time : 10;
    const fall = Math.sin(Math.PI * clamp(age / 0.86));
    const dip = run.impact?.kind === 'hole' ? fall : 0;
    const wobble = fall * (run.impact?.side || 1);
    const lean = steer * 0.34 - wave * 0.12;
    root.position.set(center(run.s) + run.x, -dip * 0.92, -run.s);
    root.rotation.y = -Math.atan(heading(run.s)) - 0.3 * steer;
    const hip = point(
      -wave * 0.106 + steer * 0.08,
      0.923 - 0.045 * wave ** 2 + Math.sin(t * 3) * 0.009,
      0,
    );
    body.position.copy(hip);
    body.rotation.set(-0.43 - fall * 0.56, -0.2 * wave, -lean + wobble * 0.52, 'ZXY');
    head.rotation.set(0.29, 0.18 * wave - 0.25 * steer, lean * 0.36);
    flutter(t, steer);
    arms.forEach((arm) => arm(wave, lean, fall));
    const feet = legs.map((leg, i) => root.localToWorld(leg(hip, phase + Math.PI * i, lean, wobble)));
    drawTrails(run, feet, dt);
  };
}
