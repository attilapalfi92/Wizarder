// Render the spell voices offline. Mono 32 kHz. Only the short wind and hold beds loop.
// Render a little extra on each bed, then overlap the ends before quantizing.
const fs=require('fs'),path=require('path'),dir=path.resolve(__dirname,'../Assets/Resources/Audio')
const {PI,exp,sin,cos,sqrt,tanh,abs,pow,min,max,round}=Math, rate=32000
let seed=795
const random=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/2147483648)-1
function print(name,seconds,notes,loop=false){
  const n=round(seconds*rate),lap=loop?rate*.25:0,a=new Float32Array(n+lap)
  function sound(start,duration,freq,end,gain,attack,fall,color=0,vibrato=0){
    let phase=random()*PI,k=0,body=0,air=0,dc=0
    const inc=2*PI/rate
    for(let i=round(start*rate);i<a.length&&k<duration;i++,k+=1/rate){
      const t=k/duration,r=random()
      body+=min(.92,freq*inc)*(r-body)
      air+=min(.93,end*inc)*(r-air)
      let f=freq+(end-freq)*(1-exp(-5*t))
      phase+=inc*f*(1+vibrato*sin(29*k)+.04*vibrato*body)
      const v=color===0?sin(phase):color===1?body-air:color===2?(body+.28*air)*sin(phase):body
      dc+=.004*(v-dc)
      a[i]+=(v-dc)*gain*min(1,k/attack,(duration-k)*11)*exp(-fall*t)
    }
  }
  const spray=(start,count,span,pitch,gain,bubbles=false)=>{
    for(let j=0;j<count;j++){
      let at=start+span*(random()+1)*.5,h=pitch*pow(2,random()*1.37)
      sound(at,.016+.06*(random()+1),h,bubbles?h*2.7:h*.45,gain*(1+.67*random()),.001,6,bubbles?0:2)
    }
  }
  notes(sound,spray)
  if(loop){
    for(let i=0;i<lap;i++)a[i]=a[n+i]*cos(PI*i/(2*lap))+a[i]*sin(PI*i/(2*lap))
  }else for(let i=1253;i<n;i++){
    a[i]+=.21*a[i-1253]
    if(i>3849)a[i]+=.17*a[i-3849]
  }
  const b=Buffer.alloc(44+2*n)
  b.write('RIFF');b.writeUInt32LE(36+2*n,4);b.write('WAVEfmt ',8);b.writeUInt32LE(16,16)
  b.writeUInt16LE(1,20);b.writeUInt16LE(1,22);b.writeUInt32LE(rate,24);b.writeUInt32LE(2*rate,28)
  b.writeUInt16LE(2,32);b.writeUInt16LE(16,34);b.write('data',36);b.writeUInt32LE(2*n,40)
  let peak=.01
  for(let i=0;i<n;i++)peak=max(peak,abs(a[i]))
  for(let i=0;i<n;i++)b.writeInt16LE(round(28500*tanh(1.47*a[i]/peak)*(loop?1:min(1,i/16,(n-i)/1800))),44+2*i)
  let file=path.join(dir,'Art'+name+'.wav')
  fs.writeFileSync(file,b)
  if(!fs.existsSync(file+'.meta')){
    let guid=require('crypto').createHash('md5').update('Wizarder.Art.'+name).digest('hex')
    fs.writeFileSync(file+'.meta',fs.readFileSync(path.join(dir,'Rime.wav.meta'),'utf8').replace(/ +$/gm,'').replace(/guid: \w+/,'guid: '+guid))
  }
}
print('Gather',2.4,s=>{
  for(const hz of [69,70,103.5,207,276.5])s(0,3,hz,hz,45/hz,.29,0,0,.008)
  s(0,3,700,54,1.8,.1,0,1)
},true)
print('Wildfire',2.9,(s,p)=>{
  s(0,2.6,122,34,.77,.046,5);s(0,2.9,130,33,7,.12,3,3)
  s(.04,2,1120,80,1.4,.16,4,1);p(.03,330,1.88,1940,.36)
})
print('Jet',1.39,(s,p)=>{
  s(0,.58,260,54,1.1,.01,6);s(0,1.38,3700,250,1.3,.04,4,1)
  s(0,.99,260,49,6,.07,4,3);p(.018,380,.8,584,.17,true)
})
print('Shear',1.42,s=>{
  for(const t of [0,.087,.19]){
    s(t,.53,970,175,2,.042,5,1);s(t,.68,431,55,.31,.057,4,0,.09)
  }
  s(.02,1.36,132,67,5,.08,4,3)
})
print('Funnel',3.6,s=>{
  s(0,4.4,260,40,6,.1,0,3);s(0,4.4,523,55,1.4,.1,0,1)
  for(let j=0;j<11;j++)s(j*.35,.7,1152,78,1.4,.21,2,1)
},true)
print('Horizon',2.72,s=>{
  for(let j=0;j<6;j++)s(j*.055,2.4,122+j*46,36+j*2,1/(j+1),.045,3,0,.04)
  s(0,1.77,1600,31,2,.017,6,2);s(0,2.6,74,39,4,.14,2,3)
})
print('Crush',1.84,s=>{
  s(0,.56,65,230,.51,.46,0,0,.04);s(0,.53,1204,88,2,.44,0,1)
  s(.51,.84,161,31,1.15,.009,5);s(.51,1.31,290,83,7,.009,5,3)
})
print('Blade',.94,s=>{
  s(0,.39,2300,87,2.7,.124,2,1);s(.061,.25,207,69,.58,.056,4)
  for(const hz of [613,922,1263,1976])s(.097,.78,hz,hz*.99,175/hz,.002,4)
})
print('Floe',1.61,(s,p)=>{
  for(let i=0;i<8;i++){
    let t=i*.113;s(t,.65,162,72,.53,.006,6);s(t,.33,510,55,3,.012,5,3)
    p(t,14,.14,1820,.18,true)
  }
})
print('Echo',2.03,s=>{
  for(let i=0;i<3;i++)for(const hz of [93,187,275,393,592,798,1295])
    s(i*.213,1.4,hz,hz+.13*hz*i,90/hz/(i+1),.009,4)
  s(0,.39,3470,73,2,.005,8,1)
})
print('Reverse',1.53,s=>{
  s(0,.46,37,206,.77,.103,1);s(0,.62,611,40,3,.29,2,1)
  s(.43,.57,272,42,.87,.004,5);s(.43,1.04,212,56,5,.012,4,3)
})
print('Magma',2.1,(s,p)=>{
  for(let i=0;i<5;i++){
    const t=i*.18;s(t,.73,126-8*i,40,.85,.036,4);s(t,1.2,210,40,5,.034,5,3)
    p(t,47,.65,1010,.37)
  }
})
print('Moths',1.44,(s,p)=>{
  for(let i=0;i<12;i++){
    const t=i*.08;s(t,.22,890,76,2.2,.041,3,1);s(t,.41,95+i*8,61,.22,.036,5)
  }
  p(0,170,1.21,2120,.31)
})
print('Bell',2.8,(s,p)=>{
  for(let h of [66,88,133,202,268])s(0,2.64,h*.68,h,46/h,.144,2.1,0,.02)
  s(0,2.06,280,55,5,.35,3,3);p(0,410,1.94,262,.12,true)
})
// Quick repeats leave room for the next attack. The higher bands are
// transient air and spray, with the pitch centre in the low register.
print('Spring',.8,(s,p)=>{
  s(0,.38,243,57,1.4,.019,6);s(.01,.56,807,121,2.6,.021,4,1)
  s(.045,.54,172,42,3.4,.052,4,3);p(.012,129,.27,411,.11,true)
})
print('Lance',.82,(s,p)=>{
  s(0,.53,120,44,.9,.019,6);s(.017,.39,2130,96,1.31,.012,5,1)
  s(.031,.65,352,37,5,.023,4,3);p(.03,94,.48,1122,.23)
})
print('Razor',.76,s=>{
  for(let i=0;i<2;i++){
    let t=i*.051
    s(t,.37,2380,265,2.1,.073,4,1);s(t,.49,408,70,.29,.074,3,0,.07)
  }
  s(.06,.4,210,51,6,.044,5,3)
})
print('Orbit',.94,s=>{
  for(let i=0;i<5;i++)s(i*.022,.64,91+27*i,52+2*i,.84/(1+i*.21),.028,4,0,.045)
  s(0,.54,750,74,2,.018,5,2);s(.02,.72,177,33,4,.082,4,3)
})
print('Rain',2.38,(s,p)=>{
  s(0,2.35,1370,303,2,.27,1.4,1);s(0,2.32,142,62,7,.72,2.2,3)
  for(let i=0;i<5;i++){
    let t=.18+i*.36
    s(t,.68,1040,134,1.42,.07,4,1);p(t+.08,84,.36,566,.14,true)
  }
})
print('Brand',1.12,(s,p)=>{
  for(let h of [83,123,167,250])s(.02,.9,h*1.7,h,47/h,.013,4)
  s(0,.76,2461,187,1.72,.017,6,1);p(.015,136,.83,1600,.24)
})
print('Thunder',2.04,s=>{
  s(0,.57,119,35,1.7,.014,4);s(.03,.98,2431,71,3,.027,6,1)
  for(let i=0;i<7;i++)s(.03+i*.16,1.13,242-19*i,39,8/(1+i*.23),.063,4,3)
})
print('Meteor',3.56,(s,p)=>{
  s(0,1.08,56,155,1.44,.89,.31,0,.062);s(0,1.22,409,2417,2.51,.86,1,1)
  for(let i=0;i<8;i++)s(.9+.048*i,2.61,271-i*19,34,8/(1+i*.37),.012+i*.02,3.4,3)
  s(.895,1.5,182,31,2.26,.008,5);s(.91,1.11,2791,73,3.26,.019,6,1)
  p(.9,246,1.47,882,.46)
})
