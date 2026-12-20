import { initSearch } from './search.js';

const article = document.querySelector('article');
const main = document.querySelector('main');
const topics = document.querySelector('#topics');
const outline = document.querySelector('#outline');

function element(tag, text) {
  const node = document.createElement(tag);
  if (text) node.textContent = text;
  return node;
}

function navigation() {
  const drawer = document.querySelector('#drawer');
  const menu = document.querySelector('#menu');
  menu.hidden = false;
  menu.onclick = () => {
    drawer.append(topics);
    drawer.showModal();
  };
  drawer.onclose = () => document.querySelector('aside').append(topics);
  drawer.onclick = event => {
    if (event.target === drawer || event.target.closest('a')) drawer.close();
  };

  const theme = document.querySelector('#theme');
  const root = document.documentElement;
  theme.hidden = false;
  theme.setAttribute('aria-pressed', root.dataset.bsTheme === 'dark');
  theme.onclick = () => {
    const dark = root.dataset.bsTheme !== 'dark';
    root.dataset.bsTheme = dark ? 'dark' : 'light';
    theme.setAttribute('aria-pressed', dark);
    localStorage.setItem('theme', root.dataset.bsTheme);
  };
}

async function guideNavigation() {
  const toc = new URL('../articles/toc.json', import.meta.url);
  const response = await fetch(toc);
  if (!response.ok) return;
  const { items } = await response.json();
  const links = [];
  const content = document.createDocumentFragment();
  for (const section of items) {
    content.append(element('h2', section.name));
    for (const item of section.items) {
      const link = element('a', item.name);
      link.href = new URL(item.href, toc);
      content.append(link);
      links.push(link);
    }
  }
  document.querySelector('#guide').replaceChildren(content);

  const index = links.findIndex(isCurrent);
  if (index <= 0) return;
  const pager = element('nav');
  pager.className = 'pager';
  pager.setAttribute('aria-label', 'Adjacent pages');
  const next = links[index + 1] || document.querySelector('header nav a:last-child');
  pager.append(links[index - 1].cloneNode(true), next.cloneNode(true));
  if (main.classList.contains('example')) main.append(pager);
  else article.append(pager);
}

function isCurrent(link) {
  return link.pathname === location.pathname.replace(/\/$/, '/index.html');
}

function markCurrentPage() {
  const current = [...topics.querySelectorAll('a')].find(link => !link.closest('.mobile') && isCurrent(link));
  if (current) current.setAttribute('aria-current', 'page');
}

function sectionLinks() {
  const headings = [...article.querySelectorAll(':scope > h2[id], :scope > h3[id]:not([data-uid]), .api-overloads > h3')];
  if (!headings.length) return;
  const links = headings.map(heading => {
    const link = element('a', heading.textContent.trim());
    link.href = '#' + heading.id;
    return link;
  });
  outline.append(element('h2', 'On this page'), ...links);
  function update() {
    const last = window.scrollY > 0 && window.scrollY + innerHeight >= document.documentElement.scrollHeight - 2;
    const active = last ? headings.length - 1 : Math.max(0,
      headings.findLastIndex(h => h.getBoundingClientRect().top <= 110));
    links.forEach((link, index) => {
      if (index === active) link.setAttribute('aria-current', 'location');
      else link.removeAttribute('aria-current');
    });
  }
  window.addEventListener('scroll', update, { passive: true });
  update();
}

// Match the links in the overview to the sample, even if its line numbers change.
function overview(used) {
  const code = article.querySelector('code.lang-csharp');
  const source = code.textContent.split('\n');
  const title = element('div', 'Program.cs');
  title.className = 'filename';
  code.parentElement.before(title);
  code.parentElement.classList.add('listing');
  for (const link of used.querySelectorAll('a')) {
    const name = link.textContent.split('.').pop();
    const line = source.findIndex(value => value.includes(name));
    if (line < 0) continue;
    const show = () => code.style.setProperty('--line-number', line);
    const clear = () => code.style.removeProperty('--line-number');
    link.onmouseenter = link.onfocus = show;
    link.onmouseleave = link.onblur = clear;
  }
  const wide = matchMedia('(min-width: 1191px)');
  const place = () => (wide.matches ? outline : article).append(used);
  wide.onchange = place;
  place();
}

function example(files) {
  const headings = [...files.querySelectorAll('h2')];
  const blocks = [...files.querySelectorAll('pre')];
  if (blocks.length !== 3 || headings.length !== 3) return;
  const tabs = element('div');
  tabs.className = 'tabs';
  tabs.setAttribute('role', 'group');
  tabs.setAttribute('aria-label', 'Example files');
  function select(index) {
    for (const [i, button] of [...tabs.children].entries()) {
      button.setAttribute('aria-pressed', index === i);
      blocks[i].hidden = index !== i;
    }
  }
  for (const [i, heading] of headings.slice(0, 2).entries()) {
    const button = element('button', heading.textContent);
    button.onclick = () => select(i);
    tabs.append(button);
    heading.hidden = true;
  }
  files.prepend(tabs);
  files.classList.add('tabbed');
  main.classList.add('example');
  main.append(files);

  // The old article anchors and the filename headings both remain linkable.
  function reveal(hash) {
    if (hash === '#wasm-source' || hash === '#' + headings[1].id) select(1);
    else if (hash === '#host-source' || hash === '#' + headings[0].id) select(0);
    else if (hash === '#output' || hash === '#' + headings[2].id) {
      headings[2].scrollIntoView();
      return;
    } else return;
    if (matchMedia('(max-width: 900px)').matches) files.scrollIntoView();
  }
  select(0);
  reveal(location.hash);
  window.addEventListener('hashchange', () => reveal(location.hash));
  for (const link of article.querySelectorAll('a[href^="#"]')) {
    link.addEventListener('click', () => reveal(link.hash));
  }
  const jump = element('button', 'View source and output');
  jump.className = 'mobile jump';
  jump.onclick = () => {
    files.scrollIntoView();
    tabs.querySelector('[aria-pressed=true]').focus({ preventScroll: true });
  };
  article.querySelector('p').after(jump);
}

// DocFX's modern template supplies highlighting, copy buttons and the search index.
export default {
  start() {
    navigation();
    initSearch();
    if (main.classList.contains('api')) {
      markCurrentPage();
      // DocFX otherwise inserts anchor links inside the interactive summaries.
      for (const heading of article.querySelectorAll('h3[data-uid]')) heading.classList.add('no-anchor');
      import('./api.js').then(({ initApi }) => initApi(article)).then(sectionLinks);
      return;
    }
    guideNavigation().then(markCurrentPage).catch(console.error);
    const files = article.querySelector('.sample-files');
    if (files) example(files);
    else sectionLinks();
    const used = article.querySelector('.used');
    if (used) overview(used);
  },
};
