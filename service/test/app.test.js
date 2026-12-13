import assert from 'node:assert/strict';
import test from 'node:test';
import { appSummary, pushText } from '../src/app.js';
import { newState } from '../src/logic.js';

const NOW = 1_800_000_000;

test('o resumo do app leva só subs, plantação, rodas, estoque e casa', () => {
  const state = newState();
  state.subs = { 1: { slot: 1, name: 'Beta', returnTime: NOW + 60 }, 0: { slot: 0, name: 'Alfa', returnTime: NOW - 60 }, 4: { slot: 4, name: 'Repetido', returnTime: 1 } };
  state.buffs = { a: { name: 'Roda', readyTime: NOW + 10 }, b: { name: 'Sem roda', readyTime: 0 } };
  state.plots = { x: { name: '\uE0BBVaso 1', nextWaterAt: NOW + 3600, dieAt: NOW + 86400, readyAt: 0, observedAt: NOW } };
  state.house = { visitedAt: NOW - 86400, by: 'Alguém' };
  const summary = appSummary(state, NOW);
  assert.deepEqual(summary.subs.map((s) => s.name), ['Alfa', 'Beta']);
  assert.deepEqual(summary.wheels, [{ name: 'Roda', readyTime: NOW + 10 }]);
  assert.equal(summary.plots[0].name, 'Vaso 1');
  assert.equal(summary.house.demolishAt, NOW - 86400 + 45 * 86400);
  assert.ok(!('by' in summary.house), 'quem entrou na casa não vai para o celular');
  assert.equal(summary.supplies, null);
});

test('a notificação usa o texto do aviso sem marcação do Discord e diz de qual FC é', () => {
  const message = pushText({ kind: 'subReady', subs: [{ name: 'Tubarão', returnTime: NOW }] }, '«MARÉ»');
  assert.equal(message.title, 'FC Companion · «MARÉ»');
  assert.match(message.body, /Tubarão/);
  assert.ok(!message.body.includes('**') && !message.body.includes('<@'));
  const dying = pushText({ kind: 'plotDying', plots: [{ name: 'Vaso', indoor: true, dieAt: NOW + 3600 }] }, null);
  assert.equal(dying.title, 'FC Companion');
  assert.ok(!dying.body.includes('<t:'));
  assert.match(dying.body, /\d{2}\/\d{2}/);
});
