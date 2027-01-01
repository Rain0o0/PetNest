(() => {
  const el = id => document.getElementById(id);
  const maps = [
    {n:4,rocks:[2,5,9],lights:[4,10],sand:[],pools:[],extra:4},
    {n:5,rocks:[1,5,12,18,22],lights:[9,15,16,7],sand:[0,3,6],pools:[14,21,23],extra:1}
  ];
  const art = {
    sea:'<path d="M12 27q5 -5 10 0t10 0t10 0t10 0M18 36q5 -5 10 0t10 0t10 0" stroke="#7bbbc1" stroke-width="3" fill="none"/>',
    boat:'<path d="M29 5V39H7Z" fill="#fffad5"/><path d="M35 14V39H54Z" fill="#fff9ed"/><path d="M4 43H60L49 56H17Z" fill="#eb7042"/>',
    tower:'<path d="M18 56L25 20H39L46 56Z" fill="#fff9dc"/><path fill="#eb694c" d="M23 32H41L43 41H21Z" stroke="none"/><path fill="#ffd466" d="M23 13H41V23H23Z"/><path d="M16 14L32 2L48 14ZM15 24H49M8 56H56" fill="#eb694c"/>',
    light:'<circle cx="26" cy="20" r="6" fill="#fff5ac"/><path d="M10 52L17 29Q26 20 35 29L42 52Z" fill="#ffde74"/><path d="M15 36H37L39 43H13Z" fill="#ed7043" stroke="none"/><path d="M6 53H47"/>',
    rock:'<path d="M4 48L17 24L24 28L30 12L49 23L60 49Z" fill="#879dab"/><path d="M30 13L23 28L37 35L32 23L48 24Z" stroke="none" fill="#c7d4d5"/>',
    sand:'<path d="M5 33Q23 6 53 27L59 36Q31 53 5 33Z" fill="#ffdfa0"/><path d="M10 42Q34 56 54 44" fill="none"/>',
    pool:'<path d="M6 30C6 8 57 8 57 30S17 52 17 32S48 16 45 32Q41 41 33 35" fill="none" stroke="#547c9f" stroke-width="5"/>'
  };
  const words = {sea:'海面',tower:'白灯塔',light:'浮灯',rock:'礁石',boat:'船',pool:'漩涡',sand:'浅滩'};
  let level, map, state, past, budget, optimum;
  const goal = () => map.n-1;
  const won = s => s.pos === goal() && s.collected === map.lights.length;
  const board = el('board');

  // 和桌面版一样，停船等潮也消耗一格油。
  function travel(s,to) {
    const n = map.n;
    const dist = Math.abs(s.pos%n-to%n)+Math.abs(Math.floor(s.pos/n)-Math.floor(to/n));
    if (map.rocks.includes(to) || dist>1 || (!dist && !level)) return null;
    if (dist && map.sand.includes(to) && s.low) return null;
    return {pos:to,collected:s.collected+Number(to===map.lights[s.collected]),low:level && !s.low,spent:s.spent+(dist && map.pools.includes(to)?3:1)};
  }
  // 用最少耗油量算提示，避开回头路和高耗油的捷径。
  function route(s) {
    const queue=[{s,path:[]}], visited=new Set();
    while(queue.length) {
      queue.sort((a,b)=>a.s.spent-b.s.spent);
      const {s:here,path}=queue.shift();
      const key=[here.pos,here.collected,here.low].join('/');
      if (visited.has(key)) continue;
      visited.add(key);
      if (won(here)) return {cost:here.spent,path};
      for(let i=0;i<map.n**2;i++){
        const next=travel(here,i);
        if(next) queue.push({s:next,path:[...path,i]});
      }
    }
    return {cost:Infinity,path:[]};
  }
  function draw() {
    const done=won(state);
    const path=route(state);
    el('aim').textContent=done?'已靠岸':state.collected===map.lights.length?'回白灯塔':'收取 '+(state.collected+1)+' 号灯';
    el('fuel').textContent='余油 '+(budget-state.spent)+' / '+budget;
    el('tide').textContent=level?(state.low?'退潮':'涨潮'):'';
    el('wait').hidden=!level;
    el('undo').disabled=!past.length;
    el('wait').disabled=done || state.spent===budget;
    el('tip').disabled=done || path.cost>budget;
    el('feedback').textContent=done?'浮灯全部到港，用油 '+state.spent+' 格。'+(state.spent===optimum?'已走完最省油的航线。':'最省油的走法只用 '+optimum+' 格。'):
      path.cost>budget?'余油不足，撤销后换条航线。':level?'浅黄色是浅滩，绿框标出可走的位置。':'绿框标出下一步可到达的位置。';
    [...board.children].forEach((tile,i)=>{
      const light = map.lights.indexOf(i);
      const target = state.pos===i ? 'boat' : i===goal()?'tower':map.rocks.includes(i)?'rock':map.pools.includes(i)?'pool':map.sand.includes(i)?'sand':light>=state.collected?'light':'sea';
      const step=travel(state,i);
      const open=step && step.spent<=budget && !done && i!==state.pos;
      tile.className='tile '+target+(target==='boat'?' current':open?' open':'')+(target==='light'&&light===state.collected?' goal':'');
      const mark=target==='pool'?'3':target==='light'?light+1:'';
      tile.innerHTML='<svg aria-hidden="true" viewBox="0 0 64 64" stroke="#235566" stroke-width="3" stroke-linejoin="round" stroke-linecap="round">'+art[target]+'</svg>'+(mark?'<small>'+mark+'</small>':'');
      const label=(Math.floor(i/map.n)+1)+' 行 '+(i%map.n+1)+' 列，'+words[target]+(mark?' '+mark:'')+(open?'，可航行':'');
      tile.setAttribute('aria-label',label);
      tile.title=label;
    });
  }
  function move(to) {
    if (won(state)) return;
    const next=travel(state,to);
    if(!next || next.spent>budget) {
      el('feedback').textContent=map.rocks.includes(to)?'这里有礁石。':map.sand.includes(to)&&state.low?'浅滩退潮了，等一轮再走。':next?'余油不足，请撤销上一步。':'每次只能向上、下、左、右走一格。';
      return;
    }
    past.push(state);
    state=next;
    draw();
  }
  function start(id) {
    level=id; map=maps[level]; past=[];
    state={pos:map.n*(map.n-1),collected:0,low:0,spent:0};
    optimum=route(state).cost;
    budget=optimum+map.extra;
    board.style.setProperty('--n',map.n);
    board.replaceChildren();
    for(let i=0;i<map.n**2;i++){
      const tile=document.createElement('button');
      tile.onclick=()=>move(i);
      board.append(tile);
    }
    el('easy').setAttribute('aria-pressed',!id);
    el('hard').setAttribute('aria-pressed',Boolean(id));
    el('rules').textContent=id?'每步换潮。涨潮时能进入浅滩，漩涡耗 3 格油。走一格或原地等潮都耗 1 格油。':'每走一格耗一格油，礁石不能通行。';
    draw();
  }
  el('undo').onclick=()=>{if(past.length){state=past.pop();draw();}};
  el('wait').onclick=()=>move(state.pos);
  el('tip').onclick=()=>{
    const at=route(state).path[0];
    if(at===undefined)return;
    board.children[at].classList.add('tip');
    el('feedback').textContent=at===state.pos?'先在原地等一轮。':'橙框标出了下一步。';
  };
  el('easy').onclick=()=>start(0);
  el('hard').onclick=()=>start(1);
  el('reset').onclick=()=>start(level);
  el('play').addEventListener('keydown',event=>{
    const directions={ArrowLeft:-1,ArrowRight:1,ArrowUp:-map.n,ArrowDown:map.n};
    if(event.altKey || event.ctrlKey || event.metaKey || !Object.hasOwn(directions,event.key))return;
    event.preventDefault();
    const to=state.pos+directions[event.key];
    if(to>=0 && to<map.n**2)move(to);
    board.children[state.pos].focus({preventScroll:true});
  });
  start(new URLSearchParams(location.search).get('level')==='tide' ? 1 : 0);
})();
