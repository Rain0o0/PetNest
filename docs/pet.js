(() => {
  const byId = id => document.getElementById(id);
  const cast = [...document.querySelectorAll('[data-pet]')];
  const actions = [
    ['kite','放风筝','我去放风筝。'],
    ['code','写代码','我也要上班。'],
    ['noodles','吃长面','面可不等人。'],
    ['nap','午睡','我眯一会儿。'],
    ['violin','拉琴','我练会儿琴。']
  ];
  const query = new URLSearchParams(location.search);
  let current = cast.find(el => el.dataset.pet === query.get('pet')) || cast[0];
  let index = Math.max(0, actions.findIndex(a => a[0] === query.get('act')));
  let paused = matchMedia('(prefers-reduced-motion: reduce)').matches;
  let serial = 0;
  const sprite = byId('pet');
  const status = byId('status');

  // 先显示正式版里的一帧，网络较慢时切换也能立即看见角色。
  function show() {
    const key = ++serial;
    const [act,label,caption] = actions[index];
    const who = current.dataset.pet;
    const still = 'assets/' + who + (index ? '-' + act : '') + '.png';
    cast.forEach(el => el.setAttribute('aria-pressed',el === current));
    byId('line').textContent = caption;
    byId('action').textContent = label;
    sprite.alt = current.textContent + ' · ' + label;
    sprite.src = still;
    status.textContent = sprite.alt;
    byId('pause').textContent = paused ? '▶' : 'Ⅱ';
    byId('pause').title = paused ? '播放动画' : '暂停动画';
    byId('pause').setAttribute('aria-label',byId('pause').title);
    if (!paused) {
      const motion = new Image();
      motion.onload = () => { if (key === serial) sprite.src = motion.src; };
      motion.src = 'assets/' + who + '-' + act + '.webp';
    }
  }
  cast.forEach(el => el.onclick = () => { current = el; show(); });
  byId('pause').onclick = () => { paused = !paused; show(); };
  for (const id of ['actor','action','next','prev']) {
    byId(id).onclick = () => { index = (index + (id === 'prev' ? -1 : 1) + actions.length) % actions.length; show(); };
  }
  document.querySelectorAll('[data-shot]').forEach(button => {
    button.onclick = () => {
      document.querySelectorAll('[data-shot]').forEach(el => el.setAttribute('aria-pressed',el === button));
      byId('screen').src = 'assets/' + button.dataset.shot + '.png';
      byId('screen').alt = button.textContent + '实机画面';
    };
  });
  // 分享链接保留当前角色和动作。
  byId('quick-share').onclick = byId('share').onclick = async () => {
    const url = new URL(location.href);
    url.search = new URLSearchParams({pet:current.dataset.pet,act:actions[index][0]});
    url.hash = '';
    try {
      if (navigator.share) await navigator.share({url:url.href,title:'PetNest · '+sprite.alt});
      else {
        await navigator.clipboard.writeText(url.href);
        byId('copy-state').textContent = '已复制链接';
        setTimeout(() => byId('copy-state').textContent = '', 2500);
        byId('share').textContent = '已复制链接';
        setTimeout(() => byId('share').textContent = '分享桌宠', 2500);
      }
    } catch (e) {
      if (e.name !== 'AbortError') prompt('复制分享链接',url.href);
    }
  };
  show();
})();
