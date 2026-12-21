import QRCode from "npm:qrcode@1.5.4";
import { callbackFields, canonicalParams, parsePayDate, payEndpoint, queryEndpoint, sign, signingKey, verify, vnpayDate } from "./vnpay.ts";

type Order = {
  id: string; user_id: string; merchant: string; amount_vnd: number; gems: number;
  status: string; created_at: string; expires_at: string;
};
const projectUrl = (Deno.env.get("SUPABASE_URL") ?? "").replace(/\/$/, "");
const serviceKey = Deno.env.get("SUPABASE_SERVICE_ROLE_KEY") ?? "";
const publicKey = Deno.env.get("SUPABASE_ANON_KEY") ?? "";
const merchant = Deno.env.get("VNPAY_TMN_CODE") ?? "";
const secret = Deno.env.get("VNPAY_HASH_SECRET") ?? "";
const base = `${projectUrl}/functions/v1/vnpay-topup`;
const prices = new Set([20000, 50000, 100000, 200000, 500000]);
const uuid = /^[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}$/i;
const validUuid = (value: unknown): value is string => typeof value === "string" && uuid.test(value);
const json = (data: unknown, status = 200) => Response.json(data, { status, headers: { "cache-control": "no-store" } });
const expired = (order: Order) => Date.parse(order.expires_at) <= Date.now();
const txnRef = (id: string) => id.replaceAll("-", "");
const orderInfo = (amount: number) => `DATN nap kim cuong ${amount} VND`;
const responses: Record<string, string> = {
  "00": "Confirm Success", "01": "Order not found", "02": "Order already confirmed",
  "04": "Invalid amount", "97": "Invalid signature", "99": "Unknown error",
};
const ipn = (code: string) => json({ RspCode: code, Message: responses[code] });

async function db<T>(path: string, body?: unknown): Promise<T> {
  const response = await fetch(`${projectUrl}/rest/v1/${path}`, {
    method: body === undefined ? "GET" : "POST",
    headers: { apikey: serviceKey, authorization: `Bearer ${serviceKey}`, "content-type": "application/json" },
    body: body === undefined ? undefined : JSON.stringify(body),
    signal: AbortSignal.timeout(8000),
  });
  if (!response.ok) throw new Error(`Database request failed (${response.status})`);
  return await response.json() as T;
}

async function userId(request: Request): Promise<string | null> {
  const authorization = request.headers.get("authorization");
  if (!authorization?.startsWith("Bearer ")) return null;
  const response = await fetch(`${projectUrl}/rest/v1/rpc/game_session_user`, {
    method: "POST",
    headers: { apikey: publicKey, authorization, "content-type": "application/json" },
    body: "{}",
    signal: AbortSignal.timeout(8000),
  });
  if (response.status === 401 || response.status === 403) return null;
  if (!response.ok) throw new Error(`Session check failed (${response.status})`);
  const user = await response.json();
  return validUuid(user) ? user : null;
}

async function loadOrder(id: string, owner?: string): Promise<Order | undefined> {
  const query = new URLSearchParams({ id: `eq.${id}`, merchant: `eq.${merchant}`, limit: "1" });
  if (owner) query.set("user_id", `eq.${owner}`);
  const [order] = await db<Order[]>(`vnpay_topup_orders?${query}`);
  return order;
}

function publicOrder(order: Order, includeQr: boolean) {
  const status = order.status === "pending" && expired(order) ? "expired" : order.status;
  const checkoutUrl = status === "pending" ? `${base}/checkout?order=${order.id}` : "";
  const matrix = includeQr && checkoutUrl ? QRCode.create(checkoutUrl, { errorCorrectionLevel: "M" }).modules : null;
  return {
    id: order.id, amount_vnd: order.amount_vnd, gems: order.gems, status,
    expires_at: order.expires_at, checkout_url: checkoutUrl,
    qr_size: matrix?.size ?? 0,
    qr_bits: matrix ? Array.from(matrix.data, (dark: number) => dark ? "1" : "0").join("") : "",
  };
}

function requestIp(request: Request) {
  const address = request.headers.get("x-forwarded-for")?.split(",").at(-1)?.trim() ?? "";
  return /^[0-9a-f.:]{3,45}$/i.test(address) ? address : "127.0.0.1";
}

async function checkout(request: Request, url: URL, key: CryptoKey) {
  const id = url.searchParams.get("order");
  const order = validUuid(id) ? await loadOrder(id) : undefined;
  if (order?.status !== "pending" || expired(order)) return browserMessage("Đơn đã đóng hoặc hết hạn. Hãy quay lại Shop để kiểm tra.", 410);
  const params = canonicalParams({
    vnp_Version: "2.1.0", vnp_Command: "pay", vnp_TmnCode: merchant, vnp_Locale: "vn",
    vnp_CurrCode: "VND", vnp_TxnRef: txnRef(order.id), vnp_OrderInfo: orderInfo(order.amount_vnd),
    vnp_OrderType: "other", vnp_Amount: String(order.amount_vnd * 100), vnp_ReturnUrl: `${base}/return`,
    vnp_IpAddr: requestIp(request), vnp_CreateDate: vnpayDate(order.created_at), vnp_ExpireDate: vnpayDate(order.expires_at),
  });
  return new Response(null, { status: 302, headers: {
    location: `${payEndpoint}?${params}&vnp_SecureHash=${await sign(key, params)}`,
    "cache-control": "no-store", "referrer-policy": "no-referrer",
  } });
}

function browserMessage(message: string, status = 200) {
  return new Response(message, { status, headers: { "content-type": "text/plain; charset=utf-8", "cache-control": "no-store" } });
}

function referenceId(ref: string | undefined): string | null {
  const parts = ref?.match(/^([0-9a-f]{8})([0-9a-f]{4})([0-9a-f]{4})([0-9a-f]{4})([0-9a-f]{12})$/i);
  return parts ? parts.slice(1).join("-").toLowerCase() : null;
}

function outcome(response: string, status: string): string {
  if (response === "07" || status === "07") return "review";
  if (response === "24") return "cancelled";
  if (response === "11") return "expired";
  if (response === "00" && status === "00") return "credited";
  if (status === "01" || status === "00") return "";
  return status === "02" || ["09", "10", "12", "13", "51", "65", "75", "79"].includes(response) ? "failed" : "review";
}

async function record(id: string, fields: Record<string, string>, result: string) {
  if (!/^\d{1,12}$/.test(fields.vnp_Amount ?? "")) return "04";
  if (!result) return "99";
  return await db<string>("rpc/vnpay_record_topup", {
    p_id: id, p_merchant: merchant, p_scaled_amount: Number(fields.vnp_Amount),
    p_transaction: fields.vnp_TransactionNo ?? null, p_outcome: result,
    p_paid_at: parsePayDate(fields.vnp_PayDate ?? ""),
  });
}

async function notify(url: URL, key: CryptoKey) {
  const fields = callbackFields(url.searchParams);
  if (!fields || !await verify(key, canonicalParams(fields), url.searchParams.get("vnp_SecureHash")) || fields.vnp_TmnCode !== merchant) return ipn("97");
  const id = referenceId(fields.vnp_TxnRef);
  if (!id) return ipn("01");
  if (!/^\d{2}$/.test(fields.vnp_ResponseCode ?? "") || !/^\d{2}$/.test(fields.vnp_TransactionStatus ?? "")) return ipn("99");
  return ipn(await record(id, fields, outcome(fields.vnp_ResponseCode, fields.vnp_TransactionStatus)));
}

async function reconcile(order: Order, owner: string, key: CryptoKey, request: Request) {
  if (order.status !== "pending" && order.status !== "expired") return order;
  const claimed = await db<boolean>("rpc/vnpay_claim_topup_query", { p_id: order.id, p_user: owner, p_merchant: merchant });
  if (!claimed) return order;
  const query = {
    vnp_RequestId: crypto.randomUUID().replaceAll("-", ""), vnp_Version: "2.1.0", vnp_Command: "querydr",
    vnp_TmnCode: merchant, vnp_TxnRef: txnRef(order.id), vnp_TransactionDate: vnpayDate(order.created_at),
    vnp_CreateDate: vnpayDate(Date.now()), vnp_IpAddr: requestIp(request), vnp_OrderInfo: orderInfo(order.amount_vnd),
  };
  try {
    const signed = await sign(key, Object.values(query).join("|"));
    const response = await fetch(queryEndpoint, {
      method: "POST", headers: { "content-type": "application/json" }, signal: AbortSignal.timeout(4000),
      body: JSON.stringify({ ...query, vnp_SecureHash: signed }),
    });
    if (!response.ok) return order;
    const fields = await response.json() as Record<string, string>;
    if (fields.vnp_ResponseCode !== "00" || fields.vnp_TmnCode !== merchant || fields.vnp_TxnRef !== query.vnp_TxnRef ||
        fields.vnp_Command !== "querydr" || fields.vnp_TransactionType !== "01") return order;
    const keys = ["ResponseId", "Command", "ResponseCode", "Message", "TmnCode", "TxnRef", "Amount", "BankCode", "PayDate",
      "TransactionNo", "TransactionType", "TransactionStatus", "OrderInfo", "PromotionCode", "PromotionAmount"];
    if (!await verify(key, keys.map((name) => fields[`vnp_${name}`] ?? "").join("|"), fields.vnp_SecureHash)) return order;
    const result = outcome(fields.vnp_ResponseCode, fields.vnp_TransactionStatus);
    if (result) await record(order.id, fields, result);
  } catch {
    console.warn("VNPAY querydr unavailable for order", order.id);
  }
  return await loadOrder(order.id, owner) ?? order;
}

Deno.serve(async (request) => {
  const url = new URL(request.url);
  const action = url.pathname.replace(/\/$/, "").split("/").at(-1);
  try {
    if (!secret || !merchant || !projectUrl || !serviceKey || !publicKey) {
      return action === "ipn" ? ipn("99") : json({ message: "VNPAY Sandbox chưa được cấu hình trên máy chủ." }, 503);
    }
    const key = await signingKey(secret);
    if (request.method === "GET" && action === "checkout") return await checkout(request, url, key);
    if (request.method === "GET" && action === "ipn") return await notify(url, key);
    if (request.method === "GET" && action === "return") {
      const fields = callbackFields(url.searchParams);
      if (!fields || !await verify(key, canonicalParams(fields), url.searchParams.get("vnp_SecureHash")) || fields.vnp_TmnCode !== merchant)
        return browserMessage("Không xác minh được phản hồi. Hãy kiểm tra trạng thái trong Shop.", 400);
      const id = referenceId(fields.vnp_TxnRef);
      const order = id ? await loadOrder(id) : undefined;
      return browserMessage(order?.status === "credited"
        ? "Thanh toán thành công. Kim cương đã được cộng vào ví. Bạn có thể quay lại game."
        : "Đã nhận phản hồi từ VNPAY. Hãy quay lại Shop để xem trạng thái đơn.");
    }
    const isCreate = request.method === "POST" && action === "create";
    const isStatus = request.method === "GET" && action === "status";
    const isCancel = request.method === "POST" && action === "cancel";
    if (!isCreate && !isStatus && !isCancel) return json({ message: "Đường dẫn không hợp lệ." }, 404);
    const owner = await userId(request);
    if (!owner) return json({ message: "Bạn cần đăng nhập lại." }, 401);
    if (isCreate) {
      const body = await request.json().catch(() => null);
      if (!validUuid(body?.request_id) || !prices.has(body?.amount_vnd)) return json({ message: "Gói nạp không hợp lệ." }, 400);
      const result = await db<Order | Order[]>("rpc/vnpay_create_topup", {
        p_user: owner, p_request: body.request_id, p_amount: body.amount_vnd, p_merchant: merchant,
      });
      const order = Array.isArray(result) ? result[0] : result;
      return json(publicOrder(order, true));
    }
    const id = url.searchParams.get("id");
    if (!validUuid(id)) return json({ message: "Mã đơn không hợp lệ." }, 400);
    const order = await loadOrder(id, owner);
    if (!order) return json({ message: "Không tìm thấy đơn nạp." }, 404);
    if (isCancel) {
      await db<boolean>("rpc/vnpay_cancel_topup", { p_id: id, p_user: owner, p_merchant: merchant });
      const current = await loadOrder(id, owner);
      return current ? json(publicOrder(current, false)) : json({ message: "Không tìm thấy đơn nạp." }, 404);
    }
    const updated = await reconcile(order, owner, key, request);
    return json(publicOrder(updated, url.searchParams.get("qr") === "1"));
  } catch (error) {
    console.error("VNPAY topup request failed", action, error instanceof Error ? error.message : "unknown error");
    return action === "ipn" ? ipn("99") : json({ message: "Chưa thể kết nối thanh toán. Vui lòng kiểm tra lại." }, 503);
  }
});
