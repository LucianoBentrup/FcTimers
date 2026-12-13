import assert from 'node:assert/strict';
import { createDecipheriv, createECDH, createHmac, createVerify, randomBytes } from 'node:crypto';
import test from 'node:test';
import { encrypt, vapidHeader, isSubscription } from '../src/push.js';

const hkdf = (salt, ikm, info, length) => {
  const prk = createHmac('sha256', salt).update(ikm).digest();
  return createHmac('sha256', prk).update(Buffer.concat([info, Buffer.from([1])])).digest().subarray(0, length);
};

// O navegador do outro lado: decifra como o RFC 8291 manda.
function decrypt(body, client, auth) {
  const salt = body.subarray(0, 16);
  const idLength = body[20];
  const serverKey = body.subarray(21, 21 + idLength);
  const shared = client.computeSecret(serverKey);
  const ikm = hkdf(auth, shared, Buffer.concat([Buffer.from('WebPush: info\0'), client.getPublicKey(), serverKey]), 32);
  const cek = hkdf(salt, ikm, Buffer.from('Content-Encoding: aes128gcm\0'), 16);
  const nonce = hkdf(salt, ikm, Buffer.from('Content-Encoding: nonce\0'), 12);
  const data = body.subarray(21 + idLength);
  const decipher = createDecipheriv('aes-128-gcm', cek, nonce);
  decipher.setAuthTag(data.subarray(data.length - 16));
  const plain = Buffer.concat([decipher.update(data.subarray(0, data.length - 16)), decipher.final()]);
  assert.equal(plain.at(-1), 2, 'último registro termina com o delimitador 2');
  return plain.subarray(0, -1).toString();
}

test('o aviso cifrado é lido pelo navegador inscrito', async () => {
  const client = createECDH('prime256v1');
  client.generateKeys();
  const auth = randomBytes(16);
  const subscription = { endpoint: 'https://push.example/x', keys: { p256dh: client.getPublicKey().toString('base64url'), auth: auth.toString('base64url') } };
  assert.ok(isSubscription(subscription));
  const message = JSON.stringify({ title: '«MARÉ»', body: '🚢 Tubarão voltou!' });
  const body = Buffer.from(await encrypt(subscription, message));
  assert.equal(decrypt(body, client, auth), message);
});

test('o VAPID é assinado com a chave do serviço e vale para a origem do push', async () => {
  const keys = await crypto.subtle.generateKey({ name: 'ECDSA', namedCurve: 'P-256' }, true, ['sign', 'verify']);
  const publicKey = Buffer.from(await crypto.subtle.exportKey('raw', keys.publicKey)).toString('base64url');
  const { d } = await crypto.subtle.exportKey('jwk', keys.privateKey);
  const header = await vapidHeader('https://fcm.googleapis.com/fcm/send/abc', publicKey, d, 'https://example.com', 1_800_000_000);
  const [, jwt, k] = header.match(/^vapid t=([^,]+), k=(.+)$/);
  assert.equal(k, publicKey);
  const [head, body, signature] = jwt.split('.');
  const claims = JSON.parse(Buffer.from(body, 'base64url'));
  assert.equal(claims.aud, 'https://fcm.googleapis.com');
  assert.equal(claims.exp, 1_800_000_000 + 12 * 3600);
  const ok = await crypto.subtle.verify({ name: 'ECDSA', hash: 'SHA-256' }, keys.publicKey, Buffer.from(signature, 'base64url'), Buffer.from(`${head}.${body}`));
  assert.ok(ok);
});

test('inscrição sem https ou sem chaves não entra', () => {
  assert.ok(!isSubscription({ endpoint: 'http://push.example/x', keys: { p256dh: 'a', auth: 'b' } }));
  assert.ok(!isSubscription({ endpoint: 'https://push.example/x' }));
  assert.ok(!isSubscription(null));
});
