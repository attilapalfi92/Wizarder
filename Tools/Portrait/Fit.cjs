// Run from the project root with Node after Bake.ps1 has decoded the inputs.
const fs=require('fs')
const {PI,section,ear,neck}=require('./Sculpt.cjs')
const {angle,uv,earUV,bake}=require('./Atlas.cjs')
const folder='Assets/Resources/PortraitLocal/'
fs.mkdirSync(folder,{recursive:true})
const scale=.000222
const world=([x,y,z])=>[-x*scale*1.037,(2010-y)*scale,(z-156)*scale]
const norm=v=>{const d=Math.hypot(...v)||1;return v.map(x=>x/d)}
function surface(close){
    const vertices=[],indices=[]
    function grid(w,h,point,flip=false){
        const start=vertices.length
        for(let j=0;j<=h;j++)for(let i=0;i<=w;i++){
            const [p,coords]=point(i/w,j/h)
            vertices.push({p,coords,n:[0,0,0]})
            if(j===0||i===0)continue
            const d=vertices.length-1,a=d-w-2,b=a+1,c=d-1
            tri(a,b,c);tri(b,d,c)
        }
        function tri(i,j,k){
            if(flip)[j,k]=[k,j]
            const [a,b,c]=[i,j,k].map(m=>world(vertices[m].p))
            for(let r=0;r<3;r++){
                const u=(r+1)%3,v=(r+2)%3
                const n=(b[u]-a[u])*(c[v]-a[v])-(b[v]-a[v])*(c[u]-a[u])
                for(const m of [i,j,k])vertices[m].n[r]+=n
            }
            indices.push(i,k,j)
        }
        for(let j=0;j<=h;j++){
            const i=start+j*(w+1),a=vertices[i],b=vertices[i+w]
            a.n=b.n=a.n.map((v,k)=>v+b.n[k])
        }
    }
    // Refine across the lips, nostrils and eyes, coarser at the crown.
    const levels=[840]
    for(const [target,count] of [[862,5],[1290,40],[1360,12],[1465,30],[1550,13],[1694,38],[1848,33],[2040,24],[2105,14]]){
        const base=levels.at(-1),n=close?count:Math.ceil(count*.51)
        for(let i=1;i<=n;i++)levels.push(base+(target-base)*i/n)
    }
    const rows=levels.map(section)
    grid(close?238:116,levels.length-1,(u,v)=>{
        const t=2*u-1,j=Math.round(v*(levels.length-1))
        return [rows[j](angle(t)),uv(t,levels[j])]
    })
    for(const side of [-1,1])grid(close?56:32,close?29:14,(u,v)=>{
        const a=2*PI*u,r=1.32*v
        return [ear(side,r,a),earUV(side,Math.min(1.04,r)*Math.cos(a),Math.min(1.04,r)*Math.sin(a))]
    },side<0)
    grid(52,10,(u,v)=>[neck(v,(2*u-1)*PI),[(1040+u*988)/2048,1-(1680+356*v)/2048]])
    const data=Buffer.alloc(8+36*vertices.length+4*indices.length)
    data.writeInt32LE(vertices.length);data.writeInt32LE(indices.length,4)
    let off=8
    for(const {p,n,coords} of vertices){
        for(const v of [...world(p),...norm(n),...coords,0]){
            if(!Number.isFinite(v))throw Error('Invalid point '+p)
            off=data.writeFloatLE(v,off)
        }
    }
    for(const index of indices)off=data.writeInt32LE(index,off)
    const name=close?'Sitting':'Field'
    fs.writeFileSync(folder+name+'.wmesh',data)
    console.log(name,vertices.length,'verts',indices.length/3,'triangles')
}
surface(false);surface(true)
const groom=require('./Groom.cjs')
groom(folder,world,false);groom(folder,world,true)
bake(folder)
