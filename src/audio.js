export function soundEffects() {
  let context, master, glide, noise;
  function enable() {
    if (!window.AudioContext) return;
    if (!context) {
      context = new AudioContext();
      master = context.createGain();
      master.gain.value = 0.55;
      master.connect(context.destination);
      noise = context.createBuffer(1, context.sampleRate * 2, context.sampleRate);
      const data = noise.getChannelData(0);
      for (let i = 0; i < data.length; i++) data[i] = Math.random() * 2 - 1;
      glide = context.createGain();
      glide.gain.value = 0;
      glide.connect(master);
      const filter = context.createBiquadFilter();
      filter.type = 'bandpass';
      filter.frequency.value = 1900;
      filter.Q.value = 0.8;
      filter.connect(glide);
      const source = context.createBufferSource();
      source.buffer = noise;
      source.loop = true;
      source.connect(filter);
      source.start();
    }
    context.resume();
  }
  function note(freq, offset, length, volume, splash = false) {
    if (!context) return;
    const time = context.currentTime + offset;
    const env = context.createGain();
    env.gain.setValueAtTime(0.001, time);
    env.gain.exponentialRampToValueAtTime(volume, time + 0.012);
    env.gain.exponentialRampToValueAtTime(0.001, time + length);
    env.connect(master);
    const source = splash ? context.createBufferSource() : context.createOscillator();
    if (splash) {
      source.buffer = noise;
      const filter = context.createBiquadFilter();
      filter.frequency.setValueAtTime(freq, time);
      filter.frequency.exponentialRampToValueAtTime(260, time + length);
      source.connect(filter);
      filter.connect(env);
    } else {
      source.frequency.value = freq;
      source.connect(env);
    }
    source.start(time);
    source.stop(time + length);
  }
  return {
    enable,
    mute(value) {
      if (master) master.gain.value = value ? 0 : 0.55;
    },
    start() {
      [523, 784].forEach((f, i) => note(f, i * 0.09, 0.44, 0.13));
    },
    finish() {
      [523, 659, 784, 1047].forEach((f, i) => note(f, i * 0.12, 0.74, 0.13));
    },
    hit(kind) {
      const water = kind === 'hole';
      note(water ? 3100 : 950, 0, water ? 0.85 : 0.35, 0.67, true);
      note(kind === 'branch' ? 170 : 85, 0, 0.3, 0.26);
    },
    skate(run) {
      if (!glide) return;
      const amount =
        run?.s > 0 ? 0.022 + Math.sin(run.s * 0.91) ** 8 * 0.078 + Math.abs(run.velocity) * 0.009 : 0;
      glide.gain.setTargetAtTime(amount, context.currentTime, 0.055);
    },
  };
}
