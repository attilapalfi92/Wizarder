// Render with node Tools/Render-Veilcleave.cjs. Credits in Assets/StreamingAssets/AudioCredits.txt.
const fs = require('node:fs');
const path = require('node:path');
const {min, max, exp, tanh, abs, PI} = Math;
const rate = 48000;
const output = path.resolve(__dirname, '../Assets/Resources/Audio');
fs.mkdirSync(output, {recursive:true});

// All three sources are stereo signed 16-bit PCM, including a broadcast WAV.
function source(name) {
    const b=fs.readFileSync(path.join(__dirname,'Audio',name+'.wav'));
    const fmt=b.indexOf('fmt ')+8, start=b.indexOf('data')+8;
    const hz=b.readUInt32LE(fmt+4), frames=b.readUInt32LE(start-4)/4;
    if(b.readUInt16LE(fmt)!==1 || b.readUInt16LE(fmt+2)!==2 || b.readUInt16LE(fmt+14)!==16)
        throw Error('Expected stereo PCM16');
    return (t,ch)=>{
        const pos=t*hz, i=Math.floor(pos);
        if(i<0 || i+1>=frames) return 0;
        const offset=start+4*i+2*ch;
        const a=b.readInt16LE(offset), c=b.readInt16LE(offset+4);
        return (a+(c-a)*(pos-i))/32768;
    };
}
const storm=source('Thunder'), rock=source('boulder_drop_0'), scrape=source('move_boulder_0');
function filter(hz) {
    const k=1-exp(-2*PI*hz/rate);
    let y=0;
    return x=>y+=k*(x-y);
}
function render(hit,ch){
    const data=new Float64Array(Math.round(rate*(hit?4.5:2.75)));
    const side=ch?1:-1;
    const dc=filter(26), low=filter(87), deep=filter(106), subsonic=filter(24);
    const near=filter(6100), debris=filter(4300), far=filter(770), tail=filter(370);
    const reflections=[[.061+.008*side,.22],[.109-.017*side,.19],[.205+.021*side,.12],[.317-.037*side,.085]]
        .map(([delay,gain])=>({offset:Math.round(delay*rate),gain,lp:filter(900)}));
    for(let i=0;i<data.length;i++){
        const t=i/rate;
        // Different stretches of the storm break at different distances.
        const close=near(storm(3.351+t*.86,ch));
        const body=storm(3.344+t*.54,1-ch);
        const middle=far(storm(6.235+t*.68,ch));
        const distant=tail(storm(9.74+t*.74,1-ch));
        const pressure=storm(3.346+t*.67,0)+storm(3.346+t*.67,1);
        const bass=deep(low(pressure));
        const weight=bass-subsonic(bass);
        const fracture=debris(rock(t*.73,ch)*.82+rock((t-.073)*.395,1-ch)*.61+
            scrape((t-.19)*.51,ch)*.42+rock((t-.42-.026*side)*.54,ch)*.21);
        // Retain mid-bass harmonics when the speakers roll off below 100 Hz.
        const impact=body*.81+close*.65+weight*1.48+.31*tanh(weight*3.5);
        const roll=middle*.84+distant*.66;
        let mix=hit?impact+fracture+roll:impact*.66+middle*.49+scrape(t*.49,ch)*.23;
        mix*=min(1,t*340)*exp(-max(0,t-.33)*(hit?.52:.96));
        for(const r of reflections) if(i>=r.offset) mix+=r.lp(data[i-r.offset])*r.gain;
        const v=tanh(1.02*(mix-dc(mix)));
        data[i]=v*min(1,(data.length-1-i)/(.58*rate))*(hit?.81:.70);
    }
    return data;
}
function write(name,hit,mix=render) {
    const tracks=[mix(hit,0),mix(hit,1)], length=tracks[0].length;
    const wav=Buffer.alloc(44+4*length);
    wav.write('RIFF'); wav.writeUInt32LE(wav.length-8,4); wav.write('WAVEfmt ',8);
    wav.writeUInt32LE(16,16); wav.writeUInt16LE(1,20); wav.writeUInt16LE(2,22);
    wav.writeUInt32LE(rate,24); wav.writeUInt32LE(rate*4,28);
    wav.writeUInt16LE(4,32); wav.writeUInt16LE(16,34);
    wav.write('data',36); wav.writeUInt32LE(length*4,40);
    let peak=0,energy=0;
    for(let i=0;i<length;i++) for(let ch=0;ch<2;ch++){
        const v=tracks[ch][i];
        peak=max(peak,abs(v));
        if(i<rate) energy+=v*v;
        wav.writeInt16LE(Math.round(v*32767),44+i*4+ch*2);
    }
    fs.writeFileSync(path.join(output,name+'.wav'),wav);
    console.log(name,'peak',peak.toFixed(3),'first second RMS', (10*Math.log10(energy/(2*rate))).toFixed(1),'dBFS');
}
// Procedural stereo combustion bed with a recorded low end. See AudioCredits.txt.
function combustion(phase,ch){
    let seed=779+ch*343
    const noise=()=>((seed=(Math.imul(1664525,seed)+1013904223)>>>0)/2147483648-1)
    const seconds=[2.4,1.8,4.8][phase]
    const data=new Float64Array(Math.round(rate*seconds))
    const dc=filter(26),air=filter(3800),roar=filter(490),roll=filter(115),pulse=filter(17)
    const {sin,pow}=Math
    let pop=0
    for(let i=0;i<data.length;i++){
        const t=i/rate
        const flow=.66+.34*sin(16*t+1.4*sin(7*t))
        const n=noise()
        if(noise()>.9989) pop=Math.abs(noise())*.63
        pop*=.986
        const flame=air(n)*(.17+pop)+roar(n)*1.5+roll(n)*4
        const flutter=.78+.32*flow+3*pulse(noise())
        let v
        if(phase===0){
            v=flame*.88*flutter+storm(5.9+t*.6,ch)*.51
        }else if(phase===1){
            const wind=exp(-2.3*t)*(.75+.32*sin(31*t-6*t*t))
            v=flame*3*wind*flutter+storm(3.36+t*1.34,ch)*.72*exp(-3*t)
              +scrape(t*.51,ch)*.58*exp(-3*t)
        }else{
            const kick=sin(2*PI*(41*t+1.32*(1-exp(-38*t))))*exp(-6*t)
            const rumble=storm(3.35+t*.46,ch)+storm(6.28+t*.71,1-ch)*.62
            const body=kick*.85+rumble*1.16
            const spray=rock(t*1.1,ch)*.85+rock((t-.245)*.74,1-ch)*.6+scrape((t-.55)*.55,ch)*.29
            v=body*exp(-.49*t)+spray+flame*flutter*(1.2*exp(-2*t)+.37*exp(-.61*t))
            for(const [s,g] of [[.082,.21],[.193,.17],[.39,.1]]) {
                const j=i-Math.round(rate*(s+.009*ch))
                if(j>=0)v+=data[j]*g
            }
        }
        data[i]=.85*tanh(1.28*(v-dc(v)))*min(1,t*230,(seconds-t)*3.4)
    }
    if(phase!==0)return data
    const count=rate*2
    for(let i=0;i<data.length-count;i++){
        const s=i/(data.length-count)
        data[i]=data[i]*s+data[count+i]*(1-s)
    }
    return data.slice(0,count)
}
// Stone contact, a slower shear, then progressively smaller falling blocks.
// Offset the stereo reflections while keeping the first hit centred.
function collapse(_,ch) {
    const data=new Float64Array(rate*2.8)
    const dc=filter(30), bass=filter(115), grit=filter(5800)
    const drops=[[0,.65,1.13],[.034,.38,.86],[.17,.84,.62],[.39,.48,.55],
        [.56,1.22,.33],[.67,.88,.44],[.92,.58,.4],[1.21,.92,.28],[1.62,1.36,.23],[1.79,.68,.18]]
    for(let i=0;i<data.length;i++){
        const t=i/rate
        let chips=0
        for(let j=0;j<drops.length;j++){
            const [delay,speed,gain]=drops[j]
            chips+=gain*rock((t-delay-(j%3)*.005*ch)*speed,(j+ch)%2)
        }
        const slide=.64*scrape(t*.49,ch)+.32*scrape((t-.34)*.71,1-ch)
        const weight=bass(storm(3.348+t*.57,ch)+.44*rock(t*.31,1-ch))
        const mixed=grit(chips+slide)+weight*.73
        data[i]=.83*tanh((mixed-dc(mixed))*1.28)*min(1,t*700,(data.length-1-i)/19200)
    }
    return data
}
if(!process.argv.includes('--elements')){
    write('TowerCollapse',true,collapse)
    if(process.argv.includes('--collapse'))process.exit(0)
    write('VeilcleaveHit',true);
    write('VeilcleaveCast',false);
    for(const [i,id] of ['Kindle','Launch','Burst'].entries())write('Pyre'+id,i,combustion)
}


// Short spells have fast attacks and independent decays. Preserve the existing recordings' credits.
function element(effect,ch){
    let seed=2461+ch*73+effect
    const random=()=>((seed=(1664525*seed+1013904223)>>>0)/2147483648-1)
    const data=new Float64Array(rate*[.75,2,1.25][effect])
    const airy=filter(7800), muddy=filter(220),dc=filter(29)
    for(let i=0;i<data.length;i++){
        const t=i/rate
        const n=random()
        let signal
        if(effect===0){
            signal=scrape(.18+t*1.92,ch)*.65+rock(t*1.53,1-ch)*.45+airy(n)*.41*exp(-12*t)
        }else if(effect===1){
            const pressure=storm(3.346+t*.55,ch)+.88*storm(6.23+t*.66,1-ch)
            signal=storm(3.35+t*1.21,ch)*.85+pressure*.6+muddy(pressure)*1.44
            for(const delay of [0,.021,.103,.121,.193,.254]){
                if(t>=delay)signal+=n*.8*exp(-119*(t-delay)-delay*5)
            }
        }else{
            signal=rock(t*1.32,ch)*.96+rock((t-.062)*.52,1-ch)*.81+airy(n)*.43*exp(-9*t)
            for(const [hz,delay] of [[893,0],[1871,.011],[2825,.027],[3660,.069],[1207,.121],[2013,.203]]){
                if(t<delay)continue
                signal+=Math.sin(2*PI*(hz+ch*4)*(t-delay))*.07*exp(-12*(t-delay))
            }
        }
        data[i]=.73*tanh((signal-dc(signal))*1.69)*min(1,t*490,(data.length-i-1)/14400)*exp(-.85*t)
    }
    return data
}
for(const [i,id] of ['Rime','Storm','RimeBreak'].entries())write(id,i,element)
