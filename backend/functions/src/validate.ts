/**
 * Kiểm tra chống gian lận cho các lần câu gửi từ client.
 * File này KHÔNG phụ thuộc Firebase để có thể test độc lập (xem test/validate.test.ts).
 *
 * Nguyên tắc: client chơi offline nên mọi dữ liệu đều có thể bị sửa.
 * Server không tin "tổng điểm", chỉ nhận từng lần câu và tự kiểm tra:
 *   1. Chuỗi hash liền mạch (không chèn/xóa/sửa bản ghi cũ)
 *   2. Thời gian hợp lý (không câu nhanh hơn mức có thể, không ở tương lai, không quá cũ)
 *   3. Nội dung hợp lệ (loài có ở bãi đó, cân nặng/chiều dài trong giới hạn, vật phẩm đã mở khóa)
 *   4. Cá quá to bất thường -> "pending" (vẫn tính tổng số cá nhưng không lên bảng cá to nhất)
 */
import { createHash } from "crypto";

export interface CatchRecord {
  seq: number;
  id: string;
  timestampMs: number;
  spotId: string;
  speciesId: string;
  weightG: number;
  lengthMm: number;
  rodId: string;
  lineId: string;
  baitId: string;
  waitMs: number;
  fightMs: number;
  prevHash: string;
  hash: string;
}

export interface SpeciesDef {
  id: string; rarity: number;
  minWeightG: number; maxWeightG: number; meanWeightG: number; stdDevG: number;
  lengthFactor: number; activeTime: number;
}
export interface SpotDef { id: string; unlockLevel: number; unlockTotalCatches: number; minBiteWaitMs: number; fish: string[]; }
export interface GearDef { id: string; slot: "rod" | "line" | "bait"; unlockLevel: number; unlockTotalCatches: number; biteTimeMul?: number; }
export interface GameData { version: number; species: SpeciesDef[]; spots: SpotDef[]; gear: GearDef[]; }

export interface PlayerChainState {
  lastSeq: number;            // 0 = chưa từng đồng bộ
  lastHash: string | null;
  lastCatchMs: number;
  totalCatches: number;       // số cá server đã chấp nhận
}

export type Status = "accepted" | "pending" | "rejected" | "duplicate";
export interface RecordResult { id: string; status: Status; reason?: string; record: CatchRecord; }

export const RULES = {
  maxFutureMs: 5 * 60 * 1000,              // lệch đồng hồ cho phép
  maxAgeMs: 14 * 24 * 3600 * 1000,         // chỉ nhận cá câu trong 14 ngày gần nhất
  minFightMs: 800,
  timingToleranceMs: 2000,
  waitTolerance: 0.9,
  lengthTolerance: 0.15,                   // client dao động ±6%, cho phép ±15%
  outlierZ: 4,                             // > mean + 4*sd -> chờ duyệt
  maxRecordsPerRequest: 100,
};

/** PHẢI giống hệt CatchRecord.Canonical() bên Unity. */
export function canonical(r: CatchRecord): string {
  return [
    r.seq, r.id, r.timestampMs, r.spotId, r.speciesId,
    r.weightG, r.lengthMm, r.rodId, r.lineId, r.baitId,
    r.waitMs, r.fightMs, r.prevHash,
  ].map(String).join("|");
}

export function computeHash(r: CatchRecord): string {
  return createHash("sha256").update(canonical(r), "utf8").digest("hex");
}

const isInt = (v: unknown) => typeof v === "number" && Number.isSafeInteger(v);
const isStr = (v: unknown, max = 64) => typeof v === "string" && v.length > 0 && v.length <= max;

export function wellFormed(r: any): r is CatchRecord {
  return r && isInt(r.seq) && r.seq > 0 && isStr(r.id) && isInt(r.timestampMs)
    && isStr(r.spotId) && isStr(r.speciesId) && isInt(r.weightG) && isInt(r.lengthMm)
    && isStr(r.rodId) && isStr(r.lineId) && isStr(r.baitId)
    && isInt(r.waitMs) && isInt(r.fightMs) && isStr(r.prevHash, 64) && isStr(r.hash, 64);
}

export function validateBatch(
  input: unknown[], state: PlayerChainState, nowMs: number, data: GameData,
): { results: RecordResult[]; state: PlayerChainState } {
  const species = new Map(data.species.map((s) => [s.id, s]));
  const spots = new Map(data.spots.map((s) => [s.id, s]));
  const gear = new Map(data.gear.map((g) => [g.id, g]));

  const s: PlayerChainState = { ...state };
  const results: RecordResult[] = [];
  const records = input.filter(wellFormed).sort((a, b) => a.seq - b.seq);
  let chainBroken = false;

  for (const r of records) {
    const reject = (reason: string) => results.push({ id: r.id, status: "rejected", reason, record: r });

    // Gửi lại bản ghi cũ (vd. lần trước mất mạng giữa chừng) -> index.ts tra trạng thái đã lưu
    if (s.lastSeq > 0 && r.seq <= s.lastSeq) { results.push({ id: r.id, status: "duplicate", record: r }); continue; }

    // ---- 1. Chuỗi hash ----
    if (chainBroken) { reject("chain"); continue; }
    const isFirstEver = s.lastSeq === 0 && s.lastHash === null;
    if (!isFirstEver && (r.seq !== s.lastSeq + 1 || r.prevHash !== s.lastHash)) { chainBroken = true; reject("chain"); continue; }
    if (computeHash(r) !== r.hash) { chainBroken = true; reject("hash"); continue; }

    // Chuỗi hợp lệ -> luôn tiến chuỗi, kể cả khi nội dung bị từ chối (để các bản ghi sau vẫn được xét)
    const prevCatchMs = s.lastCatchMs;
    s.lastSeq = r.seq;
    s.lastHash = r.hash;

    // ---- 2. Thời gian ----
    if (r.timestampMs > nowMs + RULES.maxFutureMs) { reject("future"); continue; }
    if (r.timestampMs < nowMs - RULES.maxAgeMs) { reject("stale"); continue; }
    if (r.timestampMs < prevCatchMs) { reject("time_order"); continue; }
    if (prevCatchMs > 0 && r.timestampMs - prevCatchMs < r.waitMs + r.fightMs - RULES.timingToleranceMs) { reject("too_fast"); continue; }
    s.lastCatchMs = r.timestampMs;

    // ---- 3. Nội dung ----
    const sp = species.get(r.speciesId);
    const spot = spots.get(r.spotId);
    if (!sp || !spot || !spot.fish.includes(r.speciesId)) { reject("species_spot"); continue; }

    const rod = gear.get(r.rodId), line = gear.get(r.lineId), bait = gear.get(r.baitId);
    if (rod?.slot !== "rod" || line?.slot !== "line" || bait?.slot !== "bait") { reject("gear"); continue; }
    if ([rod, line, bait].some((g) => s.totalCatches < g!.unlockTotalCatches) || s.totalCatches < spot.unlockTotalCatches) {
      reject("locked"); continue;
    }

    if (r.weightG < sp.minWeightG || r.weightG > sp.maxWeightG) { reject("weight"); continue; }
    const expectedMm = sp.lengthFactor * Math.cbrt(r.weightG) * 10;
    if (Math.abs(r.lengthMm - expectedMm) > expectedMm * RULES.lengthTolerance) { reject("length"); continue; }

    const minWait = spot.minBiteWaitMs * (bait!.biteTimeMul ?? 1) * RULES.waitTolerance;
    if (r.waitMs < minWait) { reject("wait"); continue; }
    if (r.fightMs < RULES.minFightMs) { reject("fight"); continue; }

    // ---- 4. Bất thường thống kê ----
    s.totalCatches++;
    const z = (r.weightG - sp.meanWeightG) / Math.max(1, sp.stdDevG);
    if (z > RULES.outlierZ) results.push({ id: r.id, status: "pending", reason: "outlier", record: r });
    else results.push({ id: r.id, status: "accepted", record: r });
  }

  // Bản ghi sai định dạng
  for (const r of input) {
    if (!wellFormed(r)) {
      const id = typeof (r as any)?.id === "string" ? (r as any).id : "";
      results.push({ id, status: "rejected", reason: "malformed", record: r as CatchRecord });
    }
  }
  return { results, state: s };
}

/** Khóa tuần theo ISO, vd "2026-W49". */
export function isoWeekKey(ms: number): string {
  const d = new Date(ms);
  const t = new Date(Date.UTC(d.getUTCFullYear(), d.getUTCMonth(), d.getUTCDate()));
  const day = t.getUTCDay() || 7;
  t.setUTCDate(t.getUTCDate() + 4 - day);
  const yearStart = new Date(Date.UTC(t.getUTCFullYear(), 0, 1));
  const week = Math.ceil(((t.getTime() - yearStart.getTime()) / 86400000 + 1) / 7);
  return `${t.getUTCFullYear()}-W${String(week).padStart(2, "0")}`;
}

export function sanitizeName(name: unknown): string {
  const s = typeof name === "string" ? name : "";
  const clean = s.replace(/[\u0000-\u001f<>]/g, "").trim().slice(0, 20);
  return clean || "Cần thủ";
}
