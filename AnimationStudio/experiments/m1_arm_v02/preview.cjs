/* Node 24，本目录执行 node preview.cjs。生成四模式关键帧和慢放对照。 */
require('./load.cjs')
const fs=require('node:fs'),{png}=require('../front45-right-v02/pixels.cjs')
const scale=(rows,n)=>rows.flatMap(r=>Array(n).fill([...r].map(c=>c.repeat(n)).join('')))
function strip(t,modes){
 const list=modes.map(mode=>rig.render(rig.sample(t),{mode}).rows)
 return list[0].map((_,i)=>list.map(r=>r[i]).join(''))
}
const frames=[500,600,800].flatMap(t=>strip(t,[0,1,2,3]))
for(const n of [1,3])fs.writeFileSync('angles_'+n+'x.png',png(scale(frames,n)))
// GIF 预览复用 V1 的 8 位短字典编码，透明区落到米白背景。
const le=n=>[n&255,n>>8],B=Buffer
const chunks=[B.from('GIF89a'),B.from([...le(576),...le(480),246,64,0,...sprite.pal,255,243,220,...Array(189).fill(0)]),B.from('21ff0b4e45545343415045322e300301000000','hex')]
for(let t=0;t<3200;t+=50){
 const pixels=[...scale(strip(800-Math.abs(400-t/4),[0,3]),3).join('')].map(c=>sprite.chars.indexOf(c)||64)
 const out=[128],dict=new Map()
 let code=pixels[0]
 for(let i=1;i<pixels.length;i++){
  const k=code*128+pixels[i]
  if(dict.has(k))code=dict.get(k)
  else{
   out.push(code);dict.set(k,130+dict.size);code=pixels[i]
   if(dict.size===124){out.push(128);dict.clear()}
  }
 }
 out.push(code,129)
 chunks.push(B.from([33,249,4,4,5,0,0,0,44,0,0,0,0,...le(576),...le(480),0,7]))
 for(let j=0;j<out.length;j+=255){const part=out.slice(j,j+255);chunks.push(B.from([part.length,...part]))}
 chunks.push(B.from([0]))
}
fs.writeFileSync('compare.gif',B.concat([...chunks,B.from([59])]))
