// Mobile hamburger menu. Builds itself from the links already in the header, so every
// page keeps a single source for its navigation. Without JavaScript the header is unchanged.
(function () {
  var header = document.querySelector('.nav');
  var nav = header && header.querySelector('nav');
  if (!nav) return;

  var links = nav.querySelectorAll('a:not(.btn)');
  if (!links.length) return;

  var panel = document.createElement('div');
  panel.className = 'mobile-menu';
  panel.id = 'mobile-menu';
  links.forEach(function (a) { panel.appendChild(a.cloneNode(true)); });

  var button = document.createElement('button');
  button.type = 'button';
  button.className = 'menu-btn';
  button.setAttribute('aria-label', 'Menu');
  button.setAttribute('aria-expanded', 'false');
  button.setAttribute('aria-controls', 'mobile-menu');
  button.innerHTML = '<span></span><span></span><span></span>';

  nav.appendChild(button);
  header.appendChild(panel);
  header.classList.add('has-menu');

  function setOpen(open) {
    header.classList.toggle('menu-open', open);
    button.setAttribute('aria-expanded', open ? 'true' : 'false');
  }

  button.addEventListener('click', function () { setOpen(!header.classList.contains('menu-open')); });
  panel.addEventListener('click', function (e) { if (e.target.closest('a')) setOpen(false); });
  document.addEventListener('click', function (e) { if (!header.contains(e.target)) setOpen(false); });
  document.addEventListener('keydown', function (e) { if (e.key === 'Escape') setOpen(false); });
  window.matchMedia('(min-width: 621px)').addEventListener('change', function () { setOpen(false); });
})();
