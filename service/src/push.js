// Web Push (RFC 8291 + VAPID, RFC 8292) só com WebCrypto: o Worker não tem biblioteca de push.
// Chaves VAPID: VAPID_PUBLIC_KEY (var, base64url do ponto P-256 sem compressão) e VAPID_PRIVATE_KEY
// (segredo, base64url do "d"). tools/vapid.mjs gera as duas.

const enc = new TextEncoder();

export const b64url = (bytes) => btoa(String.fromCharCode(...new Uint8Array(bytes))).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
export const fromB64url = (text) => Uint8Array.from(atob(text.replace(/-/g, '+').replace(/_/g, '/') + '='.repeat((4 - (text.length % 4)) % 4)), (c) => c.charCodeAt(0));

const concat = (...parts) => {
  const out = new Uint8Array(parts.reduce((n, p) => n + p.length, 0));
  let at = 0;
  for (const part of parts) {
    out.set(part, at);
    at += part.length;
  }
  return out;
};

const hmac = async (key, data) => new Uint8Array(await crypto.subtle.sign('HMAC', await crypto.subtle.importKey('raw', key, { name: 'HMAC', hash: 'SHA-256' }, false, ['sign']), data));

// HKDF de um bloco só (até 32 bytes), que é tudo que o RFC 8291 usa.
const hkdf = async (salt, ikm, info, length) => (await hmac(await hmac(salt, ikm), concat(info, new Uint8Array([1])))).slice(0, length);

// local: o teste de integração recebe o push num servidor http em 127.0.0.1.
export const isSubscription = (s, local = false) => typeof s?.endpoint === 'string' && (/^https:\/\//.test(s.endpoint) || (local && /^http:\/\/127\.0\.0\.1:/.test(s.endpoint))) && s.endpoint.length <= 1024
  && typeof s.keys?.p256dh === 'string' && typeof s.keys?.auth === 'string' && s.keys.p256dh.length <= 200 && s.keys.auth.length <= 50;

// Corpo cifrado aes128gcm: cabeçalho (salt, tamanho do registro, chave pública do servidor) + um registro.
export async function encrypt(subscription, payload) {
  const clientKey = fromB64url(subscription.keys.p256dh);
  const authSecret = fromB64url(subscription.keys.auth);
  const local = await crypto.subtle.generateKey({ name: 'ECDH', namedCurve: 'P-256' }, true, ['deriveBits']);
  const localKey = new Uint8Array(await crypto.subtle.exportKey('raw', local.publicKey));
  const client = await crypto.subtle.importKey('raw', clientKey, { name: 'ECDH', namedCurve: 'P-256' }, false, []);
  const shared = new Uint8Array(await crypto.subtle.deriveBits({ name: 'ECDH', public: client }, local.privateKey, 256));

  const ikm = await hkdf(authSecret, shared, concat(enc.encode('WebPush: info\0'), clientKey, localKey), 32);
  const salt = crypto.getRandomValues(new Uint8Array(16));
  const cek = await hkdf(salt, ikm, enc.encode('Content-Encoding: aes128gcm\0'), 16);
  const nonce = await hkdf(salt, ikm, enc.encode('Content-Encoding: nonce\0'), 12);

  const plain = concat(enc.encode(payload), new Uint8Array([2]));
  const key = await crypto.subtle.importKey('raw', cek, 'AES-GCM', false, ['encrypt']);
  const cipher = new Uint8Array(await crypto.subtle.encrypt({ name: 'AES-GCM', iv: nonce }, key, plain));

  const header = new Uint8Array(21);
  header.set(salt, 0);
  new DataView(header.buffer).setUint32(16, 4096);
  header[20] = localKey.length;
  return concat(header, localKey, cipher);
}

// JWT ES256 do VAPID, para o serviço de push do navegador saber quem manda.
export async function vapidHeader(endpoint, publicKey, privateKey, subject, now = Math.floor(Date.now() / 1000)) {
  const point = fromB64url(publicKey);
  const jwk = { kty: 'EC', crv: 'P-256', x: b64url(point.slice(1, 33)), y: b64url(point.slice(33, 65)), d: privateKey, ext: true };
  const key = await crypto.subtle.importKey('jwk', jwk, { name: 'ECDSA', namedCurve: 'P-256' }, false, ['sign']);
  const head = b64url(enc.encode(JSON.stringify({ typ: 'JWT', alg: 'ES256' })));
  const body = b64url(enc.encode(JSON.stringify({ aud: new URL(endpoint).origin, exp: now + 12 * 3600, sub: subject })));
  const signature = await crypto.subtle.sign({ name: 'ECDSA', hash: 'SHA-256' }, key, enc.encode(`${head}.${body}`));
  return `vapid t=${head}.${body}.${b64url(signature)}, k=${publicKey}`;
}

export const pushEnabled = (env) => Boolean(env.VAPID_PUBLIC_KEY && env.VAPID_PRIVATE_KEY);

// Devolve o status do serviço de push. 404 e 410: a inscrição acabou e pode ser apagada.
export async function sendPush(env, subscription, message) {
  try {
    const body = await encrypt(subscription, JSON.stringify(message));
    const response = await fetch(subscription.endpoint, {
      method: 'POST',
      headers: {
        Authorization: await vapidHeader(subscription.endpoint, env.VAPID_PUBLIC_KEY, env.VAPID_PRIVATE_KEY, env.VAPID_SUBJECT ?? 'https://github.com/LucianoBentrup/FcTimers'),
        'Content-Encoding': 'aes128gcm',
        'Content-Type': 'application/octet-stream',
        TTL: '43200',
        Urgency: 'high',
      },
      body,
    });
    return response.status;
  } catch (error) {
    console.error('Falha ao enviar push', error);
    return 0;
  }
}

export const sha256Hex = async (text) => [...new Uint8Array(await crypto.subtle.digest('SHA-256', enc.encode(text)))].map((b) => b.toString(16).padStart(2, '0')).join('');

export const pushGone = (status) => status === 404 || status === 410;
