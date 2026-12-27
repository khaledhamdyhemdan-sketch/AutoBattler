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
 const pace=a=>a.buff=(a.fx.haste?18:0)-(a.fx.slow?20:0)
 function fx(a,key,n=1){a.fx[key]=max(n,a.fx[key]||0);pace(a)}
 const AILMENTS=['burn','stun','stone','silence','slow','curse'],BOONS=['haste','rally','taunt','thorns','regen']
 const strip=(a,keys)=>{for(let k of keys)delete a.fx[k];pace(a)}
 const top=(list,score)=>list.reduce((m,b)=>m&&score(m)>=score(b)?m:b,null)
 const speed=b=>b.spd+b.buff,charge=b=>b.energy
 // The one extra rule that sets each hero's skill and ultimate apart (skillTwist, ultimateTwist).
 function twist(a,op,n,v,targets,struck,dealt,fell){
  const first=targets[0],allies=live(a),others=allies.filter(b=>b!==a),enemies=live(a,false)
  const friends=first&&first.team===a.team?targets.filter(b=>b.h):[a]
  // A cast that hurts nobody aims its extra rule at the fastest enemy.
  const foes=(first&&first.team===a.team?[top(enemies,speed)]:struck).filter(b=>b&&b.h)
  const extra=b=>damage(a,b,v*n/100)
  switch(op){
   case 'Splash':enemies.filter(b=>b!==first&&b.front===first.front).forEach(extra);break
   case 'Pierce':enemies.filter(b=>b!==first&&b.i%3===first.i%3).forEach(extra);break
   case 'Chain':enemies.filter(b=>b!==first).sort((x,y)=>x.h-y.h).slice(0,2).forEach(extra);break
   case 'Backline':foes.filter(b=>!b.front).forEach(extra);break
   case 'Duel':foes.filter(b=>b.h>50).forEach(extra);break
   case 'LastStand':if(a.h<75)foes.forEach(extra);break
   case 'Finish':foes.filter(b=>b.h<n).forEach(b=>damage(a,b,b.h+b.s));break
   case 'Ignite':foes.forEach(b=>fx(b,'burn',n));break
   case 'Chill':foes.forEach(b=>fx(b,'slow',n));break
   case 'Hex':foes.forEach(b=>fx(b,'curse',n));break
   case 'Stagger':if(foes.length)fx(top(foes,speed),'stun',n);break
   case 'Mute':if(foes.length)fx(top(foes,charge),'silence',n);break
   case 'Jam':foes.forEach(b=>b.ready=max(b.ready,R)+n);break
   case 'Sap':foes.forEach(b=>energy(b,-n));break
   case 'Siphon':{let sum=0;for(let b of foes){let old=b.energy;energy(b,-n);sum+=old-b.energy}energy(top(allies,b=>-b.energy),sum);break}
   case 'Dispel':foes.forEach(b=>strip(b,BOONS));break
   case 'Reap':if(fell)energy(a,n);break
   case 'Encore':if(fell)a.used=false;break
   case 'Leech':heal(a,dealt*n/100);break
   case 'Harvest':heal(low(allies),dealt*n/100);break
   case 'WardSelf':ward(a,n);break
   case 'WardTeam':allies.forEach(b=>ward(b,n));break
   case 'WardWeak':ward(low(allies),n);break
   case 'MendSelf':heal(a,n);break
   case 'MendTeam':allies.forEach(b=>heal(b,n));break
   case 'MendWeak':heal(low(allies),n);break
   case 'Cleanse':friends.forEach(b=>strip(b,AILMENTS));break
   case 'Thorns':friends.forEach(b=>fx(b,'thorns',n));break
   case 'Regen':friends.forEach(b=>fx(b,'regen',n));break
   case 'HasteSelf':fx(a,'haste',n);break
   case 'HasteTeam':allies.forEach(b=>fx(b,'haste',n));break
   case 'ChargeSelf':energy(a,n);break
   case 'ChargeTop':energy(top(others.length?others:allies,charge),n);break
   case 'ChargeTeam':allies.forEach(b=>energy(b,n));break
   case 'RallySelf':fx(a,'rally',n);break
   case 'RallyTop':fx(top(others.length?others:allies,speed),'rally',n);break
   case 'Rewind':allies.forEach(b=>b.ready=min(b.ready,R));break
   case 'Revive':{let b=P.find(u=>u.team===a.team&&!u.h);if(b){b.h=n;b.s=0;b.fx={};b.buff=0;b.used=true}break}
  }
 }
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
  if(a.h&&a.fx.regen)heal(a,8)
 }
 function resolve({a,kind,e,ult,targets,power}){
  const p=a.pass,id=a.id,v=power*9,basic=kind==='basic'
  const stoneTarget=low(live(a,false));for(let u of targets)u.msg='';const old=P.map(u=>[u.h,u.s,u.energy])
  begin(a);a.begun=false
  if(!a.h)return
  if(ult)a.energy=0
  if(kind==='skill')a.ready=R+a.cd
  if(kind!=='skip'&&!ult)energy(a,basic&&p==='Enchantress'?48:34)
  const op=a.k[kind+'Twist'],struck=[];let total=0,fell=0
  if(op==='Shatter')targets.forEach(b=>{if(b.h&&b.team!==a.team)b.s=0})
  for(let b of targets){
   if(!b.h)continue
   if(e==='ShieldTeam'){ward(b,v);continue}
   if(e==='TauntGuard'){ward(a,v);fx(a,'taunt',2);continue}
   if(e==='HealLowest'||e==='HealTeam'){heal(b,v);if(p==='Compassion')ward(b,6);continue}
   if(e==='EnergizeTeam'){energy(b,power*11);if(id==='maat')ward(b,8);continue}
   if(e==='Rally'){fx(b,'rally',2);energy(b,power*5);continue}
   let count=e==='TripleStrike'?3:1,landed=false,spiked=b.fx.thorns
   for(let j=0;j<count&&b.h;j++){
    if(['Evasion','Trickster'].includes(b.pass)&&random()<.14){b.msg='DODGE';continue}
    let value=v*({TripleStrike:.77,BurningWave:.60,AreaBlast:.72,Eclipse:.62,Cleave:.74,WeakeningCurse:ult?.60:1,Execution:b.h<=50?1.3:1}[e]||1)
    if((p==='Executioner'&&b.h<40)||(p==='Fury'&&a.h<40)||(p==='Winterborn'&&b.fx.slow)||(p==='NightHunter'&&b.fx.curse)||(p==='DeathChill'&&(b.fx.slow||b.fx.curse)))value*=1.3
    if(p==='Hunter'&&basic&&random()<.25)value*=1.75
    if(has(a,'Tactician','Banner'))value*=1.1
    if(a.fx.rally)value*=1.22
    if(b.fx.curse)value*=1.2
    if(b.front&&['Guardian','Knight','Ironhide'].includes(b.pass))value*=.82
    const dealt=damage(a,b,value);landed=true;total+=dealt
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
   if(landed)struck.push(b)
   if(!b.h)fell++
   // Thorns wound but never kill.
   if(landed&&spiked&&b.h)damage(b,a,min(4.5,a.h+a.s-1))
  }
  if(op)twist(a,op,a.k[kind+'TwistValue'],v,targets,struck,total,fell)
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
