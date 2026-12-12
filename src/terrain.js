import * as T from 'three';
import { randomStream, center, width } from './course.js';
import { clamp, mix, rgb, tau } from './geometry.js';

const rand = randomStream(2117);
const samples = Uint8Array.from({length:256*256},()=>rand()*256);
const noiseMap = new T.DataTexture(samples,256,256,T.RedFormat);
noiseMap.minFilter=T.LinearMipmapLinearFilter;
noiseMap.magFilter=T.LinearFilter;
noiseMap.wrapS=noiseMap.wrapT=T.RepeatWrapping;
noiseMap.generateMipmaps=true;
noiseMap.needsUpdate=true;

function sample(x,y) { return samples[(x&255)+((y&255)<<8)]/255; }
export function noise(x,y) {
  const i=Math.floor(x),j=Math.floor(y);
  const a=x-i,b=y-j;
  const u=a*a*(3-2*a),v=b*b*(3-2*b);
  return mix(mix(sample(i,j),sample(i+1,j),u),mix(sample(i,j+1),sample(i+1,j+1),u),v);
}

// A world-space grain keeps rock faces, timber and powder continuous across sections.
export function landscapeMaterial(dusk = { value: false }) {
  const material=new T.MeshLambertMaterial({vertexColors:true,side:T.DoubleSide});
  material.onBeforeCompile=shader=>{
    shader.uniforms.grainMap={value:noiseMap};
    shader.uniforms.dusk = dusk;
    const varying='varying vec3 groundPoint;\n';
    shader.vertexShader=varying+shader.vertexShader.replace('#include <begin_vertex>',`
      #include <begin_vertex>
      #ifdef USE_INSTANCING
        groundPoint=(instanceMatrix*vec4(position,1.)).xyz;
      #else
        groundPoint=position;
      #endif
    `);
    shader.fragmentShader=varying+'uniform sampler2D grainMap; uniform bool dusk;\n'+shader.fragmentShader.replace(
    '#include <color_fragment>',`
      #include <color_fragment>
      vec2 p=groundPoint.xz+groundPoint.y*vec2(.585,1.63);
      float m=texture2D(grainMap,p*.026).r-.5;
      float l=texture2D(grainMap,p*.121).r-.5;
      float g=texture2D(grainMap,p*.58).r-.5;
      float white=smoothstep(.21,.69,diffuseColor.b);
      float wood=smoothstep(.035,.13,diffuseColor.r-diffuseColor.b);
      float bands=texture2D(grainMap,vec2(p.x*.03,(groundPoint.y+m*.011)*.59)).r-.5;
      float textureLight=m*.32+l*.55+g*.82+bands*.8*wood;
      if(diffuseColor.r>1.1) {
        textureLight=0.;
        if (dusk) totalEmissiveRadiance=vec3(1., .38, .068);
      }
      float crystals=smoothstep(.31,.49,g)*.25;
      diffuseColor.rgb *= 1.+mix(textureLight,m*.065+l*.08+g*.125+crystals,white);
    `);
  };
  return material;
}

export function height(s,q,side) {
  const x=side*(q+5);
  const roll=noise(s*.065,x*.102);
  const ripple=noise(s*.59,x*.77);
  return .33 + .29*roll + .18*ripple + .053*noise(s*2.6,x*1.7)
    + Math.min(1,q/16)*(1.8+1.6*Math.sin(s*.092+x*.22)+.54*Math.cos(x*.35)+.59*roll);
}

export function snowbank(start,length,side,shadows,material) {
  const dist=[-.54,-.22,-.14,-.07,.04,.19,.38,.60,.86,1.15,1.5,1.9,2.4,3,3.65,4.4,5.4,6.5,8,10,13,17,22,28,36,47,63,82,105];
  const indices=[],pos=[],colors=[];
  // Only evaluate ground contact under the trees, shrubs and rocks in each row.
  const local=shadows.filter(o=>o.side===side);
  for(let i=0;i<=length*4;i++) {
    const s=start+i/4;
    const shore=center(s)+side*width(s);
    const offset=.29*(noise(s*1.12,side*13)-.64)+.1*(noise(s*5.7,side*24)-.5);
    const depth=.36+.51*noise(s*.83,side*4)+.22*noise(s*3.6,side*6);
    const near=local.filter(o=>Math.abs(o.s-s)<o.size);
    // Keep shared boundary vertices identical as neighboring sections recycle.
    const contact=clamp(Math.min(s-start,start+length-s)/1.5);
    for(let j=0;j<dist.length;j++) {
      const q=dist[j];
      const x=shore+side*(q+offset*clamp(1-q));
      let h=height(s,Math.max(0,q),side);
      if(j<7) h=[-.31,.045,.138,.222,.316,.41,.51][j]*depth;
      if(j===6) h=mix(h,height(s,q,side),.48);
      let shade=1;
      for(const o of near) {
        const d2=((x-o.x)**2+(s-o.s)**2)/(o.size*o.size);
        if(d2>=1) continue;
        shade*=1-o.strength*(1-d2)**3*contact;
        if(q>0) h+=.062*(1-d2)**3*contact;
      }
      const base=rgb(0xdef0ff).lerp(rgb(0x6e93b3),clamp(1-h*3.1));
      base.multiplyScalar(Math.max(.38,shade)*(.94+noise(s*.31,x*.6)*.08));
      colors.push(base.r,base.g,base.b);
      pos.push(x,h,-s);
      if(i && j) {
        const a=pos.length/3-1,b=a-dist.length;
        if(side>0) indices.push(b-1,b,a,a,a-1,b-1);
        else indices.push(b-1,a,b,a,b-1,a-1);
      }
    }
  }
  const geo=new T.BufferGeometry();
  geo.setAttribute('position',new T.Float32BufferAttribute(pos,3));
  geo.setAttribute('color',new T.Float32BufferAttribute(colors,3));
  geo.setIndex(indices);
  geo.computeVertexNormals();
  const mesh=new T.Mesh(geo,material);
  mesh.receiveShadow=true;
  return mesh;
}

export function stones(b,rand,x,z,size,side) {
  const tone=[0x555865,0x655c55,0x514e4e,0x494c53][Math.floor(rand()*4)];
  for(let k=0;k<3;k++){
    const r=k===0?size:size*(.26+rand()*.43);
    const cx=x+(k===0?0:side*(rand()-.46)*size);
    const cz=z+(k===0?0:(k===1?-1:1)*(.51+rand()*.55)*size);
    const y=(.03+rand()*.05)*r;
    const tall=.51+rand()*.42;
    const n=15;
    const tilt=(rand()-.5)*.38;
    // Satellite rocks follow the bank around the curve rather than hovering
    // over a straight line drawn through the center of the cluster.
    const shift=center(-cz)-center(-z)+side*(width(-cz)-width(-z));
    const angles=Array.from({length:n},(_,i)=>{
      const a=i*tau/n;
      const w=.81+rand()*.29;
      return [Math.cos(a)*w,Math.sin(a)*w,rand()*.11];
    });
    const points=(radius,h,smooth=0)=>angles.map(([dx,dz,dy])=>[
      cx+shift+r*(dx*radius*.83+tilt*h), y+r*tall*(h+dy*(1-smooth)+dx*tilt*radius), cz+r*dz*radius
    ]);
    const slate=()=>rgb(tone,.6+rand()*.61);
    b.join(points(.88,-.61),points(.98,.052),0x343847);
    b.join(points(.98,.052),points(1,.26),slate);
    b.join(points(1,.26),points(.91,.52),slate);
    b.join(points(.91,.52),points(.72,.73),slate);
    b.join(points(.72,.73),points(.42,.82),slate);
    const snow=0xe0edfb;
    b.join(points(.68,.64),points(.82,.675),0x9ebbd8);
    b.join(points(.82,.675),points(.81,.77),0xc7ddf1);
    b.join(points(.81,.77),points(.66,.884,.39),snow);
    b.join(points(.66,.884,.39),points(.34,.96,.7),snow);
    const cap=points(.34,.96,.7);
    for(let i=0;i<n;i++) b.tri(cap[i],cap[(i+1)%n],[cx+shift+tilt*r,y+r*tall,cz],snow);
  }
}

export function brush(b,rand,x,y,z,woody) {
  const height=.3+rand()*(woody?1.15:.54);
  const count=woody?10:25;
  for(let i=0;i<count;i++){
    const a=i*2.39;
    const dx=Math.cos(a),dz=Math.sin(a);
    const r=(.18+rand()*.39)*height;
    const h=height*(1.1-rand()*.44);
    const start=[x+r*dx*.3,y-.32,z+r*dz*.3];
    const bend=[x+r*dx,y+h*.52,z+r*dz];
    const end=[x+dx*r*(woody?1.47:2.4),y+h,z+dz*r*1.5];
    if(woody){
      const bark=rgb(0x593529,.77+rand()*.49);
      b.cylinder(start,bend,.019,.011,bark,4);
      b.cylinder(bend,end,.011,.003,bark,4);
      for(let j=0;j<4;j++) {
        const t=j*.23;
        const sprout=bend.map((c,d)=>mix(c,end[d],t));
        const tip=[sprout[0]+rand()*.28-.14,sprout[1]+.12+rand()*.23,sprout[2]+rand()*.27-.135];
        b.cylinder(sprout,tip,.007,.001,bark,3);
      }
    } else {
      const straw=rgb(0xbd8a47,.54+rand()*.61);
      const shifted=p=>[p[0]-.017*dz,p[1],p[2]+.017*dx];
      b.quad(start,shifted(start),shifted(bend),bend,straw);
      b.tri(bend,shifted(bend),end,straw);
      if(i%4===0) b.cylinder(end,[end[0]+dx*.04,end[1]+.13,end[2]],.018,.006,0x765339,4);
    }
  }
}
