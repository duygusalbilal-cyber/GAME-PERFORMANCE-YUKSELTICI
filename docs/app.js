const $=id=>document.getElementById(id), ctx=document.querySelector('canvas').getContext('2d');
function draw(t){
 ctx.clearRect(0,0,600,160);
 for(let i=0;i<80;i++){
  ctx.fillStyle=i%4?'#62ebc6':'#9bbaff';
  const h=10+110*Math.pow(Math.sin(i/10+t/600),2)*Math.abs(Math.cos(i/18-t/900));
  ctx.fillRect(i*7.5,80-h/2,4,h);
 }
}
draw(0);
try{$('past').textContent=localStorage.pulse||''}catch{}
let frame;
function stop(msg){cancelAnimationFrame(frame);$('result').textContent=msg;$('start').disabled=false}
document.addEventListener('visibilitychange',()=>{if(document.hidden&&$('start').disabled)stop('Test kesildi. Sayfayı açık tutun.')});
$('start').onclick=()=>{
 $('start').disabled=true;
 let begin,last;const gaps=[];
 function tick(t){
  if(begin===undefined)begin=t;else gaps.push(t-last);
  last=t;draw(t);
  const elapsed=t-begin;
  if(elapsed<10000){
   $('result').textContent=Math.ceil((10000-elapsed)/1000)+' saniye kaldı';
   frame=requestAnimationFrame(tick);return
  }
  gaps.sort((a,b)=>a-b);
  const score=(gaps.length*1000/elapsed).toFixed(1)+' FPS · P95 '+gaps[Math.ceil(gaps.length*.95)-1].toFixed(1)+' ms';
  stop(score);
  try{localStorage.pulse='Son test · '+score;$('past').textContent=localStorage.pulse}catch{}
 }
 frame=requestAnimationFrame(tick)
};
if('serviceWorker' in navigator)navigator.serviceWorker.register('./sw.js').then(()=>navigator.serviceWorker.ready).then(()=>{$('offline').textContent='Akıcılık testi çevrimdışı kullanıma hazır.'}).catch(()=>{});
