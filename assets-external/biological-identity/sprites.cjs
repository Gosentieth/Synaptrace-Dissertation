// Native cels, drawn on an integer grid. Coordinates are relative to the crown and foot axis.
// No resampling, antialiasing or source illustration participates in sprite generation.
const {createCanvas} = require('../pixel-world/node_modules/@napi-rs/canvas');
const W=112,H=64, pivot=[56,56], round=Math.round;
const ink='#0d1126',deep='#191b31',coal='#28283f',fold='#42435b',rim='#656078',
  sea='#18404a',lake='#2b6567',glint='#639994',salt='#fff4d9',linen='#dfcbb4',grey='#987f86',
  fire='#ff853d',rust='#b6412e',clip='#ff5b43',keratin='#3c263f',wine='#713556',
  pink='#f84287',rose='#ff89a6',lemon='#fff075';
const hair=[['#311e28','#56302b','#90513a','#b66833','#eca047','#ffdc83'],
            ['#20192d','#35253e','#664155','#9e2359','#ed327d','#ff79ac']];
const skin=[['#98513c','#d88359','#ffc18a'],['#735378','#ae87af','#e1b6d2']];
const runs=[ // near knee, ankle, near elbow, fist, pelvis displacement. Far side is five beats later.
  [ 7,31, 10,40, -5,19,-9,14, 0], [ 5,32,  6,41, -4,20,-7,16, 1],
  [ 4,33,  1,41, -2,20,-3,20, 1], [ 1,33, -4,40,  0,20, 4,22, 0],
  [-2,32, -8,39,  4,20, 9,17,-1], [-4,30,-12,36,  8,18,12,12, 0],
  [-4,30,-13,32,  8,19,13,13, 1], [ 0,31,-10,30,  6,20,12,16, 1],
  [ 5,29, -4,32,  2,20, 8,20, 0], [ 9,28,  5,36, -3,19,-5,17,-1]
];
const jumps=[ // far leg and arm, near leg and arm, body drop and lean
  [[-1,34,-6,41,-3,20,-8,21],[7,34,4,41,-2,21,-8,23],4,5],
  [[-3,31,-8,39,-2,20,-8,19],[8,27,4,35,7,15,9,8],-1,3],
  [[-2,30,-10,33, 1,18,-6,20],[8,27,6,35,8,16,14,14],-2,3],
  [[-2,32,-7,38, 6,17,12,16],[5,32,7,40,-5,17,-10,15],0,1],
  [[-1,35,-7,41, 9,21,13,23],[8,34,6,41,-2,23,-7,28],5,6]
];
function sprite(form,act='idle',f=0){
  if(act==='change'&&(f===0||f===9))return sprite(f===9?1:0,'idle',0);
  const shift=act==='change',run=act==='run',air=act==='air',front=act==='front';
  const step=shift?f:form?9:0, wild=step>=4;
  const p=createCanvas(W,H),g=p.getContext('2d');
  g.translate(pivot[0],pivot[1]-44);
  function box(x,y,w,h,c){g.fillStyle=c;g.fillRect(round(x),round(y),w,h)}
  const dot=(x,y,c)=>box(x,y,1,1,c);
  function line(x,y,X,Y,c,s=1){
    let n=Math.max(1,Math.abs(X-x),Math.abs(Y-y)), r=Math.floor(s/2);
    for(let j=0;j<=n;j++)box(x+(X-x)*j/n-r,y+(Y-y)*j/n-r,s,s,c)
  }
  function stamp(x,y,rows,key){
    rows.forEach((row,j)=>{for(let i=0;i<row.length;i++)if(key[row[i]])dot(x+i,y+j,key[row[i]])})
  }
  const idle=act==='idle',breath=idle?[0,0,-1,-1,0,0][f]:0;
  let lean=front?0:wild?4:1, dy=0, trail=0;
  let a=wild?[6,32,6,41,-3,20,0,27]:[3,32,3,41,-6,19,-7,26];
  let b=wild?[-1,32,-7,41,8,18,13,23]:[-2,32,-5,41,7,19,8,25];
  const far=skin[wild?1:0][0],mid=skin[wild?1:0][1],lit=skin[wild?1:0][2];
  let [base,body,shine,low,tip,hot]=hair[step>=3?1:0];
  if(front){a=[-3,32,-4,41,-7,19,-9,26];b=[3,32,4,41,7,19,9,26]}
  if(run){a=runs[f];b=runs[(f+5)%10];dy=a[8];lean=wild?8:5;trail=[6,7,8,7,6,7,7,8,7,6][f]}
  if(air){[b,a,dy,lean]=jumps[f];lean+=wild?2:0;trail=[2,4,6,3,-1][f]}
  if(shift){
    dy=[0,0,1,3,5,4,2,-1,0,0][f];lean=[1,1,2,4,7,7,6,5,4,4][f];trail=[0,0,1,1,2,4,6,4,2,0][f];
    if(f>1&&f<9){
      a=[3+round(f*.4),32+round(dy/2),2+round(f*.45),41,-3+round(f*.35),20+dy,[-3,-3,-2,-1,2,4,2,0,1][f],26+dy];
      b=[-1,32+round(dy/2),-4-round(f*.33),41,6+round(f*.4),18+dy,10+round(f*.36),22+dy]
    }
  }
  const sh=11+dy+breath+(wild&&!front?1:0), hx=lean+(run?2:0),hy=sh-11;
  const hip=23+dy;
  // Tail grows from the sacrum. Moving the control points changes curvature, not body size.
  function tail(){
    if(step<4)return;
    const beat=idle?[0,-1,-2,-1,0,1][f]:run?[1,0,-1,-2,-2,-1,1,2,2,1][f]:0;
    let path=[[-2,hip],[-19,hip+9],[-42,29+beat],[-34,14+beat],[-31,8+beat],[-26,6+beat],[-22,6+beat]];
    if(front)path=[[-2,hip],[-18,hip],[-28,42],[-32,26],[-34,19],[-30,13],[-27,13]];
    if(run)path=[[-2,hip],[-16,20+beat],[-23,32+beat],[-33,24+beat],[-38,20+beat],[-38,14+beat*2],[-43,13+beat*2]];
    if(air)path=[[-2,hip],[-18,hip+11],[-24,36-f*3],[-33,23-f],[-39,16-f],[-35,9-f],[-31,9-f]];
    const growth=shift?[0,0,0,0,.12,.36,.63,.85,1,1][f]:1;
    const parts=[];
    for(let i=0;i<=round(62*growth);i++){
      const k=i<=31?0:3,t=(i-k/3*31)/31,u=1-t;
      parts.push([0,1].map(d=>round(u*u*u*path[k][d]+3*u*u*t*path[k+1][d]+3*u*t*t*path[k+2][d]+t*t*t*path[k+3][d])))
    }
    for(let pass=0;pass<3;pass++)parts.forEach(([x,y],i)=>{
      const r=i<12?3:i<36?2:1;
      if(pass===0)box(x-r,y-r,r*2+1,r*2+1,ink);
      if(pass===1)box(x-r+1,y-r+1,r*2-1,r*2-1,i>38?wine:keratin);
      if(pass===2){
        if(i<37){dot(x,y-r+1,i%6===0?keratin:rim);dot(x,y+r-1,i%5<2?grey:linen)}
        if(i%8<6)dot(x,y,i<9?wine:pink)
      }
    });
    const [x,y]=parts.at(-1), dir=run?-1:1;
    if(growth<.3)return;
    const open=front||air||idle&&f>=2&&f<=4||shift&&f>=8;
    const blades=open?[
      '...kkkkkk....','..kggbhhpkk..','.kbbkkkkhppk.',
      'kbbk....kkkpx','bghk.........','kbkk.........',
      '.kbkk.....kpx','..khhpkkhppk.','...kkppppkk..','.....kkkk....'
    ]:[
      '.............','.....kkkkk...','..kkkgghhppk.',
      '.kgbbhhhhphpx','bbbhpppppkkk.','khhhhbkkk....',
      '.kkkkk.......','.............'
    ];
    const colors={k:ink,b:keratin,h:wine,p:pink,x:rose,g:rim};
    blades.forEach((row,j)=>[...row].forEach((key,i)=>{
      if(colors[key])dot(x+round(dir*i*growth),y+round((j-4)*growth),colors[key])
    }));
  }
  function leg([kx,ky,ax,ay],near){
    const x=front?(near?-2:2):near?-1:1, knee=near?rim:fold;
    const trouser=near?fold:coal;
    line(x,hip+1,kx,ky,ink,7);line(x,hip+1,(x+kx)/2,(hip+ky)/2,ink,8);line(kx,ky,ax,ay,ink,5);
    line(x,hip+1,kx,ky,near?coal:deep,5);line(x+1,hip,kx+1,ky-2,trouser,2);
    line(kx,ky,ax,ay,near?coal:deep,3);
    line(kx+1,ky+1,ax+1,ay-2,trouser);
    const q=round((kx+x)/2),v=round((ky+hip)/2)-1;
    if(near||front){box(q-2,v,4,3,deep);box(q-2,v,4,1,rim);box(q-1,v+1,3,1,fold)}
    box(kx-1,ky-1,4,3,deep);box(kx,ky-1,3,2,knee);dot(kx+2,ky-1,near?grey:rim);
    const tilt=(run&&ax< -6)||(air&&f===1&&!near),dir=front&&near?-1:1;
    box(ax-2,ay-3,5,6,ink);box(ax-1,ay-2,3,3,trouser);box(ax-1,ay-2,3,1,knee);
    const tx=ax+dir*(tilt?2:3), ty=ay+(tilt?2:1);
    line(ax,ay,tx,ty,ink,3);box(tx-1,ty,3,1,near||front?salt:grey);
    if(!tilt)box(Math.min(ax-2,tx-1),ay+2,8,1,ink);
  }
  function arm(p,near){
    let [ex,ey,wx,wy]=p.slice(4);
    const sx=lean+(near?-3:3),sy=sh+1;
    if(run){ex+=lean-4;wx+=wx>0?lean:lean-5}
    if(air&&wx>0)wx+=lean;
    line(sx,sy,ex,ey,ink,5);line(ex,ey,wx,wy,ink,4);
    line(sx,sy,ex,ey,near?coal:deep,3);line(sx,sy,ex,ey,near?fold:coal);
    line(ex,ey,wx,wy,near?mid:far,2);line(ex,ey,ex+(wx-ex)*.33,ey+(wy-ey)*.33,coal,3);
    if(near){line(sx+(ex-sx)*.36,sy+(ey-sy)*.36,sx+(ex-sx)*.54,sy+(ey-sy)*.54,rust,3);
      line(sx+(ex-sx)*.36-1,sy+(ey-sy)*.36,sx+(ex-sx)*.36+1,sy+(ey-sy)*.36,fire)}
    box(wx-2,wy-1,4,4,ink);box(wx-1,wy,2,2,near?fold:coal);
    if(wild){dot(wx+2,wy+1,lit);dot(wx+2,wy+2,ink);dot(wx-1,wy+3,ink)}
    else dot(wx+1,wy+1,near?lit:mid)
  }
  tail();arm(b,false);leg(b,false);leg(a,true);
  // Jacket narrows above the load belt. The orange tab swings independently.
  for(let i=0;i<=hip-sh;i++){
    let u=i/(hip-sh),x=round(lean*(1-u)),y=sh+i,r=[4,5,5,5,5,4,3,3,3,4,4][round(u*10)];
    if(!front&&u>=.2&&u<.55)x++;
    box(x-r,y,2*r+1,1,ink);box(x-r+1,y,2*r-1,1,u===1?coal:sea);
    if(u<.8){box(x,y,r-1,1,lake);dot(x+(front?0:r-2),y,u<.51?glint:fold)}
  }
  box(-4,hip-2,9,2,ink);box(-3,hip-2,7,1,fold);box(front?0:2,hip-2,2,1,grey);
  const tabX=front?4:run||air?-2:3, endX=tabX-(run?8:air?5:shift?trail:1),endY=hip+(run?3:air?4:8);
  line(tabX,hip-1,endX,endY,ink,3);line(tabX,hip-1,endX,endY,rust,2);line(tabX,hip-1,endX,endY,fire);
  arm(a,true);
  stamp(lean-6,sh-2,['...kww..kwk..','..kwwg..kwk..','.kwwwlgglwwk.','kwwwwwllwwwlk','kwlllllglglgk','klgggkkok.kk.','kk....krk....'],
    {k:ink,w:salt,l:linen,g:grey,o:fire,r:rust});
  dot(lean+1,sh+4,fire);
  if(idle||front){
    const edge=front?-5:-4;
    box(edge,hip+1,1,3,fold);box(edge+1,hip,2,3,coal);
    if(!wild&&!front)box(-4,hip+2,2,1,rim);
    const stripe=round(lean-3+(a[4]-(lean-3))*.55);
    box(stripe-1,sh+5,3,2,rust);box(stripe-1,sh+5,3,1,fire);
  }
  // Straight hair rides with the skull for the first six rows, then falls or streams with the pose.
  const palette={k:ink,b:base,h:body,u:shine,v:low,t:tip,a:hot,s:far,m:mid,l:lit,r:clip,w:salt,e:lemon,g:grey};
  for(let i=5;i<14;i++){
    const u=(i-5)/8, sway=idle?[0,0,1,1,0,0][f]:0;
    let x=hx-5-round(trail*u)+round(u*u*(1+sway)),y=hy+i-round(trail*u*.34);
    if(front&&i>8){
      for(let dir of [-1,1]){
        let dx=hx+dir*(i<13?5:4);
        box(dx-1,y,3,1,ink);box(dx-1,y,2,1,i>10?tip:low);dot(dx,y,i===13?hot:tip);
      }
      continue
    }
    let width=(front?11:5)-(i===13?1:0)+(trail>3?2:0);
    if(trail>2)width=Math.max(width,hx-1-x);
    if(trail>2&&i>8)box(x+1,y+1,width-1,1,ink);
    box(x,y,width,1,ink);box(x+1,y,width-2,1,i<8?body:i<10?low:tip);
    dot(x+1,y,i<9?shine:i<12?tip:hot);
    if(i<12)dot(x+3,y,i<9?base:low);
    if(trail>2&&i>8)box(x+2,y+1,width-3,1,i<12?low:tip);
  }
  const profile=[
    '....kkkkk...', '..kkhuuuhk..','.kuuhhhhbbk.','.khhbbblhhk.',
    '.khrrbmlmlk.','.kbhhmmbbkk.','.khrrmlwkmk.','.khmsmllmlk.',
    '.khbsmlmslk.','.kvbksmllk..','.ktb..kkk...'];
  const portrait=[
    '....kkkkk....','..kkuuuuhkk..','.kuuhhhhbhbk.','.kuhhbmllrrk.',
    '.khbbmmlllhk.','.khbkkllkkbk.','.kbmwklmkwbk.','.khmllllllhk.',
    '.kvsmlmmlsvk.','.ktbkmllmktk.','.kta.kkkk.at.'];
  const face=front?portrait:profile;stamp(hx-6,hy,face,palette);
  if(front){
    if(wild){
      for(let side of [-1,1]){
        line(hx+side*4,hy+7,hx+side*8,hy+4,ink,2);
        line(hx+side*4,hy+7,hx+side*7,hy+5,mid);
        box(hx+(side<0?-3:1),hy+6,3,1,ink);dot(hx+side*2,hy+6,lemon);
        dot(hx+side*3,hy+8,keratin)
      }
    }
  }else{
    if(wild){
      line(hx-2,hy+7,hx-8,hy+4,ink,3);line(hx-2,hy+7,hx-8,hy+4,mid);dot(hx-3,hy+6,lit);
      box(hx,hy+6,4,1,ink);dot(hx+2,hy+6,lemon);
      dot(hx-1,hy+7,lemon);dot(hx-1,hy+8,keratin);
      box(hx+1,hy+8,3,1,ink);box(hx+2,hy+8,2,1,salt);dot(hx,hy+7,ink)
    }else if(step===2){dot(hx+1,hy+6,lemon);dot(hx+2,hy+6,lemon)}
    if(idle&&f===4)box(hx,hy+6,4,1,far);
    line(hx-2,hy+8,hx-2,hy+12,low,2);line(hx-2,hy+11,hx-1,hy+13,tip);
    dot(hx-1,hy+13,hot);
  }
  if(step>=3){
    const horns=['....kkkkkk','..kgwwgkk.','.kwgkkk...','kwghhk....','.kbbhhk...','..kkbhhk..','....kkbhk.','......krk.','.......k..'];
    const n=shift?Math.min(9,(f-2)*2):9;
    for(let side of [1,-1]){
      const dx=front?0:side===1?4:0;
      const ox=hx+dx+(front?side*3:-2),oy=hy+(front?2:side===1?1:3);
      for(let j=0;j<n;j++)for(let i=0;i<10;i++){
        let char=horns[9-n+j][i];
        if(char!=='.')dot(ox+(i-7)*(front?-side:1),oy-n+1+j,char==='h'?wine:palette[char])
      }
    }
  }
  if(shift&&f>=2&&f<=8){
    // A single travelling seam, followed by four short-lived shed motes.
    const y=hy+round((f-2)*6);
    for(let i=0;i<4;i++){
      let x=lean-6+i*3;
      line(x,y-i,x+1,y-i,i===2?salt:rose);
      dot(x-6-i,y-4-(f*i)%6,i%2?lemon:pink);
    }
  }
  return p
}
module.exports={sprite,W,H,pivot};
