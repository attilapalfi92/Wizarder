// Usage: see LIBRARY.md. The head and its attachments share the same morph.
// All .target and .mhclo indices refer to the original numbering in MH.obj.
const fs=require('fs')
const read=name=>fs.readFileSync('Logs/Scans/'+name,'utf8').trim().split(/\r?\n/)
const numbers=line=>line.trim().split(/\s+/).map(Number)
const data=read('MH.obj')
const human=data.filter(l=>l.startsWith('v ')).map(l=>numbers(l.slice(2)))
for(const l of read('caucasian-male-young.target')){
  if(!/^\d/.test(l))continue
  const [id,...delta]=numbers(l)
  human[id]=human[id].map((v,k)=>v+delta[k])
}

function fit(name){
  const lines=read(name+'.mhclo'), scale=[1,1,1], points=[]
  for(const l of lines){
    if(!/^[xyz]_scale /.test(l))continue
    const k='xyz'.indexOf(l[0]), [a,b,d]=numbers(l.slice(8))
    scale[k]=Math.abs(human[a][k]-human[b][k])/d
  }
  for(const l of lines.slice(lines.findIndex(l=>l.startsWith('verts '))+1)){
    if(!/^\s*\d/.test(l))break
    const values=numbers(l)
    if(values.length===1)points.push(human[values[0]])
    else if(values.length===9)points.push(scale.map((s,k)=>
      values.slice(0,3).reduce((v,index,i)=>v+values[i+3]*human[index][k],values[6+k]*s)))
    else throw Error('Unknown proxy record in '+name)
  }
  return points
}

function pack(name,input,src,head=false){
  let keep=!head
  const uvs=[], vertices=[], indices=[], map=new Map()
  const points=src.map(([x,y,z])=>[x*.104,(y-6.945)*.104,(z-.749)*.105])
  if(head)for(const p of points){
    // Tuck the neck into the standing collar without cutting away the jaw.
    const w=Math.min(1,Math.max(0,(.012-p[1])*27))
    p[0]*=1-w*.51
    p[2]=p[2]*(1-w*.51)-.007*w
    const radius=Math.hypot(p[0],p[2]+.033)
    const limit=.055+Math.max(0,p[1]+.013)*1.97
    if(radius>limit){
      p[0]*=limit/radius
      p[2]=(p[2]+.033)*limit/radius-.033
    }
  }
  // Sweep the fringe off the eyes while leaving the nape fitted.
  if(name==='Chestnut')for(const p of points){
    const w=Math.min(1,Math.max(0,(.211-p[1])/.086))*Math.min(1,Math.max(0,(p[2]-.012)/.054))
    p[1]+=w*(.021+.004*Math.sin(p[0]*136))
    p[0]-=w*.004
  }
  const normals=points.map(()=>[0,0,0])
  function vertex(token){
    if(!map.has(token)){
      const [p,t]=token.split('/').map(n=>+n-1)
      if(!points[p]||!uvs[t])throw Error(name+' missing '+token)
      map.set(token,vertices.length);vertices.push({p,t})
    }
    return map.get(token)
  }
  for(const line of input){
    if(line.startsWith('vt '))uvs.push(numbers(line.slice(3)))
    if(head&&line.startsWith('g '))keep=line.trim()==='g body'
    if(!keep||!line.startsWith('f '))continue
    const tokens=line.trim().split(/\s+/).slice(1)
    if(head&&tokens.some(t=>src[parseInt(t)-1][1]<6.33))continue
    const face=tokens.map(vertex)
    for(let j=2;j<face.length;j++){
      const tri=[face[0],face[j-1],face[j]]
      const ids=tri.map(i=>vertices[i].p)
      const [a,b,c]=ids.map(id=>points[id])
      for(let k=0;k<3;k++){
        const u=(k+1)%3,v=(k+2)%3
        const n=(b[u]-a[u])*(c[v]-a[v])-(b[v]-a[v])*(c[u]-a[u])
        for(const id of ids)normals[id][k]+=n
      }
      indices.push(tri[0],tri[2],tri[1])
    }
  }
  if(!indices.length)throw Error(name+' is empty')
  const out=Buffer.alloc(8+36*vertices.length+4*indices.length)
  out.writeInt32LE(vertices.length);out.writeInt32LE(indices.length,4)
  let offset=8
  for(const {p,t} of vertices){
    const n=normals[p],mag=Math.hypot(...n)||1
    for(const v of [...points[p],...n.map(x=>x/mag),...uvs[t].slice(0,2),0]){
      if(!Number.isFinite(v))throw Error(name+' bad vertex')
      offset=out.writeFloatLE(v,offset)
    }
  }
  for(const index of indices)offset=out.writeInt32LE(index,offset)
  fs.writeFileSync(output(name)+name+'.wmesh',out)
  console.log(name,indices.length/3,'triangles')
}
function output(name){return name.startsWith('Chestnut')?'Tools/HeadSources/':'Assets/Resources/Library/'}
pack('Human',data,human,true)
for(const [source,name] of [['short03','Chestnut'],['eyebrow002','Brows'],['high-poly','Eyes']])
  pack(name,read(source+'.obj'),fit(source))
for(const [source,name] of [['young_lightskinned_male_diffuse','Complexion'],['short03_diffuse','ChestnutHair'],['eyebrow002','BrowHair'],['brown_eye','BrownEyes']])
  fs.copyFileSync('Logs/Scans/'+source+'.png',output(name)+name+'.png')
