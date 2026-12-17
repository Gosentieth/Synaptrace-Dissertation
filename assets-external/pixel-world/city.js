// One pixel grid for the interactive art study and the Unity texture exporter.
function createCity(createCanvas){
'use strict';
const W=480,H=270;
let g, seed=18;
const rand=()=> (seed=(Math.imul(1664525,seed)+1013904223)>>>0)/4294967296;
const R=(a,b)=>a+Math.floor(rand()*(b-a+1)),pick=a=>a[R(0,a.length-1)],round=Math.round;
const clamp=(n,a,b)=>Math.max(a,Math.min(n,b));
function box(x,y,w,h,c){g.fillStyle=c;g.fillRect(round(x),round(y),round(w),round(h))}
function line(x,y,X,Y,c,s=1){
  const n=Math.max(1,Math.ceil(Math.max(Math.abs(X-x),Math.abs(Y-y))));
  for(let k=0;k<=n;k++)box(x+(X-x)*k/n,y+(Y-y)*k/n,s,s,c);
}
function disk(x,y,r,c){
  for(let d=-r;d<=r;d++){let w=Math.floor(Math.sqrt(r*r-d*d));box(x-w,y+d,w*2+1,1,c)}
}
function wire(x,y,X,Y,sag,c,thick=1){
  for(let i=x;i<=X;i++){let f=(i-x)/(X-x);box(i,y+f*(Y-y)+sag*4*f*(1-f),1,thick,c)}
}
function layer(draw,w=560,h=270){
  const b=createCanvas(w,h),prev=g;
  g=b.getContext('2d');g.translate((w-480)/2,0);draw();g=prev;return b;
}
const black='#091022',night='#101931', steel='#273656',rail='#4b6078',
      light='#8eacb2',mint='#76ffdd',white='#fff9d6',gold='#ffb36f',coral='#ef755e';
const sky=layer(()=>{
  const stops=[[0,'#434569'],[47,'#9e6880'],[83,'#e78b7f'],[119,'#ffbe8c'],[152,'#ffdda0'],[211,'#986485']];
  for(let i=1;i<stops.length;i++){
    let [y,a]=stops[i-1],[Y,b]=stops[i],r=g.createLinearGradient(0,y,0,Y);
    r.addColorStop(0,a);r.addColorStop(1,b);box(-40,y,560,Y-y,r);
  }
  disk(283,101,35,'#ffcd8c');disk(283,101,33,'#fff1b5');
  for(let j=0;j<28;j++){
    let x=R(-90,510),y=R(25,122),w=R(24,96);
    if(x<309&&x+w>258&&y<95)continue;
    let col=y<65?'#bb7381':y<94?'#f49a80':'#ffbd8b';
    for(let i=0;i<8;i++)box(x+R(0,w-8),y-R(0,4),R(8,36),R(1,5),col);
    box(x-5,y+2,w,1,y<65?'#ef877f':'#ffcf93');
  }
  box(248,106,45,1,'#ffce91');box(305,94,31,2,'#ffb885');
  for(let k=0;k<2;k++){
    for(let x=-42;x<520;){
      let w=R(6,22),y=R(104,149)+k*12-(Math.abs(x-272)>120?16:0);
      let c=k?'#b47180':'#df8f7f';
      box(x,y,w,185-y,c);box(x+3,y-3,w-5,4,c);
      if(rand()<.35)box(x+4,y-R(5,19),1,22,c);
      if(rand()<.55)box(x+w-3,y+4,1,R(10,32),'#ffc693');
      x+=w+R(0,3);
    }
  }
});
function tower(x,y,w,p){
  const [side,face,cap,shine,win]=p, bright=x<277;
  const a=bright?x+w-3:x;
  box(x,y,w,214-y,side);box(x+2,y+2,w-6,204-y,face);
  box(x+2,y-4,w-5,4,side);box(x+4,y-7,Math.max(2,w/3),5,side);
  box(a,y+1,3,170-y,cap);box(a+(bright?2:0),y,1,125-y,shine);
  for(let i=y+5;i<170;i+=4){
    for(let j=x+4;j<x+w-5;j+=4)if(rand()<.38)box(j,i,2,rand()<.3?2:1,rand()<.17?win:cap);
    if(rand()<.16)box(x-1,i,w+2,2,side);
  }
  if(w>18){box(x+5,y-20,1,17,side);box(x+8,y-13,2,14,side);box(x+5,y-20,1,1,win)}
}
const skyline=layer(()=>{
  const far=['#815875','#94627b','#c8787d','#f79a7a','#ffbc91'];
  for(const v of [[-8,72,41],[29,98,25],[62,55,20],[91,38,32],[123,99,28],[152,71,16],[173,116,24],[203,99,10],[218,123,17],[313,90,23],[349,58,35],[385,74,15],[405,34,38],[451,89,39],[486,62,29]])tower(...v,far);
  // The relay mast sits above two separated, sunlit half-towers.
  const p=['#53496a','#665173','#895975','#ef8d79','#ffc38a'];
  tower(216,71,19,p);tower(235,86,9,p);
  box(221,53,8,22,p[0]);box(223,35,2,20,p[0]);box(224,32,1,4,white);
  box(219,60,13,3,p[0]);box(229,54,1,19,gold);
  box(218,81,3,40,p[2]);box(220,85,1,16,'#ffab81');box(225,77,2,31,p[0]);
  for(let i=0;i<3;i++)box(222,57+i*5,3,1,'#ffad80');
  for(const v of [[-15,91,60],[46,110,47],[108,75,33],[140,95,27],[168,129,27],[193,143,26],[254,146,29],[292,139,22],[331,110,20],[354,82,22],[395,53,27],[443,62,42],[482,104,38]])tower(...v,p);
  for(let i=0;i<5;i++){let y=R(124,164);box(30,y,428,R(1,4),'#ffb68724')}
  for(const x of [67,130,182,307,379,472]){
    box(x,152,8,58,'#4d4566');line(x-9,150,x+3,163,'#4d4566',3);line(x+14,150,x+4,163,'#4d4566',3);
  }
  box(-40,148,560,7,'#4d4566');box(-40,148,560,1,'#ffab81');box(-40,151,560,1,'#986076');
  for(let x=-35;x<520;x+=9)box(x,154,4,2,'#4d4566');
  const q=['#303655','#3d4264','#555077','#b57080','#f29e7d'];
  for(const v of [[-24,122,58],[26,100,41],[80,121,24],[122,139,29],[162,171,53],[235,174,15],[266,167,38],[329,139,43],[377,117,22],[410,102,48],[456,87,60]])tower(...v,q);
  box(-40,180,560,44,'#343955');
  for(let i=0;i<150;i++)box(R(-40,510),R(183,210),R(1,13),1,pick(['#565273','#414364','#272f52']));
});
function train(x){
  for(let n=0;n<4;n++){
    let xx=x-n*48;
    box(xx,139,46,8,'#413858');box(xx+2,137,42,3,'#664f69');box(xx+4,137,40,1,'#ffb184');
    box(xx+1,145,44,1,'#d47471');box(xx-2,143,3,2,'#332e49');
    for(let i=0;i<8;i++)box(xx+3+i*5,140,4,3,i%4?'#ffce8d':'#f79269');
  }
  box(x+45,141,3,6,'#413858');box(x+46,143,2,1,white);
}
const ivy=['#102437','#123a44','#1d5754','#35806b','#76ad79'];
function vine(x,y,len){
  let m=x;for(let i=0;i<len;i+=2){
    m+=R(-1,1);box(m,y+i,1,3,ivy[1]);
    if(rand()<.75){let d=rand()<.5?1:-1;let col=pick(ivy.slice(1,4));
      box(m+(d<0?-3:1),y+i,3,2,col);box(m+2*d,y+i+2,1,1,col);
    }
  }
}
function bush(x,y,s,p=ivy){
  for(let i=0;i<s*2;i++){
    const a=R(-s,s),h=R(2,s+2)*(1-.55*Math.abs(a)/s);
    line(x,y,x+a,y-h,p[1]);line(x+a*.5,y-h*.5,x+a,y-h,p[R(1,3)],2);
    box(x+a,y-h,2,1,p[R(2,4)]);
  }
}
function support(x,w){
  box(x,0,w,217,black);box(x+3,0,w-9,215,night);box(x+w-5,0,3,216,steel);
  for(let y=0;y<213;y+=34){box(x-2,y,w+4,6,black);box(x,y,w,1,steel);box(x+4,y+2,2,2,steel)}
  box(x+w-1,0,1,176,'#966177');box(x+6,56,3,155,'#182744');
}
function chevron(x,y,c){for(let i=0;i<5;i++){box(x+i,y+i,3,1,c);box(x+i,y+8-i,3,1,c)}}
const font={
 T:'11111/00100/00100/00100/00100/00100/00100',R:'11110/10001/10001/11110/10100/10010/10001',
 A:'01110/10001/10001/11111/10001/10001/10001',N:'10001/11001/11001/10101/10011/10011/10001',
 S:'01111/10000/10000/01110/00001/00001/11110',I:'111/010/010/010/010/010/111',
 H:'10001/10001/10001/11111/10001/10001/10001',U:'10001/10001/10001/10001/10001/10001/01110',
 B:'11110/10001/10001/11110/10001/10001/11110',0:'01110/10001/10001/10001/10001/10001/01110',
 1:'0010/0110/1010/0010/0010/0010/1111'
};
function print(x,y,t,c,s=1){
  for(let ch of t){let rows=font[ch].split('/');
    rows.forEach((r,j)=>[...r].forEach((q,i)=>{if(q==='1')box(x+i*s,y+j*s,s,s,c)}));x+=(rows[0].length+1)*s}
}
const frame=layer(()=>{
  wire(-15,72,186,10,35,'#413751',2);wire(-15,74,186,10,39,'#413751');
  wire(307,7,520,86,24,'#38334e');wire(298,3,520,70,36,'#38334e',2);
  wire(362,8,508,105,17,night);
  for(let x=-35;x<515;x+=48){
    let h=round(7+Math.abs(x-235)*.065);
    box(x,0,48,h,night);box(x,h-2,46,3,steel);
    if(x<125||x>328){box(x,h+2,43,6,black);box(x+3,h+2,3,13,night)}
  }
  for(let i=0;i<6;i++){line(-30,148+i*4,128,0,night,5);line(480,98+i*3,378,0,night,5)}
  line(-27,169,146,1,steel,3);line(361,0,487,129,steel,3);
  line(-25,174,148,2,black,2);line(356,0,484,132,black,2);
  for(let x=-25;x<152;x+=31){box(x,16,4,26,black);line(x,40,x+27,15,black,3)}
  box(-38,39,188,7,black);box(-38,40,185,2,steel);box(-38,46,166,2,'#704d61');
  box(388,31,150,8,night);box(388,32,147,2,steel);
  support(21,32);support(440,42);
  for(let x=59;x<137;x+=9){box(x,46,5,R(2,8),night)}
  for(let x=-27;x<156;x+=4)if(rand()<.65)vine(x,42,R(5,32));
  for(let x=380;x<520;x+=5)if(rand()<.65)vine(x,36,R(8,53));
  for(let x=124;x<366;x+=5)if(rand()<.42)vine(x,6,R(4,20));
  wire(119,20,355,7,37,black,2);wire(119,25,357,5,32,night);wire(162,0,298,2,28,night);
  for(let x=146;x<=331;x+=31){
    const f=(x-119)/236,y=round(20-13*f+148*f*(1-f));
    box(x,y,2,6,night);box(x-1,y+5,4,3,night);box(x,y+7,2,2,gold);
  }
  // Enamel station marker, hung from the surviving roof girder.
  for(let x of [69,138]){box(x,39,3,25,black);box(x+2,46,1,18,rail)}
  box(53,62,102,30,black);box(55,64,98,26,steel);box(56,65,96,23,night);
  box(57,66,28,21,gold);print(60,70,'01',night,2);print(91,69,'TRANSIT','#fff1c5');print(91,79,'HUB',light);
  chevron(133,72,mint);chevron(141,72,mint);box(54,62,98,1,rail);
  box(56,91,96,1,'#985c60');box(28,104,16,39,black);
  for(let i=0;i<5;i++)box(31,109+i*6,10,2,i===0?gold:steel);
  for(let i=0;i<6;i++){box(450+i*3,99,1,27,steel);box(450+i*3,122,1,2,gold)}
  for(let x=-32;x<521;x+=24){box(x,182,3,31,night);box(x,181,4,2,rail)}
  for(let h of [182,191,202]){box(-40,h,560,2,night);box(-40,h,560,1,steel)}
  for(let x=0;x<515;x+=5)if(x<128||x>370||rand()<.2)bush(x,214,R(3,x<94?26:11));
  // The gate at the far end of the platform.
  box(408,116,23,62,night);box(410,116,19,60,steel);box(412,121,15,51,black);
  box(415,127,9,27,'#185460');box(418,129,3,20,mint);box(416,158,7,3,rail);
  for(let i=0;i<3;i++)chevron(362+i*10,151,i===0?'#52a5ac':mint);
  for(let x of [3,65]){
    let h=x===3?53:39;box(x,212-h,21,h,black);box(x+2,214-h,17,h-2,steel);
    box(x+3,216-h,14,11,night);box(x+5,218-h,10,2,x===3?gold:mint);
    for(let i=0;i<3;i++)box(x+5,232-h+i*3,10,1,night);
  }
});
// An opaque skyline and transparent nearby structures move at different rates.
const scenes={};
function scene(id,distance,near){
  scenes[id+'-vista']=layer(()=>{box(-40,0,560,270,night);distance()});
  scenes[id+'-arch']=layer(near);
}
function gradient(y,Y,...colors){
  const brush=g.createLinearGradient(0,y,0,Y);
  colors.forEach((c,i)=>brush.addColorStop(i/(colors.length-1),c));box(-40,y,560,Y-y,brush);
}
function ring(x,y,r,c,n=1,from=0,to=2){
  for(let a=from*Math.PI;a<to*Math.PI;a+=.48/r)box(x+r*Math.cos(a),y+r*Math.sin(a),n,n,c);
}
function stars(count,p){
  for(let i=0;i<count;i++){let x=R(-40,520),y=R(0,153),c=pick(p);box(x,y,1,1,c);
    if(i%31===0){box(x-1,y,3,1,c);box(x,y-2,1,5,c)}}
}
function haze(n,y,c){
  for(let i=0;i<n;i++)box(R(-65,520),y+R(-13,13),R(6,75),R(1,3),c);
}
function girder(x,y,w,h,c,rim){
  box(x,y,w,h,c);box(x,y,w,2,rim);box(x+2,y+3,w-4,1,night);
  for(let a=x+4;a<x+w-4;a+=15){box(a,y+4,2,2,rim);line(a,y+h-1,a+6,y+3,black)}
}
function lights(x,y,X,Y,sag,col){
  wire(x,y,X,Y,sag,black,2);
  for(let i=x+12;i<X;i+=19){
    const f=(i-x)/(X-x),h=round(y+(Y-y)*f+sag*4*f*(1-f));
    box(i,h,1,6,black);box(i-2,h+5,5,2,black);
    disk(i,h+8,5,col+'18');box(i-1,h+7,3,4,col);box(i,h+7,1,3,white);
  }
}
function shore(y,c,shine){
  gradient(y,270,c,night);box(-40,y,560,1,shine);
  for(let j=0;j<310;j++)box(R(-40,515),R(y,246),R(2,18),1,pick([shine+'55',black+'66',c]));
}
function machinery(x,y,w,h,c){
  box(x,y,w,h,black);box(x+2,y+1,w-4,h-3,steel);box(x+3,y+4,w-7,h-7,night);
  for(let j=5;j<h-4;j+=4)box(x+5,y+j,w-11,2,steel);
  box(x+4,y+2,6,1,c);box(x+w-5,y+2,2,2,c);
}
function crane(x,y,size,c,lit){
  g.save();g.translate(x,y);if(size<0)g.scale(-1,1);
  let n=Math.abs(size);
  for(let i=0;i<2;i++)line(i*11,0,i*19-4,180,c,4);
  for(let j=0;j<9;j++){
    line(-1,j*16,14,j*16+16,c,2);line(14,j*16,-1,j*16+16,c,2);
  }
  line(-30,1,6,-36,c,2);line(6,-36,n,0,c);line(6,-36,n-28,0,c);
  box(5,-41,3,42,c);box(6,-42,2,2,lit);box(-38,2,25,12,c);
  box(-38,-6,n+38,2,c);box(-38,0,n+38,3,c);
  for(let k=-38;k<n-6;k+=7)line(k,1,k+6,-6,c,2);
  box(10,1,15,12,c);box(13,4,10,4,lit);box(n-17,1,1,32,c);box(n-11,1,1,32,c);
  box(n-19,32,11,6,c);line(n-13,37,n-8,45,c,2);line(n-8,45,n-14,50,c,2);
  g.restore();
}
scene('transit-hub',()=>{g.drawImage(sky,-40,0);g.drawImage(skyline,-40,0)},()=>g.drawImage(frame,-40,0));
scenes.train=layer(()=>train(144),200,152);
scene('wreckage-basin',()=>{
  gradient(0,270,'#583649','#c4513f','#fb8b42','#ffc36b','#612b3b');
  disk(181,98,33,'#ffb149');disk(181,98,29,'#ffe396');
  haze(19,65,'#ce583faa');haze(26,103,'#f9793955');
  for(let x=-52;x<520;x+=24){
    let y=R(107,162);box(x,y,25,197-y,'#bd4b36');box(x+4,y-4,10,7,'#bd4b36');
    for(let j=0;j<4;j++)box(x+3+j*5,y+4,3,1,gold);
  }
  for(const x of [12,56,236,252,406,441]){
    let y=R(63,116);
    for(let j=0;j<14;j++)disk(x+4+j*4+R(-3,3),y-j*6,R(4,8)+j,'#76384499');
    box(x,y,10,183-y,'#743443');box(x-2,y,14,4,'#452a3b');
    for(let j=8;j<38;j+=13)box(x,y+j,10,5,'#e47444');
  }
  crane(99,82,92,'#793944',gold);crane(463,93,-80,'#773845',gold);
  crane(350,59,-109,'#462839','#ffb85d');
  for(let x=-45;x<520;x+=26){
    let y=R(146,172);box(x,y,29,216-y,'#542b38');
    for(let j=0;j<4;j++)box(x+3+j*5,y+4,3,3,pick(['#b54e38','#f99546']));
  }
  // A broken freighter is still suspended above the furnace trough.
  for(let j=0;j<4;j++)for(let i=0;i<5-j;i++)machinery(260+i*28+j*3,127-j*14,29,15,gold);
  for(let y=0;y<34;y++)box(214+y,139+y,229-2*y,1,y<5?'#9b4838':'#3a2637');
  box(232,148,177,3,'#d06438');box(249,152,98,1,gold);
  shore(177,'#9f3b32','#ffc460');
},()=>{
  for(let x of [-13,442]){support(x,49);for(let i=0;i<3;i++)machinery(x+4,44+i*47,36,40,coral)}
  girder(-40,0,560,17,night,'#623341');girder(-35,27,168,10,night,'#864138');
  for(let i=0;i<5;i++)line(46,101+i*4,138,11+i*4,night,3);
  for(let x of [68,105,385,412]){
    let l=x<200?R(72,103):R(52,76);
    for(let j=12;j<l;j+=7){box(x,j,5,6,black);box(x+2,j+1,1,4,'#965040');box(x+1,j+5,2,4,black)}
    if(x===385){girder(x-10,l,48,14,night,'#bf5d3f');line(x-5,l+12,x+1,l+27,black,4);line(x+29,l+12,x+22,l+29,black,4)}
  }
  wire(312,-1,470,73,21,black,2);
  for(let x=-40;x<521;x+=17){
    if(x>107&&x<376)continue;
    let y=R(162,198);machinery(x,y,22,46,gold);
    line(x,y+2,x+10,y-12,black,3);
  }
  for(let x of [59,418]){box(x,122,3,64,black);box(x-4,117,12,9,night);box(x-2,119,8,5,gold);box(x,119,4,5,white)}
});
function arch(x,y,w,col,rim){
  box(x,y,w,10,col);box(x,y,w,2,rim);
  box(x,y+8,9,162-y+11,col);box(x+w-9,y+8,9,162-y+11,col);
  const r=w/2-9;
  for(let i=0;i<=r;i++){
    let d=r-Math.floor(Math.sqrt(r*r-(i-r)*(i-r)));
    box(x+8,y+10+i,d,1,col);box(x+w-8-d,y+10+i,d,1,col);
  }
  for(let j=3;j<w;j+=9)box(x+j,y-6,2,6,col);
  box(x,y-7,w,1,col);
}
scene('sunken-district',()=>{
  gradient(0,270,'#16233f','#285477','#3e989d','#80dbbd','#193850');
  stars(135,['#6ea9c3','#d3f7e9','#58aaaa']);disk(199,73,40,'#7bd4d522');disk(199,73,34,'#8dffe622');disk(199,73,28,'#d9ffe2');
  for(let i=0;i<19;i++)box(R(147,214),R(67,108),R(10,49),1,'#86d9d5');
  for(let i=0;i<26;i++){
    let x=R(-45,520),y=R(72,143);if(x>134&&x<233)y+=38;
    tower(x,y,R(13,32),['#30697b','#397682','#4c8c92','#86c5b5','#c3ffe1']);
  }
  for(let x=-40;x<510;x+=72)arch(x,117,72,'#295468','#6db3a1');
  for(let x of [-40,29,98,331,400,469])arch(x,90,69,'#19384e','#508d87');
  for(let x of [79,114,140,337,354,392]){
    let w=R(3,13);box(x,91,w,77,'#4caaa6');box(x,92,2,76,'#80ddc4');
    for(let i=0;i<11;i++)box(x+R(0,w),R(100,152),1,R(3,17),'#99ead3');
  }
  shore(166,'#31717d','#a6fadd');
  for(let j=0;j<31;j++)box(200+R(-30,25),167+j,R(2,20),1,'#9efbda88');
  for(let x of [37,124,313,374,422]){box(x,150,4,32,'#162c43');box(x-3,151,9,2,night)}
},()=>{
  for(let x of [9,445]){
    support(x,32);box(x-4,68,41,7,steel);box(x-4,74,41,3,black);
    for(let j=0;j<9;j++)vine(x+R(0,34),74,R(12,77));
  }
  for(let k=0;k<8;k++)wire(-40,R(-55,-19),520,R(-55,-20),R(32,58),night,4);
  for(let x=-40;x<520;x+=5){
    let h=clamp(round(75-Math.abs(x-8)*.5),4,75)+clamp(round(55-Math.abs(x-466)*.55),0,55);
    disk(x,R(0,h/2),R(8,19),pick([black,'#0d2839','#103b46']));
    if(rand()<.5)vine(x,R(0,h/2),R(8,h+22));
  }
  for(let x of [80,120,384,413]){
    let y=R(40,98);box(x,0,1,y,night);box(x-3,y,7,3,black);disk(x,y+6,7,'#74deb72b');box(x-2,y+3,5,8,mint);box(x,y+4,1,5,white);
  }
  for(let x=-35;x<517;x+=5)if(x<101||x>382)bush(x,214,R(4,32));
  for(let i=0;i<22;i++)box(R(-32,511),R(181,212),R(7,23),1,'#65bab788');
});
scene('neural-facility',()=>{
  gradient(0,270,'#100e29','#433767','#77649f','#452a61','#0c1229');
  for(let x=-38;x<520;x+=35){
    let y=R(55,119);box(x,y,27,189,'#30264c');box(x+2,y+4,2,100,'#ac8cd2');
    for(let j=0;j<15;j++)box(x+7,y+8+j*5,15,1,pick(['#685488','#201d3f','#9674aa']));
  }
  for(let x of [40,135,360,449]){
    box(x,0,14,198,'#271d45');box(x+3,0,2,178,'#b677cf');box(x-5,70,24,8,'#1e1838');
    wire(x+3,35,x+77,0,39,'#1e1838',3);
  }
  for(let x of [185,294]){
    box(x-7,0,14,205,'#161630');box(x-4,0,4,175,'#3b3050');box(x+4,0,2,182,'#a377ce');
  }
  box(192,37,96,136,'#982cf23b');box(199,39,2,129,'#b17ef2');box(205,39,1,129,'#ad89ff');
  for(let r of [22,31,39])ring(242,100,r,'#df9efe',1,.25,1.83);
  for(let i=0;i<39;i++){let w=round((1-Math.abs(i-19)/19)*12);box(242-w,81+i,w+1,1,'#ab72ff');box(242,81+i,w,1,'#ffd6ff')}
  for(let j=0;j<9;j++){let a=j*.698;disk(242+round(Math.cos(a)*31),100+round(Math.sin(a)*31),2,white)}
  for(let y of [29,162]){girder(168,y,146,16,night,'#8f65d1');box(190,y+6,99,3,'#b47afe');box(202,y+7,68,1,white)}
  for(let j=0;j<6;j++)wire(64+j*7,-2,231+j*4,31,24,night,3);
  haze(24,156,'#bd85d53c');
},()=>{
  for(let x of [-3,426]){
    box(x,0,60,230,black);box(x+3,0,3,230,'#583e8d');
    for(let j=0;j<10;j++){machinery(x+8,16+j*21,49,21,'#eb91ff');box(x+23,20+j*21,14,2,j%3?steel:'#b780f4')}
  }
  girder(-40,0,560,15,night,steel);
  for(let x of [33,397]){
    for(let j=0;j<3;j++)wire(x,-5,x+64,36,14+j*5,black,3);
    box(x+22,35,55,9,night);box(x+23,41,53,2,'#ada4f1');box(x+31,42,37,1,white);
  }
  for(let x=-40;x<520;x+=27){box(x,179,3,34,night);box(x,179,2,2,'#ce96ff')}
  box(-40,181,560,2,night);
});
scene('signal-spire',()=>{
  gradient(0,270,'#241738','#8c294e','#f24956','#ff8258','#681b40','#18152d');
  stars(88,['#ff9364','#e74e6f']);haze(21,106,'#fc80735a');
  const x=255,y=92;
  for(let r of [72,65,60])disk(x,y,r,'#ffa14c30');
  disk(x,y,55,'#ff914c');disk(x,y,52,'#ffe69b');disk(x,y,49,'#2b1331');
  ring(x,y,47,'#681a42',2);ring(x,y,41,'#461737');ring(x,y,39,'#521839');
  for(let n=0;n<8;n++){
    let a=n*.25+.02;ring(x,y,67,'#381634',3,a,a+.16);ring(x,y,71,'#ffb66e',1,a+.07,a+.17);
    let X=x+65*Math.cos(a*Math.PI),Y=y+65*Math.sin(a*Math.PI);
    box(X-2,Y-2,6,6,'#250f2d');box(X,Y,2,2,gold);
  }
  box(x-2,0,5,221,'#fb335e4a');box(x,0,1,212,'#ff854c');
  for(let i=0;i<37;i++){
    let X=R(-40,517),Y=R(108,176),w=R(5,18);
    if(X>179&&X<317)Y+=41;
    box(X,Y,w,98,'#642044');line(X,Y,X+w,Y-15,'#642044',3);box(X+w-3,Y-11,4,28,'#642044');
    box(X+1,Y+3,1,32,coral);
  }
  for(let X of [25,98,382,421]){
    let Y=R(34,82);box(X,Y,21,215,'#28162f');box(X+3,Y+2,14,190,'#412040');box(X+9,Y-34,3,98,'#311733');
    box(X+9,Y-10,2,96,'#fa5157');box(X-3,Y+14,27,6,black);
    wire(X+6,Y+6,X+97,Y+46,21,'#311733',2);
  }
  haze(37,175,'#931e4344');
},()=>{
  for(let side of [0,1]){
    g.save();if(side){g.translate(480,0);g.scale(-1,1)}
    for(let x of [-20,17,61]){
      let y=R(0,104);box(x,y,28,222,black);box(x+4,y+9,18,204,'#211630');
      for(let j=0;j<23;j++)box(x+j,y-j,1,27,black);
      box(x+21,y-17,2,153,'#b92a48');box(x+21,y+2,2,64,'#ff674d');
      line(x+24,y+56,x+45,y+26,black,3);box(x+44,y+25,2,5,coral);
    }
    for(let i=0;i<6;i++)wire(-25,73+i*7,147,-20+i*2,22+i*4,black,i%2+1);
    for(let j=0;j<3;j++){let X=100+j*17;box(X,0,2,37-j*10,black);box(X-2,30-j*10,6,8,black);box(X,32-j*10,2,4,coral)}
    g.restore();
  }
  for(let j=0;j<12;j++)box(R(-40,490),R(180,210),R(5,34),1,'#fe514679');
});
// Camp stove, canvas bivouac and beacon. The light and steam use four discrete frames.
function shelter(f){
  wire(2,15,119,10,9,black,2);box(7,12,3,70,night);box(117,7,3,76,black);
  box(6,6,5,10,steel);box(7,8,3,4,gold);box(112,5,13,3,steel);
  lights(9,15,118,11,8,gold);
  for(let j=0;j<45;j++){
    let w=round(j*.68);box(36-w,34+j,42+w,1,j%13===0?'#59354a':'#843f38');
    box(78-w,34+j,2*w+1,1,'#ce5b38');box(78-w,34+j,4,1,gold);
    if(j>8)box(79-(j-8)*.53,34+j,1+(j-8)*1.03,1,'#391e31');
    if(j>14)box(77-(j-14)*.46,34+j,2+(j-14)*.59,1,'#683237');
  }
  line(35,34,77,34,gold,2);line(36,34,6,80,'#b66a47');line(77,35,108,79,'#f19752',2);
  box(30,53,22,13,night);for(let i=0;i<3;i++)box(32+i*6,55,5,9,i%2?'#ea793d':'#ffc976');
  box(14,77,96,4,black);box(54,77,39,2,'#f99542');
  machinery(4,65,22,17,gold);machinery(24,71,15,11,mint);
  box(106,52,20,30,night);box(108,54,16,25,steel);box(110,57,12,13,black);
  box(115,59,2,9,mint);box(112,62,8,2,mint);box(111,74,7,2,rail);
  for(let r of [20,14,9])disk(94,72,r,'#ff80201e');
  box(85,78,19,4,black);box(87,76,15,4,'#c9502e');
  for(let j=0;j<12;j++){let h=4+(j*13+f*7)%9;box(88+j,77-h,1,h,coral);box(88+j,78-h*.7,1,h*.7,gold)}
  disk(94,75,3,white);for(let i=0;i<5;i++)box(88+(i*7+f)%13,67-(i*13+f*3)%21,1,2,gold);
}
const sheets=(id,w,h,n,fn)=>{
  scenes[id]=layer(()=>{g.translate((480-w*n)/2,0);for(let i=0;i<n;i++){
    g.save();g.translate(w*i,0);g.beginPath();g.rect(0,0,w,h);g.clip();fn(i);g.restore()
  }},w*n,h);
};
sheets('camp',132,84,4,shelter);
sheets('deck',16,16,6,f=>{
  box(0,0,16,16,black);box(0,1,15,14,night);
  if(f<4){
    box(0,0,16,2,light);box(0,0,16,1,'#d2f4db');box(0,2,16,2,rail);box(0,4,15,4,steel);
    box(1,5,12,2,night);box(2,5,2,1,light);box(0,9,16,1,steel);
    if(!f){box(1,4,14,4,'#195663');box(2,5,12,2,mint);box(3,5,10,1,white)}
    else if(f===2)for(let k=0;k<3;k++)line(3+k*4,6,5+k*4,4,rail);
    for(let i=0;i<3;i++)box(R(0,13),1,3,1,rail);
  }
  if(f===4){line(0,14,14,0,steel,2);box(2,2,2,12,steel)}
  if(f===5)for(let j=0;j<4;j++)box(3,2+j*3,10,2,steel);
  box(0,13,16,1,steel);box(1,14,13,2,black);
});
function symmetrical(fn){for(let s of [1,-1]){g.save();g.scale(s,1);fn();g.restore()}}
function plate(x,y,w,h,shade,rim){
  box(x-1,y+2,w+2,h-4,black);box(x+1,y,w-2,h,black);box(x+1,y+2,w-2,h-4,shade);
  box(x+2,y+1,w-4,1,rim);box(x+1,y+3,1,h-6,rim);box(x+3,y+h-3,w-6,1,night);
}
function watcher(f){
  const b=[0,1,0,-1][f%4], pulse=f===2?'#fff7b5':'#ff4562';
  g.translate(56,0);
  symmetrical(()=>{
    const y=10+2*b;
    for(let j=0;j<4;j++){
      let x=20+j*8,h=y+5*j;
      line(12,38,x+4,h+7,black,5);line(14,39,x+4,h+7,'#904055',2);
      for(let i=0;i<31;i++){
        const w=Math.min(7,round(i*.7),round((31-i)*.42));
        box(x-round(i*.1),h+i,w+2,1,black);
        if(w>2)box(x+1-round(i*.1),h+i,w-2,1,i<14?'#77394c':'#3b2446');
        if(i>8&&i<23)box(x+2-round(i*.1),h+i,1,1,pulse);
      }
    }
    line(13,36,22,53+b,black,6);line(14,37,22,53+b,'#9a4964',3);
    plate(19,50+b,10,17,'#462949','#d38078');
    for(let j=0;j<3;j++)line(20+j*3,63+b,16+j*4,70+b-j,black,2);
    for(let j=0;j<3;j++){let x=4+j*6;line(x,61,x+3-j,85-j*5,black,4);line(x,61,x+3-j,80-j*5,'#a83a52',1)}
  });
  for(let j=0;j<7;j++){
    let w=18-j*2;plate(-w,28+j*6,w*2,12,'#482440','#bd5660');
    box(-w+4,33+j*6,2*w-8,1,'#e44c59');
  }
  symmetrical(()=>{line(6,27,16,4,black,4);line(8,27,17,6,'#f1886f',1);plate(11,27,13,15,'#67334b','#e98b73')});
  plate(-11,17,22,17,'#612c45','#d67a6b');box(-9,23,18,6,black);
  box(-7,24,14,2,pulse);box(-3,24,6,3,white);
  disk(0,43,11,black);ring(0,43,9,'#a5455d',2);disk(0,43,6,pulse);disk(0,43,3+b,white);
  box(-1,33,2,21,'#ffdda3');
}
sheets('warden',112,88,4,watcher);
const foes=['skitter','orb','sentinel','brute'];
function enemy(kind,f){
  const step=[0,2,-2,3,4,-3,1,2][f],fire=f>5,lit=fire?white:'#ff5260';
  g.translate(32,63);
  if(kind==='skitter'){
    for(let i=0;i<4;i++){
      let x=i*6-10,d=i<2?-1:1,h=-10+(i%2?step:-step);
      line(x,-7,x+4*d,h,black,3);line(x+4*d,h,x+7*d,-2,black,3);line(x+4*d,h,x+7*d,-2,'#db6545');
    }
    plate(-11,-17,22,13,'#8b4143',gold);plate(1,-15,13,10,'#462b46',coral);
    box(5,-12,9,3,lit);box(11,-11,3,1,white);line(-9,-15,-13,-21,black,2);
  }else if(kind==='orb'){
    g.translate(0,-32);
    for(let i=-2;i<3;i++){
      let x=i*4;line(x,6,x+round(step*i*.6),13,black,2);box(x+round(step*i*.6),13,2,3,'#fc629a');
    }
    disk(0,-2,12,black);disk(0,-3,10,'#494484');ring(0,-3,9,'#85d0df',1,1,1.9);
    box(-9,-5,20,7,night);box(0,-4,11,4,'#f84283');box(5,-4,4,3,white);
    symmetrical(()=>{plate(9,-6+step,7,12,'#534580','#be8ad2');box(11,2+step,3,2,'#ff6d97')});
  }else{
    let big=kind==='brute',w=big?17:11,h=big?46:37,shade=big?'#924338':'#423967',rim=big?gold:'#db9dd9';
    for(let s of [-1,1]){
      let x=s*(w-5)+s*step;line(s*4-3,-17,x-3,-6,black,7);plate(x-4,-9,big?12:9,9,shade,rim);
    }
    plate(-w+1,-h+10,2*w-2,h-20,shade,rim);plate(-6,-h,17,15,steel,rim);box(-2,-h+5,14,4,black);box(1,-h+6,11,2,lit);
    plate(-w-3,-h+8,15,16,shade,rim);plate(-w-1,-h+21,10,14,steel,rim);
    for(let j=0;j<3;j++)box(-w+2,-h+12+j*3,7,1,black);
    plate(3,-h+14,19,10,steel,rim);box(15,-h+17,7,2,lit);
    if(fire)box(22,-h+16,6,4,gold);
  }
}
for(let k of foes)sheets(k,64,64,8,f=>enemy(k,f));
return scenes;
}
if(typeof module!=='undefined')module.exports=createCity;
