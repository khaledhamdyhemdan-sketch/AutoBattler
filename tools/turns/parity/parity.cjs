// Proves Assets/Chronicles/ChroniclesTurnEngine.cs plays exactly like combat.cjs.
// Run from anywhere: node tools/turns/parity/parity.cjs   (needs the .NET SDK, not Unity)
const {execFileSync}=require('node:child_process'),path=require('node:path')
const combat=require('../combat.cjs')
const H=require('../../../shared/heroes/hero-roster.json').heroes,ids=H.map(h=>h.id)
const STATUS=['burn','stun','stone','silence','slow','haste','curse','rally','taunt','thorns','regen']
function mulberry(a){return()=>{
 a=a+0x6D2B79F5|0;let t=Math.imul(a^a>>>15,1|a);t=t+Math.imul(t^t>>>7,61|t)^t
 return((t^t>>>14)>>>0)/4294967296}}
function print(m,plan){
 return `${m.R} ${plan.a.i} ${plan.kind} >${plan.targets.map(b=>b.i)}`+m.P.map(b=>
  ` | ${b.h} ${b.s} ${b.energy} ${b.spd+b.buff} ${b.ready}`+STATUS.map(k=>b.fx[k]?` ${k}${b.fx[k]}`:'').join('')).join('')
}
const scenarios=[],expected=[]
let seed=1,casts=0,sims=0,turns=0
for(const h of H)for(let slot=0;slot<12;slot++)for(const kind of ['basic','skill','ultimate','skip']){
 const party=ids.filter(x=>x!==h.id);const from=seed*7%60
 const line=party.slice(from).concat(party).slice(0,11);line.splice(slot,0,h.id)
 const s=`cast ${seed} ${slot} ${kind} ${line}`,m=combat(H,line,mulberry(seed++))
 m.P.forEach(b=>{b.h=50+b.i;b.energy=50})
 // Someone to revive, shields to break and statuses to strip.
 m.P[(slot+1)%12].h=0
 m.P.forEach(b=>{if(b.i%2&&b.h){b.s=10;b.fx={rally:2,curse:2}}})
 const plan=m.plan(m.P[slot],kind);m.resolve(plan)
 scenarios.push(s);expected.push('# '+s,print(m,plan));casts++
}
for(let j=0;j<1500;j++){
 const rnd=mulberry(900000+j),pool=ids.slice(),line=[]
 while(line.length<12)line.push(pool.splice(Math.floor(rnd()*pool.length),1)[0])
 const rounds=40,s=`sim ${seed} ${rounds} ${line}`,m=combat(H,line,mulberry(seed++))
 scenarios.push(s);expected.push('# '+s);sims++
 const both=()=>[0,1].every(t=>m.P.some(b=>b.h&&b.team===t))
 while(both()){
  const a=m.P.filter(b=>b.h&&!b.used).sort((x,y)=>y.spd+y.buff-x.spd-x.buff)[0]
  if(!a){if(m.R>=rounds)break;m.round();continue}
  a.used=true;const plan=m.plan(a);m.resolve(plan);expected.push(print(m,plan));turns++
 }
}
const args=['run','--project',path.join(__dirname,'TurnParity.csproj'),'-c','Release','-v','q']
if(process.env.PARITY_ARTIFACTS)args.push('--artifacts-path',process.env.PARITY_ARTIFACTS)
const actual=execFileSync('dotnet',args,{input:scenarios.join('\n')+'\n',encoding:'utf8',maxBuffer:1<<30,stdio:['pipe','pipe','inherit']}).trimEnd().split('\n')
let scenario=''
for(let i=0;i<Math.max(expected.length,actual.length);i++){
 if(expected[i]?.startsWith('#'))scenario=expected[i]
 if(expected[i]!==actual[i]){
  console.error('MISMATCH in',scenario,'\n prototype:',expected[i],'\n C# engine:',actual[i]);process.exit(1)
 }
}
console.log(`C# engine matches the prototype: ${casts} casts, ${sims} battles, ${turns} turns`)
