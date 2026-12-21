// Experimental 6v6 rules. Input is the canonical kit, no save data is mutated.
function combat(roster,ids,random=Math.random){
 const {min,max,round}=Math
 const P=ids.map((id,i)=>{
  const h=roster.find(x=>x.id===id),k=h.kit
  const spd=({Assassin:96,Controller:85,Support:78,Healer:74,Mage:81,Tank:62,Warrior:76})[h.role]+round((6-k.cooldown)*4)
  const cd=max(1,Math.ceil(k.cooldown/2.5)-Number(['Oracle','Sage'].includes(k.passive)))
  return {id,i,k,name:h.name,team:i<6?0:1,front:i>=3&&i<=8,h:100,s:0,spd,buff:0,used:false,cd,ready:1,energy:0,pass:k.passive,fx:{},saved:false}
 })
 if(P.length!==12)throw Error('Requires twelve slots')
 let R=1
 const live=(a,ally=true)=>P.filter(b=>b.h>0&&((a.team===b.team)===ally))
 const low=list=>list.slice().sort((a,b)=>a.h-b.h)[0]
 const energy=(a,v)=>a.energy=min(100,max(0,a.energy+round(v)))
 const ward=(a,v)=>a.s=min(55,a.s+round(v))
 const has=(a,...keys)=>live(a).some(b=>keys.includes(b.pass))
 function heal(a,v){if(a.h)a.h=min(100,a.h+round(v*(has(a,'Dawnborn')?1.15:1)))}
 function fx(a,key,n=1){a.fx[key]=max(n,a.fx[key]||0);a.buff=(a.fx.haste?18:0)-(a.fx.slow?20:0)}
 function damage(a,b,v){
  let blocked=min(b.s,round(v));b.s-=blocked
  let old=b.h;b.h=max(0,b.h-round(v)+blocked)
  if(!b.h){
   let save=!b.saved&&['Phoenix','Colossus'].includes(b.pass)?b:live(b).find(u=>u.pass==='GuardianAngel'&&!u.saved)
   if(save){save.saved=true;b.h=save.pass==='Phoenix'?30:15;b.fx={};b.buff=0}
   else for(let u of live(b,false))if(u.pass==='Gravekeeper')ward(u,12)
  }
  return max(0,old-b.h)
 }
 function start(){
  for(let a of P.filter(u=>u.h)){
   a.used=false
   if(R===1&&a.pass==='Diplomat')live(a).forEach(b=>energy(b,18))
   if(a.pass==='Rebirth')heal(a,6)
   if(a.pass==='Equilibrium'&&R%2===0)ward(low(live(a)),12)
  }
 }
 start()
 function plan(a,force){
  let k=a.k,all=live(a),en=live(a,false),front=en.filter(b=>b.front),back=en.filter(b=>!b.front)
  let kind=force||(a.fx.stun||a.fx.stone?'skip':a.fx.silence?'basic':a.energy>=100?'ultimate':R>=a.ready?'skill':'basic')
  let ult=kind==='ultimate',e=k[kind]||kind,team=front.length?front:en
  let pick=team[a.i%team.length],guard=en.find(b=>b.fx.taunt)
  let targets
  switch(e){
   case 'skip':targets=[];break
   case 'ShieldTeam':targets=a.id==='joan'&&all.some(b=>b.front)?all.filter(b=>b.front):all;break
   case 'HealTeam':case 'Rally':case 'EnergizeTeam':targets=all;break
   case 'HealLowest':targets=[low(all)];break
   case 'TauntGuard':targets=[a];break
   case 'BurningWave':case 'AreaBlast':case 'Eclipse':targets=en;break
   case 'Cleave':targets=team.slice(0,3);break
   case 'Execution':case 'HuntWeakest':targets=[guard||low(ult&&['bastet','sunwukong'].includes(a.id)&&back.length?back:en)];break
   case 'WeakeningCurse':targets=ult?en:[guard||pick];break
   default:targets=[guard||pick]
  }
  return {a,kind,e,ult,targets:targets.filter(Boolean),power:k[kind+'Power']||1}
 }
 function begin(a){
  if(a.begun)return
  a.begun=true
  if(a.h&&a.fx.burn)damage(null,a,6)
 }
 function resolve({a,kind,e,ult,targets,power}){
  const p=a.pass,id=a.id,v=power*9,basic=kind==='basic'
  const stoneTarget=low(live(a,false));for(let u of targets)u.msg='';const old=P.map(u=>[u.h,u.s,u.energy])
  begin(a);a.begun=false
  if(!a.h)return
  if(ult)a.energy=0
  if(kind==='skill')a.ready=R+a.cd
  if(kind!=='skip'&&!ult)energy(a,basic&&p==='Enchantress'?48:34)
  for(let b of targets){
   if(!b.h)continue
   if(e==='ShieldTeam'){ward(b,v);continue}
   if(e==='TauntGuard'){ward(a,v);fx(a,'taunt',2);continue}
   if(e==='HealLowest'||e==='HealTeam'){heal(b,v);if(p==='Compassion')ward(b,6);continue}
   if(e==='EnergizeTeam'){energy(b,power*11);if(id==='maat')ward(b,8);continue}
   if(e==='Rally'){fx(b,'rally',2);energy(b,power*5);continue}
   let count=e==='TripleStrike'?3:1
   for(let j=0;j<count&&b.h;j++){
    if(['Evasion','Trickster'].includes(b.pass)&&random()<.14){b.msg='DODGE';continue}
    let value=v*({TripleStrike:.77,BurningWave:.60,AreaBlast:.72,Eclipse:.62,Cleave:.74,WeakeningCurse:ult?.60:1,Execution:b.h<=50?1.3:1}[e]||1)
    if((p==='Executioner'&&b.h<40)||(p==='Fury'&&a.h<40)||(p==='Winterborn'&&b.fx.slow)||(p==='NightHunter'&&b.fx.curse)||(p==='DeathChill'&&(b.fx.slow||b.fx.curse)))value*=1.3
    if(p==='Hunter'&&basic&&random()<.25)value*=1.75
    if(has(a,'Tactician','Banner'))value*=1.1
    if(a.fx.rally)value*=1.22
    if(b.fx.curse)value*=1.2
    if(b.front&&['Guardian','Knight','Ironhide'].includes(b.pass))value*=.82
    const dealt=damage(a,b,value)
    if(e==='LifeDrain'||p==='Bloodthirst')heal(a,dealt*(e==='LifeDrain'?.52:.24))
    if(!b.h)break
    if(e==='BurningWave'||basic&&p==='SolarFlame')fx(b,'burn',basic?1:2)
    if(e==='StunStrike'||basic&&p==='Thunderlord'&&random()<.2)fx(b,'stun')
    if(e==='FrostStrike'){fx(b,'slow',2);if(id!=='hel')fx(b,'stun')}
    if(e==='WeakeningCurse'){fx(b,'curse',p==='Sorcery'?3:2);if(id==='medusa'&&ult&&b===stoneTarget)fx(b,'stone')}
    if(e==='Eclipse'){
     switch(id){
      case 'morgana':fx(b,'silence');break
      case 'apep':energy(b,-20);break
      case 'skadi':fx(b,'slow',2);break
      case 'anubis':fx(b,'stun');break
      case 'thor':case 'zeus':if(random()<.33)fx(b,'stun');break
      case 'nyx':fx(b,'slow');break
      default:fx(b,'curse',p==='Sorcery'?3:2)
     }
    }
   }
  }
  for(let key of Object.keys(a.fx))if(--a.fx[key]<=0)delete a.fx[key]
  if(p==='Stormborn'&&kind==='skill')fx(a,'haste',2)
  a.buff=(a.fx.haste?18:0)-(a.fx.slow?20:0)
  for(let b of targets){
   let [h,s,en]=old[b.i],diff=b.h-h
   b.msg=diff>0?'+'+diff:diff<0?String(diff):b.s>s?'+'+(b.s-s)+' WARD':b.s<s?'BLOCK':b.energy>en?'+'+(b.energy-en)+' EN':b.msg==='DODGE'?'DODGE':'—'
  }
 }
 return {P,plan,begin,resolve,round(){R++;start()},get R(){return R}}
}
if(typeof module!=='undefined')module.exports=combat
