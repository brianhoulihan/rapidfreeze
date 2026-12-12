import * as T from 'three';
import { Shapes, tau, rgb, add, mix } from './geometry.js';
import { randomStream, center, width, clearing } from './course.js';
import { crown, foliageMaterial } from './boughs.js';

import { landscapeMaterial, height, snowbank, stones, brush } from './terrain.js';

const snow = 0xe5f4ff;
const ring = (n, fn) => Array.from({ length: n }, (_, i) => fn((i * tau) / n, i));

function trunk(seed, birch) {
  const b = new Shapes(), rand = randomStream(seed);
  const dx = birch ? (rand()-.5)*.23 : 0;
  const radius = y => (birch?.014:.021)*(1-y*.94);
  const bark=birch?0xd8d6cd:0x493b36;
  // Taper and flare the foot, with long furrows along the trunk.
  const slices = ring(12,a=>[Math.cos(a),Math.sin(a),.89+rand()*.2,rgb(bark,.60+rand()*.57)]);
  let last;
  for(const y of [-.08,.026,.18,.55,.92,1.007]) {
    const r=radius(y)*(y<0?2:y<.05?1.3:1);
    const points=slices.map(([x,z,d])=>[y*dx+r*x*d,y,r*z*d]);
    if(last) b.join(last,points,i=>slices[i][3]);
    last=points;
  }
  if(birch){
    for(let i=0;i<64;i++){
      const y=.02+rand()*.8,a=rand()*tau,r=radius(y)*1.06;
      const edge=t=>[dx*y+r*Math.cos(a+t),y,r*Math.sin(a+t)];
      const top=edge(.18);
      top[1]+=.002+rand()*.008;
      b.tri(edge(0),top,edge(.4+rand()*.9),0x3b393b);
    }
    function fork(start,a,length,depth){
      const dx=length*Math.cos(a),dz=length*Math.sin(a);
      const end=[start[0]+dx,start[1]+length*(.43+rand()*1.4),start[2]+dz];
      const r=.00065*depth**1.46;
      b.cylinder(start,end,r,r*.55,depth===4?0x958f82:0x4c4140,4);
      if(depth>=3){
        const top=start.map((p,i)=>i===1?p+r*.93:p);
        const tip=end.map((p,i)=>i===1?p+r*.56:p);
        b.cylinder(top,tip,r*.67,r*.39,snow,4);
      }
      if(depth>1) {
        fork(end,a+rand()-.5,length*.75,depth-1);
        fork(end,a+(rand()<.5?-1:1)*(.62+rand()),length*.58,depth-1);
      }
    }
    for(let j=0;j<13;j++){
      const h=.25+j*.053;
      fork([dx*h,h,0],j*2.4,.11*(1-h*.7),4);
    }
  }
  return b.geometry();
}

function cabin(b, x, y, z) {
  const wood=0x78422a;
  const rand=randomStream(187);
  const timber=()=>rgb(wood,.72+rand()*.5);
  b.box(x,y+1.03,z,4.34,2.86,3.59,0x42261e);
  for(let i=0;i<11;i++) {
    const h=y-.08+i*.245;
    const radius=.136+rand()*.015;
    b.cylinder([x-2.33,h,z+1.78],[x+2.33,h,z+1.78],radius,radius,timber(),10,0x986644);
    for(const side of [-1,1]) {
      const sx=x+side*2.115;
      b.cylinder([sx,h+.1,z-2.04],[sx,h+.1,z+2.01],.14,.14,timber(),10,0x9a6643);
    }
  }
  for(let i=0;i<8;i++) {
    const w=2.06-i*.264;
    const h=y+2.57+i*.18;
    b.box(x,h,z+1.81,w*2,.173,.09,timber());
  }
  for (const side of [-1, 1]) {
    const wx=x+side*1.24;
    b.box(wx,y+1.35,z+1.93,1,1.12,.13,0x40251a);
    b.box(wx,y+1.35,z+2,.81,.91,.05,rgb(0xffae4c,2.1));
    for(const h of [1.21,1.53]) b.box(wx,y+h,z+2.047,.86,.038,.05,0x573b2f);
    b.box(wx,y+1.35,z+2.047,.047,.94,.05,0x553223);
    for(const d of [-1,1]){
      b.box(wx+d*.46,y+1.35,z+2.04,.068,1.05,.08,0xa0744e);
      b.box(wx,y+1.35+d*.546,z+2.034,1.16,.108,.21,0x573726);
    }
    b.box(wx,y+.88,z+2.11,1.16,.08,.20,snow);
    b.box(wx,y+1.985,z+2.095,1.16,.081,.217,snow);
    b.tri([x, y + 4, z + 1.85], [x, y + 2.44, z + 1.85], [x + side * 2.2, y + 2.44, z + 1.85], wood);
    // Small buildups along the snowy eaves and tapered icicles underneath.
    for(let i=0;i<15;i++) {
      const u=rand();
      const px=x+side*(.12+2.51*u),py=y+4.05-u*1.77;
      b.cylinder([px,py,z+2.395],[px,py-.092-rand()**2*.27,z+2.40],.022+rand()*.021,.004,0xbfdff4,5);
    }
    for(let i=0;i<5;i++) {
      const u=i*.57;
      b.box(x+side*u,y+3.86-u*.7,z+1.98,.12,.16,.80,0x553024);
    }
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
  b.box(x,y+.98,z+1.94,1.01,2.1,.15,0x301e1b);
  for(let i=0;i<6;i++) b.box(x-.33+i*.132,y+.96,z+2,.123,1.95,.11,timber());
  for(const h of [.45,1.61]) b.box(x-.24,y+h,z+2.061,.31,.056,.021,0x231c1a);
  b.box(x+.28,y+1.05,z+2.08,.064,.081,.07,0xe0a04c);
  b.box(x,y+.12,z+2.27,1.34,.19,.52,0x6e452c);
  b.box(x,y+.22,z+2.27,1.34,.07,.52,snow);
  b.box(x,y+2.074,z+2.11,1.3,.13,.43,0x4e2e21);
  b.box(x,y+2.19,z+2.11,1.34,.13,.47,snow);
  b.box(x + 1.31, y + 3.56, z - 0.64, 0.47, 2.05, 0.54, 0x753f38);
  b.box(x + 1.31, y + 4.55, z - 0.64, 0.66, 0.22, 0.74, 0x543534);
  b.box(x + 1.31, y + 4.7, z - 0.64, 0.69, 0.13, 0.77, snow);
}

// A wisp of smoke rises from whichever chimney is in the current stretch.
function chimneySmoke(){
  const geo=new T.BufferGeometry();
  geo.setAttribute('position',new T.Float32BufferAttribute(Array.from({length:24},(_,i)=>[0,i/24,0]).flat(),3));
  const mat=new T.ShaderMaterial({
    transparent:true,depthWrite:false,uniforms:{time:{value:0},size:{value:1}},
    vertexShader:`
      uniform float time,size;
      varying float fade;
      void main(){
        float t=fract(position.y+time*.154);
        vec3 plume=vec3(2.19*t*t+.17*t*sin(t*10.-time),t*3.68,-.33*t);
        vec4 p=modelViewMatrix*vec4(plume,1.);
        fade=.096*(1.-t)*(1.-t)*smoothstep(0.,.08,t)*(1.-smoothstep(30.,80.,-p.z));
        gl_PointSize=clamp(size*(.45+1.96*t)/max(-p.z,1.),1.,160.);
        gl_Position=projectionMatrix*p;
      }`,
    fragmentShader:`
      varying float fade;
      void main(){
        gl_FragColor=vec4(.88,.89,.86,fade*(1.-smoothstep(0.,.5,distance(gl_PointCoord,vec2(.5)))));
        #include <colorspace_fragment>
      }`
  });
  const plume=new T.Points(geo,mat);
  plume.layers.set(1);
  return plume;
}

const section = 28;
function scenery(index, templates, material, leaves) {
  const rand = randomStream(5521 + index * 1763);
  const start = index * section,
    sectionGroup = new T.Group(),
    b = new Shapes();
  const batches = new Map(), shadows=[];
  const shoreRand=randomStream(931+147*index);
  const placeTree = (x, y, z, h, type) => {
    if (!batches.has(type)) batches.set(type, []);
    const tree = new T.Matrix4().makeRotationY(rand() * tau);
    const girth = h*(.76+.5*rand());
    tree.scale(new T.Vector3(girth,h,girth)).setPosition(x, y, z);
    batches.get(type).push(tree);
  };

  for (const side of [-1, 1]) {
    for(let s=start;s<start+section;s++) {
      const shore=center(s)+side*width(s);
      if(shoreRand()<.17) {
        const size=.34+.74*shoreRand(),x=shore+side*(.04+shoreRand()*.32);
        stones(b,shoreRand,x,-s,size,side);
        shadows.push({x,s,side,size:size*1.65,strength:.54});
      }
      if(shoreRand()<.43) {
        const q=.57+shoreRand()**1.25*3.7;
        const x=shore+side*q;
        brush(b,shoreRand,x,height(s,q,side)-.09,-s,shoreRand()<.29);
        shadows.push({x,s,side,size:.85,strength:.29});
      }
      if(shoreRand()<.15 && clearing(s)<.4) {
        const q=1.04+shoreRand()*2.37,x=shore+side*q;
        placeTree(x,height(s,q,side)-.09,-s,1.08+shoreRand()*1.57,Math.abs(s)%4);
        shadows.push({x,s,side,size:1.11,strength:.44});
      }
    }
    // A small stand of river birch frames the opening bend.
    if(index===0 && side===-1){
      for(const [s,q,h] of [[7.5,1.62,6.9],[8.2,1.81,5.8]]){
        const x=center(s)+side*(width(s)+q);
        const matrix=new T.Matrix4().makeRotationY(s*3.8);
        matrix.scale(new T.Vector3(h,h,h)).setPosition(x,height(s,q,side)-.12,-s);
        if(!batches.has(6)) batches.set(6,[]);
        batches.get(6).push(matrix);
        shadows.push({x,s,side,size:1.36,strength:.52});
      }
    }
    const sites = side === -1 ? [22] : [];
    const nearSite = 110 + Math.round((start - 110) / 212) * 212;
    if (nearSite >= 110 && side === (nearSite % 424 === 110 ? 1 : -1)) sites.push(nearSite);
    for (const s of sites) {
      if (s < start || s >= start + section) continue;
      const offset = 6.3;
      const x = center(s) + side * (width(s) + offset);
      const y=height(s,offset,side)-.06;
      cabin(b,x,y,-s);
      sectionGroup.userData.chimney=new T.Vector3(x+1.31,y+4.76,-s-.64);
      shadows.push({x,s,side,size:4.56,strength:.85});
      for (let i = -2; i <= 2; i++) {
        const fx = x + i * 1.72;
        const q = (fx - center(s - 3.25)) * side - width(s - 3.25);
        const y = height(s - 3.25, q,side);
        b.box(fx, y + 0.26, -s + 3.25, 0.15, 1.54, 0.15, 0x82503c);
        b.box(fx, y + 1.04, -s + 3.25, 0.21, 0.14, 0.21, snow);
        if (i < 2 && i !== 0) {
          const endY=height(s-3.25,q+side*1.72,side);
          for(const h of [.35,.77,.857]) {
            const cap=h>.8;
            const radius=cap?.052:.078;
            b.cylinder([fx,y+h,-s+3.25],[fx+1.72,endY+h,-s+3.25],radius,radius,cap?snow:0x744933,6);
          }
        }
      }
    }
    for (let i = 0; i < 76; i++) {
      const s = start + rand() * section;
      const q = 1.4 + Math.pow(rand(), 1.65) * 39;
      if (q < 27 * clearing(s) + rand() * 2.1) continue;
      if (sites.some((site) => Math.abs(s - site) < 5.2 && q < 10)) continue;
      if (side < 0 && s > 5 && s < 22 && q < 9) continue;
      if (s < 4 && s > -7 && q < 3) continue;
      const h = (3.9 + rand() ** 1.36 * 8.7) * mix(1, 1.21, q / 40);
      const type = q > 13 ? 4 + (i % 2) : rand() < 0.09 ? 6 : i % 4;
      const x=center(s)+side*(width(s)+q);
      placeTree(x, height(s, q,side) - 0.12, -s, h, type);
      if(q<14) shadows.push({x,s,side,size:.54+h*.164,strength:.56});
    }
  }
  for(const side of [-1,1]) add(sectionGroup,snowbank(start,section,side,shadows,material));
  add(sectionGroup, b.mesh(true,material));
  for (const [type, matrices] of batches) {
    const {wood,foliage} = templates[type];
    for(const geo of [wood,foliage]) {
      if(!geo) continue;
      const trees = new T.InstancedMesh(geo,geo===wood?material:leaves,matrices.length);
      matrices.forEach((m, i) => trees.setMatrixAt(i, m));
      trees.castShadow = type !== 4 && type !== 5;
      trees.receiveShadow = true;
      sectionGroup.add(trees);
    }
  }
  return sectionGroup;
}

export function forest(scene, dusk) {
  const material = landscapeMaterial(dusk);
  const pine = trunk(733,false);
  const templates = [0,1,2,3,4,5].map(i=>({wood:pine,foliage:crown(343+i,i>=4)}));
  templates.push({wood:trunk(101,true)});
  const leaves=foliageMaterial();
  const chunks = new Map();
  const smoke=add(scene,chimneySmoke());
  return (s,time,resolution) => {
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
      const group = scenery(k, templates, material,leaves);
      scene.add(group);
      chunks.set(k, group);
    }
    smoke.visible=false;
    for(const group of chunks.values()) {
      const chimney=group.userData.chimney;
      if(chimney && -chimney.z>s-9 && -chimney.z<s+78){
        smoke.position.copy(chimney);
        smoke.visible=true;
        smoke.material.uniforms.time.value=time;
        smoke.material.uniforms.size.value=resolution;
        break;
      }
    }
  };
}
