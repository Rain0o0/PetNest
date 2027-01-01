(() => {
  const id = key => document.getElementById(key);
  const cast = [...document.querySelectorAll('[data-pet]')];
  const actions = [
    ['violin', '小提琴'],
    ['code', '写代码'],
    ['kite', '放风筝'],
    ['noodles', '吃面'],
    ['nap', '午睡']
  ];
  const query = new URLSearchParams(location.search);
  const reduced = matchMedia('(prefers-reduced-motion: reduce)');
  let current = cast.find(el => el.dataset.pet === query.get('pet')) || cast[0];
  let index = Math.max(0, actions.findIndex(a => a[0] === query.get('act')));
  let paused = reduced.matches;
  let serial = 0;
  const sprite = id('pet');

  function transport(button, playing, label) {
    const title = (playing ? '暂停' : '播放') + label;
    button.setAttribute('aria-label', title);
    button.title = title;
    button.querySelector('use').setAttribute('href', playing ? '#stop-icon' : '#play-icon');
  }

  function show() {
    const key = ++serial;
    const [act, label] = actions[index];
    const who = current.dataset.pet;
    cast.forEach(el => el.setAttribute('aria-pressed', el === current));
    id('segment').style.transform = 'rotate(' + (index * 72 - 119) + 'deg)';
    id('position').textContent = String(index + 1).padStart(2, '0');
    id('action').textContent = label;
    sprite.alt = current.textContent.trim() + ' · ' + label;
    sprite.src = 'assets/' + who + (act === 'kite' ? '' : '-' + act) + '.png';
    id('status').textContent = sprite.alt;
    transport(id('pause'), !paused, '动画');
    if (paused) return;
    const motion = new Image();
    motion.onload = () => { if (key === serial) sprite.src = motion.src; };
    motion.onerror = () => {
      if (key !== serial) return;
      paused = true;
      transport(id('pause'), false, '动画');
      id('status').textContent = '动画加载失败，可重新播放。';
    };
    motion.src = 'assets/' + who + '-' + act + '.webp';
  }

  function step(offset) {
    index = (index + offset + actions.length) % actions.length;
    show();
  }

  cast.forEach(el => el.onclick = () => { current = el; show(); });
  id('pause').onclick = () => { paused = !paused; show(); };
  for (const key of ['actor', 'action', 'next', 'prev']) {
    id(key).onclick = () => step(key === 'prev' ? -1 : 1);
  }
  document.querySelector('.stage').onkeydown = event => {
    if (event.key !== 'ArrowLeft' && event.key !== 'ArrowRight') return;
    event.preventDefault();
    step(event.key === 'ArrowLeft' ? -1 : 1);
  };
  reduced.addEventListener('change', () => { paused = reduced.matches; show(); });
  show();

  const shots = [...document.querySelectorAll('[data-shot]')];
  const screen = id('screen');
  const gallery = document.querySelector('.gallery');
  const detail = id('detail');
  shots.forEach(button => {
    button.onclick = () => {
      shots.forEach(el => {
        el.setAttribute('aria-pressed', el === button);
        el.setAttribute('aria-expanded', el === button);
        id(el.getAttribute('aria-controls')).hidden = el !== button;
      });
      screen.src = 'assets/' + button.dataset.shot + '.png';
      screen.alt = button.textContent + (button.dataset.shot === 'chat' ? '示例' : '实机画面');
      gallery.setAttribute('aria-label', '放大' + screen.alt);
    };
  });
  gallery.onclick = () => {
    id('zoom').src = screen.src;
    id('zoom').alt = screen.alt;
    detail.showModal();
    detail.scrollTo(0, 0);
  };
  detail.onclick = e => { if (e.target === detail || e.target === id('zoom')) detail.close(); };

  let copied;
  id('quick-share').onclick = id('share').onclick = async () => {
    const url = new URL(location.href);
    url.search = new URLSearchParams({pet:current.dataset.pet, act:actions[index][0]});
    url.hash = '';
    try {
      if (navigator.share) await navigator.share({url:url.href, title:'PetNest · ' + sprite.alt});
      else {
        await navigator.clipboard.writeText(url.href);
        id('copy-state').textContent = id('share').textContent = '链接已复制';
        clearTimeout(copied);
        copied = setTimeout(() => {
          id('copy-state').textContent = '';
          id('share').textContent = '分享预览';
        }, 2400);
      }
    } catch (e) {
      if (e.name !== 'AbortError') prompt('复制分享链接', url.href);
    }
  };

  const play = id('replay');
  const scrub = id('scrub');
  const canvas = id('sample');
  const work = id('work');
  const time = id('time');
  const sampleURL = 'assets/cape-code.webp';
  let decoder, timer, cursor = 0, reading = false, simple = false;
  let playing = false, initialized = false, pending = -1;

  function stop() {
    playing = false;
    clearInterval(timer);
    transport(play, false, '工作动画');
  }

  function previewOnly() {
    stop();
    simple = true;
    decoder?.close();
    decoder = null;
    canvas.hidden = true;
    work.hidden = false;
    scrub.hidden = true;
    time.textContent = '播放动作';
    id('demo-intro').textContent = '先试做一段「伏案打工」，对照原画检查眨眼和落指的位置。';
  }

  // 用页面已有的动画样片逐帧预览；拖动时只解码最后选中的帧。
  async function frame(n) {
    if (!decoder || simple) return;
    cursor = pending = n;
    scrub.value = n;
    time.textContent = (n / 10).toFixed(1) + ' s';
    scrub.setAttribute('aria-valuetext', (n / 10).toFixed(1) + ' 秒');
    if (reading) return;
    reading = true;
    try {
      while (pending >= 0) {
        const at = pending;
        pending = -1;
        const result = await decoder.decode({frameIndex:at});
        try {
          const ctx = canvas.getContext('2d');
          ctx.clearRect(0, 0, canvas.width, canvas.height);
          ctx.drawImage(result.image, 0, 0, canvas.width, canvas.height);
          work.hidden = true;
          canvas.hidden = false;
        } finally { result.image.close(); }
      }
    } catch { previewOnly(); }
    finally { reading = false; }
  }

  async function initDemo() {
    if (initialized) return;
    initialized = true;
    if (!window.ImageDecoder || location.protocol === 'file:') return previewOnly();
    try {
      const response = await fetch(sampleURL);
      if (!response.ok) throw Error();
      decoder = new ImageDecoder({data:await response.arrayBuffer(), type:'image/webp'});
      await decoder.tracks.ready;
      const count = decoder.tracks.selectedTrack.frameCount;
      if (count < 2) throw Error();
      scrub.max = count - 1;
      scrub.disabled = false;
      await frame(Math.floor(count * 0.3));
    } catch { previewOnly(); }
  }

  function playback() {
    if (simple) {
      playing = !playing;
      work.src = playing ? sampleURL : 'assets/cape-code.png';
      time.textContent = playing ? '暂停动作' : '播放动作';
    } else if (playing) stop();
    else {
      playing = true;
      timer = setInterval(() => frame(cursor >= +scrub.max ? 0 : cursor + 1), 100);
    }
    transport(play, playing, '工作动画');
  }

  let ready;
  const load = () => ready ??= initDemo();
  play.onclick = async () => { await load(); playback(); };
  scrub.oninput = () => { stop(); frame(+scrub.value); };
  if ('IntersectionObserver' in window) {
    const observer = new IntersectionObserver(entries => {
      if (entries[0].isIntersecting) load();
      else if (playing) playback();
    }, {rootMargin:'120px'});
    observer.observe(id('demo'));
  } else load();
  document.addEventListener('visibilitychange', () => {
    if (document.hidden && playing) playback();
  });
})();
