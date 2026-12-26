function arena(c,A,B,demo=null){
const g=c.getContext('2d'),{sin,cos,PI,min,max,floor}=Math,cl=x=>max(0,min(1,x)),ease=x=>cl(x)**2*(3-2*cl(x)),gold='#ffd478',ice='#62edff'
let names=['Medusa','Hades','Hel','Set','Nyx','Apep','Ra','Poseidon','Isis','Athena','Anubis','Amaterasu'],rows=[0,377,725,1072,1394,1727],edges=[[0,313,589,778],[0,220,493,778],[0,198,463,778],[0,300,550,778],[0,220,483,778],[0,222,476,778]],colors=['#6cf998','#bd77ff',ice,'#ff5e32','#f4a0ff','#ffa83e',gold,ice,'#80ffc7','#ff8a75','#c789ff',gold]
let battle=combat(H,names.map(x=>x.toLowerCase()),()=>rand()),seed=23
function rand(){seed=seed*16807%2147483647;return seed/2147483647}
let players=battle.P,cast
for(let u of players)u.energy=[0,6,7].includes(u.i)?100:32
let bonus=null,extra=false,test=false;let turn=1,t=0,speed=1,paused=false,inspect=-1,hit=false,done=false,hero,targets,duration,ult,boxes=[]
let history=[]
function order(){return [hero,...queue().filter(u=>u!==hero),...history.filter(u=>u.h&&u!==hero)]}
function queue(){return players.filter(p=>p.h&&!p.used).sort((a,b)=>b.spd+b.buff-a.spd-a.buff||a.i-b.i)}
function next(){
 if(turn>=30&&!queue().length||![0,6].every(k=>players.slice(k,k+6).some(p=>p.h))){done=true;return}
 if(!bonus&&!queue().length){turn++;history=[];battle.round()}
 extra=!!bonus;hero=bonus||queue()[0];bonus=null;t=0;hit=false;battle.begin(hero);cast=hero.h?battle.plan(hero):{kind:"skip",targets:[],ult:false,e:"skip"};ult=cast.ult;targets=cast.targets;duration=ult?2.55:cast.kind==='skip'?.68:1.32
}
if(demo){
 hero=players.find(u=>u.id===demo.id)
 for(let u of players){u.h=60;u.energy=50}
 hero.energy=demo.kind==='ultimate'?100:50
 cast=battle.plan(hero,demo.kind);targets=cast.targets;ult=cast.ult;duration=2.5
}else next()
function apply(){
 hit=true;if(!hero.used)history.push(hero);hero.used=true
 if(hero.h)battle.resolve(cast)
 if(!extra&&hero.h&&hero.extraTurnOnCast)bonus=hero
}
function advance(dt){
 if(typeof document!=="undefined"&&document.querySelector("dialog").open)return; if(paused||done||inspect>=0)return
 t+=dt*speed
 if(!hit&&t>=duration*.63)apply()
 if(t>=duration){if(demo){demo.end=true;t=duration}else next()}
}
function rect(x,y,w,h,col){g.fillStyle=col;g.fillRect(x,y,w,h)}
function label(v,x,y,n,col='#fff'){g.font='bold '+n+'px sans-serif';g.textAlign='center';g.textBaseline='middle';g.lineWidth=5;g.strokeStyle='#090a17';g.strokeText(v,x,y);g.fillStyle=col;g.fillText(v,x,y)}
function ring(x,y,r,col,w){g.beginPath();g.arc(x,y,r,0,2*PI);g.strokeStyle=col;g.lineWidth=w;g.stroke()}
function glow(x,y,r,col,a){g.save();g.globalCompositeOperation='lighter';g.globalAlpha=cl(a);let d=g.createRadialGradient(x,y,0,x,y,r);d.addColorStop(0,'white');d.addColorStop(.23,col);d.addColorStop(1,col+'00');rect(x-r,y-r,r*2,r*2,d);g.restore()}
function path(i){let j=floor(i/3)+(i>=6?1:0),k=i%3,y=rows[j],z=rows[j+1],a=edges[j],b=edges[j+1];g.beginPath();g.moveTo(a[k],y);g.lineTo(a[k+1],y);g.lineTo(b[k+1],z);g.lineTo(b[k],z);g.closePath()}
function face(i,x,y,r){
 let u=[144,401,680,159,394,665,141,393,654,131,382,648][i],v=[118,132,130,472,471,490,1160,1160,1163,1477,1490,1486][i]
 g.save();g.beginPath();g.arc(x,y,r,0,7);g.clip();g.drawImage(A,u-78,v-70,156,156,x-r,y-r,2*r,2*r);g.restore()
}
function draw(){
 let p=t/duration,i=hero.i,water=i===7,shade=colors[i],expand=ult?ease((p-.07)*5)*(1-ease((p-.43)*5)):0,k=1-.12*expand,ox=389*(1-k),age=t-duration*.63
 rect(0,0,911,1727,'#04091b')
 let h=1727-1380*k,w=h*B.width/B.height
 g.drawImage(B,(778-w)/2,725*k,w,h)
 rect(0,725*k,778,h,'rgba(4,5,23,'+(.12+.36*expand)+')')
 for(let j=0;j<25;j++)glow((j*113+10*t)%778,1066-((j*33+35*t)%335),4+j%4,gold,.42)
 for(let u of players){
 let n=u.i,j=floor(n/3)+(n>=6?1:0),m=n%3,yy=n<6?0:1727*(1-k),cx=(edges[j][m]+edges[j][m+1]+edges[j+1][m]+edges[j+1][m+1])/4,cy=(rows[j]+rows[j+1])/2
 let target=targets.includes(u),shock=target&&hit?cl(1-age*3):0,dx=hero.team===u.team?0:shock*sin(age*85)*13,dy=n===i?(n<6?1:-1)*18*sin(PI*cl(p*4)):0
 boxes[n]=[ox+cx*k+dx,yy+cy*k+dy]
 g.save();g.translate(ox+dx,yy+dy);g.scale(k,k);path(n);g.clip()
 g.drawImage(A,0,rows[j],778,rows[j+1]-rows[j],0,rows[j],778,rows[j+1]-rows[j])
 let bottom=rows[j+1],bx=(edges[j+1][m]+edges[j+1][m+1])/2
 rect(0,bottom-48,778,48,'#060916');rect(bx-83,bottom-39,166,14,'#422b38');rect(bx-83,bottom-39,166*u.h/100,14,n<6?'#ff3752':'#60f270');rect(bx-83,bottom-27,166*u.s/55,8,ice)
 if(u.h){
 rect(bx-83,bottom-19,166*u.energy/100,8,gold)
 if(u.fx.stone)rect(0,0,778,1727,'#929598ba')
 let status=Object.keys(u.fx)[0]
 if(status)label(status.toUpperCase(),cx,cy+60,24,ice)
 }
 if(!u.h)rect(0,0,778,1727,'#060719dd')
 if(u.s){
 let d=g.createRadialGradient(cx,cy,15,cx,cy,108);d.addColorStop(0,'#2cbeff05');d.addColorStop(.8,'#1996f22a');d.addColorStop(1,'#58ffffaa');g.fillStyle=d;g.beginPath();g.arc(cx,cy,108,0,7);g.fill();ring(cx,cy,108,ice,3)
}
 if(shock&&u.msg!=="DODGE")glow(cx,cy,180,shade,shock)
 path(n);g.strokeStyle=n===i?gold:'#090917';g.lineWidth=n===i?13:6;g.stroke();g.restore()
 }
 g.save();g.beginPath();g.rect(0,0,778,1727);g.clip()
 let [ax,ay]=boxes[i],charge=ease((p-.04)/.35)*(1-ease((p-.44)/.23))
 if(!done)label(cast.kind==='skip'?(hero.h?'SKIP':'BURN KO'):hero.k[cast.kind+'Name']||'Attack',ax,ay+85*k,24,gold)
 if(ult&&charge>0&&cast.kind!=='skip'){
 let radius=charge*(water?173:106)
 glow(ax,ay,230,shade,charge*.6)
 g.save();g.globalCompositeOperation='lighter';g.globalAlpha=charge
 if(water){
 for(let z=0;z<10;z++){
 let r=radius+z*10,angle=z*2.4+t*4
 g.strokeStyle=z%2?'#339bff8a':'#52fffdad';g.lineWidth=3+z
 g.beginPath();g.arc(ax,ay,r,angle,angle+1.7);g.stroke()
 }
 }else if(i!==6){
 for(let j=0;j<6;j++){
 let a=j*PI/3+t*2
 g.strokeStyle=shade;g.lineWidth=4
 g.beginPath();g.arc(ax,ay,radius+12*sin(a),a,a+.74);g.stroke()
 glow(ax+radius*cos(a),ay+radius*sin(a),29,shade,.7)
 }
 }else{
 let d=g.createRadialGradient(ax,ay,0,ax,ay,radius)
 d.addColorStop(0,'#ffffe7');d.addColorStop(.8,'#ff9911');d.addColorStop(1,'#ff4215')
 g.fillStyle=d;g.beginPath();g.arc(ax,ay,radius,0,7);g.fill()
 for(let z=0;z<24;z++){let a=z*PI/12+t*.45,r=radius*(1.5+.46*sin(z*33+t*7));g.strokeStyle='#ff8422c0';g.lineWidth=4;g.beginPath();g.moveTo(ax+radius*cos(a),ay+radius*sin(a));g.lineTo(ax+r*cos(a),ay+r*sin(a));g.stroke()}
 }
 g.restore()
 }
 for(let u of targets){
 let [x,y]=boxes[u.i], [sx,sy]=boxes[i],f=cl((p-.43)*5)
 if(p>.29&&p<.83&&cast.kind!=='skip'){
  const v=cl((p-.29)/.34),alpha=cl((.83-p)/.16),a=sin(PI*v),q=hero.id
  g.save();g.lineCap='round';g.lineJoin='round';g.globalCompositeOperation='lighter'
  const tint=(col,w,f=1)=>{g.globalAlpha=alpha*f;g.strokeStyle=col;g.lineWidth=w;g.stroke()}
  const ray=(fn,col,width)=>{g.beginPath()
   for(let j=0;j<=26;j++){let r=max(0,v-(1-j/26)*.48),[px,py]=fn(r);if(j)g.lineTo(px,py);else g.moveTo(px,py)}
   tint(col,width*3,.13);tint(col,width,.54);tint('#fff4d8',width*.22,.86)}
  const point=(r,dx=0,dy=0)=>[sx+(x-sx)*r+sin(PI*r)*dx,sy+(y-sy)*r+sin(PI*r)*dy]
  if(cast.kind==='basic')ray(r=>point(r,40,-35),shade,5)
  else switch(q){
   case 'poseidon':
    for(let j=-2;j<=2;j++)ray(r=>point(r,j*29,-210+40*sin(r*8+t*5+j)),j%2?ice:'#267dff',10)
    break
   case 'ra':
    for(let j=-1;j<=1;j++)ray(r=>point(r,65*j,-110),j?'#ff740b':gold,j?5:17)
    break
   case 'isis':
    for(let j of [-1,1])ray(r=>point(r,j*125,-180),gold,7)
    break
   case 'medusa':
    for(let j of [-1,1])ray(r=>point(r,j*36*cos(14*r+t*7),j*30*sin(14*r+t*7)),'#64ff85',6)
    break
   case 'hel':
    ray(r=>point(r,18*sin(12*r),0),ice,6)
    break
   case 'nyx':
    ray(r=>point(r,115*sin(r*7),100*cos(r*7)),shade,8)
    break
   case 'hades':
    ray(r=>point(r,65,-140),'#b073ff',8)
    if(hit&&cast.e==='LifeDrain'){let b=cl(age/.25);glow(x+(ax-x)*b,y+(ay-y)*b,44,'#ed2b87',alpha)}
    break
   case 'anubis':
    for(let j of [-1,1])ray(r=>point(r,j*56,-30),j>0?'#cb72ff':gold,6)
    break
   case 'athena':
    ray(r=>point(r,0,0),gold,12);break
   case 'apep':
    ray(r=>point(r,60*sin(r*16+t*4),-80),shade,12);break
   case 'set':
    for(let j=0;j<3;j++)ray(r=>point(r,120-j*45,90-j*30),'#ff4914',8)
    break
   case 'amaterasu':
    for(let j of [-1,1])ray(r=>point(r,j*150,-60),'#ff7d94',6)
  }
  let radius=cl((p-.565)*10)*89
  if(radius>0&&cast.kind!=='basic'){
   g.translate(x,y);g.rotate(t*.5)
   let sides=q==='athena'?6:q==='hel'?6:q==='amaterasu'?12:q==='isis'?10:8
   for(let j=0;j<sides;j++){
    g.rotate(2*PI/sides);g.beginPath()
    if(q==='isis'||q==='amaterasu'){g.ellipse(radius*.76,0,radius*.57,radius*.16,.34,0,2*PI)}
    else if(q==='athena'||q==='anubis'){g.moveTo(radius,0);g.lineTo(radius*cos(2*PI/sides),radius*sin(2*PI/sides))}
    else if(q==='nyx'||q==='hades'){g.arc(radius*.6,0,radius*.52,0,PI)}
    else if(q==='poseidon'||q==='apep'){g.arc(0,0,radius+j*3,0,PI*.45)}
    else if(q==='medusa'){g.moveTo(radius,0);g.quadraticCurveTo(radius*.3,radius*.36,0,0)}
    else {g.moveTo(radius*.36,0);g.lineTo(radius*1.39,0);g.lineTo(radius*.7,8)}
    tint(shade,10,.36);tint('#fff5da',2,.85)
   }
  }
  g.restore()
 }
 if(hit&&age<.9){
 if(u.fx.burn&&cast.e==="BurningWave")for(let z=0;z<14;z++)glow(x+sin(z*42)*90,y+90-((age*200+z*31)%170),29,'#ff4500',.47)
 if(cast.e.startsWith("Heal")){rect(x-9,y-39,18,78,"#66ff9b");rect(x-39,y-9,78,18,"#66ff9b")}
 if(u.fx.slow&&cast.e==="FrostStrike")for(let j=0;j<6;j++){let a=j*PI/3;g.beginPath();g.moveTo(x,y);g.lineTo(x+cos(a)*80,y+sin(a)*80);g.strokeStyle=ice;g.lineWidth=4;g.stroke()}
 
 if(ult)for(let j=0;j<16;j++){let a=j*2.4,r=age*(90+j*14);glow(x+cos(a)*r,y+sin(a)*r-90*age,10+j%6,shade,cl(1-age*1.6))}

 g.save();g.globalAlpha=cl((.9-age)*4);if(water)ring(x,y,85+30*sin(age*4),ice,6)
 label(u.msg,x,y-60*age,32,water?ice:gold);g.restore()}
 }
 g.restore();rect(778,0,133,1727,'#08132b');rect(778,0,3,1727,gold)
 label('×'+speed,845,62,38,ice);label(paused?'PLAY':'II',845,159,31,ice)
 label('R '+turn,845,226,27,gold);label('SPD',845,277,25,ice)
 order().forEach((u,z)=>{
 let y=350+z*94,spent=z>0&&u.used
 g.save()
 if(!z)rect(783,y-45,127,93,'#5c4017')
 if(spent)g.globalAlpha=.54
 face(u.i,822,y-5,34);ring(822,y-5,35,!z?gold:u.i<6?'#ff6477':ice,!z?5:3)
 label(!z?(extra||bonus?'+1':'▶'):spent?'✓':u.buff>0?'↑':u.buff<0?'↓':z+1,880,y-18,25,spent?ice:u.buff<0?'#ff7373':u.buff>0?'#7bff9d':gold)
 rect(836,y+4,72,37,'#061022');label(u.spd+u.buff,872,y+23,31,u.buff>0?'#7bff9d':u.buff<0?'#ff7373':'#fff')
 g.restore()
 })
 label("KITS",845,1502,25,gold);label(demo?"EXIT":"NEXT",845,1610,27,ice)
  if(inspect>=0||done){rect(0,0,911,1727,'#020617e6');if(inspect>=0){let u=players[inspect];face(inspect,455,663,210);ring(455,663,212,gold,6);label(u.name,455,960,61,gold);label('HP '+u.h+'    SPD '+(u.spd+u.buff)+'    WARD '+u.s,455,1050,35);label(u.k.skillName+'  /  '+u.k.ultimateName,455,1120,27,gold);label('TAP TO CLOSE',455,1190,27,ice)}else label('BATTLE OVER  /  REPLAY',455,865,47,gold)}
}
function tap(x,y){if(demo){demo.end=true;return}if(done){location.reload();return}if(inspect>=0){inspect=-1;return}if(x>778){if(y<120)speed=speed%3+1;else if(y<230)paused=!paused;else if(y>=303&&y<1431){let u=order()[floor((y-303)/94)];if(u)inspect=u.i}else if(y>1435&&y<1550)openKits();else if(y>=1550){if(!hit)apply();next()}return}
let id=boxes.findIndex(([a,b])=>Math.abs(x-a)<110&&Math.abs(y-b)<140);if(id>=0)inspect=id}
return {draw,advance,tap,order:()=>order().map(u=>u.i),state:()=>[hero.i,turn,queue().map(u=>u.i),players.map(u=>[u.h,u.s]),done]}
}
