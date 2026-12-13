// Pack the selected Poly Haven glTF meshes from Logs/Scans for RelicImporter.
// Inputs are the original 2k glTF, bin and diffuse maps. See LandscapeCredits.txt.
const fs=require('fs'), root='Logs/Scans/', dest='Assets/Resources/Relics/'
function pack(id,name,nodes,texture=id){
 const asset=JSON.parse(fs.readFileSync(root+id+'.gltf'))
 const bin=fs.readFileSync(root+asset.buffers[0].uri)
 function read(i){
   const a=asset.accessors[i],v=asset.bufferViews[a.bufferView]
   const Type={5126:Float32Array,5125:Uint32Array,5123:Uint16Array,5121:Uint8Array}[a.componentType]
   if(v.byteStride)throw Error('unexpected stride')
   return new Type(bin.buffer,bin.byteOffset+(v.byteOffset||0)+(a.byteOffset||0),a.count*({SCALAR:1,VEC2:2,VEC3:3}[a.type]))
 }
 const verts=[],tri=[]
 for(const j of nodes){
   const n=asset.nodes[j], [x,y,z,w]=n.rotation||[0,0,0,1]
   const rotate=([a,b,c])=>{
     const u=2*(y*c-z*b),v=2*(z*a-x*c),r=2*(x*b-y*a)
     return [a+w*u+y*r-z*v,b+w*v+z*u-x*r,c+w*r+x*v-y*u]
   }
   for(const prim of asset.meshes[n.mesh].primitives){
     const {POSITION,NORMAL,TEXCOORD_0}=prim.attributes
     const p=read(POSITION),normal=read(NORMAL),uv=read(TEXCOORD_0),idx=read(prim.indices),base=verts.length
     for(let i=0;i<p.length;i+=3){
       const at=rotate(Array.from(p.subarray(i,i+3),(e,k)=>e*(n.scale?.[k]??1))).map((e,k)=>e+(n.translation?.[k]??0))
       verts.push([...at,...rotate(normal.subarray(i,i+3)),uv[i/3*2],1-uv[i/3*2+1],0])
     }
     for(let i=0;i<idx.length;i+=3)tri.push(base+idx[i],base+idx[i+2],base+idx[i+1])
   }
 }
 const center=[0,1,2].map(k=>{
   const a=verts.map(v=>v[k])
   return k===1?Math.min(...a):(Math.max(...a)+Math.min(...a))/2
 })
 const out=Buffer.alloc(8+verts.length*36+tri.length*4)
 out.writeUInt32LE(verts.length);out.writeUInt32LE(tri.length,4)
 let off=8
 for(const v of verts) v.forEach((x,k)=>{off=out.writeFloatLE(x-(center[k]||0),off)})
 for(const i of tri) off=out.writeUInt32LE(i,off)
 fs.writeFileSync(dest+name+'.wmesh',out)
 fs.copyFileSync(root+texture+'_diff_2k.jpg',dest+name+'Color.jpg')
 console.log(name,tri.length/3,Math.max(...verts.map(v=>v[1]))-center[1])
}
pack('wooden_crate_01','Coffer',[0,1,2])
pack('wooden_bucket_02','Pail',[0,1,2])
pack('wooden_ladder','Ladder',[0,1])
pack('rock_moss_set_01','Crag',[3])
pack('rock_09','Shale',[0])
pack('dead_tree_trunk','Log',[0])
pack('tree_stump_01','Stump',[0])
pack('flower_gazania','Marigold',[5])


pack('wooden_barrels_01','Cask',[0],'wooden_barrels_01_barrel01')
