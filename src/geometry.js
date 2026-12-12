import * as T from 'three';

export const tau = Math.PI * 2;
export const mix = (a, b, t) => a + (b - a) * t;
export const clamp = (n, a = 0, b = 1) => Math.min(b, Math.max(a, n));
export const rgb = (hex, light = 1) => new T.Color(hex).multiplyScalar(light);
const surface = new T.MeshLambertMaterial({ vertexColors: true, side: T.DoubleSide });

// Bake the static landscape into vertex-colored triangles, one draw per section.
export class Shapes {
  vertices = [];
  colors = [];

  tri(a, b, c, tint) {
    this.vertices.push(...a, ...b, ...c);
    const { r, g, b: blue } = tint.isColor ? tint : rgb(tint);
    this.colors.push(r, g, blue, r, g, blue, r, g, blue);
  }

  quad(a, b, c, d, color) {
    this.tri(a, b, c, color);
    this.tri(c, d, a, color);
  }

  join(bottom, top, color) {
    for (let i = 0; i < bottom.length; i++) {
      const n = (i + 1) % bottom.length;
      this.quad(bottom[i], top[i], top[n], bottom[n], typeof color === 'function' ? color(i) : color);
    }
  }

  cylinder(from, to, r, endR, color, sides = 6, endColor = color) {
    const a = new T.Vector3(...from),
      b = new T.Vector3(...to);
    const axis = b.clone().sub(a).normalize();
    const p = new T.Vector3(0, 1, 0);
    if (Math.abs(axis.y) > 0.94) p.set(1, 0, 0);
    p.cross(axis).normalize();
    const q = p.clone().cross(axis);
    const bottom = [],
      top = [];
    for (let i = 0; i < sides; i++) {
      const angle = (tau * i) / sides;
      const dir = p.clone().multiplyScalar(Math.cos(angle)).addScaledVector(q, Math.sin(angle));
      bottom.push(a.clone().addScaledVector(dir, r).toArray());
      top.push(b.clone().addScaledVector(dir, endR).toArray());
    }
    this.join(bottom, top, color);
    for (let i = 0; i < sides; i++) {
      this.tri(to, top[(i + 1) % sides], top[i], endColor);
      this.tri(from, bottom[i], bottom[(i + 1) % sides], endColor);
    }
  }

  box(x, y, z, w, h, d, color) {
    const level = (sy) =>
      [
        [-1, -1],
        [1, -1],
        [1, 1],
        [-1, 1],
      ].map(([sx, sz]) => [x + (sx * w) / 2, y + (sy * h) / 2, z + (sz * d) / 2]);
    const a = level(-1),
      b = level(1);
    this.join(a, b, color);
    this.quad(...a, color);
    this.quad(...b, color);
  }

  geometry() {
    const geo = new T.BufferGeometry();
    geo.setAttribute('position', new T.Float32BufferAttribute(this.vertices, 3));
    geo.setAttribute('color', new T.Float32BufferAttribute(this.colors, 3));
    geo.computeVertexNormals();
    return geo;
  }

  mesh(cast = true, material = surface) {
    const obj = new T.Mesh(this.geometry(), material);
    obj.castShadow = cast;
    obj.receiveShadow = true;
    return obj;
  }
}

export function add(parent, child, x = 0, y = 0, z = 0) {
  parent.add(child);
  child.position.set(x, y, z);
  return child;
}
