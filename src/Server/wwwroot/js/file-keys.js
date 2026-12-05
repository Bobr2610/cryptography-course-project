export async function deriveKeys(master, salt, profile) {
  const root = await crypto.subtle.importKey('raw', master, 'HKDF', false, ['deriveBits']);
  async function derive(label, length) {
    const info = new TextEncoder().encode('V23F-v1-' + label);
    return new Uint8Array(await crypto.subtle.deriveBits({ name: 'HKDF', hash: 'SHA-256', salt, info }, root, length * 8));
  }
  const cipher = await derive('encryption', profile.keyBytes);
  const mac = await crypto.subtle.importKey('raw', await derive('authentication', 32),
    { name: 'HMAC', hash: 'SHA-256' }, false, ['sign', 'verify']);
  return { cipher, mac };
}
