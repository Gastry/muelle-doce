import scenario from "./generated/shift-v1.json";

const delays = new Set(scenario.delays);
const stamp = revision => '"' + revision + '"';

function respond(body, revision) {
  return Response.json(body, {
    headers: { "cache-control": "no-store, no-transform", etag: stamp(revision) }
  });
}

export function shiftProblem(status, title, detail) {
  return Response.json({ type: "about:blank", title, status, detail }, {
    status, headers: { "content-type": "application/problem+json", "cache-control": "no-store" }
  });
}

// Each database belongs to one reception. Keep the decision log append-only and
// store a stable schedule key, independent of JSON order or build timestamps.
export function createShiftTable(sql) {
  sql.exec(`CREATE TABLE IF NOT EXISTS shift_decisions (
    revision INTEGER PRIMARY KEY, at TEXT NOT NULL, state_key TEXT NOT NULL,
    delay INTEGER NOT NULL, strategy TEXT NOT NULL, reason TEXT NOT NULL,
    wait_minutes INTEGER NOT NULL, moved INTEGER NOT NULL)`);
}

function readShift(sql) {
  const rows = sql.exec(`SELECT revision, at, state_key, delay, strategy, reason,
    wait_minutes AS waitMinutes, moved FROM shift_decisions ORDER BY revision DESC`).toArray();
  const key = rows[0]?.state_key ?? scenario.initial;
  const state = scenario.states[key];
  if (!state) throw new Error("Stored schedule is absent from scenario v1.");
  const history = rows.map(({ state_key, ...decision }) => decision);
  return { state, snapshot: { revision: rows[0]?.revision ?? 1, loads: state.loads, history } };
}

// Called inside the Durable Object's synchronous SQLite transaction. Preview reads
// transitions compiled by the C# planner. Its decisions never come from the client.
export function handleShift(sql, path, input, ifMatch) {
  const { state, snapshot } = readShift(sql);
  const rev = snapshot.revision;
  if (path === "/shift") return respond(snapshot, rev);
  const decision = path === "/shift/decisions";
  if (decision && ifMatch === null)
    return shiftProblem(428, "Falta la revisión", "Envía el ETag del plan que has revisado en If-Match.");
  if (decision && ifMatch !== stamp(rev))
    return shiftProblem(412, "La planificación ha cambiado", "Consulta el turno y vuelve a simular antes de confirmar.");
  if (!delays.has(input.delay))
    return shiftProblem(400, "Retraso no válido", "Elige un retraso de 15, 30, 45 o 60 minutos.");
  const reason = typeof input.reason === "string" ? input.reason.trim() : "";
  if (decision && (!["keep","balance"].includes(input.strategy) || reason.length < 3 || reason.length > 160))
    return shiftProblem(400, "Decisión no válida", "Selecciona un plan e indica un motivo de 3 a 160 caracteres.");
  const transitions = state.next[input.delay];
  if (!transitions)
    return shiftProblem(409, "Fuera del horizonte del turno", "La descarga principal superaría el minuto 300 del turno.");
  if (!decision) {
    const plans = transitions.map(({ strategy, to, waitMinutes, moved }) =>
      ({ strategy, waitMinutes, moved, loads: scenario.states[to].loads }));
    return respond({revision:rev, delay:input.delay, plans}, rev);
  }
  const selection = transitions.find(t => t.strategy === input.strategy);
  const record = {
    revision: rev+1, at: new Date().toISOString(), delay: input.delay, strategy: input.strategy,
    reason, waitMinutes: selection.waitMinutes, moved: selection.moved
  };
  sql.exec(`INSERT INTO shift_decisions (revision,at,state_key,delay,strategy,reason,wait_minutes,moved)
            VALUES (?,?,?,?,?,?,?,?)`, record.revision, record.at, selection.to, record.delay,
            record.strategy, record.reason, record.waitMinutes, record.moved);
  return respond({revision:record.revision, loads:scenario.states[selection.to].loads,
    history:[record, ...snapshot.history]}, record.revision);
}
