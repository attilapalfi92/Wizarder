// Original mono contact sounds for positional playback. Rebuild with
// node Tools/Reactions.cjs. The game schedules delayed hits at damage time.
const fs=require('fs'), path=require('path')
const {PI,exp,sin,cos,sqrt,tanh,min,max,round,abs}=Math
const rate=32000,tau=2*PI,dir=path.join(__dirname,'..','Assets','Resources','Audio')
function render(name,seconds,play) {
  let seed=0
  for(const c of name)seed=(31*seed+c.charCodeAt(0))>>>0
  const random=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296)
  const range=(a,b)=>a+(b-a)*random()
  const wave=new Float32Array(round(rate*seconds))
  // A resonating body driven by turbulent air. Change the driving spectrum
  // over the envelope so a spray opens out and a vortex narrows.
  function gust(start,length,level,attack,decay,f0,f1,width=0.75,pulse=0) {
    let last=0,older=0
    for(let i=round(rate*start),t=0;i<wave.length&&t<length;i++,t+=1/rate){
      const u=t/length,f=f0*Math.pow(f1/f0,u),w=tau*f/rate
      const r=exp(-.5*w*width)
      const v=last*(2*r*cos(w))-older*(r*r)+(2*random()-1)*sin(w)*sqrt(2*(1-r*r))
      const amp=min(1,t/attack,(length-t)*45)*exp(-decay*u)
      wave[i]+=level*v*amp*(pulse?.72-.28*cos(t*tau*pulse):1)
      older=last;last=v
    }
  }
  // Short resonances in drops, splinters, displaced air and stone.
  function body(start,length,level,hz,end=hz,damping=5,attack=.002) {
    let phase=range(-.1,.1)
    for(let i=round(start*rate),t=0;i<wave.length&&t<length;i++,t+=1/rate){
      const u=t/length
      phase+=tau*(end+(hz-end)*exp(-u*6))/rate
      wave[i]+=level*sin(phase)*exp(-damping*u)*min(1,t/attack,(length-t)*51)
    }
  }
  function spray(count,span,base,magnitude,type) {
    for(let j=0;j<count;j++){
      const start=span*random()**1.52
      const hz=base*range(.48,1.79)
      const level=magnitude*range(.35,1)*exp(-start*2/span)
      if(type==='water'){
        body(start,range(.012,.11),level,hz,hz*1.72,6,.001)
      }else if(type==='ice'){
        const duration=range(.11,.56)
        for(const [ratio,mix] of [[1,1],[1.58,.31],[2.47,.13]])
          body(start,duration,level*mix,hz*ratio,hz*ratio*.997,6,.0015)
        gust(start,.043,level*.95,.0005,5,hz*1.4,hz*.58)
      }else{
        gust(start,range(.009,.074),level,.0006,6,hz,hz*.28)
        if(type==='stone')body(start,.104,level*.69,hz*.53,hz*.25,5)
      }
    }
  }
  play(gust,body,spray)
  // Short early reflections, a dark diffuse tail and DC removal.
  let low=0,late=0,peak=.01
  for(let i=0;i<wave.length;i++){
    const tap=k=>i>=k?wave[i-k]:0
    late+=.26*(.21*tap(877)-.17*tap(1741)+.14*tap(2819)+.08*tap(5233)-late)
    low+=.005*(wave[i]+late-low)
    wave[i]=(wave[i]+late-low)*min(1,i/23,(wave.length-i-1)/1600)
    peak=max(peak,abs(wave[i]))
  }
  const out=Buffer.alloc(44+2*wave.length)
  out.write('RIFF');out.writeUInt32LE(out.length-8,4);out.write('WAVEfmt ',8)
  out.writeUInt32LE(16,16);out.writeUInt16LE(1,20);out.writeUInt16LE(1,22)
  out.writeUInt32LE(rate,24);out.writeUInt32LE(rate*2,28);out.writeUInt16LE(2,32)
  out.writeUInt16LE(16,34);out.write('data',36);out.writeUInt32LE(out.length-44,40)
  for(let i=0;i<wave.length;i++)out.writeInt16LE(round(25300*tanh(1.37*wave[i]/peak)),44+i*2)
  const file=path.join(dir,name+'.wav')
  fs.writeFileSync(file,out)
  if(!fs.existsSync(file+'.meta')){
    const guid=require('crypto').createHash('sha256').update('Wizarder.Reactions.'+name).digest('hex').slice(0,32)
    const meta=fs.readFileSync(path.join(dir,'Rime.wav.meta'),'utf8')
    fs.writeFileSync(file+'.meta',meta.replace(/ +$/gm,'').replace(/guid: \w+/,'guid: '+guid))
  }
}

render('Scald',1.09,(gust,body,spray)=>{
  body(0,.24,.55,199,65)
  gust(0,.54,1,.007,5,380,73)
  gust(.015,.32,.52,.021,3,1300,5100,1.21)
  gust(.044,.95,.34,.094,3.7,3900,970,1.12)
  spray(140,.52,530,.113,'water')
})
render('Whiteout',1.38,(gust,body,spray)=>{
  gust(0,.18,.92,.002,5,1820,300)
  body(.009,.27,.37,156,58)
  gust(.012,.84,.44,.09,3,210,610,.85)
  gust(.07,1.02,.24,.16,3.4,990,308,.43)
  spray(47,.68,1350,.135,'ice')
})
render('Undertow',.61,(gust,body,spray)=>{
  gust(0,.46,.82,.041,3.6,443,95,.88)
  gust(.018,.41,.58,.069,4.2,1000,220,.96)
  body(.006,.42,.49,116,45,4,.03)
  spray(86,.29,309,.17,'water')
})
render('Firestorm',.84,(gust,body,spray)=>{
  gust(0,.57,.95,.025,3.8,297,74,.78,4)
  gust(.008,.64,.43,.05,3.8,380,1180,1.36)
  body(.005,.42,.54,139,49,4.2,.014)
  spray(121,.48,2250,.58,'fire')
})
render('RedStar',.59,(gust,body,spray)=>{
  gust(0,.53,.81,.438,.23,161,680,.39)
  gust(0,.5,.52,.34,.46,1120,198,1.18)
  body(0,.514,.46,45,116,.43,.46)
  body(.018,.52,.26,334,172,.49,.398)
  spray(71,.28,1270,.4,'fire')
})
render('RedStarBurst',1.65,(gust,body,spray)=>{
  body(0,.8,.78,141,35,6.1,.006)
  gust(0,.21,.68,.002,5,1640,193)
  gust(.003,1.09,1.26,.013,5.2,155,60,1.1)
  gust(.017,1.42,.73,.027,5.1,320,88,.81)
  spray(191,.74,2850,.65,'fire')
})
render('Upheaval',.72,(gust,body)=>{
  body(0,.56,.42,181,59,5.3,.006)
  gust(0,.6,.84,.012,3,124,417,.94)
  gust(.08,.54,.34,.39,.35,3160,356,.67)
  gust(.04,.58,.51,.37,.5,410,81,.46)
  body(.15,.46,.15,86,202,2.1,.27)
})
render('UpheavalLand',1.29,(gust,body,spray)=>{
  body(.005,.54,.56,181,45)
  gust(0,.22,.92,.002,5,880,85,1.21)
  gust(.017,1.1,1.25,.014,5.4,157,56,1.2)
  spray(65,.61,488,.56,'stone')
})
render('Concord',1.85,(gust,body)=>{
  for(const [i,hz] of [110,165,220.25,328.8].entries()){
    const at=.037*i
    body(at,1.66,.39-i*.06,hz,hz,3.37,.032)
    body(at,1.4,.24-i*.039,hz*1.004,hz,4,.015)
    body(at,1,.093,hz*2.69,hz*2.688,5,.012)
  }
  gust(0,1.5,.11,.3,2.8,89,334,.45)
})
