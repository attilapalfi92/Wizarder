// Run after the individual Windows checks have populated Logs. Check
// the local field guide data without needing a browser or web server.
const fs=require('node:fs')
const path=require('node:path')
const assert=require('node:assert/strict')
const file=relative=>path.resolve(__dirname,relative)
const source=fs.readFileSync(file('Marches.html'),'utf8').split('<script>')[1].split('</script>')[0]
new Function(source)
const data=new Function(source.split('let currentBed')[0]+
  ';return {zones,regions,views,sounds,beds,comparisons,path,wrap,relative,regionOf,sheet}')()
const {zones,regions,views,sounds,beds,comparisons,wrap,relative,regionOf}=data
assert.equal(regions.length,4)
assert.equal(zones.length,sounds.length)
assert.equal(new Set(views.map(v=>v.id)).size,views.length,'duplicate capture')
assert.equal(views.filter(v=>v.id.startsWith('Interface/Plan')).length,19)
const sizes=new Map()
function png(id){
  const names=[false,true].map(small=>file(data.path(id,small)))
  const name=names.find(p=>fs.existsSync(p))
  assert.ok(name,'missing '+names[0])
  const bytes=Buffer.alloc(24),fd=fs.openSync(name,'r')
  try{assert.equal(fs.readSync(fd,bytes,0,24,0),24)}finally{fs.closeSync(fd)}
  assert.equal(bytes.toString('ascii',1,4),'PNG',id)
  sizes.set(id,[bytes.readUInt32BE(16),bytes.readUInt32BE(20)])
}
png('Chart')
const [width,height]=sizes.get('Chart')
assert.equal(width,height)
const relief=fs.readFileSync(file('../Assets/ChartRelief.cs'),'utf8')
function constant(name){
  const found=relief.match(new RegExp('\\b'+name+'\\s*=\\s*(-?\\d+)\\b'))
  assert.ok(found,'unknown chart constant '+name)
  return Number(found[1])
}
assert.equal(width,constant('n'),'regenerate the map with -realmCheck')
assert.deepEqual(data.sheet,{span:constant('mapSpan'),west:constant('mapWest'),north:constant('mapNorth')})
for(const [id] of beds)assert.ok(fs.statSync(file('../Assets/Resources/Audio/'+id+'.wav')).size>44,id)
regions.forEach((region,r)=>{
  assert.equal(regionOf(region.first),r)
  const pins=[]
  zones.forEach(([place,x,z,...images],i)=>{
    if(regionOf(i)!==r)return
    assert.ok(beds[sounds[i]] && images.length>0,place)
    const [a,b]=relative(region,x,z).map(f=>292*f)
    assert.ok(Math.min(a,b,292-a,292-b)>=15,'clipped marker at '+place)
    for(const [p,q,other] of pins)assert.ok(Math.hypot(a-p,b-q)>=26,place+' overlaps '+other)
    pins.push([a,b,place])
  })
})
views.forEach(({id,zone,note,px,pz,yaw},i)=>{
  png(id)
  assert.ok(note && zones[zone],id)
  assert.equal(wrap(wrap(i-1,views.length)+1,views.length),i)
  if(yaw!=null){
    assert.ok(Number.isFinite(yaw),id)
    const [a,b]=relative(regions[regionOf(zone)],px,pz)
    assert.ok(a>=0 && a<=1 && b>=0 && b<=1,'off-sheet camera for '+id)
  }
})
for(const [after,[before]] of comparisons){
  assert.ok(sizes.has(before) && sizes.has(after),after)
  assert.deepEqual(sizes.get(before),sizes.get(after),after)
  const location=id=>views.find(v=>v.id===id).zone
  assert.equal(location(before),location(after),after)
}
console.log('Guide passed',regions.length,'provinces,',zones.length,'markers,',views.length,'views,',comparisons.size,'pairs,',beds.length,'recordings')
