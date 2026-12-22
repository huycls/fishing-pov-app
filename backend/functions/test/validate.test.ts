import { test } from "node:test";
import assert from "node:assert/strict";
import { CatchRecord, GameData, computeHash, validateBatch, isoWeekKey, canonical } from "../src/validate";
import gameData from "../src/game_data.json";

const DATA = gameData as GameData;
const GENESIS = "0".repeat(64);
const NOW = Date.UTC(2026, 11, 3, 12, 0, 0);

/** Tạo chuỗi bản ghi hợp lệ giống cách client Unity làm. */
function makeChain(n: number, opts: Partial<CatchRecord> = {}, startMs = NOW - 3600_000): CatchRecord[] {
  const out: CatchRecord[] = [];
  let prev = GENESIS;
  for (let i = 0; i < n; i++) {
    const weightG = opts.weightG ?? 2500;
    const r: CatchRecord = {
      seq: i + 1, id: `id${i + 1}`, timestampMs: startMs + i * 30_000,
      spotId: "lake", speciesId: "carp", weightG,
      lengthMm: Math.round(4.6 * Math.cbrt(weightG) * 10),
      rodId: "rod_bamboo", lineId: "line_basic", baitId: "bait_bread",
      waitMs: 5000, fightMs: 8000, prevHash: prev, hash: "",
      ...opts,
    };
    r.seq = i + 1; r.id = `id${i + 1}`; r.prevHash = prev; r.timestampMs = startMs + i * 30_000;
    r.hash = computeHash(r);
    prev = r.hash;
    out.push(r);
  }
  return out;
}

const fresh = { lastSeq: 0, lastHash: null, lastCatchMs: 0, totalCatches: 0 };

test("canonical format khớp với C#", () => {
  const r = makeChain(1)[0];
  assert.equal(canonical(r).split("|").length, 13);
  assert.ok(canonical(r).startsWith("1|id1|"));
});

test("chuỗi hợp lệ được chấp nhận", () => {
  const { results, state } = validateBatch(makeChain(5), fresh, NOW, DATA);
  assert.deepEqual(results.map((r) => r.status), Array(5).fill("accepted"));
  assert.equal(state.lastSeq, 5);
  assert.equal(state.totalCatches, 5);
});

test("sửa cân nặng sau khi băm -> hash", () => {
  const c = makeChain(3);
  c[1].weightG = 14000;
  const { results } = validateBatch(c, fresh, NOW, DATA);
  assert.equal(results[1].reason, "hash");
  assert.equal(results[2].reason, "chain");
});

test("xóa 1 bản ghi ở giữa -> chain", () => {
  const c = makeChain(4);
  const { state } = validateBatch(c.slice(0, 2), fresh, NOW, DATA);
  const { results } = validateBatch([c[3]], state, NOW, DATA);
  assert.equal(results[0].reason, "chain");
});

test("gửi lại bản ghi cũ -> duplicate", () => {
  const c = makeChain(3);
  const { state } = validateBatch(c, fresh, NOW, DATA);
  const { results } = validateBatch([c[0]], state, NOW, DATA);
  assert.equal(results[0].status, "duplicate");
});

test("cá quá nặng so với loài -> weight", () => {
  const { results } = validateBatch(makeChain(1, { weightG: 99_000 }), fresh, NOW, DATA);
  assert.equal(results[0].reason, "weight");
});

test("cá to bất thường nhưng trong giới hạn -> pending", () => {
  const { results } = validateBatch(makeChain(1, { weightG: 14_000 }), fresh, NOW, DATA);
  assert.equal(results[0].status, "pending");
});

test("câu quá nhanh -> too_fast", () => {
  const c = makeChain(2, { waitMs: 20_000, fightMs: 20_000 });
  const { results } = validateBatch(c, fresh, NOW, DATA);
  assert.equal(results[0].status, "accepted");
  assert.equal(results[1].reason, "too_fast");
});

test("loài không có ở bãi -> species_spot", () => {
  const { results } = validateBatch(makeChain(1, { speciesId: "giant_catfish", weightG: 60_000 }), fresh, NOW, DATA);
  assert.equal(results[0].reason, "species_spot");
});

test("dùng đồ chưa mở khóa -> locked", () => {
  const { results } = validateBatch(makeChain(1, { rodId: "rod_pro" }), fresh, NOW, DATA);
  assert.equal(results[0].reason, "locked");
});

test("thời gian ở tương lai / quá cũ", () => {
  assert.equal(validateBatch(makeChain(1, {}, NOW + 3600_000), fresh, NOW, DATA).results[0].reason, "future");
  assert.equal(validateBatch(makeChain(1, {}, NOW - 30 * 86400_000), fresh, NOW, DATA).results[0].reason, "stale");
});

test("bản ghi lỗi nội dung vẫn tiến chuỗi, bản sau vẫn được xét", () => {
  const c = makeChain(2);
  // làm hỏng nội dung bản 1 nhưng băm lại đúng (giả lập client lỗi)
  c[0].weightG = 99_000; c[0].hash = computeHash(c[0]); c[1].prevHash = c[0].hash; c[1].hash = computeHash(c[1]);
  const { results } = validateBatch(c, fresh, NOW, DATA);
  assert.equal(results[0].reason, "weight");
  assert.equal(results[1].status, "accepted");
});

test("isoWeekKey", () => {
  assert.equal(isoWeekKey(Date.UTC(2026, 11, 3)), "2026-W49");
  assert.equal(isoWeekKey(Date.UTC(2027, 0, 1)), "2026-W53");
});
