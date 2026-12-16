const $=id=>document.getElementById(id)
const view=$('view'),native=$('native').getContext('2d')
const bitmap=native.createImageData(96,160)
const colors=Object.fromEntries([...sprite.chars].map((c,i)=>[c,[...sprite.pal.slice(3*i,3*i+3),i?255:0]]))
const labels=['站立','展开','平举','屈肘','上举','收手'],hands=['自然','张开','轻握']
let target=rig.sample(600),hand=hands[0],last=0,active=-1,playing=false,start=0,raf,grab=null
function buttons(id,names,fn){
 names.forEach((name,i)=>{let b=document.createElement('button');b.textContent=name;b.onclick=()=>fn(i);$(id).append(b)})
}
function mark(id,i){[...$(id).children].forEach((b,k)=>{b.classList.toggle('on',k===i);b.setAttribute('aria-pressed',k===i)})}
let mode=3,slow=false,history=[]
const desc=['V01 固定肘向，追踪腕点。','自然摆臂按方向展开，忽略目标远近。收手或抓握请换用目标 IK。','肩部参与，优先让手腕到达目标，适合接触动作。','展开时手肘保持舒展，收近或抬高时逐步锁定腕点。']
buttons('modes',rig.modes,i=>{mode=i;draw()})
function draw(){
 const paired=$('pair').checked&&mode!==0
 $('ref').hidden=!paired
 mark('modes',mode);$('desc').textContent=desc[mode]
 const ms=Number($('time').value)
 const startMs=slow||ms<=800?400:Math.max(400,ms-400)
 const points=seeking?Array.from({length:41},(_,i)=>rig.sample(startMs+i*10)):history
 $('range').textContent=seeking?(ms<=800?'展开段轨迹':'最近 0.4 秒'):history.length?'拖动轨迹':''
 if(paired)panel(0,$('baseline'),$('refcap'))
 const p=panel(mode,view,$('caption'))
 last=p.angle
 $('angles').textContent='大臂 '+p.upper.toFixed(1)+'°　肘内角 '+p.elbow.toFixed(1)+'°'
 function panel(m,canvas,cap){
 const ctx=canvas.getContext('2d')
 const hidden=$('hide').checked,bend=$('flip').checked?-1:1,z=+$('zoom').value
 const p=rig.render(target,{hand,last,bend,hidden,mode:m})
 cap.textContent=rig.modes[m]+'　'+p.upper.toFixed(1)+'° / '+p.elbow.toFixed(1)+'°'
 let n=0
 for(const row of p.rows)for(const c of row){bitmap.data.set(colors[c],n);n+=4}
 native.putImageData(bitmap,0,0)
 if(canvas.width!==96*z){canvas.width=96*z;canvas.height=160*z}
 ctx.clearRect(0,0,canvas.width,canvas.height);ctx.imageSmoothingEnabled=false
 ctx.drawImage(native.canvas,0,0,canvas.width,canvas.height)
 const xy=([x,y])=>[(x+16.5)*z,(y+24.5)*z]
 if($('trail').checked&&!hidden&&points.length){
  const path=points.map(t=>rig.solve(t,last,bend,m))
  for(const [key,c] of [['E','#db762c'],['W','#058476']]){
   ctx.beginPath();ctx.strokeStyle=c;ctx.lineWidth=2
   for(const q of path)ctx.lineTo(...xy(q[key]))
   ctx.stroke()
  }
 }
 if($('bones').checked&&!hidden){
  ctx.save();ctx.strokeStyle='#9f5839';ctx.lineWidth=1.5;ctx.setLineDash([3,2]);ctx.beginPath();ctx.arc(...xy(target),10,0,Math.PI*2);ctx.stroke();ctx.restore()
  ctx.strokeStyle='#097869';ctx.lineWidth=2;ctx.beginPath();ctx.moveTo(...xy(p.S));ctx.lineTo(...xy(p.E));ctx.lineTo(...xy(p.W));ctx.stroke()
  for(const point of [p.S,p.E,p.W]){
   ctx.beginPath();ctx.arc(...xy(point),point===p.W?7:4,0,Math.PI*2)
   ctx.fillStyle=point===p.W?'#00b295':'white';ctx.fill();ctx.stroke()
  }
 }
 return p
 }
 const hidden=$('hide').checked
 const fmt=v=>v.map(x=>x.toFixed(1).padStart(5)).join(' , ')
 $('coords').textContent=['腕点偏差 '+p.error.toFixed(2)+' px','肩　'+fmt(p.S),'肘　'+fmt(p.E),'腕　'+fmt(p.W)].join('\n')
 $('status').textContent=hidden?'已隐藏右臂，显示胸侧与后发。':p.rest?'原位 · 使用 V1 验收像素':mode===1?'按方向控制，腕点可偏离。':p.limited?'已到达关节限制。':'两段臂长各 13.2 像素'
 $('clock').textContent=active<0&&!playing&&!seeking?'自由姿势':(+$('time').value/1000).toFixed(2)+' s'
 mark('poses',active);mark('hands',hands.indexOf(hand))
}
let seeking=true
function pause(){playing=false;slow=false;$('slow').textContent='▷ 慢放展开段';cancelAnimationFrame(raf);$('play').textContent='▶ 抬手循环'}
function pose(i){
 pause();history=[];active=i;target=rig.presets[i];$('hide').checked=false;$('flip').checked=i===5
 seeking=false;$('time').value=[0,800,1150,1600,2450,0][i];if(!i)hand=hands[0];draw()
}
buttons('poses',labels,pose);buttons('hands',hands,i=>{hand=hands[i];draw()})
$('reset').onclick=()=>pose(0)
$('bg').onclick=()=>{$('bg').textContent=$('stage').classList.toggle('dark')?'浅色背景':'深色背景'}
for(const id of ['zoom','bones','hide','flip','trail','pair'])$(id).onchange=draw
function seek(t){seeking=true;active=-1;$('hide').checked=$('flip').checked=false;target=rig.sample(t);$('time').value=t;draw()}
$('time').oninput=()=>{pause();seek(+$('time').value)}
function tick(now){if(playing){seek(slow?800-Math.abs(400-((now-start)/4)%800):(now-start)%5000);raf=requestAnimationFrame(tick)}}
$('play').onclick=()=>{if(playing&&!slow)return pause();pause();playing=true;start=performance.now()-Number($('time').value);$('play').textContent='Ⅱ 暂停';raf=requestAnimationFrame(tick)}
$('slow').onclick=()=>{if(slow)return pause();pause();slow=playing=true;start=performance.now();$('slow').textContent='Ⅱ 暂停慢放';raf=requestAnimationFrame(tick)}
function drag(e){
 if(grab!==e.pointerId)return
 const b=view.getBoundingClientRect()
 target=[(e.clientX-b.left)*96/b.width-16.5,(e.clientY-b.top)*160/b.height-24.5]
 history.push(target);if(history.length>90)history.shift();active=-1;seeking=false;draw()
}
view.onpointerdown=e=>{pause();$('hide').checked=false;history=[];grab=e.pointerId;view.setPointerCapture(grab);drag(e)}
view.onpointermove=drag
view.onlostpointercapture=()=>grab=null
$('save').onclick=()=>{
 pause()
 const data={version:2,mode,target,hand,last,flip:$('flip').checked}
 const link=document.createElement('a')
 link.href=URL.createObjectURL(new Blob([JSON.stringify(data)],{type:'application/json'}));link.download='arm_pose_v02.json';link.click();setTimeout(()=>URL.revokeObjectURL(link.href),1000)
}
$('load').onchange=async e=>{
 const file=e.target.files[0];if(!file)return
 try{
  const d=JSON.parse(await file.text())
  if(!(d.version===1||d.version===2&&[0,1,2,3].includes(d.mode))||!Array.isArray(d.target)||d.target.length!==2||!d.target.every(Number.isFinite)||!hands.includes(d.hand)||!Number.isFinite(d.last)||typeof d.flip!=='boolean')throw Error()
  pause();history=[];mode=d.version===1?0:d.mode;target=d.target;hand=d.hand;last=d.last;$('flip').checked=d.flip;$('hide').checked=false;active=-1;seeking=false;draw()
 }catch{$('status').textContent='姿势文件无效，请选择本实验保存的 JSON。'}
 e.target.value=''
}
draw()
document.body.dataset.ready='yes'
