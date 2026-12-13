// Extract just the head and neck from the CC0 MakeHuman body group.
// Input: https://raw.githubusercontent.com/makehumancommunity/makehuman/master/makehuman/data/3dobjs/base.obj
const fs=require('fs'), lines=fs.readFileSync('Logs/Scans/MH.obj','utf8').split(/\r?\n/)
const pos=[],verts=[],tris=[],index=new Map()
let body=false
function vertex(i){
 if(index.has(i))return index.get(i)
 let [x,y,z]=pos[i]
 const n=verts.length
 verts.push([.113*x,.106*(y-6.1),.111*(z-.58),0,0,0,0,0,0])
 index.set(i,n)
 return n
}
for(const line of lines){
 const [op,...a]=line.trim().split(/\s+/)
 if(op==='v')pos.push(a.map(Number))
 if(op==='g')body=a[0]==='body'
 if(!body||op!=='f')continue
 const f=a.map(t=>parseInt(t)-1)
 if(f.some(i=>pos[i][1]<5.55))continue
 const ids=f.map(vertex)
 for(let i=2;i<ids.length;i++){
   const face=[ids[0],ids[i-1],ids[i]]
   const [a,b,c]=face.map(j=>verts[j])
   for(let k=0;k<3;k++){
     const u=(k+1)%3,v=(k+2)%3
     const normal=(b[u]-a[u])*(c[v]-a[v])-(b[v]-a[v])*(c[u]-a[u])
     for(const p of [a,b,c])p[k+3]+=normal
   }
   tris.push(face[0],face[2],face[1])
 }
}
if(verts.length<2000)throw Error('MakeHuman head group not found')
let buffer=Buffer.alloc(8+36*verts.length+4*tris.length)
buffer.writeInt32LE(verts.length);buffer.writeInt32LE(tris.length,4)
let off=8
for(const p of verts){
 let len=Math.hypot(...p.slice(3,6))||1
 for(let j=0;j<9;j++)off=buffer.writeFloatLE(j>=3&&j<6?p[j]/len:p[j],off)
}
for(const i of tris)off=buffer.writeInt32LE(i,off)
fs.writeFileSync('Assets/Resources/Library/Human.wmesh',buffer)
console.log(verts.length,'vertices',tris.length/3,'triangles')
