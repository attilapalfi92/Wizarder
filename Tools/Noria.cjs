// Render the two short positional voices of the Jade Wells waterwheel.
// One catch per ten degrees. The wheel supplies the timing in play.
const fs=require('fs'),path=require('path'),crypto=require('crypto')
const folder=path.resolve(__dirname,'../Assets/Resources/Audio')
const {PI,sin,cos,exp,sqrt,min,max,round,abs}=Math
const rate=32000,tau=2*PI
let state=90386
const sample=()=>(state=(Math.imul(state,1664525)+1013904223)>>>0)/4294967296
const noise=()=>sample()*2-1
const tone=(hz,t)=>sin(tau*hz*t)
const hump=x=>exp(-x*x)

// A tapped beam has a handful of wide, slightly detuned resonances.
function modes(partials) {
  const filters=partials.map(([f,width,gain])=>{
    const angle=tau*f/rate,r=exp(-PI*width/rate)
    const a=2*r*cos(angle),b=r*r,drive=gain*sin(angle)*sqrt(2*(1-b))
    let x=0,y=0
    return input=>{const out=a*x-b*y+input*drive;y=x;x=out;return out}
  })
  return v=>filters.reduce((sum,filter)=>sum+filter(v),0)
}
function render(name,length,paint) {
  const count=round(rate*length),wave=new Float32Array(count)
  function voice(at,duration,timbre) {
    let bass=0,mid=0
    const n=round(duration*rate),j=round(at*rate)
    for(let i=0;i<n && j+i<count;i++){
      const u=noise(),t=i/rate
      bass+=.029*(u-bass);mid+=.27*(u-mid)
      wave[j+i]+=timbre(t,bass,mid-bass,u-mid)*min(1,t*730,(duration-t)*51)
    }
  }
  paint(voice)
  let mean=0,peak=.01,energy=0
  for(let i=0;i<count;i++){
    mean+=.004*(wave[i]-mean);wave[i]-=mean
    peak=max(peak,abs(wave[i]));energy+=wave[i]*wave[i]
  }
  const data=Buffer.alloc(44+2*count)
  data.write('RIFF');data.writeUInt32LE(36+count*2,4);data.write('WAVEfmt ',8)
  data.writeUInt32LE(16,16);data.writeUInt16LE(1,20);data.writeUInt16LE(1,22)
  data.writeUInt32LE(rate,24);data.writeUInt32LE(rate*2,28);data.writeUInt16LE(2,32)
  data.writeUInt16LE(16,34);data.write('data',36);data.writeUInt32LE(count*2,40)
  for(let i=0;i<count;i++)data.writeInt16LE(round(wave[i]*23500/peak),44+2*i)
  const file=path.join(folder,name+'.wav')
  fs.writeFileSync(file,data)
  if(!fs.existsSync(file+'.meta')){
    const header=fs.readFileSync(path.join(folder,'Splash.wav.meta'),'utf8')
    fs.writeFileSync(file+'.meta',header.replace(/guid: \w+/,'guid: '+crypto.randomBytes(16).toString('hex')))
  }
  console.log(name,count,'samples, crest factor',(peak/sqrt(energy/count)).toFixed(2))
}

render('NoriaBearing',.94,voice=>{
  const oak=modes([[86,17,.63],[133,26,.54],[182,19,.43],[304,53,.26],[479,91,.12]])
  voice(0,.89,(t,l,m,h)=>{
    const load=.73*hump((t-.214)*7.8)+.39*hump((t-.43)*6.8)
    const rub=oak(m+.24*h+.42*l)*(.51+.18*tone(9,t)+.16*tone(16,t))
    return (rub+.43*l+.076*m)*load*.79
  })
  // Fibres in the axle bind briefly as a brimming cup changes sides.
  for(let k=0,at=.052;k<16;k++,at+=.012+sample()*.016){
    const f=98+sample()*35+16*sin(k*.19),gain=(.144+.18*sample())*hump((at-.217)*6)
    voice(at,.17,(t,l,m)=>gain*(tone(f,t)+.22*tone(1.93*f,t)+.51*m)*exp(-59*t))
  }
  const knock=modes([[94,17,.92],[169,21,.69],[281,30,.31],[460,43,.29],[964,81,.12]])
  voice(.197,.31,(t,l,m,h)=>1.19*knock((m+h*.31)*exp(-93*t))+.33*tone(77,t)*exp(-37*t))
  for(const [at,gain] of [[.234,1],[.265,.28]]){
    voice(at,.51,(t,l,m,h)=>gain*(.19*h*exp(-177*t)+.24*tone(394,t)*exp(-23*t)+
      .16*tone(714.6,t)*exp(-15*t)+.12*tone(1173,t)*exp(-27*t)+.045*tone(1810,t)*exp(-11*t)))
  }
})

render('NoriaCup',.83,voice=>{
  const eddy=modes([[174,113,.35],[308,218,.37],[528,270,.28],[956,435,.22],[1748,861,.19]])
  voice(0,.77,(t,l,m,h)=>{
    const wake=1.28*hump((t-.087)*17)+.61*hump((t-.213)*8.1)+.29*hump((t-.412)*6)
    return (eddy(m*.49+.08*h)+.08*h+.49*l)*wake*(.92+.12*tone(23,t))
  })
  // The short rising bubble tones break up the sheet of noise.
  for(let i=0;i<122;i++){
    const onset=.016+.683*sample()**1.82
    const hz=213+sample()**2*1751,arc=.7+sample()*4.77
    const amplitude=(.038+.27*sample())*exp(-onset*2.12)
    voice(onset,.132,(t,l,m)=>amplitude*(tone(hz,t+arc*t*t)+m)*exp(-92*t))
  }
})
