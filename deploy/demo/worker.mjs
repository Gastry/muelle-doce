import { DurableObject } from "cloudflare:workers";
import { createShiftTable, handleShift, shiftProblem } from "./shift.mjs";

const json = (body, status = 200) => Response.json(body, {
  status, headers: { "cache-control": "no-store", "referrer-policy": "no-referrer" }
});
const error = (message, status) => json({ message }, status);

function openSession(id, now) {
  const parcels = Array.from({ length: 12 }, (_, i) => ({
    code: "MD-" + String(i + 1).padStart(3, "0"),
    condition: i < 10 ? "ok" : "pending", note: "",
    at: i < 10 ? new Date(now - (10 - i) * 60000).toISOString() : null
  }));
  const events = parcels.filter(p => p.at).reverse().map(p => ({
    kind: "scan", code: p.code, note: "", at: p.at
  }));
  events.push({ kind: "opened", code: "", note: "", at: new Date(now - 11 * 60000).toISOString() });
  return { id, reference: "REC-042", expected: 12, received: 10, damaged: 0,
    closed: false, closeNote: "", parcels, events };
}

function scan(session, input, at) {
  const { code, condition, note = "" } = input;
  const parcel = session.parcels.find(p => p.code === code);
  if (!parcel || !["ok", "damaged"].includes(condition) || typeof note !== "string")
    return error("Revisa la etiqueta y el estado del bulto.", 400);
  const cleanNote = note.trim();
  if (cleanNote.length > 160 || (condition === "damaged" && !cleanNote))
    return error("Describe la incidencia en un máximo de 160 caracteres.", 400);
  if (parcel.condition !== "pending") {
    if (parcel.condition === condition && parcel.note === cleanNote)
      return json({ outcome: "duplicate", session });
    return error("El bulto ya tiene una lectura con otros datos.", 409);
  }
  if (session.closed) return error("La recepción está cerrada.", 409);
  Object.assign(parcel, { condition, note: cleanNote, at });
  session.received++;
  if (condition === "damaged") session.damaged++;
  session.events.unshift({ kind: "scan", code, note: cleanNote, at });
  return json({ outcome: "registered", session });
}

function close(session, input, at) {
  if (typeof input.note !== "string" || input.note.trim().length > 160)
    return error("La justificación admite hasta 160 caracteres.", 400);
  if (session.closed) return json(session);
  const note = input.note.trim();
  if (session.received < session.expected && !note)
    return error("Justifica el cierre cuando quedan bultos pendientes.", 409);
  session.closed = true;
  session.closeNote = note;
  session.events.unshift({ kind: "close", code: "", note, at });
  return json(session);
}

// Each visitor receives one isolated object. A synchronous SQLite transaction
// covers read, decision and save, including simultaneous reads from two terminals.
export class Reception extends DurableObject {
  constructor(ctx, env) {
    super(ctx, env);
    this.storage = ctx.storage;
    this.sql = ctx.storage.sql;
    this.sql.exec("CREATE TABLE IF NOT EXISTS receipt (pk INTEGER PRIMARY KEY, body TEXT NOT NULL)");
    createShiftTable(this.sql);
  }
  async fetch(request) {
    const { pathname } = new URL(request.url);
    if (pathname === "/new") {
      const { id } = await request.json();
      const session = openSession(id, Date.now());
      await this.storage.setAlarm(Date.now() + 86400000);
      this.sql.exec("INSERT INTO receipt VALUES (1, ?)", JSON.stringify(session));
      return json(session, 201);
    }
    const isShift = pathname.startsWith("/shift");
    const requestError = (detail, status) => isShift
      ? shiftProblem(status, status === 404 ? "Sesión desconocida" : "Petición no válida", detail)
      : error(detail, status);
    let input = {};
    if (request.method === "POST") {
      try { input = await request.json(); } catch { return requestError("Se esperaba un objeto JSON.", 400); }
      if (!input || typeof input !== "object" || Array.isArray(input)) return requestError("Petición inválida.", 400);
    }
    return this.storage.transactionSync(() => {
      const row = this.sql.exec("SELECT body FROM receipt WHERE pk = 1").toArray()[0];
      if (!row) return requestError("La sesión ha caducado o no existe.", 404);
      if (isShift) return handleShift(this.sql, pathname, input, request.headers.get("If-Match"));
      const session = JSON.parse(row.body);
      if (request.method === "GET") return json(session);
      const now = new Date().toISOString();
      const response = pathname === "/scans" ? scan(session, input, now) : close(session, input, now);
      if (response.ok) this.sql.exec("UPDATE receipt SET body = ? WHERE pk = 1", JSON.stringify(session));
      return response;
    });
  }
  async alarm() { await this.storage.deleteAll(); }
}

export default {
  async fetch(request, env) {
    const url = new URL(request.url);
    if (url.hostname === "muelle-doce.gastry.es" &&
        /^\/(?:api|hubs|health|openapi|media)(?:\/|$)/i.test(url.pathname)) {
      // ASP.NET handles data, WebSockets and byte-range video playback.
      url.hostname = "ca-muelle-doce-demo.redwater-e2e84c39.northeurope.azurecontainerapps.io";
      const upstream = new Request(url, request);
      upstream.headers.delete("Host");
      upstream.headers.delete("Cookie");
      upstream.headers.delete("Authorization");
      if (url.pathname.startsWith("/api/")) {
        upstream.headers.set("Accept-Encoding", "identity");
        const origin = await fetch(upstream);
        const reply = new Response(origin.body, origin);
        // Compression by the edge would weaken the strong ETag used by If-Match.
        reply.headers.set("Cache-Control", "no-store, no-transform");
        return reply;
      }
      if (url.pathname.startsWith("/media/")) {
        // Recorded demos retain their public filenames across releases.
        const origin = await fetch(upstream, { cache: "no-store" });
        const reply = new Response(origin.body, origin);
        reply.headers.set("Cache-Control", "no-cache");
        return reply;
      }
      return fetch(upstream);
    }
    if (url.pathname === "/api/capabilities")
      return json({ signalR: false, storage: "Cloudflare Durable Objects · SQLite" });
    if (url.pathname === "/api/sessions" && request.method === "POST") {
      const id = crypto.randomUUID();
      return env.RECEPCIONES.getByName(id).fetch("https://session/new", {
        method: "POST", body: JSON.stringify({ id })
      });
    }
    const match = /^\/api\/sessions\/([a-f0-9-]{36})(?:\/(scans|close|shift(?:\/(?:preview|decisions))?))?$/.exec(url.pathname);
    if (match) {
      const path = match[2] || "";
      const expected = path === "" || path === "shift" ? "GET" : "POST";
      if (request.method === expected)
        return env.RECEPCIONES.getByName(match[1]).fetch("https://session/" + path, request);
    }
    if (url.pathname.startsWith("/api/")) return error("Recurso desconocido.", 404);
    const asset = await env.ASSETS.fetch(request);
    const response = new Response(asset.body, asset);
    response.headers.set("referrer-policy", "no-referrer");
    response.headers.set("permissions-policy", "camera=(self), microphone=()");
    return response;
  }
};
