// Check the local captures after the Windows player tests. The gallery
// itself runs entirely from a file URL, without a service or a build step.
const assert=require('node:assert/strict')
const fs=require('node:fs'),path=require('node:path')
const read=name=>fs.readFileSync(path.resolve(__dirname,name),'utf8')
const code=html=>html.split('<script>')[1].split('</script>')[0]
const viewer=code(read('NightWatch.html'))
new Function(viewer)
const sets=new Function(viewer.split('const el=s=>')[0]+';return sets')()
const movement=read('Movement.html')
new Function(code(movement))
const shots=new Set(),missing=[]
function picture(id){
  if(shots.has(id))return
  shots.add(id)
  assert.match(id,/^(?:(?:Preview|Interface)\/)?[a-zA-Z0-9_-]+$/)
  const files=[id]
  if(!id.startsWith('Interface/'))files.push(id.startsWith('Preview/')?id.slice(8):'Preview/'+id)
  const file=files.map(p=>path.resolve(__dirname,'../Logs',p+'.png')).find(p=>fs.existsSync(p))
  if(!file){missing.push(id);return}
  const head=Buffer.alloc(24)
  const fd=fs.openSync(file,'r')
  try{assert.equal(fs.readSync(fd,head,0,24,0),24)}finally{fs.closeSync(fd)}
  assert.equal(head.toString('ascii',1,4),'PNG',file)
  assert.ok(head.readUInt32BE(16)>100 && head.readUInt32BE(20)>100,file)
}
const routes=new Set(),spellNames=new Set()
for(const [section,items] of Object.entries(sets)){
  assert.ok(items.length>0)
  for(const [file,title,caption,id] of items){
    const route=section+'/'+file
    assert.ok(!routes.has(route) && title && caption,route)
    routes.add(route)
    picture(file)
    if(['Casting','Grimoire','Originals'].includes(section))spellNames.add(title.replaceAll('’',"'"))
    if(!id)continue
    if(section==='Casting'){
      for(const phase of ['Gather','Flight','Impact'])picture('Weave'+id+phase)
    }else if(id==='Draw'){
      for(let i=0;i<4;i++)picture('ArtCut'+i)
    }else{
      if(id!=='15')picture('Art'+id+'Held')
      if(id==='5')picture('ArtWaterProfile')
      picture(id==='7'?'ArtTurn':'Art'+id+'After')
    }
  }
}
const spells=[...read('../Assets/Grimoire.cs').matchAll(/new\("([^"]+)",/g)]
assert.equal(spells.length,25)
for(const [,title] of spells)assert.ok(spellNames.has(title),'missing spell '+title)
const clips=[...movement.matchAll(/data-src="([^"]+)"/g)]
assert.ok(clips.length>=14)
for(const [,id] of clips)picture(id)
assert.deepEqual(missing,[],'Missing Windows captures  '+missing.join(', '))
console.log('Gallery passed',routes.size,'views,',shots.size,'captures,',spells.length,'spells,',clips.length,'movement loops')
