const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const { createCanvas } = require('@napi-rs/canvas');
const draw = require('./city.js');
const root = path.resolve(__dirname, '../..');
const folder = path.join(root, 'game/Synaptrace/Assets/Resources/Synaptrace/Pixel/City');
fs.mkdirSync(folder, {recursive:true});
const textures = draw(createCanvas);
const atlas = {camp:[528,84],deck:[96,16],warden:[448,88],train:[200,152],
  skitter:[512,64],orb:[512,64],sentinel:[512,64],brute:[512,64]};
for (const name of ['transit-hub','wreckage-basin','sunken-district','neural-facility','signal-spire']) {
  atlas[name+'-vista'] = [560,270];
  atlas[name+'-arch'] = [560,270];
}
assert.deepEqual(Object.keys(textures).sort(), Object.keys(atlas).sort());
for (const [name,canvas] of Object.entries(textures)) {
  assert.deepEqual([canvas.width,canvas.height],atlas[name],name);
  const {data} = canvas.getContext('2d').getImageData(0,0,canvas.width,canvas.height);
  const alpha = data.filter((_,i)=>i%4===3);
  assert(alpha.some(a=>a>0),name+' is empty');
  if (name==='train') {
    for (let i=0;i<4;i++) assert(alpha[141*canvas.width+7+48*i]===255,'Missing carriage '+(i+1));
  }
  assert.equal(alpha.every(a=>a===255),name.endsWith('-vista')||name==='deck',name+' alpha');
  fs.writeFileSync(path.join(folder,name+'.png'),canvas.toBuffer('image/png'));
}
const dest=path.join(root,'Builds','PixelWorld.html');
fs.mkdirSync(path.dirname(dest),{recursive:true});
fs.writeFileSync(dest,fs.readFileSync(path.join(__dirname,'index.html'),'utf8')
  .replace('<script src="city.js"></script>',()=>'<script>'+fs.readFileSync(path.join(__dirname,'city.js'),'utf8')+'</script>'));
console.log(Object.keys(textures).length+' city textures validated and exported. '+dest);
