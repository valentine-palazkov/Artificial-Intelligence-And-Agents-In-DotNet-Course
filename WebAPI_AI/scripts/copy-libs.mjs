import { cpSync, mkdirSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = dirname(dirname(fileURLToPath(import.meta.url)));
const lib = (name) => join(root, 'wwwroot', 'lib', name);

const files = [
    ['node_modules/marked/lib/marked.umd.js', 'marked/marked.umd.js'],
    ['node_modules/dompurify/dist/purify.min.js', 'dompurify/purify.min.js'],
    ['node_modules/@highlightjs/cdn-assets/highlight.min.js', 'highlightjs/highlight.min.js'],
    ['node_modules/@highlightjs/cdn-assets/styles/github.min.css', 'highlightjs/styles/github.min.css'],
];

for (const [src, dest] of files) {
    const target = join(root, 'wwwroot', 'lib', dest);
    mkdirSync(dirname(target), { recursive: true });
    cpSync(join(root, src), target);
    console.log(`copied ${src} -> wwwroot/lib/${dest}`);
}