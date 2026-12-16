/* Node 24，在本目录运行 node assets.cjs。V1 PNG → 离线页面内嵌像素表。 */
const fs=require('node:fs'),assert=require('node:assert/strict')
const {master,read,chars,pal}=require('../front45-right-v02/pixels.cjs')
const front=master('front').rows
const layers=['sleeveR','handR'].map(n=>read('../../references/layers/'+n+'.png').rows)
let count=0
const body=front.map((row,y)=>[...row].map((c,x)=>{
 if(layers.some(l=>l[y][x]!=='.')){count++;return '.'}
 return c
}))
assert.equal(count,268)
// 仅在手臂移开后可见的后发、外套侧缝与短裤边缘。
const patch=(x,y,rows)=>rows.forEach((s,i)=>[...s].forEach((c,j)=>body[y+i][x+j]=c))
patch(48,60,[
 'QUUemmnU4','FTUemmUUU4','FFUyeyUm644','FFUyyyemn44','FFUyydmmn44',
 'FFUynPmnn44','FFUynUmnyd44','FFUnnUemUnV4','FFUenUeVnnz4','FFUenUVznnz4',
 'FFUenUVznn64','FFUynUUUmU4','FFUnnUUUeU','FFUynnyUV','FFUUennUU','FFTUUUUU',
 'FFTU.......','FFTU.......','FFTU.......','FFTU........','FFTU........','FFTU.........',
 'FFTU.........','FFTU.........','FFTU.........','FFTU..........','FFTU...........',
 'zVU............','ClU............','8NyU...........','NNhU...........','NNAU...........',
 'NNiU..........','NNiU.........','hhUU.........','hhUU........'])
const names=['wave','jump'],actions=require('../../legacy/accepted/manifest.json').actions
function frame(name,i){
 const p=read('../../legacy/accepted/'+actions[name].frames[i])
 assert.deepEqual(p.pal,pal)
 return p.rows
}
const data={front,body:body.map(a=>a.join('')),chars,pal:[...pal],
 history:[frame(names[0],3),frame(names[1],6)],markers:require('./landmarks.json').screen_right}
fs.writeFileSync('data.js','globalThis.sprite='+JSON.stringify(data)+';\n')
