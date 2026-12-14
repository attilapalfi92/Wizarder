// Offline packed relief for the seven hosts. Run node Tools/Husk.cjs from the project root.
// RG encodes the slope of a torn surface. B stores discoloration and A the raised fibres.
const fs=require("node:fs")
const size=1024, pixels=size*size
let state=48713
function random(){
  state=(Math.imul(1664525,state)+1013904223)>>>0
  return state/4294967296
}
const noise=Float32Array.from({length:pixels},()=>2*random()-1)
const clamp=x=>Math.max(0,Math.min(1,x))
const mix=(a,b,t)=>a+(b-a)*t
function tile(u,v,x,y=x){
  const fx=u*x, fy=v*y, i=Math.floor(fx),j=Math.floor(fy)
  const a=(fx-i)**2*(3-2*(fx-i)),b=(fy-j)**2*(3-2*(fy-j))
  const p=i&(x-1), q=(i+1)&(x-1), r=(j&(y-1))*size,s=((j+1)&(y-1))*size
  return mix(mix(noise[p+r],noise[q+r],a),mix(noise[p+s],noise[q+s],a),b)
}
// Warp the cell boundaries so cracks branch and fade into mottling.
function split(u,v){
  let a=4,b=4
  u*=16;v*=16
  const x=Math.floor(u),y=Math.floor(v)
  for(let i=x-1;i<=x+1;i++)for(let j=y-1;j<=y+1;j++){
    const k=(i&15)+(j&15)*size
    const d=(i+.5+.42*noise[k]-u)**2+(j+.5+.42*noise[k+16]-v)**2
    if(d<a){b=a;a=d}else if(d<b)b=d
  }
  return clamp(1-(Math.sqrt(b)-Math.sqrt(a))*14)
}
const h=new Float32Array(pixels)
const out=Buffer.alloc(18+4*pixels)
out[2]=2;out.writeUInt16LE(size,12);out.writeUInt16LE(size,14);out[16]=32;out[17]=8
for(let j=0;j<size;j++)for(let i=0;i<size;i++){
  const u=i/size,v=j/size, k=i+j*size
  const a=u+.034*tile(u,v,8)+.009*tile(u,v,32)+.002*tile(u,v,128)
  const b=v+.03*tile(u+.5,v,8)+.009*tile(u+.5,v,32)+.002*tile(v,u,128)
  const rind=tile(a,b,8)*.53+tile(a,b,16)*.47+tile(a,b,32)*.38+tile(a,b,64)*.29+tile(a,b,128)*.21
  const fibre=tile(a,b,128,16)*.58+tile(a,b,256,32)*.45+tile(a,b,512,64)*.25
  const crack=split(a,b)*clamp(.56+1.4*tile(b,a,8)+.5*rind)
  const pore=tile(u,v,256)*.48+tile(u,v,512)*.28+noise[k]*.22
  h[k]=rind*.85+.38*fibre-.77*crack+.25*pore
  out[18+4*k]=Math.round(255*clamp(.51+rind*.46+fibre*.12+.15*pore-.59*crack))
  out[21+4*k]=Math.round(255*clamp(.51+.46*fibre+.34*pore-.22*crack))
}
for(let j=0;j<size;j++)for(let i=0;i<size;i++){
  const k=i+j*size
  const dx=h[j*size+((i+1)&1023)]-h[j*size+((i-1)&1023)]
  const dy=h[(k+size)&(pixels-1)]-h[(k-size)&(pixels-1)]
  out[20+4*k]=Math.round(255*clamp(.5-.72*dx))
  out[19+4*k]=Math.round(255*clamp(.5-.72*dy))
}
fs.writeFileSync("Assets/Resources/Library/Husk.tga",out)
