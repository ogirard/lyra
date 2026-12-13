(function () {
  var d = document.documentElement;
  var store = window.localStorage;
  var themes = ['auto', 'light', 'dark'];
  var labels = { de: { auto: 'Auto', light: 'Hell', dark: 'Dunkel' }, en: { auto: 'Auto', light: 'Light', dark: 'Dark' } };

  function lang() { return d.dataset.lang === 'en' ? 'en' : 'de'; }
  function theme() { return store.getItem('lyra-theme') || 'auto'; }
  function dark() {
    var t = theme();
    return t === 'dark' || (t === 'auto' && window.matchMedia('(prefers-color-scheme: dark)').matches);
  }

  function refresh() {
    var mode = dark() ? 'dark' : 'light';
    document.querySelectorAll('img[data-shot]').forEach(function (img) {
      img.src = 'img/screens/' + img.dataset.shot + '-' + lang() + '-' + mode + '.png';
    });
    document.querySelectorAll('img[data-projector]').forEach(function (img) {
      img.src = 'img/screens/projector-' + img.dataset.projector + '-' + mode + '.png';
    });
    document.getElementById('theme-label').textContent = labels[lang()][theme()];
    document.title = lang() === 'de' ? 'Lyra · Liedtexte für den Gottesdienst' : 'Lyra · Song texts for the church service';
  }

  document.getElementById('lang').addEventListener('click', function () {
    var next = lang() === 'de' ? 'en' : 'de';
    d.dataset.lang = next; d.lang = next;
    store.setItem('lyra-lang', next);
    refresh();
  });

  document.getElementById('theme').addEventListener('click', function () {
    var next = themes[(themes.indexOf(theme()) + 1) % themes.length];
    store.setItem('lyra-theme', next);
    if (next === 'auto') delete d.dataset.theme; else d.dataset.theme = next;
    refresh();
  });

  window.matchMedia('(prefers-color-scheme: dark)').addEventListener('change', refresh);

  var cmd = document.getElementById('cmd');
  // <wbr> lets a narrow screen wrap the command before the path, not inside a word.
  cmd.textContent = '';
  cmd.append('irm ' + location.origin, document.createElement('wbr'), '/install.ps1 | iex');
  document.getElementById('copy').addEventListener('click', function (e) {
    var btn = e.currentTarget;
    navigator.clipboard.writeText(cmd.textContent).then(function () {
      btn.classList.add('done');
      setTimeout(function () { btn.classList.remove('done'); }, 1500);
    });
  });

  var about = document.getElementById('about');
  document.getElementById('about-open').addEventListener('click', function () { about.showModal(); });
  // A click on the backdrop closes the dialog too.
  about.addEventListener('click', function (e) {
    var r = about.getBoundingClientRect();
    if (e.clientX < r.left || e.clientX > r.right || e.clientY < r.top || e.clientY > r.bottom) about.close();
  });

  fetch('/api/info', { cache: 'no-store' })
    .then(function (r) { return r.ok ? r.json() : null; })
    .then(function (info) {
      if (!info) return;
      var mb = (info.bytes / 1048576).toFixed(0);
      document.getElementById('version').textContent = 'Version ' + info.version + ' · ' + mb + ' MB';
      document.getElementById('footer-version').textContent = info.version;
    })
    .catch(function () { });

  refresh();
})();
