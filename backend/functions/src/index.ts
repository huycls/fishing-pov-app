/**
 * Cloud Functions cho game câu cá.
 *   POST /submitCatches   (cần Bearer idToken)  - nhận các lần câu từ client, kiểm tra, cập nhật bảng xếp hạng
 *   GET  /getLeaderboard?board=total|biggest|weekly|species&speciesId=&limit=50
 *
 * Cấu trúc Firestore:
 *   players/{uid}                     tổng hợp + trạng thái chuỗi hash
 *   players/{uid}/catches/{catchId}   từng lần câu (kèm status)
 *   speciesBests/{speciesId}_{uid}    kỷ lục mỗi loài của mỗi người
 */
import { onRequest } from "firebase-functions/v2/https";
import { setGlobalOptions } from "firebase-functions/v2";
import * as logger from "firebase-functions/logger";
import { initializeApp } from "firebase-admin/app";
import { getAuth } from "firebase-admin/auth";
import { getFirestore, FieldValue, Query, DocumentData } from "firebase-admin/firestore";
import gameData from "./game_data.json";
import {
  GameData, PlayerChainState, RULES, validateBatch, isoWeekKey, sanitizeName,
} from "./validate";

initializeApp();
setGlobalOptions({ region: "asia-southeast1", maxInstances: 10 });
const db = getFirestore();
const DATA = gameData as GameData;

async function uidFromRequest(req: { headers: Record<string, any> }): Promise<string | null> {
  const h = String(req.headers.authorization || "");
  if (!h.startsWith("Bearer ")) return null;
  try {
    const decoded = await getAuth().verifyIdToken(h.slice(7));
    return decoded.uid;
  } catch {
    return null;
  }
}

// ======================= submitCatches =======================
export const submitCatches = onRequest({ cors: true }, async (req, res) => {
  if (req.method !== "POST") { res.status(405).send("POST only"); return; }
  const uid = await uidFromRequest(req);
  if (!uid) { res.status(401).json({ error: "unauthenticated" }); return; }

  const body = req.body ?? {};
  const records: unknown[] = Array.isArray(body.records) ? body.records.slice(0, RULES.maxRecordsPerRequest) : [];
  const displayName = sanitizeName(body.displayName);
  const now = Date.now();
  const weekKey = isoWeekKey(now);

  // TODO: kiểm tra token Play Integrity / App Attest gửi kèm (body.integrityToken)

  try {
    const out = await db.runTransaction(async (tx) => {
      const playerRef = db.collection("players").doc(uid);
      const snap = await tx.get(playerRef);
      const p: DocumentData = snap.exists ? snap.data()! : {};

      if (p.banned) {
        return { results: records.map((r: any) => ({ id: String(r?.id ?? ""), status: "rejected", reason: "banned" })), total: p.totalCatches ?? 0 };
      }

      const state: PlayerChainState = {
        lastSeq: p.lastSeq ?? 0,
        lastHash: p.lastHash ?? null,
        lastCatchMs: p.lastCatchMs ?? 0,
        totalCatches: p.totalCatches ?? 0,
      };
      const { results, state: next } = validateBatch(records, state, now, DATA);

      // ---- Đọc trước mọi thứ cần (Firestore transaction: đọc hết rồi mới ghi) ----
      const dupRefs = results.filter((r) => r.status === "duplicate").map((r) => playerRef.collection("catches").doc(r.id));
      const dupSnaps = dupRefs.length ? await tx.getAll(...dupRefs) : [];
      const dupStatus = new Map(dupSnaps.map((d) => [d.id, d.exists ? (d.data()!.status as string) : "rejected"]));

      const counted = results.filter((r) => r.status === "accepted" || r.status === "pending");
      const bestBySpecies = new Map<string, number>();
      for (const r of results.filter((x) => x.status === "accepted")) {
        bestBySpecies.set(r.record.speciesId, Math.max(bestBySpecies.get(r.record.speciesId) ?? 0, r.record.weightG));
      }
      const bestRefs = [...bestBySpecies.keys()].map((sid) => db.collection("speciesBests").doc(`${sid}_${uid}`));
      const bestSnaps = bestRefs.length ? await tx.getAll(...bestRefs) : [];

      // ---- Ghi ----
      for (const r of results) {
        if (r.status === "duplicate" || !r.id) continue;
        tx.set(playerRef.collection("catches").doc(r.id), {
          ...r.record, status: r.status, reason: r.reason ?? null, serverMs: now,
        });
      }

      let bestWeightG = p.bestWeightG ?? 0;
      let bestSpeciesId = p.bestSpeciesId ?? null;
      for (const [sid, w] of bestBySpecies) if (w > bestWeightG) { bestWeightG = w; bestSpeciesId = sid; }

      bestSnaps.forEach((snapBest, i) => {
        const sid = [...bestBySpecies.keys()][i];
        const w = bestBySpecies.get(sid)!;
        if (!snapBest.exists || (snapBest.data()!.weightG ?? 0) < w) {
          tx.set(bestRefs[i], { speciesId: sid, uid, displayName, weightG: w, updatedMs: now });
        }
      });

      const sameWeek = p.weekKey === weekKey;
      tx.set(playerRef, {
        displayName,
        lastSeq: next.lastSeq,
        lastHash: next.lastHash,
        lastCatchMs: next.lastCatchMs,
        totalCatches: next.totalCatches,
        bestWeightG,
        bestSpeciesId,
        weekKey,
        weeklyCatches: (sameWeek ? (p.weeklyCatches ?? 0) : 0) + counted.length,
        rejectedCount: (p.rejectedCount ?? 0) + results.filter((r) => r.status === "rejected").length,
        appVersion: String(body.appVersion ?? "").slice(0, 20),
        updatedAt: FieldValue.serverTimestamp(),
        ...(snap.exists ? {} : { createdAt: FieldValue.serverTimestamp() }),
      }, { merge: true });

      return {
        results: results.map((r) => ({
          id: r.id,
          status: r.status === "duplicate" ? dupStatus.get(r.id) ?? "rejected" : r.status,
          reason: r.reason ?? "",
        })),
        total: next.totalCatches,
      };
    });

    const rejected = out.results.filter((r) => r.status === "rejected");
    if (rejected.length) logger.warn("Rejected catches", { uid, reasons: rejected.map((r) => r.reason) });
    res.json({ results: out.results, serverTimeMs: now, totalCatches: out.total });
  } catch (e) {
    logger.error("submitCatches failed", e);
    res.status(500).json({ error: "internal" });
  }
});

// ======================= getLeaderboard =======================
const BOARDS: Record<string, { field: string; value: (d: DocumentData) => number }> = {
  total: { field: "totalCatches", value: (d) => d.totalCatches ?? 0 },
  biggest: { field: "bestWeightG", value: (d) => d.bestWeightG ?? 0 },
  weekly: { field: "weeklyCatches", value: (d) => d.weeklyCatches ?? 0 },
  species: { field: "weightG", value: (d) => d.weightG ?? 0 },
};

export const getLeaderboard = onRequest({ cors: true }, async (req, res) => {
  const board = String(req.query.board ?? "total");
  const speciesId = String(req.query.speciesId ?? "");
  const limit = Math.min(100, Math.max(1, parseInt(String(req.query.limit ?? "50"), 10) || 50));
  const def = BOARDS[board];
  if (!def) { res.status(400).json({ error: "bad board" }); return; }
  if (board === "species" && !speciesId) { res.status(400).json({ error: "speciesId required" }); return; }

  const weekKey = isoWeekKey(Date.now());
  const base = (): Query => {
    if (board === "species") return db.collection("speciesBests").where("speciesId", "==", speciesId);
    if (board === "weekly") return db.collection("players").where("weekKey", "==", weekKey);
    return db.collection("players");
  };

  try {
    const q = base().orderBy(def.field, "desc").limit(limit);
    const snap = await q.get();

    const entries = snap.docs
      .filter((d) => !d.data().banned && def.value(d.data()) > 0)
      .map((d, i) => {
        const x = d.data();
        return {
          rank: i + 1,
          playerId: board === "species" ? x.uid : d.id,
          displayName: x.displayName ?? "Cần thủ",
          value: def.value(x),
          speciesId: board === "species" ? x.speciesId : (board === "biggest" ? x.bestSpeciesId ?? "" : ""),
        };
      });

    // Hạng của người gọi (nếu có đăng nhập)
    let me: any = null;
    const uid = await uidFromRequest(req);
    if (uid) {
      const myRef = board === "species" ? db.collection("speciesBests").doc(`${speciesId}_${uid}`) : db.collection("players").doc(uid);
      const mySnap = await myRef.get();
      const myData = mySnap.data();
      const inWeek = board !== "weekly" || myData?.weekKey === weekKey;
      if (mySnap.exists && inWeek && def.value(myData!) > 0) {
        const myVal = def.value(myData!);
        const higher = await base().where(def.field, ">", myVal).count().get();
        me = { rank: higher.data().count + 1, playerId: uid, displayName: myData!.displayName ?? "", value: myVal, speciesId: "" };
      }
    }

    res.set("Cache-Control", "private, max-age=30");
    res.json({ board, speciesId, entries, me });
  } catch (e) {
    logger.error("getLeaderboard failed", e);
    res.status(500).json({ error: "internal" });
  }
});
