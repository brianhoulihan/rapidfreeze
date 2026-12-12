import * as T from 'three';
import { randomStream } from './course.js';
import { clamp, mix, tau } from './geometry.js';

// Two projections of a spray of needles. Each 3D bough uses a folded canopy
// and a profile through its center, so it holds its shape from below and above.
const W = 512, H = 256;

function drawSpray(ctx, seed, overhead) {
  const rand = randomStream(seed);
  const line = (x,y,u,v,color,width) => {
    ctx.strokeStyle=color;
    ctx.lineWidth=width;
    ctx.beginPath();
    ctx.moveTo(x,y);
    ctx.lineTo(u,v);
    ctx.stroke();
  };
  const needles = ['#102821','#172e25','#16332c','#224239','#324d40','#45614c','#59725e'];
  function shoot(x,y,a,len,r) {
    const dx=Math.cos(a),dy=Math.sin(a);
    const u=x+dx*len,v=y+dy*len;
    line(x,y,u,v,'#293027',Math.max(1,r*.26));
    for(let i=0;i<len*1.4;i++){
      const t=rand();
      const angle=a+(rand()-.5)*2.64;
      const n=(.55+rand()*.76)*r*(1-.46*t*t);
      const shade=Math.floor(clamp(.15+.44*rand()+.31*t-.12*dy,0,.999)*needles.length);
      const sx=mix(x,u,t),sy=mix(y,v,t);
      line(sx,sy,sx+Math.cos(angle)*n,sy+Math.sin(angle)*n,needles[shade],.9+rand()*1.6);
    }
  }
  const patches=[];
  const axis = t => 134 - 16*t*t + Math.sin(19*t+seed)*4;
  const cover = .42 + (seed%4)*.109;
  line(9,135,479,119,'#503b29',7);
  for(let i=0;i<50;i++){
    const t=(i+rand())/51;
    const x=8+t*456, y=axis(t);
    const sign = i%2===0?1:-1;
    const k = (1-.7*t*t)*(.65+.51*rand());
    const dx = 38+rand()*66*k;
    const dy = sign*(overhead?75:sign>0?72:38)*k;
    const u=Math.min(485,x+dx),v=y+dy;
    line(x,y,u,v,'#332f25',4*k);
    for(let j=0;j<9;j++){
      const f=j/10;
      const a=Math.atan2(dy,u-x)+(j%2===0?1:-1)*(.22+rand()*.74);
      shoot(mix(x,u,f),mix(y,v,f),a,(18+rand()*24)*k,13+rand()*11);
    }
    shoot(x,y,Math.atan2(dy,u-x),Math.hypot(u-x,dy),14);
    if(rand()<cover && (overhead || sign<0)) {
      patches.push({x,y,u,v,k});
    }
  }
  // Accumulate the upper envelope of snow gathered on neighboring twigs.
  // A single height field joins the deposits and leaves the needles below exposed.
  const relief=new Float32Array(W*H);
  function deposit(cx,cy,rx,ry,h) {
    for(let y=Math.max(0,Math.floor(cy-ry));y<Math.min(H,cy+ry);y++) {
      const dy=(y-cy)/ry;
      for(let x=Math.max(0,Math.floor(cx-rx));x<Math.min(W,cx+rx);x++){
        const dx=(x-cx)/rx;
        const v=1-dx*dx-dy*dy;
        if(v>0) relief[y*W+x]=Math.max(relief[y*W+x],h*Math.sqrt(v));
      }
    }
  }
  for(const {x,y,u,v,k} of patches) {
    const z=.68+rand()*.52;
    for(let j=0;j<10;j++) {
      const f=(j+rand())*.104;
      const r=z*(10+k*14)*(1-f*.37);
      const sx=mix(x,u,f)+rand()*10-5, sy=mix(y,v,f)-(overhead?0:13)+rand()*10-5;
      deposit(sx,sy,r*1.45,r,r);
      for(let l=0;l<5;l++) {
        deposit(sx+(rand()-.5)*2.4*r,sy+(rand()-.5)*2*r,(.18+rand()*.32)*r,.3*r,.34*r);
      }
    }
  }
  const img=ctx.getImageData(0,0,W,H), data=img.data;
  for(let y=5;y<H-5;y++) for(let x=5;x<W-5;x++){
    const i=y*W+x;
    const h=relief[i], grain=rand();
    if(h<2+grain*2) continue;
    const dx=relief[i+3]-relief[i-3],dy=relief[i+3*W]-relief[i-3*W];
    const sun=(dy+.26*dx+4)/Math.sqrt(dx*dx+dy*dy+36);
    const value=clamp(.48+.24*sun+.012*h+.09*grain);
    const weight=data[i*4+3]===0?1:clamp(h/8);
    const color=[118+value*136,148+value*107,172+value*83];
    for(let c=0;c<3;c++) data[i*4+c]=mix(data[i*4+c],color[c],weight);
    data[i*4+3]=255;
  }
  ctx.putImageData(img,0,0);
}

export function foliageMaterial() {
  const canvas=document.createElement('canvas');
  canvas.width=2*W;
  canvas.height=4*H;
  const ctx=canvas.getContext('2d');
  const tile=document.createElement('canvas');
  tile.width=W;
  tile.height=H;
  const brush=tile.getContext('2d',{willReadFrequently:true});
  for(let i=0;i<8;i++) {
    brush.clearRect(0,0,W,H);
    drawSpray(brush,137+i,i>=4);
    ctx.drawImage(tile,(i%2)*W,Math.floor(i/2)*H);
  }
  const map=new T.CanvasTexture(canvas);
  map.colorSpace=T.SRGBColorSpace;
  map.anisotropy=2;
  const material=new T.MeshLambertMaterial({
    map,side:T.DoubleSide,vertexColors:true,alphaTest:.38,
  });
  // Shading follows the branching volume, including the backs of the sprays.
  material.onBeforeCompile=shader=>{
    shader.fragmentShader=shader.fragmentShader.replace('#include <normal_fragment_begin>',
      '#include <normal_fragment_begin>\nnormal *= faceDirection;');
  };
  return material;
}

export function crown(seed,distant) {
  const rand=randomStream(seed);
  const pos=[],uv=[],normals=[],colors=[],indices=[];
  const base=.11+rand()*.17;
  const spread=.18+.067*rand();
  const levels=distant?14:16+seed%4;
  const sweep=.12+rand()*.36;
  const tint=.85+rand()*.23;
  for(let j=0;j<levels;j++) {
    const tier=j/(levels-1);
    const pivot=mix(base,.984,tier);
    const count=(distant?6:7)-Math.floor(tier*1.9);
    const twist=j*2.4+rand();
    for(let branch=0;branch<count;branch++){
      const y=pivot+(rand()-.5)*(.076-.048*tier);
      const a=twist+tau*(branch+rand()*.46)/count;
      const dx=Math.cos(a),dz=Math.sin(a);
      const r=(.70+.46*rand())*spread*(.115+.90*(1-tier)**.76);
      const slope=sweep+.31*rand()-.13*tier-.96*tier**6;
      const curve=(rand()-.5)*.27;
      const variant=Math.floor(rand()*4);
      const exposure=(.71+rand()*.27)*tint;
      function ribbon(profile) {
        const tile=profile?variant:variant+4;
        const segments=distant?1:3;
        const rows=profile||distant?2:3;
        for(let k=0;k<=segments;k++) {
          const f=k/segments;
          const along=f-.018;
          const x=dx*along-dz*curve*f*f;
          const z=dz*along+dx*curve*f*f;
          const h=y+r*(.05-slope*f-.055*Math.sin(f*Math.PI));
          for(let row=0;row<rows;row++){
            const v=row/(rows-1);
            const transverse=(v-.5)*(.53+tier*.29);
            const side=profile?0:transverse;
            const lift=profile?-transverse: (distant?.035:.10)-Math.abs(side)*.43;
            pos.push((x-dz*side)*r,h+lift*r,(z+dx*side)*r);
            uv.push((tile%2+.009+f*.982)*.5,1-(Math.floor(tile/2)+.018+v*.964)*.25);
            const ny=profile?.66:.91;
            const nx=dx*.58-dz*side*1.6, nz=dz*.58+dx*side*1.6;
            const len=Math.hypot(nx,ny,nz);
            normals.push(nx/len,ny/len,nz/len);
            const light=exposure*(.33+f*.66+.17*tier);
            colors.push(light*.95,light,light*1.035);
            if(k && row){
              const end=pos.length/3-1;
              indices.push(end-rows-1,end-1,end,end-rows-1,end,end-rows);
            }
          }
        }
      }
      ribbon(true);
      ribbon(false);
    }
  }
  const geo=new T.BufferGeometry();
  geo.setAttribute('position',new T.Float32BufferAttribute(pos,3));
  geo.setAttribute('normal',new T.Float32BufferAttribute(normals,3));
  geo.setAttribute('uv',new T.Float32BufferAttribute(uv,2));
  geo.setAttribute('color',new T.Float32BufferAttribute(colors,3));
  geo.setIndex(indices);
  return geo;
}
