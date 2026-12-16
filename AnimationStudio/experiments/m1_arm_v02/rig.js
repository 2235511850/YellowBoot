// 先加载 V01 的 data.js 和 rig.js。沿用相同画布、母版、目标和时长。
globalThis.originalRig=globalThis.rig
globalThis.rig=(()=>{
const legacy=globalThis.originalRig
const {front,body,markers}=sprite
const [sx,sy]=markers.historical_shoulder
const {sample,presets,track}=legacy
const len=Math.hypot,L=len(11,24)/2,rad=Math.PI/180
const clamp=(x,a,b)=>Math.min(b,Math.max(a,x))
const smooth=(a,b,x)=>{let t=clamp((x-a)/(b-a),0,1);return t*t*(3-2*t)}
const modes=['V01 原始 IK','A 自然 FK','B 目标 IK','C 混合']
const aim=(p,q)=>Math.atan2(q[1]-p[1],q[0]-p[0])
const advance=(p,a,r)=>[p[0]+r*Math.cos(a),p[1]+r*Math.sin(a)]
function describe(p,t,weight){
 const {S,E,W}=p
 const upper=Math.atan2(E[0]-S[0],E[1]-S[1])/rad
 const elbow=Math.acos(clamp(Math.cos(aim(E,S)-aim(E,W)),-1,1))/rad
 return {...p,upper,elbow,weight,error:len(W[0]-t[0],W[1]-t[1])}
}
function solve(target,last=0,bend=1,mode=3){
 if(mode===0)return describe(legacy.solve(target,last,bend),target,1)
 const [x,y]=target
 const lift=smooth(61,36,y)
 const side=smooth(56,70,x)
 const pivot=[sx+.45*side,sy-3*lift]
 const d=len(x-pivot[0],y-pivot[1])
 const angle=d<1?last:aim(pivot,target)
 // FK：只用指向决定抬臂幅度，近肩的目标距离不强迫肘关节折叠。
 const elevation=Math.acos(clamp(Math.sin(angle),-1,1))/rad
 const relax=(6*smooth(24.6,61,elevation)+8*smooth(80,121,elevation))*rad
 // IK：在低位用有限的肩带位移补偿直线目标沿弦内收的距离。
 const slack=Math.max(0,2*L*Math.cos(relax)-d)
 const travel=(slack<3.3?slack*(1-(slack/3.3)**2/3):2.2)*(1-smooth(65,95,elevation))*smooth(10,22,d)
 const ik=Math.acos(clamp((d+travel)/(2*L),7/(2*L),1))
 // 混合：外展优先舒展，主动收近或抬高时逐渐锁定腕点。
 const proximity=1-smooth(19,24,d)
 const weight=mode===1?0:mode===2?1:Math.max(proximity,.18+.82*smooth(68,103,elevation))
 const S=advance(pivot,angle,-travel*weight)
 const half=bend*(relax+(ik-relax)*weight)
 const E=advance(S,angle+half,L),W=advance(E,angle-half,L)
 return describe({S,E,W,angle,limited:d+travel>2*L||d+travel<7},target,weight)
}
function render(target,options={}){
 const {mode=3,hand='自然',hidden=false,last=0,bend=1}=options
 if(mode===0)return describe(legacy.render(target,options),target,1)
 const pose=solve(target,last,bend,mode),{S,E,W}=pose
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
  const flex=clamp((173-pose.elbow)/65,0,1)
  const low=1-clamp((Math.abs(pose.upper)-25)/36,0,1)
  for(let y=26;y<=98;y++)for(let x=10;x<=78;x++){
   const dx=x-S[0],dy=y-S[1],ex=x-E[0],ey=y-E[1]
   const t=clamp(dx*a+dy*b,0,bone),s=ex*u+ey*v,z=cross(ex,ey)
   const upper=len(dx-a*t,dy-b*t)-(5.7-.065*t)
   const lower=Math.max(len(ex-u*Math.max(0,s),ey-v*Math.max(0,s))-(4.9+.065*Math.max(0,s)),s-bone)
   const blend=2.6*flex*Math.max(0,1-len(ex,ey)/10)
   const round=blend>0?Math.max(0,blend-Math.abs(upper-lower))**2/(4*blend):0
   if(Math.min(upper,lower)<=round)mask.set(y*128+x,{x,y,s,z,lower,upper})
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
   if(edge(mask,k))c=join&&!cuff?'F':coat&&x<=50&&y>69?(low>.35?'5':'T'):'U'
   else if(cuff)c=s<10.8?'T':s>12?'B':'F'
   else if(flex>.25&&s>0&&s<3&&z*bend< -2.8&&upper<0)c='T'
   else if(lower<=0?z>3.1:y-S[1]>2&&upper> -2)c='B'
   else if(flex>.2&&s>0&&s<2&&z*bend< -1.5&&lower<=0)c='Q'
   put(x,y,c)
  }
 }
 return {...pose,rows:rows.map(a=>a.join('')),rest}
}
return {render,solve,sample,presets,track,modes}
})()
