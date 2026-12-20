import { execFileSync } from 'node:child_process';
import { readFile, readdir, writeFile } from 'node:fs/promises';
import { join } from 'node:path';
import { transformerStyleToClass } from '@shikijs/transformers';
import { parse, parseFragment, serialize, defaultTreeAdapter as tree } from 'parse5';
import { createHighlighter } from 'shiki';

const version = execFileSync('dotnet', [
  'msbuild', '../src/Wasmtime.csproj', '-getProperty:WasmtimePackageVersion',
], { encoding: 'utf8' }).trim();
execFileSync('docfx', ['docfx.json', '--warningsAsErrors', '--metadata', '_packageVersion=' + version],
  { stdio: 'inherit' });

const themes = { light: 'light-plus', dark: 'dark-plus' };
const highlighter = await createHighlighter({ themes: Object.values(themes), langs: ['csharp'] });
const styles = transformerStyleToClass();

// Adjust the VS Code colors for the guide's tinted code backgrounds.
const colorReplacements = {
  'light-plus': {
    '#267f99': '#14667b', '#098658': '#006c47', '#008000': '#136a30', '#0000ff': '#003eb3',
    '#000000': '#1d2b3c', '#af00db': '#7a2696', '#795e26': '#784300',
  },
  'dark-plus': { '#569cd6': '#80bcff', '#6a9955': '#9ac593', '#d4d4d4': '#ecf6ff' },
};

function text(node) {
  return node.nodeName === '#text' ? node.value : node.childNodes.map(text).join('');
}

// Keep the raw string delimiters in C#. Group the lines between them into
// one WAT block so DocFX can highlight it just like a standalone .wat file.
function embeddedModule(nodes) {
  const quotes = nodes.filter(node => text(node).includes('"""'));
  if (quotes.length !== 2) return;
  const start = nodes.indexOf(quotes[0]) + 1;
  const end = nodes.indexOf(quotes[1]);
  const wat = nodes.slice(start, end).map(text).join('');
  if (!/^\s*\((?:module|component)\b/.test(wat)) return;
  const [span] = parseFragment('<span class="language-wasm"></span>').childNodes;
  tree.insertText(span, wat);
  nodes.splice(start, end - start, span);
}

function highlight(node) {
  if (node.tagName !== 'code' || node.parentNode.tagName !== 'pre') {
    node.childNodes?.forEach(highlight);
    return;
  }
  const classes = node.attrs.find(attr => attr.name === 'class');
  if (!classes?.value.split(/\s+/).includes('lang-csharp')) return;
  const source = text(node);
  const html = highlighter.codeToHtml(source, {
    lang: 'csharp', themes, defaultColor: false, colorReplacements, transformers: [styles],
  });
  const [pre] = parseFragment(html).childNodes;
  // Keep the DocFX wrapper and tell Highlight.js to skip this block.
  classes.value = classes.value.replace('lang-csharp', 'shiki nohighlight');
  node.childNodes = pre.childNodes[0].childNodes;
  if (source.includes('"""')) embeddedModule(node.childNodes);
  if (text(node) !== source) throw new Error('Highlighting changed the source');
}

for (const file of await readdir('_site', { recursive: true })) {
  if (!file.endsWith('.html')) continue;
  const path = join('_site', file);
  const html = await readFile(path, 'utf8');
  if (!html.includes('lang-csharp')) continue;
  const document = parse(html);
  highlight(document);
  await writeFile(path, serialize(document));
}
highlighter.dispose();
const css = await readFile('template/public/main.css', 'utf8');
await writeFile('_site/public/main.css', css + styles.getCSS() + '\n');
