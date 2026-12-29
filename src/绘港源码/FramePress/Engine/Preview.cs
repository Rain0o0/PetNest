using System.Text.Json;

namespace PetNest.Frames;

internal static class Preview
{
    internal static string Html(Output output,Clip[] scenes)
    {
        var shots=scenes.Select((c,i)=>new {id=c.Id,title=c.Title,category=c.Group,n=c.Length,ms=output.Results[i].Ms});
        string data=JsonSerializer.Serialize(shots);
        string title=scenes.Length==1?"单段试做":"动作预览";
        return """
<!doctype html>
<html lang="zh-CN">
<meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<meta http-equiv="Content-Security-Policy" content="default-src 'none'; img-src 'self' file:; script-src 'unsafe-inline'; style-src 'unsafe-inline'">
<title>PetNest · {TITLE}</title>
<style>
:root{color-scheme:light dark;--bg:#f3f6f2;--ink:#172d32;--line:#c0d3cf;--accent:#09685d;--muted:#516568;--pad:#fff}
@media(prefers-color-scheme:dark){:root{--bg:#0e191e;--ink:#ecf7f3;--line:#425b5b;--pad:#1b2b30;--accent:#90e6c9;--muted:#afc3c5}}
*{box-sizing:border-box}body{background:var(--bg);color:var(--ink);font:16px/1.6 "Segoe UI","Microsoft YaHei",sans-serif;margin:0}
main{max-width:870px;margin:5vh auto;padding:20px}header,.row{display:flex;gap:10px;align-items:center;flex-wrap:wrap}
header{justify-content:space-between;border-bottom:1px solid var(--line);margin-bottom:22px}
h1{font-size:24px}small{font-size:14px;color:var(--muted)}.view{display:grid;grid-template-columns:1.4fr 1fr;gap:24px;align-items:center}
figure{background-color:#fff;background-image:conic-gradient(#edf2ef 25%,transparent 0 50%,#edf2ef 0 75%,transparent 0);background-size:24px 24px;border:1px solid var(--line);border-radius:14px;margin:0;cursor:pointer}
figure.dark{background:#1f3038}img{display:block;width:100%;max-width:480px;aspect-ratio:1;margin:auto}
button,select,input{font:inherit;accent-color:var(--accent);cursor:pointer}button,select{padding:8px 14px;color:var(--ink);background:var(--pad);border:1px solid var(--line);border-radius:8px;min-height:42px}
button:hover,select:hover{border-color:var(--accent)}button:focus-visible,select:focus-visible,input:focus-visible{outline:3px solid var(--accent);outline-offset:2px}
select,input{width:100%;min-width:0;margin:6px 0 15px}#play{font-weight:600;color:var(--accent);min-width:86px}#id{font-variant-numeric:tabular-nums}
p{font-size:14px;color:var(--muted);margin:16px 0}#issue{color:var(--ink)}
@media(max-width:690px){main{margin:0 auto;padding:16px}.view{grid-template-columns:minmax(0,1fr);gap:18px}figure{max-width:400px;margin:auto;width:100%}header{margin-bottom:12px}h1{margin:8px 0}}
</style>
<main><header><h1>{TITLE}</h1><small>PetNest　/　384 × 384</small></header>
<div class="view"><figure id="back"><img alt="动作当前帧" id="frame"></figure><section>
<label for="list">动作</label><select id="list"></select><div id="id"></div>
<input type="range" aria-label="当前帧" id="slider" min="0" value="0">
<div class="row"><button id="prev">上一帧</button><button id="play">暂停</button><button id="next">下一帧</button></div>
<p id="issue" role="status"></p><div class="row"><button id="theme">深色底</button><button id="flow" hidden>试看打工流程</button></div>
<p>{TIP}</p></section></div></main>
<script>
const shots={DATA},el=id=>document.getElementById(id),menu=el('list'),slider=el('slider'),frame=el('frame'),play=el('play'),back=el('back'),flow=el('flow');
const work=['a053','a103','a054','a100','a055','a056'].map(id=>shots.findIndex(x=>x.id===id)).filter(i=>i>=0);
let n=0,current=0,timer,run=!matchMedia('(prefers-reduced-motion:reduce)').matches,sequence=-1,cache=[];
for(const item of shots) menu.add(new Option(item.category+' · '+item.title,item.id));
function present(i){
 const a=shots[current];n=(i+a.n)%a.n;slider.value=n;
 frame.src=cache[n].src;
 el('id').textContent=a.id+'　'+(n+1)+' / '+a.n+' 帧　'+a.ms+' ms';
}
function cue(i){
 current=i;menu.selectedIndex=i;
 const a=shots[i];slider.max=a.n-1;
 cache=Array.from({length:a.n},(_,k)=>{const im=new Image();im.src='animations/'+a.id+'/frame_'+k+'_'+a.ms+'.png';return im});
 el('issue').textContent='';present(0);schedule();
}
function schedule(){
 clearTimeout(timer);play.textContent=run?'暂停':'播放';
 if(run&&!document.hidden)timer=setTimeout(()=>{
  if(n===shots[current].n-1&&sequence>=0){sequence=(sequence+1)%work.length;cue(work[sequence]);return}
  present(n+1);schedule()
 },shots[current].ms);
}
function stopFlow(){sequence=-1;flow.textContent='试看打工流程'}
function step(i){run=false;stopFlow();present(i);schedule()}
menu.onchange=()=>{stopFlow();cue(menu.selectedIndex)};
frame.onerror=()=>{run=false;schedule();el('issue').textContent='帧图缺失。请把预览文件和 animations 文件夹放在一起。'};
slider.oninput=()=>step(Number(slider.value));el('prev').onclick=()=>step(n-1);el('next').onclick=()=>step(n+1);
play.onclick=back.onclick=()=>{run=!run;schedule()};
el('theme').onclick=()=>{el('theme').textContent=back.classList.toggle('dark')?'方格底':'深色底'};
flow.hidden=work.length<2;flow.onclick=()=>{if(sequence>=0){stopFlow();return}sequence=0;flow.textContent='结束连播';run=true;cue(work[0])};
document.addEventListener('visibilitychange',schedule);cue(0);
</script></html>
""".Replace("{TITLE}",title).Replace("{DATA}",data).Replace("{TIP}",scenes.Length==1?
            "只生成了这一段。确认角色没有变形，再制作整包。":"导入时选择本页所在的文件夹。");
    }
}
