const $=id=>document.getElementById(id)
const view=$('view'),ctx=view.getContext('2d'),native=$('native').getContext('2d')
const bitmap=native.createImageData(96,160)
const colors=Object.fromEntries([...sprite.chars].map((c,i)=>[c,[...sprite.pal.slice(3*i,3*i+3),i?255:0]]))
const labels=['站立','展开','平举','屈肘','上举','收手'],hands=['自然','张开','轻握']
let target=rig.presets[3],hand=hands[0],last=0,active=3,playing=false,start=0,raf,grab=null
function buttons(id,names,fn){
 names.forEach((name,i)=>{let b=document.createElement('button');b.textContent=name;b.onclick=()=>fn(i);$(id).append(b)})
}
function mark(id,i){[...$(id).children].forEach((b,k)=>{b.classList.toggle('on',k===i);b.setAttribute('aria-pressed',k===i)})}
function draw(){
 const hidden=$('hide').checked,bend=$('flip').checked?-1:1,z=+$('zoom').value
 const p=rig.render(target,{hand,last,bend,hidden})
 last=p.angle
 let n=0
 for(const row of p.rows)for(const c of row){bitmap.data.set(colors[c],n);n+=4}
 native.putImageData(bitmap,0,0)
 if(view.width!==96*z){view.width=96*z;view.height=160*z}
 ctx.clearRect(0,0,view.width,view.height);ctx.imageSmoothingEnabled=false
 ctx.drawImage(native.canvas,0,0,view.width,view.height)
 const xy=([x,y])=>[(x+16.5)*z,(y+24.5)*z]
 if($('bones').checked&&!hidden){
  ctx.strokeStyle='#097869';ctx.lineWidth=2;ctx.beginPath();ctx.moveTo(...xy(p.S));ctx.lineTo(...xy(p.E));ctx.lineTo(...xy(p.W));ctx.stroke()
  for(const point of [p.S,p.E,p.W]){
   ctx.beginPath();ctx.arc(...xy(point),point===p.W?7:4,0,Math.PI*2)
   ctx.fillStyle=point===p.W?'#00b295':'white';ctx.fill();ctx.stroke()
  }
 }
 const fmt=v=>v.map(x=>x.toFixed(1).padStart(5)).join(' , ')
 $('coords').textContent=['肩　'+fmt(p.S),'肘　'+fmt(p.E),'腕　'+fmt(p.W)].join('\n')
 $('status').textContent=hidden?'已隐藏右臂，显示胸侧与后发。':p.rest?'原位 · 使用 V1 验收像素':p.limited?'目标超出范围，已限制腕点。':'两段臂长各 13.2 像素 · 试算'
 $('clock').textContent=active<0&&!playing&&!seeking?'自由姿势':(+$('time').value/1000).toFixed(2)+' s'
 mark('poses',active);mark('hands',hands.indexOf(hand))
}
let seeking=true
function pause(){playing=false;cancelAnimationFrame(raf);$('play').textContent='▶ 抬手循环'}
function pose(i){
 pause();active=i;target=rig.presets[i];$('hide').checked=false;$('flip').checked=i===5
 seeking=false;$('time').value=[0,800,1150,1600,2450,0][i];if(!i)hand=hands[0];draw()
}
buttons('poses',labels,pose);buttons('hands',hands,i=>{hand=hands[i];draw()})
$('reset').onclick=()=>pose(0)
$('bg').onclick=()=>{$('bg').textContent=$('stage').classList.toggle('dark')?'浅色背景':'深色背景'}
for(const id of ['zoom','bones','hide','flip'])$(id).onchange=draw
function seek(t){seeking=true;active=-1;$('hide').checked=$('flip').checked=false;target=rig.sample(t);$('time').value=t;draw()}
$('time').oninput=()=>{pause();seek(+$('time').value)}
function tick(now){if(playing){seek((now-start)%5000);raf=requestAnimationFrame(tick)}}
$('play').onclick=()=>{if(playing)return pause();playing=true;start=performance.now()-Number($('time').value);$('play').textContent='Ⅱ 暂停';raf=requestAnimationFrame(tick)}
function drag(e){
 if(grab!==e.pointerId)return
 const b=view.getBoundingClientRect()
 target=[(e.clientX-b.left)*96/b.width-16.5,(e.clientY-b.top)*160/b.height-24.5]
 active=-1;seeking=false;draw()
}
view.onpointerdown=e=>{pause();$('hide').checked=false;grab=e.pointerId;view.setPointerCapture(grab);drag(e)}
view.onpointermove=drag
view.onlostpointercapture=()=>grab=null
$('save').onclick=()=>{
 pause()
 const data={version:1,target,hand,last,flip:$('flip').checked}
 const link=document.createElement('a')
 link.href=URL.createObjectURL(new Blob([JSON.stringify(data)],{type:'application/json'}));link.download='arm_pose.json';link.click();setTimeout(()=>URL.revokeObjectURL(link.href),1000)
}
$('load').onchange=async e=>{
 const file=e.target.files[0];if(!file)return
 try{
  const d=JSON.parse(await file.text())
  if(d.version!==1||!Array.isArray(d.target)||d.target.length!==2||!d.target.every(Number.isFinite)||!hands.includes(d.hand)||!Number.isFinite(d.last)||typeof d.flip!=='boolean')throw Error()
  pause();target=d.target;hand=d.hand;last=d.last;$('flip').checked=d.flip;$('hide').checked=false;active=-1;seeking=false;draw()
 }catch{$('status').textContent='姿势文件无效，请选择本实验保存的 JSON。'}
 e.target.value=''
}
draw()
document.body.dataset.ready='yes'
