// Tapered ribbons on the same loft as the fitted skin. Positions, strand
// directions, pigment and stiffness are baked once, not walked each frame.
const fs=require('fs')
const {PI,section,step}=require('./Sculpt.cjs')
const {sin,cos,abs,max,min}=Math
const add=(a,b,t=1)=>[a[0]+b[0]*t,a[1]+b[1]*t,a[2]+b[2]*t]
const cross=(a,b)=>[a[1]*b[2]-b[1]*a[2],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]]
const unit=a=>{const inv=1/(Math.hypot(...a)||1);return a.map(x=>x*inv)}
const direction=(a,b)=>unit(add(a,b,-1))

function groom(folder,world,close){
    let seed=879411
    const rand=()=>(seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296
    const signed=()=>rand()*2-1
    const verts=[],indices=[]
    function fibre(steps,width,dye,fn){
        const path=[]
        for(let i=0;i<=steps;i++)path.push(fn(i/steps))
        for(let i=0;i<=steps;i++){
            const t=i/steps,axis=direction(path[min(i+1,steps)],path[max(0,i-1)])
            // Side, width and distance from the root for screen-filtered ribbons.
            const encoded=1+Math.floor(width*8)+.99*t
            const start=verts.length
            const tangent=[-axis[0],-axis[1],axis[2]]
            for(const s of [-1,1])
                verts.push([...world(add(path[i],unit(cross(axis,[.46,1,0])),s*.002)),...tangent,dye,encoded*s,0])
            if(i)indices.push(start-2,start-1,start,start,start-1,start+1)
        }
    }
    // Lift away from the actual surface. Tangents remain accurate even on
    // the return under the chin or where the forelock rolls over itself.
    function root(a,y,lift){
        y=max(842,min(2103,y))
        const at=section(y),p=at(a)
        const lateral=direction(at(a+.004),at(a-.004))
        const down=direction(section(y+1)(a),section(y-1)(a))
        return add(p,unit(cross(lateral,down)),lift)
    }
    // Sweep over the forehead from an off-centre part, then break into
    // waves behind the temples. Scatter fibres within the guide locks.
    for(let guide=0;guide<122;guide++){
        const side=guide%4===2?1:-1
        const part=rand(),bend=signed(),drift=signed()
        const start=.225+side*(part*.87)+.06*bend
        const span=(.98+rand()*.89)*(side===1?.77:1)
        const line=1049+36*part*part+13*bend
        const height=(74+115*rand())*(1-.32*part)
        const fall=rand()*59+12
        for(let j=0;j<(close?10:2);j++){
            const k=rand(),tip=span*(.84+.34*rand()),lift=5+k*19+23*(j===0?.74:0)
            const phase=signed(),shift=signed(),extra=signed()
            const pigment=rand()>.976?.83:rand()*.66
            fibre(close?18:9,(close?2.3:4.8)*(.53+rand()),pigment,t=>{
                const a=start+.048*shift+side*(tip*(t*t*.63+t*.37)+.047*sin(5*t+phase))
                const y=line+14*phase-(height+19*extra)*sin(3.45*t)+fall*t*t+
                    (9+5*drift)*sin(10*t+bend+phase*.3)
                return root(a,y,-8+(lift+4)*sin(2.57*t)+3*sin(11*t+phase))
            })
        }
    }
    // A continuous front wave rolls up, then across the part.
    for(let i=0;i<(close?740:90);i++){
        const k=rand(),m=rand(),r=signed(),phase=signed()
        const tilt=1.44+.64*rand(),drift=signed()*.09
        const y=1042-99*k+11*r
        fibre(close?21:10,(close?1.95:4.4)*(.62+rand()),rand()>.971?.85:.69*rand(),t=>{
            const a=.04+m*.56+drift+.202*sin(4.68*t+phase*.1)-tilt*t*t
            const height=89+46*phase
            const line=y-height*sin(2.94*t)+91*t*t+16*sin(11*t+2*m+phase)
            return root(a,line,-7+(28+r*9)*sin(2.73*t))
        })
    }
    // Overlapping, shorter comb lines at the back of the skull.
    for(let i=0;i<(close?1450:155);i++){
        const side=rand()>.5?1:-1,a=side*(.63+rand()*2.52),depth=rand()
        const y=848+depth*304,offset=signed(),tilt=rand()
        const fall=(95+rand()*158)*(1-depth*.45)
        fibre(close?10:7,(close?2.2:4.7)*(.56+rand()),rand()*.62,t=>
            root(a+side*(.16+.56*tilt)*t+.032*sin(8*t+offset),
                y+fall*t+15*sin(7*t+3*a),-6+(13+7*offset)*sin(2.8*t)))
    }
    // Small comb lines in the close-cropped fade.
    if(close)for(let i=0;i<1600;i++){
        const side=rand()>.5?1:-1,angle=1.21+rand()*1.93
        const y=1178+rand()*(angle>2.17?483:219),length=14+rand()*36
        const lean=side*(.036+.058*rand())
        fibre(3,.84+rand()*.56,rand()*.72,t=>
            root(side*angle+lean*t,y+length*t,-2+7*sin(t*2.6)))
    }
    // Individual wiry ends break up the outline below the cheeks and chin.
    for(let i=0;i<(close?2780:340);i++){
        const side=rand()>.5?1:-1,a=side*rand()*1.87,angle=abs(a)
        const start=angle<.22?1836:angle<.5?1872:1855-210*step(.5,1.56,angle)+58*step(1.68,1.97,angle)
        const end=2062-137*step(.25,1.98,angle)
        const y=start+(end-start)*rand(),length=24+rand()*70
        const lean=signed()*.09-.11*side*step(.3,1.45,angle)
        const phase=rand()*6.28,curl=1+rand()*3,fly=rand()
        const dye=1+(rand()>.957?.82+rand()*.156:rand()*.68)
        const extension=length*(.52+.45*rand())
        fibre(close?7:4,(close?1.45:3.45)*(.55+rand()),dye,t=>{
            const p=root(a+t*lean+.012*sin(5*t+phase),y+extension*t*.58,
                -6+sin(t*2.31)*(10+fly*8)+curl*sin(6*t+phase))
            p[1]=y+t*extension+curl*sin(5*t+phase)
            p[2]+=t*(6+curl*cos(10*t+phase))
            p[0]+=t*curl*sin(8*t+phase)
            return p
        })
    }
    if(close)for(const side of [-1,1]){
        for(let j=0;j<252;j++){
            const k=rand(),a=side*(.013+k*.44),y=1679+45*k+rand()*27
            const sideward=.025+.12*rand(),fall=rand()*26+19+16*k
            fibre(6,.81+rand(),1+rand()*.62,t=>root(a+side*t*sideward,
                y+fall*t,-3+8*sin(t*2.6)+sin(6*t)))
        }
        for(let j=0;j<158;j++){
            const k=rand(),a=side*(.16+.61*k),y=1363-9*k+signed()*13
            fibre(5,.94+rand(),rand()*.53,t=>root(a+side*t*.106,
                y-14*sin(t*2.6)+9*t*k,-3+8*sin(t*2.5)))
        }
    }
    const out=Buffer.alloc(8+36*verts.length+4*indices.length)
    out.writeInt32LE(verts.length);out.writeInt32LE(indices.length,4)
    let off=8
    for(const row of verts)for(const x of row){
        if(!Number.isFinite(x))throw Error('Nonfinite strand')
        off=out.writeFloatLE(x,off)
    }
    for(const i of indices)off=out.writeInt32LE(i,off)
    fs.writeFileSync(folder+(close?'Groom':'Crop')+'.wmesh',out)
    console.log(close?'Groom':'Crop',indices.length/3,'triangles')
}
module.exports=groom
