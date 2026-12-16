// 本目录用 Node 24 执行 node test.cjs，无写入。
const assert=require('node:assert/strict'),r=require('./load.cjs')
const dist=(a,b)=>Math.hypot(a[0]-b[0],a[1]-b[1])
const base=originalRig.render([56,87]).rows
let n=0
function check(target,opt){
 const p=r.render(target,opt)
 n++
 for(const d of [dist(p.S,p.E),dist(p.E,p.W)])assert(Math.abs(d-Math.hypot(11,24)/2)<1e-8)
 assert.equal(p.rows.length,160)
 assert(p.rows.every(row=>row.length===96&&/^[.A-Za-z0-9_-]+$/.test(row)))
 assert.deepEqual(p.rows.slice(125),base.slice(125))
 if(opt.mode===0)assert.deepEqual(p.rows,originalRig.render(target,opt).rows)
 if(opt.mode===2&&!p.limited&&dist(p.S,target)>7)assert(p.error<1e-6)
 for(const q of [p.S,p.E,p.W])assert.notEqual(p.rows[24+Math.round(q[1])][16+Math.round(q[0])],'.')
 return p
}
for(let mode=0;mode<4;mode++){
 let last=null,worst=0,back=0,dip=0,error=0
 for(let t=400;t<=800;t++){
  const p=r.solve(r.sample(t),0,1,mode)
  if(last){back+=Math.max(0,last.E[0]-p.E[0]);dip+=Math.max(0,last.upper-p.upper)}
  last=p;error=Math.max(error,p.error)
 }
 console.log(r.modes[mode],{back,dip,error})
 if(mode!==0){assert(back<.01);assert(dip<.01)}
 if(mode===2)assert(error<1e-6)
 last=null
 for(let t=0;t<=5000;t+=20){
  const p=check(r.sample(t),{mode})
  if(last)worst=Math.max(worst,dist(last.E,p.E),dist(last.W,p.W))
  last=p
 }
 console.log('maximum 20ms delta',worst)
 assert(worst<3)
 assert.deepEqual(last.rows,base)
 for(const bend of [1,-1])for(const hand of ['自然','张开','轻握']){
  for(let i=0;i<360;i+=5)for(const d of [5,14,26,50]){
   const a=i*Math.PI/180
   check([45+Math.cos(a)*d,63+Math.sin(a)*d],{mode,bend,hand})
  }
  for(const p of [...r.presets,[45,63],[-999,0],[900,63]])check(p,{mode,bend,hand})
 }
}
console.log(n,'poses OK')
