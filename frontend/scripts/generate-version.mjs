
import { readFileSync, writeFileSync } from 'node:fs';

const version = readFileSync(
  new URL('../../VERSION', import.meta.url),
  'utf8'
).trim();

writeFileSync(
  new URL('../src/app/app-version.ts', import.meta.url),
  `export const APP_VERSION = ${JSON.stringify(version)};\n`
);
