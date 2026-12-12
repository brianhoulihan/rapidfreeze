import * as T from 'three';
import { forest } from './forest.js';
import { snowfall, sky } from './weather.js';
import { hazards, river } from './ice.js';
import { skater } from './skater.js';
import { center, heading } from './course.js';
import { clamp, mix } from './geometry.js';

export function createScene(canvas) {
  const renderer = new T.WebGLRenderer({ canvas, antialias: true, powerPreference: 'high-performance' });
  renderer.shadowMap.enabled = true;
  renderer.shadowMap.type = T.PCFShadowMap;
  renderer.shadowMap.autoUpdate = false;
  const camera = new T.PerspectiveCamera(52, 1, 0.07, 500);
  camera.layers.enable(1);
  const scene = new T.Scene();
  scene.fog = new T.FogExp2(0xd5efff, 0.0186);
  const sunlight = new T.DirectionalLight(0xffefd7, 3.13);
  sunlight.castShadow = true;
  Object.assign(sunlight.shadow.camera, {
    left: -24,
    right: 24,
    top: 25,
    bottom: -25,
    near: 1,
    far: 94,
  });
  sunlight.shadow.mapSize.set(1536, 1536);
  sunlight.shadow.radius = 0.78;
  sunlight.shadow.bias = -0.00074;
  scene.add(sunlight, sunlight.target);
  scene.add(new T.HemisphereLight(0xc5e0ff, 0x9fbddb, 1.94));
  const fill = new T.DirectionalLight(0xfff1da, 0.69);
  fill.position.set(4, 3, 6);
  scene.add(fill);

  const updateSky = sky(scene),
    updateForest = forest(scene),
    updateSkater = skater(scene);
  const updateRiver = river(scene),
    updateHazards = hazards(scene),
    updateSnow = snowfall(scene);
  let narrow = 0,
    scale = 1;
  function resize() {
    const w = canvas.clientWidth,
      h = canvas.clientHeight;
    camera.aspect = w / h;
    narrow = clamp((1.25 - camera.aspect) / 0.78);
    camera.fov = 52 + narrow * 19;
    camera.updateProjectionMatrix();
    renderer.setPixelRatio(Math.min(1.7, devicePixelRatio, Math.sqrt(3000000 / (w * h))) * scale);
    renderer.setSize(w, h, false);
  }
  resize();
  window.addEventListener('resize', resize);
  let chase = 0,
    frames = 0,
    perf = 0,
    time = 0;
  return (run, dt, menu, active) => {
    if (active && frames < 42) {
      frames++;
      perf += dt;
      if (frames === 42 && perf > 1.36) {
        scale = perf > 2 ? 0.67 : 0.83;
        resize();
      }
    }
    time += dt;
    const s = run.s;
    if (menu) chase = 0;
    else if (active) chase = Math.min(1, chase + dt * 1.6);
    const f = chase ** 2 * (3 - 2 * chase);
    const angle = Math.atan(mix(heading(s), (center(s + 14) - center(s)) / 14, 0.47));
    const dist = mix(7.3, 6.35, f) + narrow * 0.53;
    camera.position.set(
      center(s) + run.x * (0.67 + narrow * 0.29) - Math.sin(angle) * dist,
      mix(2.81, 3.48, f) + narrow * 1.27,
      -s + Math.cos(angle) * dist,
    );
    camera.rotation.set(-mix(0.139, 0.207, f) - narrow * 0.063, -angle, 0, 'YXZ');
    sunlight.target.position.set(center(s), 0, -s - 9);
    sunlight.position.copy(sunlight.target.position).add(new T.Vector3(-29, 35, -18));
    updateSky(camera);
    updateForest(s);
    updateSkater(run, time, dt, menu);
    updateHazards(run);
    updateSnow(time, canvas.height);
    renderer.shadowMap.needsUpdate = true;
    updateRiver(renderer, camera, s);
    renderer.render(scene, camera);
  };
}
