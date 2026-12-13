import assert from 'node:assert/strict';
import { inflateSync } from 'node:zlib';
import test from 'node:test';
import { formatBits, interleave, qrMatrix, qrPng, rawModules, rsDivisor, rsRemainder, versionBits } from '../src/qr.js';

test('Reed-Solomon bate com o exemplo da norma (HELLO WORLD, 1-M)', () => {
  const data = [32, 91, 11, 120, 209, 114, 220, 77, 67, 64, 236, 17, 236, 17, 236, 17];
  assert.deepEqual(rsRemainder(data, rsDivisor(10)), [196, 35, 39, 119, 235, 215, 231, 226, 93, 23]);
});

test('bits de formato e de versão batem com as tabelas da norma', () => {
  assert.equal(formatBits(0).toString(2).padStart(15, '0'), '101010000010010');
  assert.equal(formatBits(5).toString(2).padStart(15, '0'), '100000011001110');
  assert.equal(versionBits(7).toString(2).padStart(18, '0'), '000111110010010100');
  assert.equal(versionBits(10).toString(2).padStart(18, '0'), '001010010011010011');
  assert.deepEqual([1, 2, 7, 10].map((v) => Math.floor(rawModules(v) / 8)), [26, 44, 196, 346]);
});

// Leitor mínimo: lê o formato da própria matriz, desfaz a máscara, junta os blocos e confere a correção.
function read(matrix) {
  const size = matrix.length;
  const version = (size - 17) / 4;
  let format = 0;
  const at = (x, y) => (matrix[y][x] ? 1 : 0);
  const coords = [[8, 0], [8, 1], [8, 2], [8, 3], [8, 4], [8, 5], [8, 7], [8, 8], [7, 8], [5, 8], [4, 8], [3, 8], [2, 8], [1, 8], [0, 8]];
  coords.forEach(([x, y], i) => { format |= at(x, y) << i; });
  const mask = ((format ^ 0x5412) >>> 10) & 7;
  assert.equal(formatBits(mask), format, 'formato válido');
  // Copia do segundo lugar confere com o primeiro.
  let second = 0;
  for (let i = 0; i < 8; i++) second |= at(size - 1 - i, 8) << i;
  for (let i = 8; i < 15; i++) second |= at(8, size - 15 + i) << i;
  assert.equal(second, format, 'as duas cópias do formato são iguais');

  // Módulos de função: os que mudam entre duas matrizes geradas com textos diferentes nunca são de função.
  const fn = functionMap(version);
  const masks = [(x, y) => (x + y) % 2 === 0, (x, y) => y % 2 === 0, (x) => x % 3 === 0, (x, y) => (x + y) % 3 === 0,
    (x, y) => (Math.floor(x / 3) + Math.floor(y / 2)) % 2 === 0, (x, y) => ((x * y) % 2) + ((x * y) % 3) === 0,
    (x, y) => (((x * y) % 2) + ((x * y) % 3)) % 2 === 0, (x, y) => (((x + y) % 2) + ((x * y) % 3)) % 2 === 0];
  const bits = [];
  for (let right = size - 1; right >= 1; right -= 2) {
    if (right === 6) right = 5;
    for (let vert = 0; vert < size; vert++) {
      for (let j = 0; j < 2; j++) {
        const x = right - j;
        const y = ((right + 1) & 2) === 0 ? size - 1 - vert : vert;
        if (!fn[y][x]) bits.push(matrix[y][x] !== masks[mask](x, y) ? 1 : 0);
      }
    }
  }
  const codewords = [];
  for (let i = 0; i + 8 <= bits.length; i += 8) codewords.push(bits.slice(i, i + 8).reduce((a, b) => (a << 1) | b, 0));
  return { version, codewords };
}

// Onde ficam os padrões fixos, pela norma: localizadores + separadores, tempo, formato, alinhamento e versão.
function functionMap(version) {
  const size = version * 4 + 17;
  const fn = Array.from({ length: size }, () => new Array(size).fill(false));
  const mark = (x0, y0, w, h) => { for (let y = y0; y < y0 + h; y++) for (let x = x0; x < x0 + w; x++) fn[y][x] = true; };
  mark(0, 0, 9, 9); mark(size - 8, 0, 8, 9); mark(0, size - 8, 9, 8);
  mark(6, 0, 1, size); mark(0, 6, size, 1);
  const table = { 1: [], 2: [6, 18], 3: [6, 22], 4: [6, 26], 5: [6, 30], 6: [6, 34], 7: [6, 22, 38], 8: [6, 24, 42], 9: [6, 26, 46], 10: [6, 28, 50] }[version];
  // Só os três cantos dos localizadores ficam sem alinhamento; os que encostam no padrão de tempo existem.
  const last = table.at(-1);
  for (const x of table) for (const y of table) if (!((x === 6 && y === 6) || (x === 6 && y === last) || (x === last && y === 6))) mark(x - 2, y - 2, 5, 5);
  if (version >= 7) { mark(size - 11, 0, 3, 6); mark(0, size - 11, 6, 3); }
  return fn;
}

for (const text of ['https://fc-timers.example.workers.dev/app/', 'https://fc-timers.lucianobentrup.workers.dev/app/#FCC-7K2Q9M', 'x'.repeat(150)]) {
  test(`QR de ${text.length} bytes: formato, blocos e texto conferem (${text.slice(0, 20)}…)`, () => {
    const matrix = qrMatrix(text);
    const { version, codewords } = read(matrix);
    // De-intercala com a mesma divisão de blocos da norma e confere a correção de cada bloco.
    const blocks = [0, 1, 1, 1, 2, 2, 4, 4, 4, 5, 5][version];
    const ecc = [0, 10, 16, 26, 18, 24, 16, 18, 22, 22, 26][version];
    const raw = Math.floor(rawModules(version) / 8);
    const short = blocks - (raw % blocks);
    const shortLen = Math.floor(raw / blocks);
    const lens = Array.from({ length: blocks }, (_, i) => shortLen + (i < short ? 0 : 1));
    const split = lens.map(() => []);
    let k = 0;
    // No ponto do byte extra dos blocos longos, os curtos não entram; depois, a correção vem alinhada.
    for (let i = 0; i < shortLen + 1; i++) {
      for (let j = 0; j < blocks; j++) {
        const pos = lens[j] === shortLen && i >= shortLen - ecc ? i - 1 : i;
        if (lens[j] === shortLen && i === shortLen - ecc) continue;
        if (pos < lens[j]) split[j].push(codewords[k++]);
      }
    }
    const data = [];
    for (const block of split) {
      assert.deepEqual(rsRemainder(block, rsDivisor(ecc)), new Array(ecc).fill(0), 'bloco sem erro');
      data.push(...block.slice(0, block.length - ecc));
    }
    assert.deepEqual(interleave(data, version), codewords.slice(0, raw));
    const bits = data.flatMap((b) => [7, 6, 5, 4, 3, 2, 1, 0].map((i) => (b >>> i) & 1));
    const num = (from, n) => bits.slice(from, from + n).reduce((a, b) => (a << 1) | b, 0);
    assert.equal(num(0, 4), 0b0100, 'modo byte');
    const countBits = version <= 9 ? 8 : 16;
    const length = num(4, countBits);
    const bytes = Array.from({ length }, (_, i) => num(4 + countBits + i * 8, 8));
    assert.equal(new TextDecoder().decode(new Uint8Array(bytes)), text);
  });
}

test('o PNG abre e tem o tamanho do QR com margem', () => {
  const matrix = qrMatrix('https://example.com/app/');
  const png = Buffer.from(qrPng(matrix, 4, 4));
  assert.equal(png.subarray(1, 4).toString(), 'PNG');
  const side = png.readUInt32BE(16);
  assert.equal(side, (matrix.length + 8) * 4);
  const idat = png.indexOf('IDAT');
  const raw = inflateSync(png.subarray(idat + 4, idat + 4 + png.readUInt32BE(idat - 4)));
  assert.equal(raw.length, side * (1 + Math.ceil(side / 8)));
  // Canto de cima à esquerda é margem (branco); logo depois começa o localizador (escuro).
  const rowBytes = 1 + Math.ceil(side / 8);
  const pixel = (x, y) => (raw[y * rowBytes + 1 + (x >> 3)] >> (7 - (x & 7))) & 1;
  assert.equal(pixel(0, 0), 1);
  assert.equal(pixel(16, 16), 0);
});
