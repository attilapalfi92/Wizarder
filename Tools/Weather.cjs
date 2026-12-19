// Original location sound and Foley for the Marches. Run with Node from
// any directory. The longer stereo tracks use an equal-power loop overlap.
const fs=require('fs'), path=require('path'), crypto=require('crypto')
const {sin,cos,exp,abs,PI,min,max,round,sqrt}=Math
const root=path.resolve(__dirname,'../Assets/Resources/Audio')
const rate=24000,tau=PI*2
let seed=75264
const random=()=>(seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296
const between=(a,b)=>a+(b-a)*random()
const tone=(f,t)=>sin(f*tau*t)
const hump=x=>exp(-x*x)
// Damped resonances excited by the same stream of turbulent air. A wide
// cavity whuffs and a narrow gap whistles. Keep independent stereo states.
function resonance(hz,width){
  const angle=hz*tau/rate,r=exp(-PI*width/rate),drive=sin(angle)*sqrt(2*(1-r*r))
  const a=2*r*cos(angle),b=r*r
  let x=0,y=0
  return n=>{const out=a*x-b*y+drive*n;y=x;x=out;return out}
}
function air(bands){
  const ears=[0,1].map(()=>bands.map(([f,w])=>resonance(f,w)))
  return (noise,channel=0)=>{
    let sum=0
    for(let i=0;i<bands.length;i++)sum+=ears[channel][i](noise)*bands[i][2]
    return sum
  }
}
function render(id,seconds,loop,fill){
  const channels=loop?2:1, count=round(seconds*rate), overlap=loop?rate*2:0
  const pcm=Array.from({length:channels},()=>new Float32Array(count+overlap))
  const end=seconds+overlap/rate
  // Separate low pressure, leaves, fine impacts and hiss from shared noise.
  function layer(start,len,voice,pan=0,stereo=false){
    const offset=round(rate*start),size=round(rate*len)
    for(let c=0;c<(stereo?channels:1);c++){
      let bass=0,low=0,mid=0,treble=0
      for(let i=0;i<size&&offset+i<pcm[0].length;i++){
        const t=i/rate,n=2*random()-1
        bass+=.009*(n-bass)
        low+=.047*(n-low)
        mid+=.23*(n-mid)
        treble+=.67*(n-treble)
        const s=voice(t,bass,low-bass,mid-low,treble-mid,n-treble,c)*
          min(1,370*t,22*(len-t))
        if(stereo||channels===1)pcm[c][offset+i]+=s
        else{
          pcm[0][offset+i]+=sqrt(1-pan)*s
          pcm[1][offset+i]+=sqrt(1+pan)*s
        }
      }
    }
  }
  const drops=(start,length,gain,n)=>{
    for(let i=0;i<n;i++){
      const onset=between(0,length),f=between(246,1450),bend=between(.62,2.45)
      const amplitude=gain*between(.17,1)*exp(-onset/length)
      layer(start+onset,.13,(t,b,l,m)=>amplitude*(tone(f,t*(1+bend*t))+.83*m)*exp(-t*94),between(-.8,.8))
    }
  }
  fill(end,layer,drops)
  if(loop){
    for(const [lag,gain] of [[.113,.14],[.173,.094],[.341,.061]]){
      const gap=round(rate*lag)
      let a=0,b=0
      for(let i=gap;i<pcm[0].length;i++){
        a+=.33*(pcm[0][i-gap]-a)
        b+=.33*(pcm[1][i-gap]-b)
        pcm[0][i]+=gain*b
        pcm[1][i]+=gain*a
      }
    }
  }
  let peak=0,power=0
  for(const ch of pcm){
    let dc=0
    for(let i=0;i<ch.length;i++){dc+=.003*(ch[i]-dc);ch[i]-=dc}
    for(let i=0;i<overlap;i++){
      const a=PI*.5*i/overlap
      ch[i]=ch[i]*sin(a)+ch[count+i]*cos(a)
    }
    for(let i=0;i<count;i++){peak=max(peak,abs(ch[i]));power+=ch[i]*ch[i]}
  }
  const gain=min(.81/max(peak,1e-6),(loop?.119:.105)/sqrt(power/(channels*count)))
  const out=Buffer.alloc(44+2*count*channels)
  out.write('RIFF');out.writeUInt32LE(out.length-8,4);out.write('WAVEfmt ',8)
  out.writeUInt32LE(16,16);out.writeUInt16LE(1,20);out.writeUInt16LE(channels,22)
  out.writeUInt32LE(rate,24);out.writeUInt32LE(rate*channels*2,28)
  out.writeUInt16LE(2*channels,32);out.writeUInt16LE(16,34)
  out.write('data',36);out.writeUInt32LE(out.length-44,40)
  for(let i=0;i<count;i++)for(let c=0;c<channels;c++)
    out.writeInt16LE(round(pcm[c][i]*gain*32767),44+2*(channels*i+c))
  const target=path.join(root,id+'.wav')
  fs.writeFileSync(target,out)
  if(!fs.existsSync(target+'.meta')){
    const base=fs.readFileSync(path.join(root,'StepGrass.wav.meta'),'utf8')
    fs.writeFileSync(target+'.meta',base.replace(/guid: \w+/,'guid: '+crypto.randomBytes(16).toString('hex')))
  }
}

const thud=(t,hz)=>tone(hz,t+.019*(1-exp(-t*53)))*exp(-33*t)
render('Splash',.66,false,(duration,layer,drops)=>{
  const burst=air([[152,76,1.1],[261,137,.86],[618,461,.41]])
  layer(0,duration,(t,b,l,m,h,s)=>.87*thud(t,58)+
    (burst(b+l+m+h+s)+.37*m+.043*h)*(.92*hump((t-.032)*26)+.67*hump((t-.113)*16)))
  drops(.016,.46,.286,64)
})
render('Crunch',.41,false,(duration,layer)=>{
  const foot=air([[156,118,.68],[346,251,.38]])
  layer(0,duration,(t,b,l,m,h,s)=>.86*thud(t,51)+foot(b+l+m+h+s)*exp(-17*t))
  for(let i=0;i<37;i++){
    const start=between(.011,.218),weight=between(.11,.63)*(.63+.42*cos(41*start))
    const press=resonance(between(317,1554),between(105,517))
    layer(start,.073,(t,b,l,m,h,s)=>weight*(press(b+l+m+h+s)+.35*m+.11*h)*exp(-t*76))
  }
})
render('Rustle',.48,false,(duration,layer)=>{
  layer(0,duration,(t,b,l,m,h)=>.66*thud(t,59)+(1.5*l+1.6*b)*exp(-t*16))
  for(let i=0;i<15;i++){
    const start=.31*random()**1.41,weight=exp(-5*start)*between(.34,.86)
    const brush=resonance(between(671,1805),between(353,838))
    layer(start,.12,(t,b,l,m,h,s)=>weight*(.61*brush(b+l+m+h+s)+.48*m+.19*h)*hump((t-.026)*60))
  }
})
render('Sand',.43,false,(duration,layer)=>{
  const slip=air([[186,113,.37],[623,471,.26],[1184,520,.13]])
  layer(0,duration,(t,b,l,m,h,s)=>.86*thud(t,54)+(slip(b+l+m+h+s)+.21*m+.066*h+1.3*b)*
    (exp(-t*27)+.64*hump((t-.143)*16)))
})
render('Ice',1.73,false,(duration,layer)=>{
  const slab=air([[57,18,.49],[85,37,.53],[198,58,.36],[534,74,.19]])
  layer(0,duration,(t,b,l,m,h,s)=>1.7*thud(t,82)+slab(b+l+m+h+s)*exp(-3.8*t)+
    (.5*l+1.38*m+.46*h)*exp(-79*t))
  for(let i=0;i<44;i++){
    const start=between(0,.93)**2,f=between(385,2298)
    const crack=resonance(f,between(33,138))
    layer(start,.65,(t,b,l,m,h,s)=>exp(-4.6*start)*(.86*crack(b+l+m+h+s)*exp(-36*t)+
      .069*tone(f,t+.00016*tone(8,t))*exp(-11*t)))
  }
})
render('Cirque',16.7,true,(duration,layer)=>{
  const gully=air([[66,29,.39],[106,38,.28],[189,23,.21],[337,53,.13],[763,271,.057]])
  layer(0,duration,(t,b,l,m,h,s,c)=>{
    const gust=.49+.23*sin(t*.91+c*.9)+.12*cos(t*1.41)+.09*sin(t*3.1)
    return (gully(b+l+m+h+s,c)+b*1.68+.17*l+.033*m)*gust
  },0,true)
  const snowfield=air([[42,29,.52],[71,26,.41],[95,71,.23]])
  layer(4.24,6.4,(t,b,l,m,h,s)=>snowfield(b+l+m+h+s)*hump((t-2)*.69)*(.82+.18*sin(t*15)),-.53)
  const flute=resonance(387,9)
  layer(8.7,6.89,(t,b,l,m,h,s)=>.13*flute(b+l+m+h+s)*hump((t-3.71)*.79),.52)
})
render('Boughs',21.2,true,(duration,layer)=>{
  const wood=air([[143,95,.22],[242,189,.17],[446,238,.21],[1133,780,.16],[2054,771,.075]])
  layer(0,duration,(t,b,l,m,h,s,c)=>(wood(b+l+m+h+s,c)+.64*b+.089*m+.021*h)*
    (.54+.23*cos(t*.85+c*.25)+.17*sin(t*2.2+.21*cos(t*1.76+c*.85))),0,true)
  // Short, breathy calls in the upper canopy.
  for(const start of [1.3,6.11,12.8,18.6]){
    const pan=between(-.89,.89),pitch=between(825,1228)
    for(let i=0;i<3;i++){
      const hz=pitch*between(.91,1.22),duration=between(.086,.31)
      layer(start+i*.29,duration,(t,b,l,m)=>{
        const v=t+.0039*tone(3.1,t)+.00026*tone(16.1,t)
        return .12*(tone(hz,v)+.29*tone(hz*2,v)+.47*m)*sin(PI*t/duration)**2
      },pan)
    }
  }
  // A loaded bough bends and creaks as the wind changes direction.
  for(const start of [4.11,15.06]){
    const joint=air([[167,19,.14],[382,27,.083],[513,31,.067]])
    layer(start,1.91,(t,b,l,m,h,s)=>joint(b+l+m+h+s)*(.51+.47*tone(8,t+.006*sin(t*21)))*
      hump((t-.76)*2.65),between(-.86,.86))
  }
})
render('Pond',18.9,true,(duration,layer,drops)=>{
  const pool=air([[92,67,.23],[257,174,.11],[513,218,.062],[824,421,.04]])
  layer(0,duration,(t,b,l,m,h,s,c)=>(pool(b+l+m+h+s,c)+.47*b+.034*m)*
    (.61+.21*sin(t*1.14+c*.61)+.11*sin(t*3.76)),0,true)
  for(let i=0;i<16;i++)drops(between(0,duration-1),between(.11,.82),.47,between(4,11))
  for(const start of [1.84,2.48,4.16,5.29,7.7,8.41,11.46,14.32,14.99,15.88,17.41,19.12]){
    const pan=between(-.94,.94),f=between(113,168)
    const throat=resonance(f*3.2,65)
    layer(start,.55,(t,b,l,m,h,s)=>{
      const u=t+.0034*tone(4,t)-.014*t*t
      return (.123*tone(f,u)+.091*tone(f*2,u)+.06*tone(f*4,u)+.17*throat(b+l+m+h+s))*
        (.58+.42*tone(26,u))*hump((t-.21)*8.14)
    },pan)
  }
})
render('Scour',13.3,true,(duration,layer)=>{
  const dunes=air([[138,84,.24],[261,38,.28],[464,71,.21],[817,392,.13],[1762,751,.072]])
  layer(0,duration,(t,b,l,m,h,s,c)=>(dunes(b+l+m+h+s,c)+1.41*b+.046*m+.019*h)*
    (.54+.28*cos(t*.87+c*.19)+.19*sin(t*1.63+c*.94)),0,true)
  for(let i=0;i<12;i++){
    const time=between(.2,duration-1.7),pan=between(-.93,.93)
    const salt=resonance(between(454,1086),between(52,171))
    layer(time,1.71,(t,b,l,m,h,s)=>(.142*salt(b+l+m+h+s)+.059*m+.025*h)*hump((t-.71)*3.28),pan)
  }
})
