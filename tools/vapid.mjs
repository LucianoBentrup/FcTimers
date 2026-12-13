// Gera as chaves VAPID do push do app. Rodar uma vez:
//   node tools/vapid.mjs
// A pública vai no wrangler.toml (VAPID_PUBLIC_KEY); a privada vai como segredo:
//   npx wrangler secret put VAPID_PRIVATE_KEY
// Trocar as chaves desfaz as inscrições: cada celular liga as notificações de novo.
const keys = await crypto.subtle.generateKey({ name: 'ECDSA', namedCurve: 'P-256' }, true, ['sign']);
const raw = new Uint8Array(await crypto.subtle.exportKey('raw', keys.publicKey));
const jwk = await crypto.subtle.exportKey('jwk', keys.privateKey);
const b64url = (bytes) => Buffer.from(bytes).toString('base64url');
console.log(`VAPID_PUBLIC_KEY  = ${b64url(raw)}`);
console.log(`VAPID_PRIVATE_KEY = ${jwk.d}`);
