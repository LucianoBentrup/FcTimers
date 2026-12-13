// Arquivos do app do celular. O wrangler importa .html e .txt como texto.
import index from '../app/index.html';
import worker from '../app/sw.txt';
import manifest from '../app/manifest.txt';
import icon from '../app/icon.txt';

export const APP_FILES = {
  '/app/': { body: index, type: 'text/html; charset=utf-8' },
  '/app/sw.js': { body: worker, type: 'text/javascript; charset=utf-8' },
  '/app/manifest.webmanifest': { body: manifest, type: 'application/manifest+json' },
  '/app/icon.svg': { body: icon, type: 'image/svg+xml' },
};
