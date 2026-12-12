import * as T from 'three';
import { add, mix, clamp, rgb } from './geometry.js';
import { noise } from './terrain.js';
import { randomStream } from './course.js';

// Fold ridges into each other on several scales. More snow stays on the
// shallow faces. Sheer cuts reveal cool rock beneath the sunlit summits.
function mountains(dusk) {
  const cols=1210, rows=62;
  const positions=[],colors=[],indices=[];
  const peaks=[
    [-1.95,34],[-1.67,41],[-1.45,29],[-1.29,50],[-1.07,28],[-.92,39],
    [-.74,23],[-.53,49],[-.38,33],[-.24,25],[-.16,31],[-.04,26],
    [.117,48],[.21,40],[.26,44],[.44,23],[.57,38],[.66,30],[.84,48],
    [1.07,26],[1.15,36],[1.3,43],[1.49,21],[1.73,48],[1.95,34]
  ];
  let peak=0;
  for(let i=0;i<=cols;i++) {
    const a=3.9*(i/cols-.5);
    while(peak<peaks.length-2 && peaks[peak+1][0]<a) peak++;
    const [a0,h0]=peaks[peak], [a1,h1]=peaks[peak+1];
    const summit=mix(h0,h1,(a-a0)/(a1-a0))*.84 + (noise(a*43,1)-.5)*3+(noise(a*155,2)-.5)*1.5;
    for(let j=0;j<=rows;j++) {
      const t=j/rows;
      const radius=139+73*t+2.4*noise(6*a,t*3);
      const u=a*11+noise(a*18,t*4)*.31+t*.66;
      const gullies=Math.abs(noise(u*1.5,t*1.8)-.51)*14
        +Math.abs(noise(u*4,t*6)-.5)*7+Math.abs(noise(a*137,t*13)-.5)*3.6;
      const h=(summit+6)*t-6+(gullies-6)*(.97-.71*t**3)+(noise(a*361,t*27)-.5)*1.08;
      positions.push(Math.sin(a)*radius,h,-Math.cos(a)*radius);
      if(i && j){
        const k=positions.length/3-1;
        indices.push(k-rows-2,k-1,k,k-rows-2,k,k-rows-1);
      }
    }
  }
  const geo=new T.BufferGeometry();
  geo.setAttribute('position',new T.Float32BufferAttribute(positions,3));
  geo.setIndex(indices);
  geo.computeVertexNormals();
  const normal=geo.attributes.normal;
  const sun=new T.Vector3(-1,.89,-.23).normalize();
  const n=new T.Vector3();
  const sky=rgb(0xcce3fa),lightSnow=rgb(0xfff6df),stone=rgb(0x425877);
  for(let i=0;i<normal.count;i++) {
    const h=positions[i*3+1],x=positions[i*3];
    n.fromBufferAttribute(normal,i);
    if(n.y<0) n.negate();
    const sunlit=clamp(n.dot(sun)*1.25+.06);
    const strata=noise(x*.34,h*1.5);
    const cover=clamp((n.y-.58+strata*.22)*6+(h-27)*.057);
    const c=stone.clone().multiplyScalar(.73+.51*strata+sunlit*.75);
    c.lerp(rgb(0x93b2d2).lerp(lightSnow,sunlit),cover);
    c.lerp(sky,.29+.69*clamp(1-h/37)**1.36);
    colors.push(c.r,c.g,c.b);
  }
  geo.setAttribute('color',new T.Float32BufferAttribute(colors,3));
  const material = new T.MeshBasicMaterial({ vertexColors: true, side: T.DoubleSide, fog: false });
  material.onBeforeCompile = (shader) => {
    shader.uniforms.dusk = dusk;
    shader.vertexShader = 'uniform bool dusk;\n' + shader.vertexShader.replace('#include <color_vertex>', `
      #include <color_vertex>
      if (dusk) {
        float crest = smoothstep(8., 38., position.y);
        float light = smoothstep(.43, .89, color.r);
        vec3 rock = mix(vec3(.065,.028,.12), vec3(.56,.165,.208), light * crest);
        vColor = mix(vec3(.47,.208,.335), rock, .35 + .65*crest);
      }
    `);
  };
  return new T.Mesh(geo, material);
}

export function sky(scene, dusk) {
  const group = add(scene, new T.Group());
  const dome = new T.Mesh(
    new T.SphereGeometry(430, 32, 22),
    new T.ShaderMaterial({
      uniforms: { dusk },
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
      uniform bool dusk;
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
        vec3 sky=mix(vec3(.89,.98,1.),vec3(.057,.365,.732),smoothstep(.012,.387,h));
        sky=mix(sky,vec3(.025,.22,.59),smoothstep(.44,.9,h));
        vec2 p=d.xz*2.65/(h+.075);
        float cloud=noise(p)*.60+noise(p*2.6)*.23+noise(p*6.)*.11+noise(p*12.)*.06;
        sky=mix(sky,vec3(1.),smoothstep(.50,.82,cloud)*.63);
        float sun=length(d-normalize(vec3(-.267,.265,-1.)));
        sky=mix(sky,vec3(1.,.92,.71),exp(-sun*5.8)*.86);
        sky+=vec3(1.,.84,.55)*exp(-sun*15.)*.86;
        sky+=vec3(1.,1.,.91)*(1.-smoothstep(.038,.041,sun));
        if (dusk) {
          // The sun stays over the same mountain pass as the river bends.
          vec3 sunset = normalize(vec3(.386, .167, -.922));
          float radius = length(d - sunset);
          float glow = exp(-radius * 3.6);
          float level = h + .045*(cloud-.46) - .042*glow;
          vec3 evening = mix(vec3(1.,.245,.044), vec3(.92,.13,.175), smoothstep(.085,.225,level));
          evening = mix(evening,vec3(.134,.043,.309),smoothstep(.155,.294,level));
          evening = mix(evening,vec3(.036,.018,.131),smoothstep(.285,.55,level));
          vec2 wind = vec2(atan(d.x,-d.z)*3.4, h*24.);
          wind.y += .45*sin(wind.x*2.1)+.81*cloud;
          float mist = .56*noise(wind)+.28*noise(wind*2.6)+.16*noise(wind*6.4);
          vec3 cirrus = mix(vec3(1.,.38,.142),vec3(.328,.099,.42),smoothstep(.14,.324,h));
          evening = mix(evening,cirrus,smoothstep(.44,.80,mist)*.69);
          float halo = 1. - .95*smoothstep(.18,.35,h);
          evening += (vec3(1.,.32,.047)*glow*.8 + vec3(1.,.55,.17)*exp(-radius*13.))*halo;
          float disc = 1.-smoothstep(.032,.034,radius);
          sky = mix(evening,vec3(1.,.93,.58),disc);
        }
        gl_FragColor=vec4(sky,1.);
        #include <colorspace_fragment>
      }`,
    }),
  );
  dome.renderOrder = -100;
  group.add(dome);
  group.add(mountains(dusk));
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
