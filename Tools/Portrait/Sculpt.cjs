// Portrait loft. Units are pixels of the frontal study, y runs down,
// depth increases towards the camera. Frame and neck joint are in Fit.
const {PI,sin,cos,pow,sqrt,exp,abs,min,max}=Math
const sat=x=>max(0,min(1,x))
function step(a,b,x){const t=sat((x-a)/(b-a));return t*t*(3-2*t)}
const sq=x=>x*x, bell=(x,w)=>exp(-sq(x/w))

// Hermite through measured sections with zero slope at local extrema.
function spline(rows){
    const slopes=rows.map((p,i)=>p.map((v,k)=>{
        const l=rows[i-1],r=rows[i+1]
        const a=l?(v-l[k])/(p[0]-l[0]):0,b=r?(r[k]-v)/(r[0]-p[0]):0
        return !l?b:!r?a:a*b<=0?0:2*a*b/(a+b)
    }))
    return t=>{
        let i=0
        while(i<rows.length-2 && t>rows[i+1][0])++i
        const a=rows[i],b=rows[i+1],d=b[0]-a[0],f=sat((t-a[0])/d)
        return a.map((v,k)=>v+(b[k]-v)*f*f*(3-2*f)+f*(1-f)*d*((1-f)*slopes[i][k]-f*slopes[i+1][k]))
    }
}

// Height, half-width, depth of temple, front plane, occiput, lateral drift.
// The low return under the jaw and the neck overlap inside the beard.
const skull=spline([
    [840,0,151,151,151,-28],[854,96,139,300,-42,-31],
    [888,192,117,462,-157,-38],[930,268,103,538,-240,-35],
    [982,343,100,601,-308,-24],[1035,384,106,601,-360,-14],
    [1090,380,112,546,-391,-11],[1140,363,112,519,-401,-14],
    [1210,348,94,534,-408,-19],[1260,337,80,544,-412,-11],
    [1320,331,69,548,-411,0],[1355,328,68,535,-407,1],
    [1380,326,71,510,-402,1],[1414,329,74,495,-395,0],
    [1454,334,78,497,-389,0],[1502,337,82,503,-377,0],
    [1550,336,81,501,-363,0],[1610,331,80,497,-336,0],
    [1665,327,80,499,-314,0],[1720,323,83,522,-289,0],
    [1770,320,96,511,-266,0],[1830,319,110,508,-214,0],
    [1880,312,129,510,-139,0],[1920,301,147,531,-69,0],
    [1970,268,164,546,1,0],[2015,227,204,545,66,0],
    [2055,174,266,532,127,0],[2080,139,324,508,201,0],
    [2098,80,368,456,288,0],[2105,0,382,382,382,0]
])
// Height, bridge projection, falloff, ala and tip. Keep the breaks at
// the radix, supratip and columella independent of the cheek profile.
const nose=spline([
    [1300,0,65,0,0],[1360,12,58,0,0],[1395,31,51,0,0],
    [1430,49,48,0,0],[1490,70,49,0,0],[1540,90,51,12,0],
    [1580,107,54,40,10],[1609,109,59,64,35],[1626,99,58,64,39],
    [1640,91,54,56,42],[1654,82,44,30,29],[1666,63,32,14,10],
    [1681,22,21,0,0],[1694,0,22,0,0]
])
function relief(x,y,bridge){
    const mid=x+3+5*bell(y-1600,100),u=abs(x),a=abs(mid),e=u-157
    const eye=y-1414+.064*e+(x>0?2:-1),lid=eye+.0041*sq(e)
    const orb=bell(e,84)*bell(eye,49)
    let z= -22*orb + 25*bell(e,54)*bell(eye,31)
    z-=11*bell(e+65,28)*bell(eye-7,18)
    z+=5*bell(e,66)*bell(lid+17,11)-4*bell(e,71)*bell(lid+30,8)
    z+=6*bell(e,64)*bell(eye-23+.0036*sq(e),10)
    z+=7*bell(e-17,90)*bell(eye+53+.063*e,30)
    z+=13*bell(u-206,86)*bell(y-1493,69)-16*bell(u-232,85)*bell(y-1668,104)
    const [,height,width,wing,tip]=bridge
    z+=height*bell(mid,width)+tip*bell(mid,45)
    z+=wing*bell(a-69,31)-26*bell(a-61,23)*bell(y-1654+(a-61)*.25,10)
    z-=6*bell(a-102,14)*bell(y-1621,43)
    z-=9*bell(a-111-(y-1650)*.49,19)*bell(y-1705,82)
    z+=30*bell(x,136)*bell(y-1727,52)+8*bell(a-19,12)*bell(y-1705,31)
    const mouth=y-1776+9*step(0,129,u)-3*bell(x,21)
    z+=bell(x,109)*(19*bell(mouth+27,19)-11*bell(mouth,6)+37*bell(mouth-26,21))
    z-=13*bell(u-126,24)*bell(mouth-1,21)+16*bell(x,85)*bell(y-1846,22)
    z+=20*bell(u-164,40)*bell(y-1762,68)-11*bell(x,31)*bell(y-1743,18)
    return z
}
function section(y){
    const [,w,temple,front,rear,drift]=skull(y),bridge=nose(y)
    return a=>{
        const s=sin(a),c=cos(a),u=abs(s)
        const wave=step(1260,1060,y)*step(841,980,y)
        const lock=wave*(8*sin(y*.034+5*a)+5*sin(y*.061+9*a))
        const x=drift+s*(w+lock+28*step(1050,1270,y)*step(2050,1650,y))
        let z=temple+(c>0?(front-temple)*pow(c,.86):(temple-rear)*c)
        if(c>0){
            z+=step(0,.48,c)*relief(x,y,bridge)
            z+=step(1215,1080,y)*step(846,935,y)*step(0,.5,c)*
                (lock+18*sin(a*3+.67+(y-915)*.014)+11*sin(a*7+.016*y))
            z-=step(1955,1820,y)*step(1520,1640,y)*26*bell(u-.7,.17)
        }
        // Break the lower silhouette into small clumps rather than a hard rim.
        const tuft=step(1820,2050,y)*step(2105,2082,y)*step(0,220,z)
        const chin=3.1*sin(15*a+.027*y)+2.2*sin(41*a-.039*y)
        return [x+s*tuft*chin,y+tuft*chin,z+c*tuft*chin]
    }
}

// Concha, rim and lobe. The rear edge projects away from the skull.
function ear(side,r,a){
    const ca=cos(a),sa=sin(a),radius=r-.48*step(.94,1.31,r),h=radius*ca,v=radius*sa
    const y=1498+v*164, z=-49+109*h+v*27+v*v*17
    const rim=bell(r-.83,.115)
    const x=389-18*h-18*v-21*v*v+15*rim-15*bell(h-.06,.46)*bell(v+.01,.42)
        +13*bell(h-.33,.15)*bell(v-.09,.19)+13*bell(h+.31,.16)*bell(v+.18,.46)-120*step(.87,1.33,r)
    return [side*x,y,z]
}
function neck(t,a){
    const width=255+74*t+12*cos(2*a+1.7*t)+12*bell(abs(a)-1.56+.88*t,.26)
    return [width*sin(a),1620+t*900,-12-75*t+cos(a)*(279+53*t)+14*bell(a,.27)*bell(t-.55,.1)]
}
module.exports={PI,step,sq,sat,bell,spline,section,ear,neck}
