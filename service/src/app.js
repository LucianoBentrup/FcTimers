// O app do celular: resumo de cada FC do dono e o texto das notificações.
import { HOUSE_LIMIT, TIME_ZONE, activePlots, alertPayload, isRealSlot, supplyForecast } from './logic.js';

const cleanName = (name) => String(name ?? '').replace(/[\uE000-\uF8FF]/g, '').replace(/\s+/g, ' ').trim();
const bySlot = (record) => Object.values(record ?? {}).filter((v) => isRealSlot(v.slot ?? 0)).sort((a, b) => (a.slot ?? 0) - (b.slot ?? 0));

// Só o que a tela do app mostra: o celular não baixa viagens nem loot.
export function appSummary(state, now) {
  const forecast = supplyForecast(state, now);
  return {
    subs: bySlot(state.subs).map((s) => ({ name: s.name, returnTime: s.returnTime ?? 0 })),
    airships: Object.values(state.airships ?? {}).sort((a, b) => (a.slot ?? 0) - (b.slot ?? 0)).map((s) => ({ name: s.name, returnTime: s.returnTime ?? 0 })),
    wheels: Object.values(state.buffs ?? {}).filter((b) => b.readyTime > 0).map((b) => ({ name: b.name, readyTime: b.readyTime })),
    plots: activePlots(state, now).map((p) => ({ name: cleanName(p.name) || null, nextWaterAt: p.nextWaterAt, dieAt: p.dieAt ?? 0, readyAt: p.readyAt ?? 0 })),
    supplies: state.supplies ? {
      tanks: state.supplies.tanks, kits: state.supplies.kits, tanksUntil: forecast?.tanks?.until ?? 0, kitsUntil: forecast?.kits?.until ?? 0,
    } : null,
    house: state.house?.visitedAt ? { visitedAt: state.house.visitedAt, demolishAt: state.house.visitedAt + HOUSE_LIMIT } : null,
  };
}

const pushTime = new Intl.DateTimeFormat('pt-BR', { timeZone: TIME_ZONE, day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit' });

// O mesmo texto do aviso no Discord, sem marcação: notificação não mostra negrito nem <t:...>.
export function pushText(alert, label) {
  const text = alertPayload(alert, null).content
    .replace(/<t:(\d+):[a-zA-Z]>/g, (_, unix) => pushTime.format(new Date(Number(unix) * 1000)))
    .replace(/\*\*/g, '')
    .replace(/<@&?\d+>/g, '')
    .replace(/\s+/g, ' ')
    .trim();
  return { title: label ? `FC Companion · ${label}` : 'FC Companion', body: text, tag: alert.kind };
}
