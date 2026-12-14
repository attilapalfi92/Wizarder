// Bake view-dependent samples into a single light-neutral wrap. Only the
// fitted atlas reaches the player. The reference plates remain local.
const fs=require('fs')
const {PI,step,sq,sat,bell,spline,section,ear}=require('./Sculpt.cjs')
const {abs,min,max,sin,cos,round,exp,sqrt}=Math
const refs=[]
for(let i=2;i<=7;i++){
    const bytes=fs.readFileSync('Logs/PortraitCache/'+i+'.bgr')
    if(bytes.length!==1920*2560*3)throw Error('Run Bake.ps1 with full-resolution plates')
    refs[i]=bytes
}
function sample(which,x,y){
    const data=refs[which],i=min(1918,max(0,x|0)),j=min(2558,max(0,y|0))
    const dx=sat(x-i),dy=sat(y-j),p=3*(i+1920*j)
    const get=k=>(1-dy)*((1-dx)*data[p+k]+dx*data[p+k+3])+dy*((1-dx)*data[p+k+5760]+dx*data[p+k+5763])
    return [get(2),get(1),get(0)]
}
function mix(c,d,t){
    return [c[0]+(d[0]-c[0])*t,c[1]+(d[1]-c[1])*t,c[2]+(d[2]-c[2])*t]
}
function gain(c,r,g=r,b=r){return [r*c[0],g*c[1],b*c[2]]}
const value=c=>.26*c[0]+.63*c[1]+.11*c[2]
const dark=[26,22,24],skin=[196,143,121],chestnut=[71,45,35]
const bias=spline([[850,1040],[1190,1035],[1415,1034],[1600,1026],[1770,1036],[2105,1031]])
function frontal(x,y,z,axis){
    const d=(452-z),u=axis+x*(.994-d*.00035)+d*.141
    const v=y-(y-1450)*sat(d/430)*.096
    let c=sample(2,u,v)
    // Lift broad illumination imbalance, preserve beard and brow fibres.
    const high=step(198,249,value(c))
    c=gain(c,.955-.062*x/323-high*.08,.934-.055*x/323-high*.055,.915-.061*x/323-high*.047)
    if(y>1815 || y<1240){
        const alt=sample(7,1007+.943*x-.11*d,1388+(v-1414)*.903)
        c=mix(c,gain(alt,1.1,1.065,1.02),.23*max(step(1830,2000,y),step(1150,995,y)))
    }
    return c
}

// Side plates have different pitch, distance and exposure. Register the
// temple, sideburn, cheek and underside separately from frontal features.
function temple(x,y,z,earOnly=false){
    const right=x>0,depth=abs(x)
    let u=right?1127-z*1.375:785+z*1.246
    let v=right?1660+(y-1414)*1.44-.268*(440-z):1320+(y-1414)*1.208-.147*(445-z)
    if(earOnly){
        u=right?1239-(z+48)*1.21:679+(z+48)*1.15
        v=right?1666+(y-1494)*1.41:1424+(y-1494)*1.17
    }else{
        // Keep the opposite eye and ear from doubling on the cheek.
        u=right?max(574,min(1585,u)):min(1254,max(403,u))
        if(y<1250)v+=step(1240,1035,y)*max(0,(right?1070:768)-v)
    }
    let c=sample(right?3:4,u,v)
    c=right?gain(c,.928,.878,.832):gain(c,1.052,1.016,.976)
    if(earOnly)return c
    // Use the lower obliques for the beard turned under the jaw.
    if(y>1580 && z>76){
        const oblique=right?sample(6,1377-z*1.16-.291*depth,1474+(y-1414)*1.2-.23*(z-100)):
            sample(5,716+z*.963+.131*depth,1544+(y-1414)*1.02-.246*(z-100))
        const weight=step(1580,1730,y)*step(2110,2010,y)*step(85,218,z)
        c=mix(c,gain(oblique,.974,.923,.89),.48*weight)
    }
    return c
}
function complexion([x,y,z],a,axis){
    const u=abs(a)
    let c=frontal(x,y,z,axis)
    const hair=step(1140,1035,y)
    const outer=step(.77+.17*hair,1.4+.11*hair,u)
    if(outer>0){
        let side=temple(x,y,z)
        const nape=step(2,2.91,u)
        const edge=step(1620,1820,y)*step(42,-166,z)
        side=mix(side,mix([49,37,33],gain(skin,.77),step(1630,1800,y)),max(edge,nape*.84))
        c=mix(c,side,outer)
    }
    // The crown and return under the chin are silhouettes in every plate.
    // Fade their samples into neighbouring hair instead of the room behind it.
    const top=step(1045,960,y)
    const back=step(1.15,1.6,u)*step(1370,1180,y)
    const jaw=step(1880,2020,y)*step(25,224,z)
    const shade=step(67,132,value(c))
    c=mix(c,dark,max(top,back)*(.18+.81*shade))
    c=mix(c,chestnut,jaw*(.1+.8*step(105,156,value(c))))
    return c
}
const size=2048,out=Buffer.alloc(18+size*size*3)
out[2]=2;out.writeUInt16LE(size,12);out.writeUInt16LE(size,14);out[16]=24;out[17]=32
function write(i,j,c){
    const p=18+3*(j*size+i)
    for(let k=0;k<3;k++)out[p+2-k]=min(255,max(0,round(c[k])))
}
// Spend most texels on the front. Keep a duplicated gutter at the nape.
const angle=t=>PI*t*(.55+.45*t*t)
const uv=(t,y)=>[(1024+t*1016)/size,1-(12+(y-840)*1.3)/size]
const earUV=(s,h,v)=>[((s===1?772:260)+220*h)/size,1-(1856+177*v)/size]
function bake(folder){
    const angles=Array.from({length:size},(_,i)=>angle(max(-1,min(1,(i+.5-1024)/1016))))
    for(let j=0;j<1672;j++){
        const y=840+(j+.5-12)/1.3,at=section(y),axis=bias(y)[1]
        for(let i=0;i<size;i++){
            const a=angles[i]
            write(i,j,complexion(at(a),a,axis))
        }
    }
    for(let j=1672;j<size;j++)for(let i=0;i<size;i++){
        const s=i<512?-1:1,h=(i+.5-(s===1?772:260))/220,v=(j+.5-1856)/177
        const p=ear(s,min(1,sqrt(sq(h)+sq(v))),Math.atan2(v,h))
        const c=i<1024?temple(...p,true):gain(skin,.65+.15*(j-1672)/376)
        write(i,j,c)
    }
    fs.writeFileSync(folder+'Pigment.tga',out)
}
module.exports={angle,uv,earUV,bake}
