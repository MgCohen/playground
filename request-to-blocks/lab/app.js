{
/* Request to blocks lab. Data: data.json (repo config, samples, labels, v0 runs).
   Runs and edited config: db (configs/current, runs/<id>, batches/<id>). Model: sample. */
const $ = s => document.querySelector(s);
const esc = v => String(v ?? "").replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;").replace(/"/g, "&quot;").replace(/'/g, "&#39;");
const S = {data: null, cfg: null, repoCfg: null, db: null, sample: null, batches: [], runs: [], sel: {sample: "P1", batch: "v0"}, busy: false, stop: false, openBatch: "v0"};
const KEYS = ["stage1_prompt", "stage1_context", "stage2_prompt", "systems", "primitives"];

/* ---------- code colors and fit (from the house style) ---------- */
const KW = new Set("true false null".split(" "));
const color = text => text.split("\n").map(line => {
  const m = line.match(/#.*$/); const ci = m && !/["']/.test(line.slice(m.index)) ? m.index : -1;
  const code = ci >= 0 ? line.slice(0, ci) : line; const cm = ci >= 0 ? line.slice(ci) : "";
  return code.replace(/("[^"]*"|'[^']*')|(\b\d+(?:\.\d+)?\b)|(\b[A-Za-z_][\w-]*\b)|([^"'\w]+)/g, (x, s, n, w, o) =>
    s ? `<span class="s">${esc(s)}</span>` : n ? `<span class="n">${n}</span>` : w ? (KW.has(w) ? `<span class="k">${w}</span>` : /^[A-Z]/.test(w) ? `<span class="t">${w}</span>` : esc(w)) : esc(o)) +
    (cm ? `<span class="c">${esc(cm)}</span>` : "");
}).join("\n");
const cb = (name, lang, text) => `<div class="cb"><div class="bar-top"><span>${esc(name)}</span><span>${esc(lang)}</span></div><div class="scroll"><pre>${color(text)}</pre></div></div>`;
const fitCode = s => { const p = s.firstElementChild; p.style.zoom = 1; if (!s.clientWidth) return; const k = s.clientWidth / p.scrollWidth; if (k < 1) p.style.zoom = Math.max(k, 0.5); };
const fitTable = w => { const t = w.firstElementChild; w.classList.remove("stacked"); t.style.zoom = 1; if (!w.clientWidth) return; t.style.width = "max-content"; const need = t.offsetWidth; t.style.width = ""; const k = w.clientWidth / need; if (k >= 1) return; if (k < 0.7) w.classList.add("stacked"); else t.style.zoom = k; };
const fitAll = () => { document.querySelectorAll(".tw").forEach(w => { const h = [...w.querySelectorAll("thead th")].map(th => th.textContent); w.querySelectorAll("tbody tr").forEach(r => [...r.children].forEach((td, i) => td.dataset.l = h[i] || "")); fitTable(w); }); document.querySelectorAll(".cb .scroll").forEach(fitCode); };
addEventListener("resize", fitAll);
document.addEventListener("toggle", fitAll, true);
const yml = v => jsyaml.dump(v, {lineWidth: 140, noRefs: true, flowLevel: -1});
const table = (head, rows) => `<div class="tw"><table><thead><tr>${head.map(h => `<th>${esc(h)}</th>`).join("")}</tr></thead><tbody>${rows.map(r => `<tr>${r.map(c => `<td>${c}</td>`).join("")}</tr>`).join("")}</tbody></table></div>`;
const chip = (cls, t) => `<span class="chip ${cls}">${esc(t)}</span>`;

/* ---------- tabs: #shapes, #shapes-scope, #flow, #runs ---------- */
const show = () => {
  const h = location.hash.slice(1) || "shapes"; const top = h.split("-")[0];
  document.querySelectorAll("section.tab").forEach(s => s.hidden = s.dataset.p !== (["shapes", "flow", "runs"].includes(top) ? top : "shapes"));
  document.querySelectorAll("#tabs button").forEach(b => b.setAttribute("aria-selected", b.dataset.t === top ? "true" : "false"));
  if (top === "shapes") { const sub = SHAPES.find(x => "shapes-" + x.id === h) ? h.slice(7) : SHAPES[0].id; S.sub = sub; renderShapes(); }
  fitAll();
};
$("#tabs").addEventListener("click", e => { const b = e.target.closest("button"); if (b) location.hash = b.dataset.t; });
addEventListener("hashchange", show);

/* ---------- small JSON schema check (the parts that the two schemas use) ---------- */
const validate = (v, s, p = "$") => {
  if (s.enum) return s.enum.includes(v) ? [] : [`${p}: not one of ${s.enum.join(", ")}`];
  const t = s.type;
  if (t === "object") {
    if (!v || typeof v !== "object" || Array.isArray(v)) return [`${p}: not an object`];
    const e = [];
    (s.required || []).forEach(k => { if (!(k in v)) e.push(`${p}.${k}: missing`); });
    Object.keys(v).forEach(k => { if (s.properties?.[k]) e.push(...validate(v[k], s.properties[k], `${p}.${k}`)); else if (s.additionalProperties === false) e.push(`${p}.${k}: not allowed`); });
    return e;
  }
  if (t === "array") { if (!Array.isArray(v)) return [`${p}: not an array`]; if (s.maxItems != null && v.length > s.maxItems) return [`${p}: more than ${s.maxItems}`]; return v.flatMap((x, i) => s.items ? validate(x, s.items, `${p}[${i}]`) : []); }
  if (t === "string") { if (typeof v !== "string") return [`${p}: not a string`]; if (s.pattern && !new RegExp(s.pattern).test(v)) return [`${p}: does not match ${s.pattern}`]; return []; }
  if (t === "number") { if (typeof v !== "number") return [`${p}: not a number`]; return []; }
  return [];
};

/* ---------- checks and gold tests (a port of score.py) ---------- */
const catOf = cfg => { try { return jsyaml.load(cfg.systems).systems || {}; } catch (e) { return {}; } };
const providers = (CAT, f) => Object.keys(CAT).filter(s => f in (CAT[s].features || {}));
const rulePick = (CAT, ps) => { const used = ps.filter(p => CAT[p].in_use); if (used.length === 1) return used[0]; return ps.slice().sort((a, b) => (CAT[a].preference ?? 99) - (CAT[b].preference ?? 99))[0]; };
function checks(spec, b, CAT) {
  const f = []; const ve = validate(b, S.data.schemas.blocks); if (ve.length) return ["schema: " + ve[0]];
  const scope = new Set(b.scope.systems.map(s => s.id)); const links = b.scope.links;
  scope.forEach(s => { if (!CAT[s]) f.push(`system not in catalog: ${s}`); });
  const work = new Set(b.features.filter(x => x.status !== "reused").map(x => x.id));
  const covered = new Set(b.features.filter(x => x.status !== "reused").flatMap(x => x.lines));
  (spec.requirements || []).forEach(r => { if (!covered.has(r.id)) f.push(`line not covered: ${r.id}`); });
  b.features.forEach(x => { const known = CAT[x.system] && x.id in (CAT[x.system].features || {});
    if (x.status !== "new" && !known) f.push(`${x.status} feature not in catalog: ${x.system}.${x.id}`);
    if (x.status === "new" && known) f.push(`new feature is in catalog: ${x.id}`); });
  const composed = new Set(b.compose.map(c => c.feature));
  work.forEach(w => { if (!composed.has(w)) f.push(`no steps: ${w}`); });
  composed.forEach(c => { if (!work.has(c)) f.push(`steps for a feature that is not new or changed: ${c}`); });
  const steps = b.compose.flatMap(c => c.steps);
  const published = new Set(steps.filter(s => s.op === "publish").map(s => s.arg.trim()));
  const events = new Set([...scope].flatMap(s => CAT[s]?.events || []));
  const called = [];
  steps.forEach(s => {
    if (s.op === "call") { const [sys, ...r] = s.arg.trim().split("."); const feat = r.join("."); called.push([sys, feat]);
      if (!CAT[sys] || !(feat in (CAT[sys].features || {}))) f.push(`call not in catalog: ${s.arg}`);
      else if (!scope.has(sys)) f.push(`call to a system out of scope: ${s.arg}`);
      else if (!links.some(l => l.to === sys && l.uses === feat)) f.push(`call with no link: ${s.arg}`); }
    if (s.op === "on" && !published.has(s.arg.trim()) && !events.has(s.arg.trim())) f.push(`on with no publisher: ${s.arg}`);
  });
  links.forEach(l => { if (!called.some(([s, ft]) => s === l.to && ft === l.uses)) f.push(`link with no call: ${l.to}.${l.uses}`); });
  const chosen = Object.fromEntries(b.choose.map(c => [c.feature, c]));
  [...new Set(called.map(c => c.join(".")))].map(c => c.split(".")).forEach(([sys, feat]) => {
    const ps = providers(CAT, feat); if (ps.length < 2) return; const c = chosen[feat];
    if (!c) f.push(`no provider choice: ${feat}`);
    else if (c.pick !== sys) f.push(`call does not use the pick: ${feat}`);
    else if (c.rule !== "forced_by" && c.pick !== rulePick(CAT, ps)) f.push(`provider rule gives ${rulePick(CAT, ps)}: ${feat}`);
  });
  return f;
}
const matchOps = (gold, ops) => { const left = {}; ops.forEach(o => left[o] = (left[o] || 0) + 1); let n = 0;
  gold.slice().sort((a, b) => a.split("|").length - b.split("|").length).forEach(g => { for (const a of g.split("|")) if (left[a] > 0) { left[a]--; n++; break; } }); return n; };
function gold(lab, b) {
  const so = Object.fromEntries(b.scope.systems.map(s => [s.id, s.change]));
  const okSys = Object.entries(lab.systems).every(([s, ch]) => s in so && ch.includes(so[s])) && Object.keys(so).every(s => s in lab.systems || lab.optional_systems.includes(s));
  const links = new Set(b.scope.links.map(l => `${l.from}>${l.to}:${l.uses}`));
  const okLinks = lab.links.every(l => links.has(l)) && [...links].filter(l => !lab.links.includes(l)).every(l => (lab.links_ok || []).includes(l) || lab.optional_systems.includes(l.split(">")[1].split(":")[0]));
  const picks = Object.fromEntries(b.choose.map(c => [c.feature, c.pick]));
  const okChoose = Object.entries(lab.choose).every(([f, p]) => !(f in picks || lab.links.some(l => l.endsWith(":" + f))) || picks[f] === p);
  const changed = b.features.filter(x => x.status === "changed").map(x => x.id);
  const okChanged = (!lab.changed_any.length || changed.some(c => lab.changed_any.includes(c))) && changed.every(c => lab.changed_any.includes(c) || lab.changed_ok.includes(c));
  const reused = b.features.filter(x => x.status === "reused").map(x => `${x.system}.${x.id}`);
  const okReused = lab.reused.every(r => reused.includes(r));
  const nNew = b.features.filter(x => x.status === "new").length;
  const ops = b.compose.flatMap(c => c.steps.map(s => s.op));
  return {tests: {systems: okSys, links: okLinks, provider: okChoose, changed: okChanged, reused: okReused, new: lab.new_count[0] <= nNew && nNew <= lab.new_count[1]}, hit: matchOps(lab.ops, ops), tot: lab.ops.length, nOps: ops.length};
}
const shape = b => JSON.stringify([b.scope.systems.map(s => s.id + ":" + s.change).sort(), b.features.filter(x => x.status !== "new").map(x => x.id).sort(), b.features.filter(x => x.status === "new").length]);
const sig = b => shape(b) + JSON.stringify(b.compose.flatMap(c => c.steps.map(s => s.op)).sort());
const labelOf = id => S.data.samples.find(s => s.id === id);

/* Score one run: checks always, gold only for a sample with labels. */
function scoreRun(r) {
  if (r._score) return r._score;
  const cfg = r.config ? (S.configs[r.config] || S.repoCfg) : S.repoCfg;
  if (!r.blocks || !r.spec) return r._score = {error: r.error || "no output"};
  const fails = checks(r.spec, r.blocks, catOf(cfg)); const lab = labelOf(r.sample);
  const g = lab && lab.systems ? gold(lab, r.blocks) : null;
  return r._score = {fails, g, drafts: r.blocks.drafts?.primitives?.length || 0};
}
function batchStats(runs) {
  const t = {runs: runs.length, err: 0, chk: 0, gN: 0, all: 0, hit: 0, tot: 0, ops: 0, ok: 0}; const by = {};
  runs.forEach(r => { const s = scoreRun(r); if (s.error) { t.err++; return; } t.ok++; t.chk += !s.fails.length; t.ops += r.blocks.compose.flatMap(c => c.steps).length;
    if (s.g) { t.gN++; t.all += Object.values(s.g.tests).every(Boolean); t.hit += s.g.hit; t.tot += s.g.tot; }
    (by[r.sample + "|" + r.model] ||= []).push(r); });
  const multi = Object.values(by).filter(a => a.length > 1);
  t.shapeSame = multi.filter(a => new Set(a.map(r => shape(r.blocks))).size === 1).length;
  t.stepsSame = multi.filter(a => new Set(a.map(r => sig(r.blocks))).size === 1).length;
  t.multi = multi.length; return t;
}
const pct = (a, b) => b ? Math.round(100 * a / b) + "%" : "-";

/* ---------- Shapes tab: template and instance for each step ---------- */
const SHAPES = [
  {id: "request", name: "Request", note: "Free text. The input of the flow.", tpl: "request: <free text, one change>", pick: r => ({request: r.request || labelOf(r.sample)?.request})},
  {id: "spec", name: "Spec", note: "Stage 1 output: change type, target and EARS lines with IDs.", tpl: `summary: <one sentence>
change_type: new_feature | extend | change_behaviour | bug_fix | refactor | chore | decision
target: <catalog ID> | new
new_name: <only when target is new>
confidence: <0 to 1>
status: ready | needs_answers
actors: [<actor>]
entities: [<entity>]
requirements:              # 2 to 8 EARS lines
  - id: R<n>
    pattern: event | state | unwanted | optional | ubiquitous | complex
    subject: <part before "shall">
    text: "When <trigger>, the <subject> shall <response>."
    source: request | inferred
open_questions: [<question>]   # 3 maximum`, pick: r => r.spec},
  {id: "scope", name: "Scope", note: "Level 1: the systems that the request touches, and the links between them.", tpl: `scope:
  change_type: <copied from the spec>
  systems:
    - {id: <system ID>, role: owner | integration, change: new | extend | change | none}
  links:                     # one for each call to another system
    - {from: <system ID>, to: <system ID>, uses: <feature ID>}`, pick: r => r.blocks && {scope: r.blocks.scope}},
  {id: "provider", name: "Provider", note: "One provider for each needed feature that two or more systems give. Rules in order: forced_by, in_use, preference.", tpl: `choose:
  - feature: <feature ID>
    providers: [<system ID>, <system ID>]
    pick: <system ID>
    rule: forced_by | in_use | preference
    reason: <one sentence>`, pick: r => r.blocks && {choose: r.blocks.choose}},
  {id: "features", name: "Features", note: "Level 2: the features of each system, with the EARS lines that each feature covers.", tpl: `features:
  - system: <system ID>
    id: <kebab-case: verb-noun>
    status: new | changed | reused
    lines: [R<n>]            # [] for a reused feature`, pick: r => r.blocks && {features: r.blocks.features}},
  {id: "steps", name: "Steps", note: "Level 3: the primitive steps of each new or changed feature.", tpl: `compose:
  - feature: <new or changed feature ID>
    steps:
      - op: check | validate | add | remove | move | transform | read | publish | on | call | draft
        arg: <rule | element, set | filter | EventName | system.feature>
        lines: [R<n>]`, pick: r => r.blocks && stepsText(r.blocks)},
  {id: "drafts", name: "Drafts", note: "Side effects: draft primitives and missing systems, for a human to approve. Open questions.", tpl: `drafts:
  primitives:
    - {name: <name>, does: <one sentence>, needed_by: <feature ID>}
  systems:
    - {need: <feature>, reason: <one sentence>}
open_questions: [<question>]   # 3 maximum`, pick: r => r.blocks && {drafts: r.blocks.drafts, open_questions: r.blocks.open_questions}},
  {id: "catalogs", name: "Catalogs", note: "The inputs of stage 2. Edit them on the Flow tab.", tpl: null, pick: null},
];
const stepsText = b => "compose:\n" + b.compose.map(c => `  ${c.feature}:\n` + c.steps.map(x => `    - ${x.op}: ${x.arg}${x.lines.length ? "   # " + x.lines.join(", ") : ""}`).join("\n")).join("\n");
function allRuns() { return [...S.data.baseline.map(r => ({...r, sample: r.id, batch: "v0", id: `v0.${r.id}.${r.model}.${r.n}`})), ...S.runs]; }
function renderShapes() {
  const sh = SHAPES.find(x => x.id === S.sub) || SHAPES[0];
  $("#subtabs").innerHTML = SHAPES.map(x => `<button role="tab" data-t="shapes-${x.id}" aria-selected="${x.id === sh.id}">${x.name}</button>`).join("");
  const runs = allRuns().filter(r => r.batch === S.sel.batch && r.sample === S.sel.sample);
  const bOpts = [{id: "v0", name: "v0 · repository runs"}, ...S.batches].map(b => `<option value="${esc(b.id)}" ${b.id === S.sel.batch ? "selected" : ""}>${esc(b.name)}</option>`).join("");
  const ids = [...new Set(allRuns().filter(r => r.batch === S.sel.batch).map(r => r.sample))];
  const sOpts = ids.map(i => `<option ${i === S.sel.sample ? "selected" : ""}>${esc(i)}</option>`).join("");
  const r = runs.find(x => x.model === "sonnet") || runs[0];
  let body;
  if (sh.id === "catalogs") {
    body = `<div class="card"><h2>System catalog</h2><p>Systems with tier, entities, events, features and the provider fields.</p>${cb("systems.yaml", "YAML", S.cfg.systems)}</div>
      <div class="card"><h2>Primitive catalog</h2><p>The fixed list of steps. A step outside the list becomes a draft.</p>${cb("primitives.yaml", "YAML", S.cfg.primitives)}</div>`;
  } else {
    const inst = r ? sh.pick(r) : null;
    body = `<div class="card"><h2>Template</h2><p>${esc(sh.note)}</p>${cb(sh.id + ".template.yaml", "YAML", sh.tpl)}</div>
      <div class="card"><h2>Instance</h2><div class="pick"><label>Batch <select id="selBatch">${bOpts}</select></label><label>Sample <select id="selSample">${sOpts}</select></label></div>
      ${inst ? cb(`${r.sample}.${r.model}.${sh.id}.yaml`, "YAML", typeof inst === "string" ? inst : yml(inst)) : `<p class="src">No output for this sample in this batch.</p>`}</div>`;
  }
  $("#shapeBody").innerHTML = body; fitAll();
}
document.addEventListener("change", e => {
  if (e.target.id === "selBatch") { S.sel.batch = e.target.value; const ids = allRuns().filter(r => r.batch === S.sel.batch).map(r => r.sample); if (!ids.includes(S.sel.sample)) S.sel.sample = ids[0]; renderShapes(); }
  if (e.target.id === "selSample") { S.sel.sample = e.target.value; renderShapes(); }
});
$("#subtabs").addEventListener("click", e => { const b = e.target.closest("button"); if (b) location.hash = b.dataset.t; });

/* ---------- Flow tab: steps and editable instructions ---------- */
const FLOW = [
  {n: 1, name: "Request to spec", by: "Model", in: "Request, context pack", out: "Spec", edit: [["stage1_prompt", "Instructions", "stage1/prompt.md"], ["stage1_context", "Context pack", "stage1/notes-app.md"]]},
  {n: 2, name: "Spec to blocks", by: "Model", in: "Request, spec, catalogs", out: "Scope, provider, features, steps, drafts", edit: [["stage2_prompt", "Instructions", "stage2/prompt.md"], ["systems", "System catalog", "catalog/systems.yaml"], ["primitives", "Primitive catalog", "catalog/primitives.yaml"]]},
  {n: 3, name: "Code checks", by: "Code", in: "Spec, blocks, system catalog", out: "Failed checks", list: ["The output obeys the blocks schema.", "Each system, changed feature, reused feature and call is in the catalog.", "Each EARS line goes to a new or changed feature.", "Each new or changed feature has steps. A reused feature has none.", "Each call has a link, and each link has a call.", "Each on step has an event that a step or a catalog system publishes.", "Each provider choice obeys the rules. Code calculates in_use and preference again."]},
  {n: 4, name: "Gold tests", by: "Code", in: "Blocks, hand labels", out: "Pass or fail for each test, step recall", list: ["Systems: the labelled systems, with an accepted change, and no other system.", "Links: the labelled links, plus only accepted links.", "Provider: the labelled pick for each choice.", "Changed: one of the expected changed features, and no other.", "Reused: the labelled reused features.", "New count: the number of new features is in the labelled range.", "Step recall: the labelled steps that the output has. A gold step can accept alternatives (move|transform)."]},
];
function renderFlow() {
  $("#flowBody").innerHTML = `<div class="fl">${FLOW.map(f => `<details ${f.n <= 2 ? "open" : ""}><summary><span class="id">${f.n}</span><span class="tt"><b>${esc(f.name)}</b><small>${esc(f.by)} · ${esc(f.in)} → ${esc(f.out)}</small></span>${f.edit && f.edit.some(([k]) => S.cfg[k] !== S.repoCfg[k]) ? chip("warn", "edited") : ""}</summary><div class="body">
    ${f.edit ? f.edit.map(([k, label, file]) => `<div class="ed"><div class="edh"><span class="lbl">${esc(label)} · <code>${esc(file)}</code></span>${S.cfg[k] !== S.repoCfg[k] ? chip("warn", "edited") : chip("ok", "as in repository")}<button class="btn sm" data-reset="${k}">Reset</button></div><textarea id="ed_${k}" spellcheck="false" rows="12">${esc(S.cfg[k])}</textarea></div>`).join("") : `<ul>${f.list.map(x => `<li>${esc(x)}</li>`).join("")}</ul>`}
  </div></details>`).join("")}</div>`;
  $("#saveState").textContent = S.db ? "Edits save for all your devices." : "Edits stay in this view: the database is not available.";
}
let saveT;
document.addEventListener("input", e => { const k = e.target.id?.startsWith("ed_") && e.target.id.slice(3); if (!k) return; S.cfg[k] = e.target.value; clearTimeout(saveT); saveT = setTimeout(saveCfg, 800); });
document.addEventListener("click", e => { const k = e.target.dataset?.reset; if (!k) return; S.cfg[k] = S.repoCfg[k]; renderFlow(); saveCfg(); });
async function saveCfg() { if (!S.db) return; try { await S.db.doc("configs/current").set({...S.cfg, at: Date.now()}); $("#saveState").textContent = "Saved."; } catch (e) { $("#saveState").textContent = "Not saved: " + (e.message || e.code); } }

/* ---------- model calls ---------- */
const hash = s => { let h = 5381; for (let i = 0; i < s.length; i++) h = (h * 33 ^ s.charCodeAt(i)) >>> 0; return h.toString(36); };
const parseJSON = t => { const a = t.indexOf("{"), b = t.lastIndexOf("}"); return JSON.parse(t.slice(a, b + 1)); };
async function ask(system, schema, input, tier, signal) {
  const base = `${system}\n\nAnswer with one JSON object only, that matches this JSON schema. No prose and no code fence.\nSCHEMA:\n${JSON.stringify(schema)}\n\n${input}`;
  let msgs = [{role: "user", content: base}], last = "";
  for (let i = 0; i < 2; i++) {
    const res = await S.sample(msgs, {modelTier: tier, signal, cache: false});
    last = res.text; let v, err;
    try { v = parseJSON(res.text); err = validate(v, schema); } catch (e) { err = ["not JSON: " + e.message]; }
    if (!err.length) return {value: v, model: res.modelApplied || tier, tries: i + 1};
    msgs = [...msgs, {role: "assistant", content: res.text}, {role: "user", content: "The JSON does not match the schema: " + err.slice(0, 5).join("; ") + ". Send the corrected JSON object only."}];
  }
  throw {code: "schema", message: "no valid JSON after 2 tries", text: last};
}
async function runOne(job, cfg, tier, signal) {
  const request = job.request;
  const spec = (await ask(cfg.stage1_prompt, S.data.schemas.spec, `CONTEXT:\n${cfg.stage1_context}\nREQUEST:\n${request}`, tier, signal));
  const blocks = await ask(cfg.stage2_prompt, S.data.schemas.blocks, `REQUEST:\n${request}\nSPEC:\n${JSON.stringify(spec.value, null, 2)}\nSYSTEM CATALOG:\n${cfg.systems}\nPRIMITIVE CATALOG:\n${cfg.primitives}`, tier, signal);
  return {spec: spec.value, blocks: blocks.value, modelApplied: blocks.model, tries: spec.tries + blocks.tries};
}

/* ---------- Runs tab ---------- */
function renderRunForm() {
  $("#samplePick").innerHTML = S.data.samples.map(s => `<label class="ck"><input type="checkbox" value="${esc(s.id)}" ${["P1", "M1", "N6"].includes(s.id) ? "checked" : ""}> <b>${esc(s.id)}</b> <span>${esc(s.request.split("\n")[0])}</span></label>`).join("");
  $("#runState").textContent = S.sample ? "" : "Runs need the model and the database. Open this page in Claude to run.";
  $("#runBtn").disabled = !S.sample;
}
$("#allBtn").addEventListener("click", () => { const c = [...document.querySelectorAll("#samplePick input")]; const on = c.some(x => !x.checked); c.forEach(x => x.checked = on); });
$("#runBtn").addEventListener("click", startBatch);
$("#stopBtn").addEventListener("click", () => { S.stop = true; S.ac?.abort(); });
async function startBatch() {
  if (S.busy || !S.sample) return;
  const ids = [...document.querySelectorAll("#samplePick input:checked")].map(x => x.value);
  const own = $("#ownReq").value.trim();
  const jobs0 = ids.map(i => ({sample: i, request: labelOf(i).request}));
  if (own) jobs0.push({sample: "X" + hash(own).slice(0, 4), request: own});
  if (!jobs0.length) { $("#runState").textContent = "Select a sample or write a request."; return; }
  const reps = +$("#reps").value, tier = $("#tier").value;
  const cfg = {...S.cfg}; const cid = hash(KEYS.map(k => cfg[k]).join("\u0000"));
  const name = $("#bname").value.trim() || `Run ${new Date().toLocaleString([], {month: "short", day: "numeric", hour: "2-digit", minute: "2-digit"})}`;
  const batch = {id: "b" + Date.now().toString(36), name, at: Date.now(), tier, reps, config: cid, edited: KEYS.filter(k => cfg[k] !== S.repoCfg[k])};
  S.busy = true; S.stop = false; S.ac = new AbortController(); $("#runBtn").disabled = true; $("#stopBtn").hidden = false;
  S.configs[cid] = cfg;
  if (S.db) { try { await S.db.doc("configs/" + cid).set(cfg); await S.db.doc("batches/" + batch.id).set(batch); } catch (e) {} }
  S.batches.unshift(batch); S.openBatch = batch.id;
  const jobs = jobs0.flatMap(j => Array.from({length: reps}, (_, n) => ({...j, n})));
  let done = 0; const prog = () => $("#runState").textContent = `${done} of ${jobs.length} runs done${S.stop ? " · stopped" : ""}`; prog(); renderRuns();
  const worker = async () => {
    while (jobs.length && !S.stop) {
      const j = jobs.shift();
      const r = {id: `${batch.id}.${j.sample}.${j.n}`, batch: batch.id, sample: j.sample, n: j.n, model: tier, request: j.request, config: cid, at: Date.now()};
      try { Object.assign(r, await runOne(j, cfg, tier, S.ac.signal)); }
      catch (e) { r.error = (e.code ? e.code + ": " : "") + (e.message || String(e)); if (e.code === "rate_limited" || e.code === "not_granted") S.stop = true; }
      S.runs.push(r); done++; prog(); renderRuns();
      if (S.db) { try { const {_score, ...doc} = r; await S.db.doc("runs/" + r.id).set(doc); } catch (e) { r.error = (r.error ? r.error + "; " : "") + "not saved: " + (e.message || e.code); } }
    }
  };
  await Promise.all([worker(), worker(), worker()]);
  S.busy = false; $("#runBtn").disabled = false; $("#stopBtn").hidden = true; prog(); renderRuns();
}

const ord = id => { const i = S.data.samples.findIndex(s => s.id === id); return i < 0 ? 999 : i; };
const TESTS = ["systems", "links", "provider", "changed", "reused", "new"];
function renderRuns() {
  const all = allRuns();
  const bl = [{id: "v0", name: "v0 · repository runs", at: 0, tier: "claude -p: opus 1, sonnet 3", edited: []}, ...S.batches];
  const rows = bl.map(b => { const rs = all.filter(r => r.batch === b.id); const t = batchStats(rs);
    return [`<button class="lnk" data-open="${esc(b.id)}">${esc(b.name)}</button>`, esc(b.tier), `<span class="num">${t.runs}${t.err ? " (" + t.err + " failed)" : ""}</span>`, `<span class="num">${pct(t.chk, t.ok)}</span>`, `<span class="num">${pct(t.all, t.gN)}</span>`, `<span class="num">${pct(t.hit, t.tot)}</span>`, `<span class="num">${t.multi ? t.shapeSame + "/" + t.multi : "-"}</span>`, b.edited.length ? chip("warn", b.edited.length + " edited") : chip("ok", "repository")]; });
  $("#batchTable").innerHTML = table(["Batch", "Model", "Runs", "Checks pass", "All gold", "Step recall", "Same levels", "Config"], rows);
  const b = bl.find(x => x.id === S.openBatch) || bl[0];
  const rs = all.filter(r => r.batch === b.id).sort((x, y) => ord(x.sample) - ord(y.sample) || String(x.model).localeCompare(y.model) || x.n - y.n);
  $("#batchHead").textContent = `${b.name} · ${rs.length} runs`;
  $("#runList").innerHTML = rs.map(runItem).join("") || `<p class="src">No runs yet.</p>`;
  fitAll();
}
document.addEventListener("click", e => { const o = e.target.dataset?.open; if (o) { S.openBatch = o; renderRuns(); $("#batchHead").scrollIntoView({behavior: "smooth", block: "start"}); } });
function runItem(r) {
  const s = scoreRun(r);
  if (s.error) return `<details><summary><span class="id">${esc(r.sample)}</span><span class="tt"><b>${esc(r.model)} · run ${r.n + 1}</b><small>${esc(s.error)}</small></span>${chip("bad", "error")}</summary><div class="body"><p>${esc(r.request)}</p></div></details>`;
  const miss = s.g ? TESTS.filter(k => !s.g.tests[k]) : null;
  const gchip = !s.g ? chip("info", "no labels") : miss.length ? chip("warn", miss.length + " gold miss") : chip("ok", "gold pass");
  const cchip = s.fails.length ? chip("bad", s.fails.length + " check fail") : chip("ok", "checks pass");
  const b = r.blocks, sp = r.spec;
  const feats = b.features.map(f => [esc(f.system), `<code>${esc(f.id)}</code>`, chip(f.status === "new" ? "ok" : f.status === "changed" ? "info" : "warn", f.status), esc(f.lines.join(", ") || "-")]);
  const steps = stepsText(b);
  const scope = `systems:\n${b.scope.systems.map(x => `  - ${x.id}: ${x.role}, ${x.change}`).join("\n")}\nlinks:\n${b.scope.links.map(l => `  - ${l.from} -> ${l.to}.${l.uses}`).join("\n") || "  []"}${b.choose.length ? "\nchoose:\n" + b.choose.map(c => `  - ${c.feature}: ${c.pick}   # ${c.rule}: ${c.reason}`).join("\n") : ""}`;
  return `<details><summary><span class="id">${esc(r.sample)}</span><span class="tt"><b>${esc(r.model)} · run ${(r.n ?? 0) + 1} · ${esc(sp.change_type)} → ${esc(sp.target)}</b><small>${esc((r.request || labelOf(r.sample)?.request || "").split("\n")[0])}</small></span><span class="chips">${cchip}${gchip}</span></summary><div class="body">
    <div><div class="lbl">Request</div><p class="pre">${esc(r.request || labelOf(r.sample)?.request)}</p></div>
    <div><div class="lbl">Spec · ${sp.requirements.length} EARS lines</div>${table(["ID", "Line"], sp.requirements.map(q => [`<code>${esc(q.id)}</code>`, esc(q.text)]))}</div>
    <div><div class="lbl">Scope and provider</div>${cb("scope.yaml", "YAML", scope)}</div>
    <div><div class="lbl">Features</div>${table(["System", "Feature", "Status", "Lines"], feats)}</div>
    <div><div class="lbl">Steps</div>${cb("compose.yaml", "YAML", steps)}</div>
    ${b.drafts.primitives.length || b.drafts.systems.length ? `<div><div class="lbl">Drafts</div>${cb("drafts.yaml", "YAML", yml(b.drafts))}</div>` : ""}
    ${b.open_questions.length ? `<div><div class="lbl">Open questions</div><ul>${b.open_questions.map(q => `<li>${esc(q)}</li>`).join("")}</ul></div>` : ""}
    <div><div class="lbl">Checks</div>${s.fails.length ? `<ul>${s.fails.map(f => `<li>${esc(f)}</li>`).join("")}</ul>` : "<p>All checks pass.</p>"}</div>
    ${s.g ? `<div><div class="lbl">Gold tests · steps ${s.g.hit} of ${s.g.tot} found, ${s.g.nOps} given</div><p>${TESTS.map(k => chip(s.g.tests[k] ? "ok" : "bad", k)).join(" ")}</p></div>` : ""}
    <details class="raw"><summary>Full JSON output</summary>${cb(r.id + ".json", "JSON", JSON.stringify({spec: sp, blocks: b}, null, 2))}</details>
  </div></details>`;
}

/* ---------- start ---------- */
(async () => {
  try { S.data = await (await fetch("data.json")).json(); } catch (e) { $("#boot").textContent = "The data file did not load."; return; }
  S.repoCfg = {...S.data.config}; S.cfg = {...S.data.config}; S.configs = {};
  $("#boot").hidden = true; show(); renderFlow(); renderRunForm(); renderRuns();
  const claude = window.claude;
  if (!claude?.use) return;
  const [db, sample] = await Promise.all([claude.use("db").catch(() => null), claude.use("sample").catch(() => null)]);
  S.db = db; S.sample = sample; renderRunForm(); renderFlow();
  if (!db) return;
  try {
    const cur = await db.doc("configs/current").get();
    if (cur.exists) { const d = cur.data(); KEYS.forEach(k => { if (typeof d[k] === "string") S.cfg[k] = d[k]; }); }
    const bs = await db.collection("batches").orderBy("at", "desc").limit(50).get();
    S.batches = bs.docs.map(d => d.data());
    const ids = new Set(S.batches.map(b => b.config));
    for (const id of ids) { const c = await db.doc("configs/" + id).get(); if (c.exists) S.configs[id] = c.data(); }
    const rs = await db.collection("runs").limit(1000).get();
    S.runs = rs.docs.map(d => ({...d.data()}));
  } catch (e) { $("#saveState").textContent = "The database did not answer: " + (e.message || e.code); }
  show(); renderFlow(); renderRuns();
})();
}
