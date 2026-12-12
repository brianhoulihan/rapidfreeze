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
  scene.fog = new T.FogExp2();
  // Share a single shader uniform across both the main view and its reflection.
  const dusk = { value: false };
  const lightOffset = new T.Vector3();
  const sunlight = new T.DirectionalLight();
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
  const skylight = new T.HemisphereLight();
  scene.add(skylight);
  const fill = new T.DirectionalLight();
  fill.position.set(4, 3, 6);
  scene.add(fill);

  const updateSky = sky(scene, dusk),
    updateForest = forest(scene, dusk),
    updateSkater = skater(scene);
  const updateRiver = river(scene, dusk),
    updateHazards = hazards(scene),
    updateSnow = snowfall(scene);
  let narrow = 0,
    scale = 1;
  function resize() {
    const w = canvas.clientWidth,
      h = canvas.clientHeight;
    camera.aspect = w / h;
    narrow = clamp((1.25 - camera.aspect) / 0.78);
    camera.fov = 52 + narrow * 19 + (dusk.value ? 6 * (1 - narrow) : 0);
    camera.updateProjectionMatrix();
    renderer.setPixelRatio(Math.min(1.7, devicePixelRatio, Math.sqrt(3000000 / (w * h))) * scale);
    renderer.setSize(w, h, false);
  }
  function setDusk(enabled) {
    dusk.value = enabled;
    scene.fog.color.set(enabled ? 0xbc829d : 0xcce3f7);
    scene.fog.density = enabled ? 0.0148 : 0.0168;
    skylight.color.set(enabled ? 0xb4a0fc : 0xc5e0ff);
    skylight.groundColor.set(enabled ? 0x8777ba : 0x9fbddb);
    skylight.intensity = enabled ? 1.23 : 1.94;
    sunlight.color.set(enabled ? 0xff934c : 0xffefd7);
    sunlight.intensity = enabled ? 3.52 : 3.13;
    fill.color.set(enabled ? 0xffb7a1 : 0xfff1da);
    fill.intensity = enabled ? 0.72 : 0.69;
    if (enabled) lightOffset.set(16.8, 10.4, -40);
    else lightOffset.set(-29, 35, -18);
    resize();
  }
  setDusk(false);
  window.addEventListener('resize', resize);
  let chase = 0,
    frames = 0,
    perf = 0,
    time = 0;
  function paint(run, dt, menu, active) {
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
    // Leave room above the treeline for the sunset, even in the chase view.
    const tilt = dusk.value ? mix(0.042, 0.051, f) * (1 - narrow) : 0;
    camera.rotation.set(-mix(0.139, 0.207, f) - narrow * 0.063 + tilt, -angle, 0, 'YXZ');
    sunlight.target.position.set(center(s), 0, -s - 9);
    sunlight.position.copy(sunlight.target.position).add(lightOffset);
    updateSky(camera);
    updateForest(s, time, canvas.height);
    updateSkater(run, time, dt, menu);
    updateHazards(run);
    updateSnow(time, canvas.height);
    renderer.shadowMap.needsUpdate = true;
    updateRiver(renderer, camera, s);
    renderer.render(scene, camera);
  }
  return { paint, setDusk };
}
