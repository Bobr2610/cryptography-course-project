import { profile } from './profiles.js';
import { deriveKeys } from './file-keys.js';

const prefix = new Uint8Array([86, 50, 51, 70, 1]);
const saltStart = 6, ivStart = 22, tagSize = 32;
const invalid = () => new Error('Проверьте ключ и целостность файла.');

function concat(...parts) {
  const result = new Uint8Array(parts.reduce((sum, part) => sum + part.length, 0));
  let offset = 0;
  for (const part of parts) {
    result.set(part, offset);
    offset += part.length;
  }
  return result;
}

export async function seal(transform, master, suite, input) {
  const spec = profile(suite);
  const salt = crypto.getRandomValues(new Uint8Array(16));
  const iv = crypto.getRandomValues(new Uint8Array(spec.block));
  const keys = await deriveKeys(master, salt, spec);
  const padding = spec.block - input.length % spec.block;
  const padded = concat(input, new Uint8Array(padding).fill(padding));
  const encrypted = transform(suite, keys.cipher, iv, padded, false);
  const payload = concat(prefix, Uint8Array.of(suite), salt, iv, encrypted);
  const tag = new Uint8Array(await crypto.subtle.sign('HMAC', keys.mac, payload));
  return concat(payload, tag);
}

export async function open(transform, master, input) {
  if (!prefix.every((value, i) => value === input[i])) throw invalid();
  const spec = profile(input[5]);
  const start = ivStart + spec.block;
  const end = input.length - tagSize;
  if (end <= start || (end - start) % spec.block) throw invalid();
  const keys = await deriveKeys(master, input.slice(saltStart, ivStart), spec);
  const authentic = await crypto.subtle.verify('HMAC', keys.mac, input.slice(end), input.slice(0, end));
  if (!authentic) throw invalid();
  const plain = transform(spec.id, keys.cipher, input.slice(ivStart, start), input.slice(start, end), true);
  const count = plain.at(-1);
  if (count < 1 || count > spec.block || !plain.slice(-count).every(b => b === count)) throw invalid();
  return plain.slice(0, plain.length - count);
}
