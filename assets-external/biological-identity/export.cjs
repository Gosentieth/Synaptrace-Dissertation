const {createCanvas,loadImage}=require('../pixel-world/node_modules/@napi-rs/canvas');
const {sprite,W,H,pivot}=require('./sprites.cjs');
const fs=require('node:fs'), assert=require('node:assert/strict'), path=require('node:path');
process.chdir(__dirname);
const page=fs.readFileSync('index.html','utf8');
const timing=JSON.parse(page.match(/<script id="timing" type="application\/json">([\s\S]+?)<\/script>/)[1]);
const names=['human','predator'], actions={idle:6,run:10,air:5,front:1,change:10};
const book={size:[W,H],footFromTop:pivot,pixelsPerUnit:32,rows:{}};
const atlas=createCanvas(W*10,H*9),g=atlas.getContext('2d');let row=0;
for(const act of Object.keys(actions)){
  for(const form of act==='change'?[0]:[0,1]){
    let key=act==='change'?act:names[form]+'-'+act,count=actions[act];
    const strip=createCanvas(W*count,H),s=strip.getContext('2d');
    assert.equal(timing[act].length,count);
    assert(timing[act].every(ms=>Number.isInteger(ms)&&ms>0));
    book.rows[key]={row,frames:count,ms:timing[act]};
    for(let i=0;i<count;i++){
      const frame=sprite(form,act,i),d=frame.getContext('2d').getImageData(0,0,W,H).data;
      let t=H,b=0;
      for(let j=0;j<W*H;j++)if(d[j*4+3]){
        let x=j%W,y=Math.floor(j/W);t=Math.min(t,y);b=Math.max(b,y);
        assert(d[j*4+3]===255&&x>0&&x<W-1&&y>0&&y<H-1,'pixel bounds: '+key+' '+i);
      }
      assert(b-t>=28,'empty frame');
      if(act==='idle'&&i===0){assert.equal(b-t+1,form?50:44);assert.equal(b,55)}
      if(act==='change'&&(i===0||i===9))assert(frame.toBuffer('image/png').equals(sprite(Number(i===9)).toBuffer('image/png')));
      s.drawImage(frame,i*W,0);
    }
    g.drawImage(strip,0,row*H);row++;
  }
}
fs.writeFileSync('sheets/counterpart.png',atlas.toBuffer('image/png'));
fs.writeFileSync('sheets/counterpart.json',JSON.stringify(book,null,2)+'\n');
const out=path.resolve('../../Builds/BiologicalIdentity');fs.mkdirSync(out,{recursive:true});

const city=path.resolve('../../game/Synaptrace/Assets/Resources/Synaptrace/Pixel/City');
const save=(canvas,filename)=>fs.writeFileSync(filename,canvas.toBuffer('image/png'));
function drawActor(ctx,x,sole,row,f,scale=1){
  ctx.imageSmoothingEnabled=false;
  ctx.drawImage(atlas,f*W,row*H,W,H,x-pivot[0]*scale,sole-pivot[1]*scale,W*scale,H*scale);
}
// The existing camera covers 12 units vertically. Stage the actors at exactly 32 PPU.
async function stages(){
 const load=id=>loadImage(path.join(city,id+'.png'));
 const [deck,train,camp,guard]=await Promise.all(['deck','train','camp','sentinel'].map(load));
 for(const name of ['transit-hub','neural-facility']){
   const transit=name==='transit-hub';
   const canvas=createCanvas(682,384),c=canvas.getContext('2d');
   c.imageSmoothingEnabled=false;
   c.drawImage(await load(name+'-vista'),-57,0,796,384);
   if(transit)c.drawImage(train,240,0,284,216);
   c.drawImage(await load(name+'-arch'),-57,0,796,384);
   function floor(x,y,len,deep){
     for(let i=0;i<len;i++)for(let j=0;j<deep;j++){
       const n=j?4+(i+j)%2:i%4;c.drawImage(deck,n*16,0,16,16,x+16*i,y+16*j,16,16)
     }
   }
   floor(-7,277,44,2);
   if(transit){
     c.drawImage(camp,132,0,132,84,74,195,132,84);
     floor(494,212,9,1);floor(611,160,6,1);
   }else{
     floor(-16,202,11,1);floor(524,213,12,1);
     c.save();c.translate(559,278);c.scale(-1,1);c.drawImage(guard,64,0,64,64,-38,-76,76,76);c.restore()
   }
   save(canvas,'sheets/'+name+'.png');
   scaleRow(canvas,transit);
   drawActor(c,274,277,0,0);drawActor(c,411,277,1,2);
   save(canvas,'sheets/'+name+'-comparison.png');
 }
}
function proof(){
 const page=createCanvas(1600,1240),c=page.getContext('2d');
 const paper='#ebe5db', ink='#15182b',teal='#116665';
 function fill(x,y,w,h,col){c.fillStyle=col;c.fillRect(x,y,w,h)}
 function label(s,x,y,sz,col=ink,font='Consolas'){c.font='bold '+sz+'px "'+font+'"';c.fillStyle=col;c.fillText(s,x,y)}
 fill(0,0,1600,1240,paper);
 label('COUNTERPART',54,86,62,ink,'Segoe UI');label('SYNAPTRACE    /    02     BIOLOGICAL IDENTITY',925,80,23,teal);
 fill(58,117,1484,3,ink);
 const headings=['FRONT','PROFILE','STRIDE','APEX'];
 for(let i=0;i<4;i++)label('0'+(i+1)+'  '+headings[i],90+385*i,163,22,teal);
 for(let n=0;n<2;n++){
   let y=435+290*n;
   fill(58,y,1484,2,'#c6bdb3');
   for(let i=0;i<4;i++)drawActor(c,238+380*i,y,[6,0,2,4][i]+n,[0,0,0,2][i],5);
 }
 label('05   TRANSFORMATION    /    10 CELLS',58,787,23,teal);
 for(let i=0;i<5;i++){
   const x=58+i*298;fill(x,817,286,168,i%2?'#d8cfc8':'#ded6ce');
   drawActor(c,x+184,976,8,[0,3,5,7,9][i],3);
   label(['01','04','06','08','10'][i],x+12,847,19,teal)
 }
 label('06   COLOUR KEYS',58,1045,22,teal);
 const sets=[['DISGUISE','#311e28','#90513a','#eca047','#ffdc83','#d88359','#ffc18a'],['PREDATOR','#20192d','#9e2359','#ed327d','#ff79ac','#ae87af','#fff075'],['WORKWEAR','#0d1126','#42435b','#18404a','#2b6567','#fff4d9','#ff853d']];
 sets.forEach(([name,...hex],i)=>{let x=58+500*i;label(name,x,1092,22);hex.forEach((v,k)=>fill(x+k*77,1113,75,60,v))});
 label('44 PX  /  CROWN TO SOLE      +6 PX  /  HORN CLEARANCE      32 PX  /  WORLD UNIT',58,1215,19,teal);
 save(page,'sheets/model-sheet.png')
}
const comparison=createCanvas(1536,818),plate=comparison.getContext('2d');
function scaleRow(background,transit){
  const rowY=transit?166:498,ink='#15182b',teal='#116665';
  function text(s,x,y,size,color=ink){
    plate.fillStyle=color;plate.font='bold '+size+'px "Consolas"';plate.fillText(s,x,y)
  }
  if(transit){
    plate.fillStyle='#ebe5db';plate.fillRect(0,0,1536,818);
    text('COUNTERPART    /    SCALE',42,62,36);
    text('32 PX PER UNIT    /    FIXED DECK    /    3× DETAIL',885,60,20,teal);
    plate.fillStyle=ink;plate.fillRect(42,84,1452,3);
  }
  text(transit?'TRANSIT HUB':'NEURAL FACILITY',42,rowY-27,23,teal);
  [40,44,48].forEach((height,i)=>{
    const canvas=createCanvas(156,88),c=canvas.getContext('2d'),x=42+i*492;
    c.drawImage(background,-270,-206);
    drawActor(c,39,71,0,0,height/44);drawActor(c,117,71,1,0,height/44);
    if(i===1){plate.fillStyle=teal;plate.fillRect(x-5,rowY-5,478,274)}
    plate.imageSmoothingEnabled=false;plate.drawImage(canvas,x,rowY,468,264);
    text(height+' PX'+(i===1?'   /   NATIVE':'   /   ESTIMATE'),x+248,rowY-27,19,i===1?teal:ink)
  });
  if(!transit)save(comparison,'sheets/scale.png');
}
function packageView(){
  const inline=html=>html.replace(/src="((?:sheets|concepts)\/[a-z-]+\.png)"/g,(_,name)=>'src="data:image/png;base64,'+fs.readFileSync(name).toString('base64')+'"');
  fs.writeFileSync(path.join(out,'Counterpart.html'),inline(page));
  fs.writeFileSync(path.join(out,'motion.html'),inline(page.replace(/<!-- portfolio -->[\s\S]*?<!-- end portfolio -->/,'')));
}
proof();
stages().then(packageView).catch(e=>{console.error(e);process.exitCode=1});
