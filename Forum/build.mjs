// Bundles client/ into wwwroot/scripts and wwwroot/styles. Usage: npm run build | npm run watch
import * as esbuild from 'esbuild';
import { readdirSync } from 'node:fs';

const pages = 'client/styles/pages';
const common = { bundle: true, minify: true, target: 'es2020', logLevel: 'info', external: ['../images/*', '../../images/*'] };

// Order matters: later files override earlier ones.
const globalStyles = [
	'global-elements', 'layout', 'forms', 'buttons', 'standard-classes', 'bbc', 'smiley-selector'
].map(name => `@import "./${name}.css";`).join('\n');

const builds = [
	{ ...common, entryPoints: ['client/app/app.ts'], outfile: 'wwwroot/scripts/app.js', format: 'iife', sourcemap: true },
	{ ...common, stdin: { contents: globalStyles, resolveDir: 'client/styles', loader: 'css' }, outfile: 'wwwroot/styles/global.css' },
	{ ...common, entryPoints: ['node_modules/flatpickr/dist/flatpickr.min.css'], outfile: 'wwwroot/styles/lib.css' },
	{ ...common, entryPoints: readdirSync(pages).filter(f => f.endsWith('.css')).map(f => `${pages}/${f}`), outdir: 'wwwroot/styles' }
];

if (process.argv.includes('--watch')) {
	for (const options of builds) {
		await (await esbuild.context(options)).watch();
	}
}
else {
	await Promise.all(builds.map(options => esbuild.build(options)));
}
