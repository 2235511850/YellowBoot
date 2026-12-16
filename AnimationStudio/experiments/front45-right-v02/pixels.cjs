/* Node 24, run here. V1 indexed PNG subset only. */
const fs=require('node:fs'),z=require('node:zlib'),B=Buffer,assert=require('node:assert/strict')
const chars='.123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz_-'
function read(path){
 const f=fs.readFileSync(path),p=f.indexOf('IDAT'),w=f.readUInt32BE(16),h=f.readUInt32BE(20)
 assert.equal(f[25],3)
 const raw=z.inflateSync(f.subarray(p+4,p+4+f.readUInt32BE(p-4)))
 assert.equal(raw.length,(w+1)*h)
 const rows=Array.from({length:h},(_,y)=>{let i=y*(w+1);assert.equal(raw[i],0);return [...raw.subarray(i+1,i+w+1)].map(v=>chars[v]).join('')})
 return {rows,pal:f.subarray(41,233),alpha:f.subarray(f.indexOf('tRNS')+4,p-8)}
}
const master=n=>read('../../references/masters/'+n+'.png')
const {pal}=master('front')
function int(n){let b=B.alloc(4);b.writeUInt32BE(n);return b}
function chunk(tag,data){let d=B.concat([B.from(tag),data]);return B.concat([int(data.length),d,int(z.crc32(d))])}
function png(rows){
 let w=rows[0].length,raw=rows.flatMap(r=>{assert.equal(r.length,w);return [0,...[...r].map(c=>{assert(chars.includes(c));return chars.indexOf(c)})]})
 return B.concat([B.from('89504e470d0a1a0a','hex'),chunk('IHDR',B.concat([int(w),int(rows.length),B.from([8,3,0,0,0])])),chunk('PLTE',pal),chunk('tRNS',B.from([0])),chunk('IDAT',z.deflateSync(B.from(raw))),chunk('IEND',B.alloc(0))])
}
module.exports={read,master,pal,png,chars}
