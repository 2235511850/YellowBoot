// 浏览器与 Node 共用。所有姿势在 64×128 母版坐标中求解，输出 96×160。
globalThis.rig=(()=>{
const {front,body,markers}=globalThis.sprite
const [sx,sy]=markers.historical_shoulder
const presets=[[56,87],[66,76],[71,63],[66,51],[60,38],[38,60]]
const track=[[0,0],[400,0],[800,1],[1150,2],[1600,3],[2000,3],[2450,4],[3000,4],[3450,3],[3850,2],[4200,1],[4650,0],[5000,0]]
const clamp=(n,a,b)=>Math.min(b,Math.max(a,n))
const len=Math.hypot
function sample(ms){
 let t=ms%5000,i=1
 while(track[i][0]<t)i++
 const [a,k]=track[i-1],[b,j]=track[i],p=(t-a)/(b-a),q=p*p*(3-2*p)
 return presets[k].map((v,n)=>v+(presets[j][n]-v)*q)
}
// 显式选择肘弯分支。接近肩心时沿用上一有效方向。
function solve([x,y],last=0,bend=1){
 const lift=clamp((sy-y-3)/23,0,1)*3
 const S=[sx,sy-lift],dx=x-sx,dy=y-S[1],d=len(dx,dy)
 const angle=d<1?last:Math.atan2(dy,dx)
 const a=len(56-sx,87-sy)/2,b=a,r=clamp(d,7,a+b)
 const h=bend*Math.acos(clamp((a*a+r*r-b*b)/(2*a*r),-1,1))
 const E=[sx+a*Math.cos(angle+h),S[1]+a*Math.sin(angle+h)]
 const W=[sx+r*Math.cos(angle),S[1]+r*Math.sin(angle)]
 return {S,E,W,angle,limited:Math.abs(d-r)>.01}
}
function render(target,{hand='自然',hidden=false,last=0,bend=1}={}){
 const pose=solve(target,last,bend),{S,E,W}=pose
 const rows=Array.from({length:160},()=>Array(96).fill('.'))
 const put=(x,y,c)=>{if(x< -16||x>=80||y< -24||y>=136)throw Error('越界');rows[y+24][x+16]=c}
 const at=(x,y)=>rows[y+24][x+16]
 const rest=!hidden&&hand==='自然'&&len(target[0]-56,target[1]-87)<.5
 ;(rest?front:body).forEach((s,y)=>[...s].forEach((c,x)=>put(x,y,c)))
 if(!rest&&!hidden){
  const unit=(p,q)=>{const x=q[0]-p[0],y=q[1]-p[1],l=len(x,y);return [x/l,y/l]}
  const bone=len(E[0]-S[0],E[1]-S[1])
  const [u,v]=unit(E,W),[a,b]=unit(S,E)
  const cross=(x,y)=>-x*v+y*u
  // 连续袖子取两段变宽中心线的并集，腕口使用垂直切面。
  const mask=new Map()
  for(let y=26;y<=98;y++)for(let x=10;x<=78;x++){
   const dx=x-S[0],dy=y-S[1],ex=x-E[0],ey=y-E[1]
   const t=clamp(dx*a+dy*b,0,bone),s=ex*u+ey*v,z=cross(ex,ey)
   const upper=len(dx-a*t,dy-b*t)-(5.7-.065*t)
   const lower=Math.max(len(ex-u*Math.max(0,s),ey-v*Math.max(0,s))-(4.9+.065*Math.max(0,s)),s-bone)
   if(Math.min(upper,lower)<=0)mask.set(y*128+x,{x,y,s,z,lower,upper})
  }
  // 掌心、拇指与指尖用腕部局部坐标逐点构形。
  const palm=new Set()
  for(let y=Math.floor(W[1])-9;y<=W[1]+9;y++)for(let x=Math.floor(W[0])-9;x<=W[0]+9;x++){
   const dx=x-W[0],dy=y-W[1],s=dx*u+dy*v,z=cross(dx,dy)
   const open=hand==='张开',fist=hand==='轻握'
   let inside=(s-2.3)**2/((fist?3.8:5.1)**2)+z*z/23<=1
   if(!fist&&len(s-2,z-4)<2)inside=true
   if(open)for(let i=-1;i<=1;i++)if(len(s-(i===0?6.4:5.4),z-i*2.55)<=1.45)inside=true
   if(inside)palm.add(y*128+x)
  }
  const edge=(set,k)=>[1,-1,128,-128].some(n=>!set.has(k+n))
  for(const k of palm){
   const x=k%128,y=Math.floor(k/128),dx=x-W[0],dy=y-W[1]
   const s=dx*u+dy*v,z=cross(dx,dy)
   put(x,y,edge(palm,k)?'U':z>2&&s>2?'a':hand==='轻握'&&s>3&&s<4.3?'s':dy>3?'r':'q')
  }
  for(const [k,{x,y,s,z,lower,upper}] of mask){
   const base=at(x,y),coat='FBT5xQ'.includes(base),join=x>=41&&x<=49&&y>=58&&y<=69&&coat
   if(x<=42&&y>=59&&y<=68&&lower>0&&v>0.45)continue
   const cuff=lower<=0&&s>9.4
   let c='F'
   if(edge(mask,k))c=join&&!cuff?'F':coat&&x<=50&&y>69?'T':'U'
   else if(cuff)c=s<10.8?'T':s>12?'B':'F'
   else if(lower<=0&&upper<0&&s>2&&Math.abs(z)>3.3)c='T'
   else if(lower<=0?z>3.1:y-S[1]>2&&upper> -2)c='B'
   else if(s>0&&s<3&&z>1.8&&lower<=0)c='Q'
   put(x,y,c)
  }
 }
 return {...pose,rows:rows.map(a=>a.join('')),rest}
}
return {render,solve,sample,presets,track}
})()
