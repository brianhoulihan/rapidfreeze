import * as T from 'three';
import { add, Shapes, tau } from './geometry.js';
import { randomStream, center, width } from './course.js';

function surfaceMap() {
  // Red stores frost, green stores fractures, blue distorts the reflection.
  const canvas = document.createElement('canvas');
  canvas.width = canvas.height = 1024;
  const ctx = canvas.getContext('2d');
  const rand = randomStream(2341);
  ctx.fillStyle = '#000020';
  ctx.fillRect(0, 0, 1024, 1024);
  ctx.globalCompositeOperation = 'lighter';
  for (let i = 0; i < 4500; i++) {
    const x = rand() * 1024,
      y = rand() * 1024;
    const r = rand() ** 4 * 56 + 1.5;
    ctx.fillStyle = `rgba(90,0,255,${rand() * 0.105})`;
    ctx.beginPath();
    ctx.ellipse(x, y, r, r * (0.15 + rand() * 0.55), rand() * 2, 0, tau);
    ctx.fill();
  }
  function crack(x, y, a, len, thickness) {
    for (let j = 0; j < 6; j++) {
      ctx.beginPath();
      ctx.moveTo(x, y);
      a += (rand() - 0.5) * 1.2;
      x += Math.cos(a) * len;
      y += Math.sin(a) * len;
      ctx.lineTo(x, y);
      ctx.lineWidth = thickness;
      ctx.strokeStyle = 'rgba(60,255,135,.59)';
      ctx.stroke();
      if (thickness > 1 && rand() < 0.35) crack(x, y, a + 1.2, len * 0.44, thickness * 0.49);
      thickness *= 0.87;
    }
  }
  for (let i = 0; i < 26; i++)
    crack(rand() * 1024, rand() * 1024, rand() * tau, rand() * 32 + 5, rand() * 1.5 + 0.5);
  for (let i = 0; i < 1050; i++) {
    const x = rand() * 1024,
      y = rand() * 1024;
    ctx.lineWidth = 0.45 + rand() * 1.1;
    ctx.strokeStyle = `rgba(215,90,90,${rand() * 0.26})`;
    ctx.beginPath();
    ctx.moveTo(x, y);
    ctx.lineTo(x + (rand() - 0.5) * 23, y + rand() * 75);
    ctx.stroke();
  }
  for (let i = 0; i < 6200; i++) {
    ctx.fillStyle = `rgba(255,95,45,${rand() * 0.43})`;
    ctx.fillRect(rand() * 1024, rand() * 1024, 1 + rand(), 1 + rand());
  }
  const map = new T.CanvasTexture(canvas);
  map.wrapS = map.wrapT = T.RepeatWrapping;
  map.anisotropy = 4;
  return map;
}

export function river(scene) {
  const target = new T.WebGLRenderTarget(640, 360);
  const mirror = new T.PerspectiveCamera();
  const mat = new T.MeshLambertMaterial({ color: 0x70c9e6, side: T.DoubleSide });
  const size = new T.Vector2();
  const map = surfaceMap();
  mat.onBeforeCompile = (shader) => {
    shader.uniforms.iceMap = { value: map };
    shader.uniforms.reflection = { value: target.texture };
    shader.uniforms.screenSize = { value: size };
    const vars = 'varying vec3 icePos; varying float across;\n';
    shader.vertexShader =
      vars +
      shader.vertexShader.replace(
        '#include <begin_vertex>',
        `
      #include <begin_vertex>
      icePos=position;
      across=uv.x;
    `,
      );
    shader.fragmentShader =
      vars +
      'uniform sampler2D iceMap,reflection; uniform vec2 screenSize;\n' +
      shader.fragmentShader
        .replace(
          '#include <color_fragment>',
          `
        vec2 uvIce=icePos.xz/18.;
        vec3 detail=texture2D(iceMap,uvIce).rgb;
        float grain=texture2D(iceMap,uvIce*vec2(.55,.76)+.3).b;
        float edge=smoothstep(.67,1.,abs(across)+detail.b*.14-.03);
        diffuseColor.rgb*=.89+grain*.45;
        diffuseColor.rgb=mix(diffuseColor.rgb,vec3(.63,.89,1.),edge*.84);
      `,
        )
        .replace(
          '#include <opaque_fragment>',
          `
        vec2 refl=gl_FragCoord.xy/screenSize;
        refl.y=1.-refl.y;
        refl+=vec2(detail.b-.26,grain-.24)*.021;
        vec3 reflected=texture2D(reflection,clamp(refl,0.,1.)).rgb;
        float fresnel=1.-normalize(cameraPosition-icePos).y;
        outgoingLight=mix(outgoingLight,reflected,(.18+.50*fresnel*fresnel)*(1.-edge*.8));
        float frost=clamp(detail.r*.95+detail.g*.86+edge*grain,0.,1.);
        outgoingLight=mix(outgoingLight,vec3(.92,.98,1.),frost);
        #include <opaque_fragment>
      `,
        );
  };
  const length = 126;
  const geo = new T.PlaneGeometry(2, length, 1, length);
  const ice = add(scene, new T.Mesh(geo, mat));
  ice.layers.set(1);
  ice.receiveShadow = true;
  ice.frustumCulled = false;
  let anchor;
  return (renderer, camera, s) => {
    const base = Math.floor(s) - 14;
    if (anchor !== base) {
      anchor = base;
      const { position, uv, normal } = geo.attributes;
      for (let i = 0; i <= length; i++) {
        const p = base + i;
        for (let j = 0; j < 2; j++) {
          const side = 1 - j * 2;
          position.setXYZ(i * 2 + j, center(p) + side * (width(p) + 0.1), 0, -p);
          normal.setXYZ(i * 2 + j, 0, 1, 0);
          uv.setXY(i * 2 + j, side, 0);
        }
      }
      position.needsUpdate = true;
    }
    renderer.getDrawingBufferSize(size);
    mirror.projectionMatrix.copy(camera.projectionMatrix);
    mirror.position.copy(camera.position);
    mirror.position.y *= -1;
    mirror.rotation.set(-camera.rotation.x, camera.rotation.y, 0, 'YXZ');
    renderer.setRenderTarget(target);
    renderer.render(scene, mirror);
    renderer.setRenderTarget(null);
  };
}

function hole(b, rand) {
  const n = 17;
  const points = Array.from({ length: n }, (_, i) => {
    const a = (tau * i) / n,
      length = 0.88 + rand() * 0.23;
    return [Math.cos(a) * length * 1.24, Math.sin(a) * length, rand()];
  });
  const rim = (r, h, depth = 0) => points.map(([x, z, f]) => [x * r, h + f * depth, z * r]);
  const water = rim(1, 0.023);
  for (let i = 0; i < n; i++) b.tri([0, 0.025, 0], water[i], water[(i + 1) % n], 0x073553);
  b.join(rim(0.91, 0.026), rim(0.99, 0.033), 0x0c607e);
  b.join(rim(0.99, 0.031), rim(1, 0.07, 0.09), 0x2a99c6);
  b.join(rim(1, 0.07, 0.09), rim(1.14, 0.06, 0.065), 0xcaf6ff);
  b.join(rim(1.14, 0.06, 0.065), rim(1.18, 0.008), 0x75bbdf);
  for (let i = 0; i < 16; i++) {
    const a = (tau * i) / 16,
      x = Math.cos(a),
      z = Math.sin(a);
    const r = rand() * 0.32 + 0.035;
    const cx = x * 1.62,
      cz = z * 1.35;
    b.tri(
      [cx, 0.013, cz],
      [cx + r, 0.012, cz + 0.04],
      [cx + r * 0.3, 0.03 + rand() * 0.08, cz + r],
      0xc7f1ff,
    );
    const q = rand() * 0.8;
    b.tri(
      [q * x, 0.031, q * z],
      [q * x + 0.17, 0.031, q * z],
      [q * x + 0.12, 0.031, q * z + 0.035],
      0x1a6686,
    );
    if (i % 2 === 0)
      b.tri(
        [x * 1.2, 0.011, z],
        [x * 1.2 + 0.07, 0.011, z],
        [x * 1.97 + 0.17, 0.011, z * 1.68],
        0xd5f6ff,
      );
  }
}

function branch(b, rand) {
  const sign = rand() > 0.5 ? 1 : -1;
  const stick = (a, c, r, r2, frost = false) => {
    const start = [a[0] * sign, a[1], a[2]],
      end = [c[0] * sign, c[1], c[2]];
    b.cylinder(start, end, r, r2, 0x65301e, 8, 0xefaa58);
    if (frost) {
      start[1] += r * 0.86;
      end[1] += r2 * 0.88;
      b.cylinder(start, end, r * 0.48, r2 * 0.55, 0xecf7ff, 6);
    }
  };
  stick([-1.37, 0.16, 0.23], [-0.25, 0.19, -0.1], 0.16, 0.125, true);
  stick([-0.25, 0.19, -0.1], [0.66, 0.18, 0.08], 0.13, 0.09, true);
  stick([0.66, 0.18, 0.08], [1.48, 0.28, -0.31], 0.09, 0.042);
  stick([0.66, 0.18, 0.08], [1.17, 0.24, 0.61], 0.077, 0.019);
  stick([-0.25, 0.19, -0.1], [0.06, 0.47, -0.31], 0.092, 0.058);
  stick([0.06, 0.47, -0.31], [0.64, 0.73, -0.43], 0.06, 0.023);
  stick([0.06, 0.47, -0.31], [0, 0.81, -0.38], 0.041, 0.012);
  stick([-0.86, 0.2, 0.07], [-0.96, 0.47, 0.02], 0.065, 0.032);
  stick([-0.96, 0.47, 0.02], [-1.32, 0.65, -0.1], 0.04, 0.008);
  stick([-0.72, 0.18, 0.03], [-0.4, 0.23, 0.51], 0.06, 0.023);
  stick([-0.4, 0.23, 0.51], [0.05, 0.26, 0.65], 0.032, 0.013);
}

export function hazards(scene) {
  const shown = new Map();
  return (run) => {
    const visible = new Set();
    for (let i = Math.max(0, run.first - 3); i < run.course.length; i++) {
      const obstacle = run.course[i];
      const { s, kind, offset, seed } = obstacle;
      if (s < run.s - 10) continue;
      if (s > run.s + 78) break;
      visible.add(obstacle);
      if (shown.has(obstacle)) continue;
      const b = new Shapes();
      (kind === 'hole' ? hole : branch)(b, randomStream(seed));
      const mesh = add(scene, b.mesh(kind === 'branch'), center(s) + offset, 0, -s);
      if (kind === 'hole') mesh.layers.set(1);
      shown.set(obstacle, mesh);
    }
    for (const [item, mesh] of shown) {
      if (visible.has(item)) continue;
      mesh.geometry.dispose();
      scene.remove(mesh);
      shown.delete(item);
    }
  };
}
