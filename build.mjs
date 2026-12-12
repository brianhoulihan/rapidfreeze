import * as esbuild from 'esbuild';
import { readFile, writeFile } from 'node:fs/promises';

const options = {
  entryPoints: ['src/game.js'],
  bundle: true,
  minify: true,
  outdir: 'build',
  loader: { '.woff2': 'dataurl' },
  legalComments: 'inline',
};

if (process.argv.includes('--serve')) {
  const context = await esbuild.context(options);
  await context.watch();
  const { port } = await context.serve({ servedir: '.', host: '127.0.0.1', port: 5173 });
  console.log(`Play Rapid Freeze at http://127.0.0.1:${port}/`);
} else {
  await esbuild.build(options);
  const [html, css, js, ...licenses] = await Promise.all(
    [
      'index.html',
      'build/game.css',
      'build/game.js',
      'node_modules/three/LICENSE',
      'node_modules/@fontsource/lilita-one/LICENSE',
      'node_modules/@fontsource/nunito/LICENSE',
    ].map((path) => readFile(path, 'utf8')),
  );
  const portable = html
    .replace('<link rel="stylesheet" href="build/game.css">', () => '<style>' + css + '</style>')
    .replace(
      '<script src="build/game.js"></script>',
      () => '<script>' + js.replace(/<\/script/gi, '<\\/script') + '</script>',
    );
  await writeFile('Rapid Freeze.html', portable + '\n<!--\n' + licenses.join('\n') + '\n-->\n');
}
