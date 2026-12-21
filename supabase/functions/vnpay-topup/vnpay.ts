const encoder = new TextEncoder();
const sandboxOrigin = "https://sandbox.vnpaytest.vn";
export const payEndpoint = `${sandboxOrigin}/paymentv2/vpcpay.html`;
export const queryEndpoint = `${sandboxOrigin}/merchant_webapi/api/transaction`;

export function vnpayDate(date: string | number | Date): string {
  return new Date(new Date(date).getTime() + 7 * 3600_000).toISOString().slice(0, 19).replace(/\D/g, "");
}

export function parsePayDate(value: string): string | null {
  if (!/^\d{14}$/.test(value)) return null;
  const [, y, m, d, h, min, s] = value.match(/^(\d{4})(\d{2})(\d{2})(\d{2})(\d{2})(\d{2})$/)!;
  const time = new Date(`${y}-${m}-${d}T${h}:${min}:${s}+07:00`);
  return Number.isFinite(time.getTime()) && vnpayDate(time) === value ? time.toISOString() : null;
}

export function canonicalParams(fields: Record<string, string>): string {
  const params = new URLSearchParams();
  for (const key of Object.keys(fields).sort()) params.set(key, fields[key]);
  // VNPAY's form signing format uses + for spaces and %7E is not used by its Node sample.
  return params.toString().replace(/%7E/g, "~").replace(/%21|%27|%28|%29/g, (encoded) => decodeURIComponent(encoded));
}

export function callbackFields(params: URLSearchParams): Record<string, string> | null {
  const fields: Record<string, string> = {};
  const names = new Set<string>();
  for (const [key, value] of params) {
    if (!/^vnp_[A-Za-z0-9]+$/.test(key) || names.has(key)) return null;
    names.add(key);
    if (key !== "vnp_SecureHash" && key !== "vnp_SecureHashType") fields[key] = value;
  }
  return fields;
}

export async function signingKey(secret: string): Promise<CryptoKey> {
  return await crypto.subtle.importKey("raw", encoder.encode(secret), { name: "HMAC", hash: "SHA-512" }, false, ["sign", "verify"]);
}

export async function sign(key: CryptoKey, data: string): Promise<string> {
  const signature = new Uint8Array(await crypto.subtle.sign("HMAC", key, encoder.encode(data)));
  return Array.from(signature, (byte) => byte.toString(16).padStart(2, "0")).join("");
}

export async function verify(key: CryptoKey, data: string, signature: string | null): Promise<boolean> {
  if (!signature || !/^[0-9a-f]{128}$/i.test(signature)) return false;
  const bytes = Uint8Array.from(signature.match(/../g)!, (byte) => parseInt(byte, 16));
  return await crypto.subtle.verify("HMAC", key, bytes, encoder.encode(data));
}
