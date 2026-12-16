const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict'),{execFileSync}=require('node:child_process')
process.chdir(path.resolve(__dirname,'..'))
const read=f=>fs.readFileSync(f),hash=f=>crypto.createHash('sha256').update(read(f)).digest('hex')
const baseline=JSON.parse(read('docs/baseline.json'))
for(const [file,h] of Object.entries(baseline))assert.equal(hash(file),h,file)
const base='legacy/accepted/',data=JSON.parse(read(base+'manifest.json')),ids=Object.keys(data.actions)
let count=0
function checkPNG(f,w,h){
 const b=read(f)
 assert.equal(b.toString('ascii',1,4),'PNG',f)
 assert.equal(b.readUInt32BE(16),w,f);assert.equal(b.readUInt32BE(20),h,f)
}
function match(f){assert.equal(hash(base+f),hash('../src/assets/'+f),f)}
if(!process.argv.includes('--archive-only'))match('manifest.json')
for(const [id,a] of Object.entries(data.actions)){
 let n=a.ms.length;count+=n
 assert.equal(a.anchors.length,n);assert.equal(a.frames.length,n)
 assert.equal(a.total,a.ms.reduce((x,y)=>x+y,0))
 assert(a.ms.every(t=>t>0))
 checkPNG(base+a.sheet,96*n,160)
 if(!process.argv.includes('--archive-only'))match(a.sheet)
 for(const f of a.frames)checkPNG(base+f,96,160)
}
assert.equal(ids.length,38);assert.equal(count,388)
console.log('V1 archive OK',ids.length,count,Object.keys(baseline).length)
if(process.argv.includes('--rebuild')){
 const tmp=fs.mkdtempSync(path.join(require('node:os').tmpdir(),'YellowBoot-'))
 console.log('Temporary copies:',tmp)
 const done=new Set(),seen=new Set()
 for(const line of read(base+'清单.csv').toString().trim().split(/\r?\n/).slice(1)){
  let [id,,dir,stem]=line.split(',')
  if(id==='pout'){dir='Pout';stem='angry'}
  const cwd=path.join(tmp,dir)
  if(!done.has(dir)){
   fs.cpSync('legacy/generators/'+dir,cwd,{recursive:true})
   for(const f of fs.readdirSync(cwd))if(f.endsWith('.png'))fs.renameSync(path.join(cwd,f),path.join(cwd,f+'.copy'))
   for(const f of ['left','right','hug3','ledge','ledge-background']){
    const dest=path.join(cwd,f+'.png')
    if(fs.existsSync(dest+'.copy'))fs.copyFileSync(dest+'.copy',dest)
   }
   execFileSync(process.execPath,[dir==='Motion3'?'make.cjs':'build.cjs'],{cwd,stdio:'pipe'})
   done.add(dir)
  }
  assert.equal(hash(path.join(cwd,stem+'.png')),hash(base+data.actions[id].sheet),id)
  seen.add(id)
 }
 assert.equal(seen.size,38);console.log('Rebuilt sheets OK',seen.size)
 if(path.dirname(tmp)===path.resolve(require('node:os').tmpdir())&&path.basename(tmp).startsWith('YellowBoot-'))fs.rmSync(tmp,{recursive:true})
}
