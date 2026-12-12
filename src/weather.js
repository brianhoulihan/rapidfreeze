import * as T from 'three';
import { Shapes, add, mix, clamp, rgb, tau } from './geometry.js';
import { randomStream } from './course.js';

function mountains(seed, count, distance, altitude) {
  const rand = randomStream(seed);
  const b = new Shapes(),
    last = [],
    n = count * 9;
  const peaks = Array.from({ length: count }, () => altitude * (0.42 + rand() * 0.59));
  const levels = 9;
  for (let i = 0; i <= n; i++) {
    const a = (tau * i) / n;
    const m = (i % 9) / 9;
    const peak = Math.floor(i / 9);
    const high = mix(peaks[peak % count], peaks[(peak + 1) % count], m) + (rand() - 0.5) * 6;
    let prev;
    for (let k = 0; k <= levels; k++) {
      const f = k / levels,
        d = distance + f * (high * 1.23) + rand() * 5;
      const r = a + (rand() - 0.5) * 0.016;
      const p = [Math.sin(r) * d, f * (high + 9) - 9 + (rand() - 0.5) * 4, -Math.cos(r) * d];
      if (i && k) {
        const faces = [
          [last[k - 1], prev, p],
          [last[k - 1], p, last[k]],
        ];
        for (const [u, v, w] of faces) {
          const normal = new T.Triangle(...[u, v, w].map((pt) => new T.Vector3(...pt))).getNormal(
            new T.Vector3(),
          );
          if (normal.y < 0) normal.negate();
          const light = clamp((normal.y - normal.x * 0.95) * 0.8);
          const snowy = normal.y > 0.68 - rand() * 0.18 || (f > 0.92 && normal.y > 0.38);
          const color = snowy
            ? rgb(0x97b5d5).lerp(rgb(0xfffbec), light)
            : rgb(0x50759b).lerp(rgb(0xadc8e2), light * 0.78);
          color.lerp(rgb(0xd7eeff), clamp(1.1 - f, 0.15, 0.89));
          b.tri(u, v, w, color);
        }
      }
      if (k) last[k - 1] = prev;
      prev = p;
    }
    last[levels] = prev;
  }
  return b.mesh(false, new T.MeshBasicMaterial({ vertexColors: true, side: T.DoubleSide, fog: false }));
}

export function sky(scene) {
  const group = add(scene, new T.Group());
  const dome = new T.Mesh(
    new T.SphereGeometry(430, 32, 22),
    new T.ShaderMaterial({
      side: T.BackSide,
      depthWrite: false,
      vertexShader: `
      varying vec3 viewDir;
      void main(){
        viewDir=position;
        gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);
      }`,
      fragmentShader: `
      varying vec3 viewDir;
      float hash(vec2 p) {
        return fract(17.7*fract(dot(mod(p,289.),vec2(0.318309,0.367879)))*fract(p.x*0.207+p.y*0.537));
      }
      float noise(vec2 p) {
        vec2 i=floor(p), u=fract(p); u=u*u*(3.-2.*u);
        return mix(mix(hash(i),hash(i+vec2(1,0)),u.x),mix(hash(i+vec2(0,1)),hash(i+vec2(1,1)),u.x),u.y);
      }
      void main(){
        vec3 d=normalize(viewDir);
        float h=max(0.,d.y);
        vec3 sky=mix(vec3(.89,.98,1.),vec3(.04,.39,.81),smoothstep(.012,.387,h));
        sky=mix(sky,vec3(.025,.22,.59),smoothstep(.44,.9,h));
        vec2 p=d.xz*2.65/(h+.075);
        float cloud=noise(p)*.60+noise(p*2.6)*.23+noise(p*6.)*.11+noise(p*12.)*.06;
        sky=mix(sky,vec3(1.),smoothstep(.50,.82,cloud)*.63);
        float sun=length(d-normalize(vec3(-.267,.265,-1.)));
        sky=mix(sky,vec3(1.,.92,.71),exp(-sun*5.8)*.86);
        sky+=vec3(1.,.84,.55)*exp(-sun*15.)*.86;
        sky+=vec3(1.,1.,.91)*(1.-smoothstep(.038,.041,sun));
        gl_FragColor=vec4(sky,1.);
        #include <colorspace_fragment>
      }`,
    }),
  );
  dome.renderOrder = -100;
  group.add(dome);
  group.add(mountains(107, 23, 147, 41));
  return (camera) => group.position.set(camera.position.x, 0, camera.position.z);
}

export function snowfall(scene) {
  const n = 2400,
    rand = randomStream(314);
  const geo = new T.BufferGeometry();
  geo.setAttribute('position', new T.Float32BufferAttribute(Array.from({ length: n * 3 }, rand), 3));
  const mat = new T.ShaderMaterial({
    transparent: true,
    depthWrite: false,
    uniforms: { now: { value: 0 }, resolution: { value: 1 } },
    vertexShader: `
      uniform float now,resolution;
      varying float alpha;
      void main() {
        vec3 p=position*vec3(30,17,35);
        p.x+=sin(p.z*2.+now*.9)*.44+now*.42;
        p.y-=now*(.82+position.x*.51);
        p.z+=sin(now*.43+p.y)*.5;
        vec3 box=vec3(30,17,35);
        vec3 delta=mod(p-cameraPosition+vec3(15,5,32),box)-vec3(15,5,32);
        vec4 v=viewMatrix*vec4(cameraPosition+delta,1.);
        float size=fract(position.z*611.)*.031+.021;
        gl_PointSize=clamp(resolution*size/max(1.,-v.z),1.3,8.);
        alpha=smoothstep(.55,2.5,-v.z)*(.85-.45*smoothstep(6.,32.,-v.z));
        gl_Position=projectionMatrix*v;
      }`,
    fragmentShader: `
      varying float alpha;
      void main(){
        float r=length(gl_PointCoord-.5);
        gl_FragColor=vec4(1.,1.,1.,alpha*(1.-smoothstep(.23,.5,r)));
        #include <colorspace_fragment>
      }`,
  });
  const snow = new T.Points(geo, mat);
  snow.frustumCulled = false;
  snow.renderOrder = 5;
  snow.layers.set(1);
  scene.add(snow);
  return (t, height) => {
    mat.uniforms.now.value = t;
    mat.uniforms.resolution.value = height;
  };
}
