/* 在本目录执行 node test.cjs。只读检查。 */
const assert=require('node:assert/strict')
require('./data.js');require('./rig.js')
const {render,solve,presets,sample}=rig
const dist=([x,y],[a,b])=>Math.hypot(x-a,y-b)
const base=render(presets[0]).rows
assert.deepEqual(base,sprite.front.map(r=>'.'.repeat(16)+r+'.'.repeat(16)).reduce((a,r,i)=>(a[i+24]=r,a),Array(160).fill('.'.repeat(96))))
let n=0
function check(target,options){
 const {S,E,W,rows}=render(target,options);n++
 for(const d of [dist(S,E),dist(E,W)])assert(Math.abs(d-Math.hypot(11,24)/2)<1e-8)
 assert.equal(rows.length,160)
 for(const r of rows)assert.equal(r.length,96)
 assert.deepEqual(rows.slice(125),base.slice(125))
 assert.deepEqual(rows.slice(0,48),base.slice(0,48))
 const data=rows.join('')
 assert(/^[.A-Za-z0-9_-]+$/.test(data))
 for(const p of [S,E,W])assert.notEqual(rows[24+Math.round(p[1])][16+Math.round(p[0])],'.')
}
for(const hand of ['自然','张开','轻握'])for(const bend of [1,-1]){
 for(const p of [...presets,[45,63],[-999,0],[900,63]])check(p,{bend,hand})
 for(let i=0;i<360;i+=5)for(const r of [5,14,40]){
  let a=i*Math.PI/180;check([45+Math.cos(a)*r,63+Math.sin(a)*r],{hand,bend})
 }
}
let worst=0,prev=solve(sample(0))
for(let t=0;t<=5000;t+=20){
 const p=sample(t);check(p,{})
 const q=solve(p);worst=Math.max(worst,dist(q.E,prev.E),dist(q.W,prev.W));prev=q
}
assert(worst<3)
assert.deepEqual(render(sample(4999)).rows,base)
console.log(n,'poses OK, max joint delta / 20ms',worst)
