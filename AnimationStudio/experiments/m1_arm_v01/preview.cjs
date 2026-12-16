require('./data.js');require('./rig.js')
const fs=require('node:fs'),{png}=require('../front45-right-v02/pixels.cjs')
const poses=rig.presets.map((p,i)=>rig.render(p,{bend:i===5?-1:1}).rows)
const scale=(rows,n)=>rows.flatMap(r=>Array(n).fill([...r].map(c=>c.repeat(n)).join('')))
function strip(list){return list[0].map((_,y)=>list.map(r=>r[y]).join(''))}
for(const n of [1,3])fs.writeFileSync('poses_'+n+'x.png',png(scale(strip(poses),n)))
fs.writeFileSync('compare.png',png(scale(strip([sprite.history[0],poses[3],sprite.history[1],poses[4],rig.render([56,87],{hidden:true}).rows]),3)))

const transition=[400,450,500,550].map(t=>rig.render(rig.sample(t)).rows.slice(76,125).map(r=>r.slice(55,87)+'....'))
fs.writeFileSync('transition.png',png(scale(strip(transition),6)))
console.log('400 → 450 ms',transition[0].join('').split('').filter((v,i)=>v!==transition[1].join('')[i]).length)
// GIF 预览复用 V1 的 8 位短字典编码，透明区落到米白背景。
const le=n=>[n&255,n>>8],B=Buffer
const chunks=[B.from('GIF89a'),B.from([...le(288),...le(480),246,64,0,...sprite.pal,255,243,220,...Array(189).fill(0)]),B.from('21ff0b4e45545343415045322e300301000000','hex')]
for(let t=0;t<5000;t+=50){
 const pixels=[...scale(rig.render(rig.sample(t)).rows,3).join('')].map(c=>sprite.chars.indexOf(c)||64)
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
 chunks.push(B.from([33,249,4,4,5,0,0,0,44,0,0,0,0,...le(288),...le(480),0,7]))
 for(let j=0;j<out.length;j+=255){const part=out.slice(j,j+255);chunks.push(B.from([part.length,...part]))}
 chunks.push(B.from([0]))
}
fs.writeFileSync('arm_cycle.gif',B.concat([...chunks,B.from([59])]))
