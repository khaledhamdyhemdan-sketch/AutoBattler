const combat=require('./combat.cjs'),assert=require('node:assert/strict')
const H=require('../../shared/heroes/hero-roster.json').heroes
let ids=H.map(h=>h.id),cases=0
assert.equal(ids.length,72)
for(let h of H)for(let slot=0;slot<12;slot++)for(let kind of ['basic','skill','ultimate']){
 let party=ids.filter(x=>x!==h.id).slice(0,11);party.splice(slot,0,h.id)
 let m=combat(H,party,()=>.9),a=m.P[slot];m.P.forEach(b=>{b.h=50+b.i;b.energy=50})
 let plan=m.plan(a,kind)
 let ally=['HealLowest','HealTeam','EnergizeTeam','Rally','ShieldTeam','TauntGuard'].includes(plan.e)
 assert(plan.targets.length>0)
 for(let b of plan.targets)assert.equal(a.team===b.team,ally)
 m.resolve(plan)
 for(let b of m.P)assert(b.h>=0&&b.h<=100&&b.energy>=0&&b.energy<=100&&b.s>=0&&b.s<=55&&Number.isFinite(b.spd))
 cases++
}
const set=['medusa','hades','hel','set','nyx','apep','ra','poseidon','isis','athena','anubis','amaterasu']
function duel(id,kind='ultimate'){
 let m=combat(H,[...set.slice(0,6),id,...set.slice(7)],()=>.8)
 m.P.forEach(b=>b.energy=50)
 m.resolve(m.plan(m.P[6],kind));return m.P
}
assert.equal(duel('medusa').filter(b=>b.fx.stone).length,1)
assert(duel('poseidon').slice(6).every(b=>b.s>0))
assert(duel('ra').slice(0,6).every(b=>b.h<100&&!b.buff))
assert(duel('apep').slice(0,6).every(b=>b.energy===30))
assert(duel('morgana').slice(0,6).every(b=>b.fx.silence))
assert(duel('hel','skill').some(b=>b.buff===-20))
assert.equal(duel('susanoo','skill')[6].buff,18)
assert.equal(duel('joan','skill').filter(b=>b.s).length,3)
for(let j=0;j<72;j++){
 let m=combat(H,ids.slice(j).concat(ids).slice(0,12),()=>.6)
 for(let r=0;r<24;r++){
  let a
  while((a=m.P.filter(b=>b.h&&!b.used).sort((x,y)=>y.spd+y.buff-x.spd-x.buff)[0])){
   a.used=true;m.resolve(m.plan(a));if(!m.P.some(b=>b.h&&b.team!==a.team))break
  }
  if(![0,1].every(t=>m.P.some(b=>b.h&&b.team===t)))break
  m.round()
 }
}
console.log(cases,'casts, 8 targeted checks and 72 simulations passed')
{
 const m=combat(H,set),a=m.P[0];a.fx.burn=2;a.h=12
 m.begin(a);m.begin(a);assert.equal(a.h,6)
 m.resolve(m.plan(a));assert.equal(a.h,6)
 m.begin(a);assert.equal(a.h,0)
}
console.log('Burn timing OK')
