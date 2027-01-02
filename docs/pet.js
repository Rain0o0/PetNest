(() => {
  const id = key => document.getElementById(key);
  const cast = [...document.querySelectorAll('[data-pet]')];
  const signature = {tide:'掌心小鲸', cape:'打字机', pear:'接星星'};
  const media = (role, action, ext) => 'assets/' + role + '-' + action + '.' + ext + '?v=4';
  const actions = [
    ['special'],
    ['hello', '打招呼'],
    ['read', '翻书'],
    ['code', '写代码'],
    ['violin', '小提琴'],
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
    const who = current.dataset.pet;
    const [act, label = signature[who]] = actions[index];
    cast.forEach(el => el.setAttribute('aria-pressed', el === current));
    id('segment').style.transform = 'rotate(' + (index * 360 / actions.length - 108) + 'deg)';
    id('position').textContent = String(index + 1).padStart(2, '0');
    id('action').textContent = label;
    sprite.alt = current.textContent.trim() + ' · ' + label;
    sprite.src = media(who, act, 'png');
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
    motion.src = media(who, act, 'webp');
  }

  function step(offset) {
    index = (index + offset + actions.length) % actions.length;
    show();
  }

  cast.forEach(el => el.onclick = () => {
    if (current !== el) {
      current = el;
      selectDemo();
    }
    show();
  });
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
  const interval = 58;
  let demo, near = false;
  let timer, playing = false;

  function stop() {
    playing = false;
    clearInterval(timer);
    transport(play, false, '工作动画');
  }

  function previewOnly(track) {
    if (track !== demo) return;
    stop();
    track.simple = true;
    track.decoder?.close();
    track.decoder = null;
    canvas.hidden = true;
    work.hidden = false;
    scrub.hidden = true;
    time.textContent = '播放动作';
    id('demo-intro').textContent = '点播放，对照原画查看工作时的动作。';
  }

  // 用页面已有的动画样片逐帧预览；拖动时只解码最后选中的帧。
  async function frame(n) {
    const track = demo;
    if (!track.decoder || track.simple) return;
    track.cursor = track.pending = n;
    scrub.value = n;
    const timestamp = (n * interval / 1000).toFixed(2);
    time.textContent = timestamp + ' s';
    scrub.setAttribute('aria-valuetext', timestamp + ' 秒');
    if (track.reading) return;
    track.reading = true;
    try {
      while (track === demo && track.pending >= 0) {
        const at = track.pending;
        track.pending = -1;
        const result = await track.decoder.decode({frameIndex:at});
        try {
          if (track !== demo) return;
          const ctx = canvas.getContext('2d');
          ctx.clearRect(0, 0, canvas.width, canvas.height);
          ctx.drawImage(result.image, 0, 0, canvas.width, canvas.height);
          work.hidden = true;
          canvas.hidden = false;
        } finally { result.image.close(); }
      }
    } catch { previewOnly(track); }
    finally { track.reading = false; }
  }

  async function initDemo(track) {
    if (!window.ImageDecoder || location.protocol === 'file:') return previewOnly(track);
    try {
      const response = await fetch(track.clip, {signal:track.abort.signal});
      if (!response.ok) throw Error();
      const data = await response.arrayBuffer();
      if (track !== demo) return;
      track.decoder = new ImageDecoder({data, type:'image/webp'});
      await track.decoder.tracks.ready;
      if (track !== demo) return;
      const count = track.decoder.tracks.selectedTrack.frameCount;
      if (count < 2) throw Error();
      scrub.max = count - 1;
      scrub.disabled = false;
      await frame(Math.floor(count * 0.3));
    } catch { previewOnly(track); }
  }

  function playback() {
    if (demo.simple) {
      playing = !playing;
      work.src = playing ? demo.clip : demo.poster;
      time.textContent = playing ? '暂停动作' : '播放动作';
    } else if (playing) stop();
    else {
      playing = true;
      timer = setInterval(() => frame(demo.cursor >= +scrub.max ? 0 : demo.cursor + 1), interval);
    }
    transport(play, playing, '工作动画');
  }

  const load = () => demo.ready ??= initDemo(demo);

  function selectDemo() {
    stop();
    demo?.abort.abort();
    demo?.decoder?.close();
    const who = current.dataset.pet;
    const name = current.textContent.trim();
    demo = {clip:media(who, 'code', 'webp'), poster:media(who, 'code', 'png'),
      cursor:0, pending:-1, abort:new AbortController()};
    id('art-caption').textContent = name + ' · 原画';
    id('original').src = media(who, 'art', 'png');
    id('original').alt = name + '的原始立绘';
    work.src = demo.poster;
    work.alt = name + '在电脑前工作';
    canvas.setAttribute('aria-label', name + '的工作动画');
    canvas.hidden = true;
    work.hidden = false;
    scrub.hidden = false;
    scrub.disabled = true;
    scrub.value = 0;
    time.textContent = '0.00 s';
    if (near) load();
  }

  selectDemo();
  play.onclick = async () => {
    const track = demo;
    await load();
    if (track === demo) playback();
  };
  scrub.oninput = () => { stop(); frame(+scrub.value); };
  if ('IntersectionObserver' in window) {
    const observer = new IntersectionObserver(entries => {
      near = entries[0].isIntersecting;
      if (near) load();
      else if (playing) playback();
    }, {rootMargin:'120px'});
    observer.observe(id('demo'));
  } else { near = true; load(); }
  document.addEventListener('visibilitychange', () => {
    if (document.hidden && playing) playback();
  });
})();
