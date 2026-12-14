// Original mono Foley and encounter cues. Render once into Resources.
const fs=require('fs'), path=require('path'), crypto=require('crypto')
const folder=path.resolve(__dirname,'../Assets/Resources/Audio')
const rate=32000,{sin,exp,PI,min,max}=Math
const tone=(hz,t)=>sin(2*PI*hz*t)
let seed=781
const rand=()=>((seed=Math.imul(1664525,seed)+1013904223>>>0)/4294967296)*2-1
function render(name,len,voice) {
  const n=Math.round(len*rate), samples=new Float32Array(n), data=Buffer.alloc(44+n*2)
  let low=0,mid=0,peak=.01,dc=0
  for(let i=0;i<n;i++){
    const t=i/rate,w=rand()
    low+=.031*(w-low)
    mid+=.27*(w-mid)
    let s=voice(t,low,mid-low,w-mid)*min(1,t*350,(len-t)*12)
    dc+=.003*(s-dc)
    samples[i]=s-dc
    peak=max(peak,Math.abs(samples[i]))
  }
  data.write('RIFF');data.writeUInt32LE(36+n*2,4);data.write('WAVEfmt ',8)
  data.writeUInt32LE(16,16);data.writeUInt16LE(1,20);data.writeUInt16LE(1,22)
  data.writeUInt32LE(rate,24);data.writeUInt32LE(rate*2,28);data.writeUInt16LE(2,32);data.writeUInt16LE(16,34)
  data.write('data',36);data.writeUInt32LE(n*2,40)
  for(let i=0;i<n;i++)data.writeInt16LE(Math.round(24700*samples[i]/peak),44+i*2)
  const file=path.join(folder,name+'.wav')
  fs.writeFileSync(file,data)
  if(!fs.existsSync(file+'.meta')){
    let meta=fs.readFileSync(path.join(folder,'Rime.wav.meta'),'utf8')
    fs.writeFileSync(file+'.meta',meta.replace(/ +$/gm,'').replace(/guid: \w+/,'guid: '+crypto.randomBytes(16).toString('hex')))
  }
}
const knock=(t,hz)=>tone(hz,t+.014*(1-exp(-t*65)))*exp(-t*29)
render('StepSlate',.31,(t,l,m,h)=>knock(t,88)+.47*knock(t,175)+(.45*m+2*l)*exp(-t*16)+.19*h*exp(-Math.abs(t-.059)*65))
render('StepGrass',.37,(t,l,m,h)=>knock(t,62)*.46+(m+.31*h+l)*(exp(-t*14)+.5*exp(-Math.abs(t-.073)*24))*(.72+.28*tone(21,t)))
render('StaffTap',.29,(t,l,m,h)=>(.9*tone(479,t)+tone(1220,t)*.47+.39*h)*exp(-t*44)+knock(t,191))
render('WingAir',.54,(t,l,m,h)=>(3*l+.22*m+.028*h)*exp(-Math.pow((t-.23)*8,2))*(1+.12*tone(32,t)))
render('StoneBlow',.8,(t,l,m,h)=>knock(t,46)+(.4*m+3*l+.08*h)*exp(-t*6.4)+.35*tone(52,t)*exp(-t*8))
render('ChoirBell',3.5,(t,l,m)=>.14*m*exp(-t*38)+[83,165,198,333,435,582,823,1257].reduce((v,hz,i)=>
  v+(tone(hz,t)+.7*tone(hz+.48+i*.36,t))*exp(-t*(.78+i*.44))/(1+i*.43),0))
render('Throat',1.02,(t,l,m)=> {
  const p=t+.067*(1-exp(-t*5))+.0012*tone(16,t)+.003*tone(7,t)
  return (tone(69,p)+.58*tone(138,p)+.52*tone(202,p)+2*l+.16*m)*min(1,9*t)*exp(-t*3.4)*(1+.26*tone(28,t))
})
render('Lament',1.38,(t,l,m)=> {
  let p=t-.064*(1-exp(-t*3.6))+.0006*tone(5,t)
  return (tone(258,p)+.56*tone(261,p)+.28*tone(520,p)+.26*tone(385,p)+.46*l+.1*m)*min(1,t*4)*exp(-t*2.13)
})
render('Chitin',.74,(t,l,m,h)=> {
  const d=t%(.090+.011*t)
  return (knock(d,257)+.4*knock(d,1331)+.49*h*exp(-d*44)+m*exp(-d*21))*exp(-t*3)
})
