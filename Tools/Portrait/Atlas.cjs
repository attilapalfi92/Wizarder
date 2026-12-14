// Bake view-dependent samples into a single light-neutral wrap. Only the
// fitted atlas reaches the player. The reference plates remain local.
const fs=require('fs')
const {PI,step,sq,sat,bell,spline,section,ear}=require('./Sculpt.cjs')
const {abs,min,max,sin,cos,round,exp,sqrt}=Math
const refs=[]
const plateSize=1920*2560*3
const plates=fs.readFileSync(0)
if(plates.length!==6*plateSize)throw Error('Run Bake.ps1 with six full-resolution plates')
for(let i=2;i<=7;i++)refs[i]=plates.subarray((i-2)*plateSize,(i-1)*plateSize)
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
// Reconstruct the unseen nape with clipped fibres. Noise is stationary
// in the atlas so filtering follows the surface at every camera distance.
let seed=177
function grain(){
    seed=(Math.imul(seed,1664525)+1013904223)>>>0
    return seed/4294967296-.5
}
function throat(y,a){
    const n=Math.abs(a)
    const rim=step(1.28,2.1,n)
    const line=1665+23*cos(n*4)+8*cos(n*13)+5*cos(y*.18)
    const cut=step(line+107,line-109,y)*rim
    const short=.92+.43*grain()+.12*sin(a*389+.068*y+.91*sin(a*45+y*.01))
    const shadow=1-.46*step(1910,1760,y)*step(1.79,.6,n)-.10*step(2150,1860,y)*step(1.25,2.4,n)
    const tendon=1+.047*bell(n-1.12+(y-1935)*.001,.16)-.068*bell(n-1.35+(y-1935)*.001,.18)
    const flesh=gain(skin,(.95+.056*grain())*shadow*tendon)
    return mix(flesh,gain([61,45,39],short),cut)
}
function complexion([x,y,z],a,axis){
    const u=abs(a)
    let c=frontal(x,y,z,axis)
    const hair=step(1140,1035,y)
    const outer=step(.77+.17*hair,1.4+.11*hair,u)
    if(outer>0){
        let side=temple(x,y,z)
        const nape=step(1.95,2.51,u)
        const auricle=step(145,55,z)*step(-268,-187,z)*step(1225,1340,y)*step(1770,1690,y)
        const trim=step(140,0,z)*step(1570,1750,y)
        const clipped=gain([57,42,37],1+.52*grain()+.14*sin(487*a+.16*y+.2*cos(18*a+.123*y)))
        const behind=mix(clipped,throat(y,a),step(1480,1610,y))
        side=mix(side,behind,max(auricle,nape,trim))
        side=mix(side,gain(skin,.87+.08*grain()),step(185,50,z)*step(-79,0,z)*step(1278,1426,y)*step(1712,1630,y))
        c=mix(c,side,outer)
    }
    // The crown and return under the chin are silhouettes in every plate.
    // Fade their samples into neighbouring hair instead of the room behind it.
    const top=step(1058,988,y)
    const back=step(.85,1.45,u)*step(1295,1115,y)
    const jaw=step(1880,2020,y)*step(25,224,z)
    const shade=step(67,132,value(c))
    const tint=step(.15,.97,u)*step(1210,1085,y)
    c=mix(c,dark,max(top,back,tint)*(.31+.69*shade))
    c=mix(c,gain(dark,.98+.32*grain()),step(1.9,2.65,u)*step(1430,1100,y))
    if(y>1520)c=mix(c,throat(y,a),step(123,-75,z)*step(1570,1710,y))
    c=mix(c,chestnut,jaw*(.1+.8*step(105,156,value(c))))
    const fade=step(1.18,1.69,u)*step(1770,1500,y)*step(991,1170,y)
    const flicker=sin(a*391+y*.19+sin(a*32+.021*y))*.15+grain()*.56
    c=gain(c,1+fade*flicker)
    const cap=step(1250,1080,y)*step(.53,1.47,u)+step(985,914,y)
    c=mix(c,gain(dark,.78+.19*grain()),min(1,cap)*step(41,85,value(c)))
    const beard=step(1770,1900,y)*step(-30,120,z)
    c=gain(c,1-.14*beard+.035*grain())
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
        let c=i<1024?temple(...p,true):throat(1620+(j-1680)*900/356,PI*((i-1040)/494-1))
        if(i<1024){
            const back=step(.94,1.021,sqrt(h*h+v*v))
            c=mix(c,gain([184,119,95],.93+.11*grain()+.08*v),back)
        }
        write(i,j,c)
    }
    fs.writeFileSync(folder+'Pigment.tga',out)
}
module.exports={angle,uv,earUV,bake}
