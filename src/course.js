export const penalties = { hole: 15, branch: 10, bank: 5 };

export function randomStream(seed) {
  return () => {
    seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0;
    return seed / 4294967296;
  };
}

export function center(s) {
  return 7 * Math.sin(s / 23) - 2.9 * Math.sin(s / 9) + 10 * Math.sin(s / 43);
}

export function width(s) {
  return 5.18 + 0.48 * Math.sin(s / 13) - 0.32 * Math.sin(s / 6.4);
}

export function heading(s) {
  return (center(s + 0.25) - center(s - 0.25)) * 2;
}

// A clearing every 212 m, with a gradual transition at the tree line.
export function clearing(s) {
  const d = Math.abs(((((s + 1) % 212) + 212) % 212) - 106);
  return Math.max(0, Math.min(1, (39 - d) / 14));
}

export function obstacles(seed, maxDistance) {
  const random = randomStream(seed);
  const list = [];
  function add(kind, s, offset) {
    list.push({ kind, s, offset, seed: Math.floor(random() * 100000), hit: false });
  }
  add('hole', 3.8, -2.75);
  add('branch', 6.5, 2.67);
  add('hole', 21, 0);
  let previousLane = 0;
  for (let s = 36; s < maxDistance; s += 13 + random() * 6) {
    const lane = Math.floor(random() * 3) - 1;
    const next = lane === previousLane ? ((lane + 2) % 3) - 1 : lane;
    const kind = random() < 0.52 ? 'hole' : 'branch';
    add(kind, s, next * (2.55 + random() * 0.6));
    // A pair blocks at most two lanes, always leaving an escape route.
    if (s > 65 && random() < 0.44) {
      const side = next === 0 ? (random() < 0.5 ? 1 : -1) : 0;
      add(kind === 'branch' ? 'hole' : 'branch', s + 0.9, side * 2.9);
    }
    previousLane = next;
  }
  return list;
}

export class Run {
  constructor(seconds, seed = 12) {
    this.duration = seconds;
    this.time = 0;
    this.points = 100;
    this.s = 0;
    this.x = 0;
    this.velocity = 0;
    this.hits = { hole: 0, branch: 0, bank: 0 };
    this.losses = { hole: 0, branch: 0, bank: 0 };
    this.impact = null;
    this.course = obstacles(seed, seconds * 12 + 90);
    this.first = 0;
    this.bankSide = 0;
  }

  get remaining() {
    return Math.max(0, this.duration - this.time);
  }
  get speed() {
    return 8.4 + Math.min(this.time * 0.065, 3.2);
  }

  collide(kind) {
    if (this.impact && this.time - this.impact.time < 1.05) return;
    const loss = Math.min(this.points, penalties[kind]);
    this.points -= loss;
    this.hits[kind]++;
    this.losses[kind] += loss;
    this.impact = { time: this.time, kind, loss, side: Math.sign(this.x) || 1 };
  }

  // A small bounded step keeps steering and collision tests independent of frame rate.
  advance(elapsed, direction) {
    const end = Math.min(this.duration, this.time + elapsed);
    while (this.time < end) {
      const dt = Math.min(end - this.time, 1 / 100);
      this.time = Math.min(this.time + dt, end);
      const recovering = this.impact?.kind === 'hole' && this.time - this.impact.time < 0.72;
      this.s += dt * this.speed * (recovering ? 0.32 : 1);
      // Push off the bank until both skates are clear, even if the key is held.
      const input = this.bankSide ? -this.bankSide : direction;
      this.velocity += (input * 7.6 - this.velocity) * (1 - Math.exp(-9.5 * dt));
      this.x += this.velocity * dt;
      const edge = width(this.s) - 0.44;
      if (Math.abs(this.x) >= edge) {
        const side = Math.sign(this.x);
        this.x = side * edge;
        this.velocity = -side * 3.8;
        if (this.bankSide !== side) this.collide('bank');
        this.bankSide = side;
      } else if (Math.abs(this.x) < edge - 1.28) {
        this.bankSide = 0;
      }
      while (this.course[this.first]?.s < this.s - 2) this.first++;
      for (let i = this.first; i < this.course.length; i++) {
        const item = this.course[i];
        if (item.s - this.s > 1.5) break;
        if (item.hit) continue;
        const dx = this.x - item.offset;
        const dz = this.s - item.s;
        const overlap =
          item.kind === 'branch'
            ? Math.abs(dx) < 1.42 && Math.abs(dz) < 0.55
            : (dx / 1.25) ** 2 + (dz / 1.04) ** 2 < 1;
        if (overlap) {
          item.hit = true;
          this.collide(item.kind);
        }
      }
    }
  }
}
