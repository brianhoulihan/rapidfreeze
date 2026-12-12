import * as T from 'three';
import { add, Shapes, tau } from './geometry.js';
import { randomStream, center, width } from './course.js';
import { landscapeMaterial } from './terrain.js';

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

export function river(scene, dusk) {
  const target = new T.WebGLRenderTarget(640, 360);
  const mirror = new T.PerspectiveCamera();
  const mat = new T.MeshLambertMaterial({ color: 0x71b1ca, side: T.DoubleSide });
  const size = new T.Vector2();
  const map = surfaceMap();
  mat.onBeforeCompile = (shader) => {
    shader.uniforms.dusk = dusk;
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
      'uniform sampler2D iceMap,reflection; uniform vec2 screenSize; uniform bool dusk;\n' +
      shader.fragmentShader
        .replace(
          '#include <color_fragment>',
          `
        vec2 uvIce=icePos.xz/18.;
        vec3 detail=texture2D(iceMap,uvIce).rgb;
        float grain=texture2D(iceMap,uvIce*vec2(.55,.76)+.3).b;
        float edge=smoothstep(.68,1.,abs(across)+detail.b*.185-.029);
        float bloom=texture2D(iceMap,uvIce*.37).b;
        diffuseColor.rgb*=.86+bloom*.51;
        diffuseColor.rgb*=.89+grain*.45;
        diffuseColor.rgb=mix(diffuseColor.rgb,vec3(.64,.84,.98),edge*.84);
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
        outgoingLight=mix(outgoingLight,reflected,(.17+.48*fresnel*fresnel)*(1.-edge*.8));
        float frost=clamp(detail.r*.93+detail.g*.78+edge*grain*1.25,0.,1.);
        vec3 frostColor = vec3(.92,.98,1.);
        if (dusk) {
          vec3 view = normalize(icePos - cameraPosition);
          vec2 sun = normalize(vec2(.386,-.922));
          float offset = length(normalize(view.xz)-sun) + (grain-.22)*.082;
          float strip = exp(-abs(offset)*13.)*(.35+detail.b+grain);
          float warmth = strip*smoothstep(.23,.91,fresnel);
          outgoingLight *= vec3(.95,.83,1.20);
          outgoingLight += vec3(.049,.018,.065)*(.57+fresnel);
          outgoingLight += vec3(1.,.362,.047)*warmth*(1.-edge);
          frostColor = mix(vec3(.60,.48,.83),vec3(1.,.73,.45),warmth);
        }
        outgoingLight=mix(outgoingLight,frostColor,frost);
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
  const n = 37;
  const points = Array.from({ length: n }, (_, i) => {
    const a = (tau * i) / n,
      length = 0.94 + rand() * 0.13 + Math.sin(4*a)*.068;
    return [Math.cos(a) * length * 1.24, Math.sin(a) * length, rand()];
  });
  const rim = (r, h, depth = 0) => points.map(([x, z, f]) => [x * r, h + f * depth, z * r]);
  const water = rim(1, 0.023);
  for (let i = 0; i < n; i++) b.tri([0, 0.025, 0], water[i], water[(i + 1) % n], 0x082741);
  b.join(rim(0.925, 0.026), rim(0.99, 0.033), 0x10405b);
  b.join(rim(0.99, 0.031), rim(1, 0.07, 0.09), 0x5394ad);
  b.join(rim(1, 0.07, 0.09), rim(1.12, 0.054, 0.043), ()=>rand()>.5?0xceeffa:0xb5dfea);
  b.join(rim(1.12, 0.054, 0.043), rim(1.18, 0.008), 0x91bdd1);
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
  for(const tip of [[.64,.73,-.43], [1.17,.24,.61], [-1.32,.65,-.1], [0,.81,-.38]]) {
    const side=Math.sign(tip[0])||1;
    const fork=[tip[0]+side*(.05+.126*rand()),tip[1]+.12*rand(),tip[2]+.1*rand()];
    stick(tip,fork,.023,.012);
    stick(fork,[fork[0]+side*.13,fork[1]+rand()*.13,fork[2]-.18],.013,.003);
    stick(fork,[fork[0]+side*.04,fork[1]+rand()*.17,fork[2]+.09],.011,.002);
  }
}

export function hazards(scene) {
  const shown = new Map();
  const bark=landscapeMaterial();
  const water=new T.MeshLambertMaterial({side:T.DoubleSide,vertexColors:true});
  const time={value:0};
  water.onBeforeCompile=shader=>{
    shader.uniforms.seconds=time;
    shader.vertexShader='varying vec3 point;\n'+shader.vertexShader.replace('#include <begin_vertex>',`
      #include <begin_vertex>
      point=position;
    `);
    shader.fragmentShader='varying vec3 point; uniform float seconds;\n'+shader.fragmentShader.replace(
      '#include <opaque_fragment>',`
      if(vColor.b<.16){
        vec2 p=point.xz;
        float phase=sin(8.*p.x+seconds*1.1)*sin(p.y*12.-seconds)+cos(7.*p.y-p.x*6.);
        float wave=sin(p.y*58.+p.x*4.+2.*seconds+phase)+sin(p.y*91.-p.x*6.-seconds)+.6*sin(p.x*17.+p.y*46.+phase);
        float light=smoothstep(1.48,2.69,wave)*(.56-.38*p.y);
        float sky=clamp(.44-p.y*.47,0.,1.);
        outgoingLight+=vec3(.028,.076,.11)*sky*sky + light*vec3(.16,.29,.43);
      }
      #include <opaque_fragment>
    `);
  };
  return (run) => {
    time.value=run.time;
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
      const mesh = add(scene, b.mesh(kind === 'branch',kind==='branch'?bark:water), center(s) + offset, 0, -s);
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
