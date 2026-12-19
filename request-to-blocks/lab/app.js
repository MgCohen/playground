{
/* Request to blocks lab. Data: data.json (repository config, schemas, samples, labels, v0 and v1 runs).
   Runs and edited config: db (configs/current, configs/<hash>, batches/<id>, runs/<id>). Model: sample. */
const $ = s => document.querySelector(s);
const esc = v => String(v ?? "").replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;").replace(/"/g, "&quot;").replace(/'/g, "&#39;");
const S = {data: null, cfg: null, repoCfg: null, configs: {}, db: null, sample: null, batches: [], runs: [], sel: {sample: "P1", batch: "v2"}, busy: false, stop: false, openBatch: "v2"};
const KEYS = ["clarify_prompt", "stage1_prompt", "stage1_context", "stage2_prompt", "systems", "primitives"];
const BASE = [{id: "v2", name: "v2 · repository runs, facts and open points", tier: "claude -p: opus 1, sonnet 3", edited: []}, {id: "v1", name: "v1 · repository runs, default answers", tier: "claude -p: opus 1, sonnet 3", edited: []}, {id: "v0", name: "v0 · repository runs, no questions", tier: "claude -p: opus 1, sonnet 3", edited: []}];

/* ---------- code colors and fit (from the house style) ---------- */
const color = text => text.split("\n").map(line => {
  const m = line.match(/#.*$/); const ci = m && !/["']/.test(line.slice(m.index)) ? m.index : -1;
  const code = ci >= 0 ? line.slice(0, ci) : line; const cm = ci >= 0 ? line.slice(ci) : "";
  return code.replace(/("[^"]*"|'[^']*')|(\b\d+(?:\.\d+)?\b)|(\b[A-Za-z_][\w-]*\b)|([^"'\w]+)/g, (x, s, n, w, o) =>
    s ? `<span class="s">${esc(s)}</span>` : n ? `<span class="n">${n}</span>` : w ? (/^[A-Z]/.test(w) ? `<span class="t">${w}</span>` : esc(w)) : esc(o)) +
    (cm ? `<span class="c">${esc(cm)}</span>` : "");
}).join("\n");
const cb = (name, lang, text) => `<div class="cb"><div class="bar-top"><span>${esc(name)}</span><span>${esc(lang)}</span></div><div class="scroll"><pre>${color(text)}</pre></div></div>`;
const fitCode = s => { const p = s.firstElementChild; p.style.zoom = 1; if (!s.clientWidth) return; const k = s.clientWidth / p.scrollWidth; if (k < 1) p.style.zoom = Math.max(k, 0.5); };
const fitTable = w => { const t = w.firstElementChild; w.classList.remove("stacked"); t.style.zoom = 1; if (!w.clientWidth) return; t.style.width = "max-content"; const need = t.offsetWidth; t.style.width = ""; const k = w.clientWidth / need; if (k >= 1) return; if (k < 0.7) w.classList.add("stacked"); else t.style.zoom = k; };
const fitAll = () => { document.querySelectorAll(".tw").forEach(w => { const h = [...w.querySelectorAll("thead th")].map(th => th.textContent); w.querySelectorAll("tbody tr").forEach(r => [...r.children].forEach((td, i) => td.dataset.l = h[i] || "")); fitTable(w); }); document.querySelectorAll(".cb .scroll").forEach(fitCode); };
addEventListener("resize", fitAll);
document.addEventListener("toggle", fitAll, true);
const yml = v => jsyaml.dump(v, {lineWidth: 140, noRefs: true});
const table = (head, rows) => `<div class="tw"><table><thead><tr>${head.map(h => `<th>${esc(h)}</th>`).join("")}</tr></thead><tbody>${rows.map(r => `<tr>${r.map(c => `<td>${c}</td>`).join("")}</tr>`).join("")}</tbody></table></div>`;
const chip = (cls, t) => `<span class="chip ${cls}">${esc(t)}</span>`;

/* ---------- Mermaid: draw each pre.mermaid in a visible tab, then wire clicks on nodes ---------- */
let mmReady = false;
if (window.mermaid) mermaid.initialize({startOnLoad: false}); /* no auto run: a diagram in a hidden tab draws at 16 px */
async function drawMermaid(root) {
  if (!window.mermaid) return;
  if (!mmReady) { const r = document.documentElement.dataset.theme; const dark = r === "dark" || (!r && matchMedia("(prefers-color-scheme: dark)").matches); mermaid.initialize({startOnLoad: false, theme: dark ? "dark" : "neutral", flowchart: {useMaxWidth: true}, securityLevel: "strict"}); mmReady = true; }
  const els = [...root.querySelectorAll("pre.mermaid:not([data-processed])")];
  if (els.length) { try { await mermaid.run({nodes: els}); } catch (e) {} }
  root.querySelectorAll("[data-go] svg g.node").forEach(g => { const id = (g.id.match(/flowchart-(\w+)-/) || [])[1]; const go = g.closest("[data-go]").dataset.go.split(",").find(x => x.startsWith(id + ":")); if (!go) return; g.style.cursor = "pointer"; g.onclick = () => openStep(go.split(":")[1]); });
}

/* ---------- tabs: #shapes, #shapes-<sub>, #flow, #runs ---------- */
const show = () => {
  const h = location.hash.slice(1) || "shapes"; let top = h.split("-")[0]; if (!["shapes", "flow", "runs"].includes(top)) top = "shapes";
  document.querySelectorAll("section.tab").forEach(s => s.hidden = s.dataset.p !== top);
  document.querySelectorAll("#tabs button").forEach(b => b.setAttribute("aria-selected", b.dataset.t === top ? "true" : "false"));
  if (top === "shapes") { S.sub = SHAPES.find(x => "shapes-" + x.id === h)?.id || SHAPES[0].id; renderShapes(); }
  if (top === "flow") drawMermaid($("#flowGraph"));
  fitAll();
};
$("#tabs").addEventListener("click", e => { const b = e.target.closest("button"); if (b) location.hash = b.dataset.t; });
addEventListener("hashchange", show);

/* ---------- small JSON schema check (the parts that the schemas use) ---------- */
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
function checks(spec, b, CAT, schema) {
  const f = []; const ve = validate(b, schema); if (ve.length) return ["schema: " + ve[0]];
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
  const nNew = b.features.filter(x => x.status === "new").length;
  const ops = b.compose.flatMap(c => c.steps.map(s => s.op));
  return {tests: {systems: okSys, links: okLinks, provider: okChoose, changed: okChanged, reused: lab.reused.every(r => reused.includes(r)), new: lab.new_count[0] <= nNew && nNew <= lab.new_count[1]}, hit: matchOps(lab.ops, ops), tot: lab.ops.length, nOps: ops.length};
}
const shape = b => JSON.stringify([b.scope.systems.map(s => s.id + ":" + s.change).sort(), b.features.filter(x => x.status !== "new").map(x => x.id).sort(), b.features.filter(x => x.status === "new").length]);
const labelOf = id => S.data.samples.find(s => s.id === id);
const schemaFor = r => r.clarify ? S.data.schemas.blocks : S.data.schemas.blocks_v0;

function scoreRun(r) {
  if (r._score) return r._score;
  if (r.waiting) return {waiting: true};
  if (!r.blocks || !r.spec) return r._score = {error: r.error || "no output"};
  const cfg = r.config ? (S.configs[r.config] || S.repoCfg) : S.repoCfg;
  const fails = checks(r.spec, r.blocks, catOf(cfg), schemaFor(r)).filter(x => !x.startsWith("draft"));
  const lab = labelOf(r.sample);
  return r._score = {fails, g: lab ? gold(lab, r.blocks) : null};
}
function batchStats(runs) {
  const t = {runs: runs.length, err: 0, wait: 0, chk: 0, gN: 0, all: 0, hit: 0, tot: 0, ok: 0}; const by = {};
  runs.forEach(r => { const s = scoreRun(r); if (s.waiting) { t.wait++; return; } if (s.error) { t.err++; return; } t.ok++; t.chk += !s.fails.length;
    if (s.g) { t.gN++; t.all += Object.values(s.g.tests).every(Boolean); t.hit += s.g.hit; t.tot += s.g.tot; }
    (by[r.sample + "|" + r.model] ||= []).push(r); });
  const multi = Object.values(by).filter(a => a.length > 1);
  t.shapeSame = multi.filter(a => new Set(a.map(r => shape(r.blocks))).size === 1).length; t.multi = multi.length; return t;
}
const pct = (a, b) => b ? Math.round(100 * a / b) + "%" : "-";
function allRuns() { return [...S.data.baseline.map(r => ({...r, sample: r.id, id: `${r.batch}.${r.id}.${r.model}.${r.n}`})), ...S.runs]; }

/* ---------- trees: a template tree from a JSON schema, an instance tree from a value ---------- */
const norm = p => p.replace(/\[\d+\]/g, "[]");
function schemaNode(s, key, path, req) {
  const n = {key, path, note: s.description || "", req};
  if (s.enum) { n.type = "one of"; n.vals = s.enum; return n; }
  if (s.type === "object") { n.type = "object"; n.kids = Object.entries(s.properties || {}).map(([k, v]) => schemaNode(v, k, `${path}.${k}`, (s.required || []).includes(k))); return n; }
  if (s.type === "array") { n.type = "list" + (s.maxItems ? `, ${s.maxItems} max` : ""); const it = s.items || {}; n.kids = it.type === "object" ? schemaNode(it, "each item", `${path}[]`).kids : [schemaNode(it, "each item", `${path}[]`)]; return n; }
  n.type = s.type + (s.pattern ? ` ${s.pattern}` : ""); return n;
}
function valueNode(v, key, path) {
  if (Array.isArray(v)) return {key, path, type: `${v.length} items`, kids: v.map((x, i) => valueNode(x, labelFor(x, i), `${path}[${i}]`))};
  if (v && typeof v === "object") return {key, path, type: "", kids: Object.entries(v).map(([k, x]) => valueNode(x, k, `${path}.${k}`))};
  return {key, path, val: v};
}
const labelFor = (x, i) => x && typeof x === "object" && !Array.isArray(x) ? (x.id || x.feature || x.name || (x.op ? `${x.op}: ${x.arg}` : null) || String(i + 1)) : String(i + 1);
function treeHTML(n, depth = 0, open = 2) {
  const kids = n.kids || []; const has = kids.length > 0;
  const right = n.vals ? n.vals.map(v => `<i class="v">${esc(v)}</i>`).join("") : n.val !== undefined ? `<span class="val">${esc(n.val)}</span>` : n.type ? `<span class="ty">${esc(n.type)}</span>` : "";
  return `<li data-p="${esc(norm(n.path))}" data-note="${esc(n.note || "")}"${has && depth >= open ? ' class="shut"' : ""}><div class="tr">${has ? '<button class="tg" aria-label="Fold or open"></button>' : '<span class="tg none"></span>'}<button class="k">${esc(n.key)}${n.req ? "" : n.req === false ? '<em>optional</em>' : ""}</button>${right}</div>${has ? `<ul>${kids.map(k => treeHTML(k, depth + 1, open)).join("")}</ul>` : ""}</li>`;
}
const tree = (n, open) => `<div class="jt"><ul>${treeHTML(n, 0, open)}</ul><div class="jn"><span class="hint">Select a name to see its note and the matching parts.</span></div></div>`;
document.addEventListener("click", e => {
  const tg = e.target.closest(".jt .tg:not(.none)"); if (tg) { tg.closest("li").classList.toggle("shut"); return; }
  const k = e.target.closest(".jt .k"); if (!k) return;
  const li = k.closest("li"); const p = li.dataset.p; const card = k.closest(".pair") || document;
  card.querySelectorAll(".jt li.hit").forEach(x => x.classList.remove("hit"));
  card.querySelectorAll(`.jt li[data-p="${CSS.escape(p)}"]`).forEach(x => { x.classList.add("hit"); let q = x.parentElement.closest("li"); while (q) { q.classList.remove("shut"); q = q.parentElement.closest("li"); } });
  const note = li.dataset.note || card.querySelector(`.jt li[data-p="${CSS.escape(p)}"][data-note]:not([data-note=""])`)?.dataset.note || "No note.";
  const bar = k.closest(".jt").querySelector(".jn"); bar.textContent = ""; const b = document.createElement("b"); b.textContent = p.replace(/^\$\.?/, "") || "root"; bar.append(b, " " + note);
});

/* ---------- Shapes tab ---------- */
const sub = (sch, key) => key.split(".").reduce((s, k) => s.properties[k], sch);
const SHAPES = [
  {id: "levels", name: "Levels"},
  {id: "request", name: "Request", note: "Free text: one change. The input of the flow.", tpl: () => ({key: "request", path: "$.request", type: "string", note: "Free text, or an issue with a title and a body"}), inst: r => valueNode(r.request || labelOf(r.sample)?.request, "request", "$.request")},
  {id: "questions", name: "Questions", note: "The clarify step reads the request and the facts, and asks only about the gaps that change the spec. Each question gets your answer, or stays open: then the spec and the blocks support each option.", tpl: () => { const n = schemaNode(S.data.schemas.clarify, "clarify", "$"); n.kids.unshift({key: "facts", path: "$.facts", type: "string", note: "Input: what the user already said. A sample fixture holds them for evals"}); n.kids.push({key: "answers", path: "$.answers", type: "object", note: "Added by the flow for each question: by you with an answer, or by open (no answer, support each option)", kids: [{key: "Q<n>", path: "$.answers.Q", type: "by: you | open, answer"}]}); return n; }, inst: r => r.clarify ? valueNode(r.clarify, "clarify", "$") : null},
  {id: "spec", name: "Spec", note: "Stage 1: change type, target and EARS lines. No open questions: the questions step closed them.", tpl: () => schemaNode(S.data.schemas.spec, "spec", "$"), inst: r => r.spec && valueNode(r.spec, "spec", "$")},
  {id: "scope", name: "Scope", level: 1, note: "Level 1: which systems the request touches, and the links between them.", tpl: () => schemaNode(sub(S.data.schemas.blocks, "scope"), "scope", "$.scope"), inst: r => r.blocks && valueNode(r.blocks.scope, "scope", "$.scope")},
  {id: "provider", name: "Provider", level: 1, note: "Level 1: one provider for each needed feature that two or more systems give.", tpl: () => schemaNode(sub(S.data.schemas.blocks, "choose"), "choose", "$.choose"), inst: r => r.blocks && valueNode(r.blocks.choose, "choose", "$.choose")},
  {id: "features", name: "Features", level: 2, note: "Level 2: what each system does for this request: new, changed or reused features.", tpl: () => schemaNode(sub(S.data.schemas.blocks, "features"), "features", "$.features"), inst: r => r.blocks && valueNode(r.blocks.features, "features", "$.features")},
  {id: "steps", name: "Steps", level: 3, note: "Level 3: how each new or changed feature works, as primitive steps.", tpl: () => schemaNode(sub(S.data.schemas.blocks, "compose"), "compose", "$.compose"), inst: r => r.blocks && valueNode(r.blocks.compose, "compose", "$.compose")},
  {id: "drafts", name: "Drafts", note: "Side effects: a draft primitive or a missing system, for a human to approve.", tpl: () => schemaNode(sub(S.data.schemas.blocks, "drafts"), "drafts", "$.drafts"), inst: r => r.blocks && valueNode(r.blocks.drafts, "drafts", "$.drafts")},
  {id: "catalogs", name: "Catalogs"},
];
const strip = n => { if (!n) return n; const o = {...n}; delete o.path; return o; };
const asPlain = n => n.kids ? Object.fromEntries(n.kids.map(k => [k.key, asPlain(k)])) : n.vals ? n.vals.join(" | ") : n.val !== undefined ? n.val : n.type;
const CAT_NOTES = {tier: "app, service or infrastructure", in_use: "true: the app uses this system today. The provider rule in_use reads it", entities: "The things that the system owns. A system is a part that owns its entities", events: "Events that the system publishes. An on step can start on them", features: "Behaviours that the system gives. Other systems call them with a link", when_to_use: "When this provider fits", avoid_when: "When this provider does not fit", preference: "Rank between equal providers. Lower wins"};
const catNode = (v, key, path) => { const n = valueNode(v, key, path); const walk = x => { const k = x.path.split(".").pop(); if (CAT_NOTES[k]) x.note = CAT_NOTES[k]; (x.kids || []).forEach(walk); }; walk(n); return n; };

function renderShapes() {
  const sh = SHAPES.find(x => x.id === S.sub) || SHAPES[0];
  $("#subtabs").innerHTML = SHAPES.map(x => `<button role="tab" data-t="shapes-${x.id}" aria-selected="${x.id === sh.id}">${x.name}${x.level ? ` <small>L${x.level}</small>` : ""}</button>`).join("");
  if (sh.id === "levels") { $("#shapeBody").innerHTML = $("#levelsTpl").innerHTML; drawMermaid($("#shapeBody")); fitAll(); return; }
  if (sh.id === "catalogs") {
    let sys = {}, prim = {}; try { sys = jsyaml.load(S.cfg.systems); prim = jsyaml.load(S.cfg.primitives); } catch (e) {}
    $("#shapeBody").innerHTML = `<div class="card pair"><h2>System catalog</h2><p>The ontology of systems: what each system owns, publishes and gives. Edit it on the Flow tab.</p>${tree(catNode(sys.systems || {}, "systems", "$.systems"), 1)}<details class="raw"><summary>Text</summary>${cb("systems.yaml", "YAML", S.cfg.systems)}</details></div>
      <div class="card pair"><h2>Primitive catalog</h2><p>The fixed list of steps. A step outside the list becomes a draft.</p>${tree(valueNode(prim.primitives || {}, "primitives", "$.primitives"), 1)}<details class="raw"><summary>Text</summary>${cb("primitives.yaml", "YAML", S.cfg.primitives)}</details></div>`;
    fitAll(); return;
  }
  const all = allRuns(); const runs = all.filter(r => r.batch === S.sel.batch && r.sample === S.sel.sample && !r.waiting);
  const bOpts = [...BASE, ...S.batches].map(b => `<option value="${esc(b.id)}" ${b.id === S.sel.batch ? "selected" : ""}>${esc(b.name)}</option>`).join("");
  const ids = [...new Set(all.filter(r => r.batch === S.sel.batch).map(r => r.sample))];
  const sOpts = ids.map(i => `<option ${i === S.sel.sample ? "selected" : ""}>${esc(i)}</option>`).join("");
  const r = runs.find(x => x.model === "sonnet") || runs[0];
  const t = sh.tpl(); const inst = r ? sh.inst(r) : null;
  $("#shapeBody").innerHTML = `<div class="pair">
    <div class="card"><h2>Template${sh.level ? ` · level ${sh.level}` : ""}</h2><p>${esc(sh.note)}</p>${tree(t, 3)}<details class="raw"><summary>Text</summary>${cb(sh.id + ".template.yaml", "YAML", yml(asPlain(t)))}</details></div>
    <div class="card"><h2>Instance</h2><div class="pick"><label>Batch <select id="selBatch">${bOpts}</select></label><label>Sample <select id="selSample">${sOpts}</select></label></div>
      ${r ? `<p class="src">${esc(r.model)} · run ${(r.n ?? 0) + 1} · ${esc((r.request || labelOf(r.sample)?.request || "").split("\n")[0])}</p>` : ""}
      ${inst ? tree(inst, 2) + `<details class="raw"><summary>Text</summary>${cb(`${r.sample}.${sh.id}.yaml`, "YAML", yml(asPlain(inst)))}</details>` : `<p class="src">No output of this shape for this sample in this batch.</p>`}</div></div>`;
  fitAll();
}
document.addEventListener("change", e => {
  if (e.target.id === "selBatch") { S.sel.batch = e.target.value; const ids = allRuns().filter(r => r.batch === S.sel.batch).map(r => r.sample); if (!ids.includes(S.sel.sample)) S.sel.sample = ids[0]; renderShapes(); }
  if (e.target.id === "selSample") { S.sel.sample = e.target.value; renderShapes(); }
});
$("#subtabs").addEventListener("click", e => { const b = e.target.closest("button"); if (b) location.hash = b.dataset.t; });

/* ---------- Flow tab: graph, then steps with editable instructions ---------- */
const FLOW = [
  {id: "s1", name: "Clarify", by: "Model", in: "Request, facts, context pack, system catalog", out: "Questions with options, assumptions", edit: [["clarify_prompt", "Instructions", "clarify/prompt.md"]]},
  {id: "s2", name: "Answers", by: "You", in: "Questions with options", out: "An answer, or open, for each question", list: ["The flow never answers a question itself.", "Batch option \"Stop and ask me\": the run waits on the Runs tab. For each question, select an option, write your own answer, or keep it open.", "Batch option \"Keep open\": each question stays open. Evals use this option, with the facts of each sample.", "An open question goes to the spec as one \"Where <option>\" line for each option. The blocks then support each option with a setting."]},
  {id: "s3", name: "Spec", by: "Model", in: "Request, facts, answers, context pack, system catalog", out: "Spec: change type, target, EARS lines", edit: [["stage1_prompt", "Instructions", "stage1/prompt.md"], ["stage1_context", "Context pack", "stage1/notes-app.md"]]},
  {id: "s4", name: "Blocks", by: "Model", in: "Request, spec, both catalogs", out: "Scope, provider, features, steps, drafts", edit: [["stage2_prompt", "Instructions", "stage2/prompt.md"], ["systems", "System catalog", "catalog/systems.yaml"], ["primitives", "Primitive catalog", "catalog/primitives.yaml"]]},
  {id: "s5", name: "Code checks", by: "Code", in: "Spec, blocks, system catalog", out: "Failed checks", list: ["The output obeys the blocks schema.", "Each system, changed feature, reused feature and call is in the catalog.", "Each EARS line goes to a new or changed feature.", "Each new or changed feature has steps. A reused feature has none.", "Each call has a link, and each link has a call.", "Each on step has an event that a step or a catalog system publishes.", "Each provider choice obeys the rules. Code calculates in_use and preference again."]},
  {id: "s6", name: "Gold tests", by: "Code", in: "Blocks, hand labels", out: "Pass or fail for each test, step recall", list: ["Systems: the labelled systems, with an accepted change, and no other system.", "Links: the labelled links, plus only accepted links.", "Provider: the labelled pick for each choice.", "Changed: one of the expected changed features, and no other.", "Reused: the labelled reused features.", "New count: the number of new features is in the labelled range.", "Step recall: the labelled steps that the output has. A gold step can accept alternatives (move|transform)."]},
];
function renderFlow() {
  $("#flowBody").innerHTML = `<div class="fl">${FLOW.map((f, i) => `<details id="step-${f.id}"><summary><span class="id">${i + 1}</span><span class="tt"><b>${esc(f.name)}</b><small>${esc(f.by)} · ${esc(f.in)} → ${esc(f.out)}</small></span>${f.edit && f.edit.some(([k]) => S.cfg[k] !== S.repoCfg[k]) ? chip("warn", "edited") : ""}</summary><div class="body">
    ${f.edit ? f.edit.map(([k, label, file]) => `<div class="ed"><div class="edh"><span class="lbl">${esc(label)} · <code>${esc(file)}</code></span>${S.cfg[k] !== S.repoCfg[k] ? chip("warn", "edited") : chip("ok", "as in repository")}<button class="btn sm" data-reset="${k}">Reset</button></div><textarea id="ed_${k}" spellcheck="false" rows="12">${esc(S.cfg[k])}</textarea></div>`).join("") : `<ul>${f.list.map(x => `<li>${esc(x)}</li>`).join("")}</ul>`}
  </div></details>`).join("")}</div>`;
  $("#saveState").textContent = S.db ? "Edits save for all your devices. Each run keeps a copy of the text that it used." : "Edits stay in this view: the database is not available.";
}
function openStep(id) { const d = document.getElementById("step-" + id); if (!d) return; d.open = true; d.scrollIntoView({behavior: "smooth", block: "start"}); }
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
    if (!err.length) return {value: v, model: res.modelApplied || tier};
    msgs = [...msgs, {role: "assistant", content: res.text}, {role: "user", content: "The JSON does not match the schema: " + err.slice(0, 5).join("; ") + ". Send the corrected JSON object only."}];
  }
  throw {code: "schema", message: "no valid JSON after 2 tries", text: last};
}
const context = cfg => `${cfg.stage1_context}\n## System catalog\n\n${cfg.systems}`;
const ansOf = (c, q) => { const a = c.answers?.[q.id]; return a?.by === "you" ? a.answer : a?.by === "open" ? "OPEN: support each option: " + (q.options || []).join(" | ") : (a?.answer ?? q.default_answer); };
const answersText = c => [...c.questions.map(q => `${q.id} ${q.question} -> ${ansOf(c, q)}`), ...c.assumptions.map(a => `Assumption: ${a}`)].join("\n") || "No questions.";
async function clarify(r, cfg, tier, signal) { r.clarify = (await ask(cfg.clarify_prompt, S.data.schemas.clarify, `CONTEXT:\n${context(cfg)}\nREQUEST:\n${r.request}\nFACTS:\n${r.facts || "None."}`, tier, signal)).value; r.clarify.facts = r.facts || ""; r.clarify.answers = {}; }
async function finish(r, cfg, tier, signal) {
  r.spec = (await ask(cfg.stage1_prompt, S.data.schemas.spec, `CONTEXT:\n${context(cfg)}\nREQUEST:\n${r.request}\nFACTS:\n${r.facts || "None."}\nANSWERS:\n${answersText(r.clarify)}`, tier, signal)).value;
  const b = await ask(cfg.stage2_prompt, S.data.schemas.blocks, `REQUEST:\n${r.request}\nSPEC:\n${JSON.stringify(r.spec, null, 2)}\nSYSTEM CATALOG:\n${cfg.systems}\nPRIMITIVE CATALOG:\n${cfg.primitives}`, tier, signal);
  r.blocks = b.value; r.modelApplied = b.model;
}
async function saveRun(r) { if (!S.db) return; try { const {_score, ...doc} = r; await S.db.doc("runs/" + r.id).set(JSON.parse(JSON.stringify(doc))); } catch (e) { r.error = (r.error ? r.error + "; " : "") + "not saved: " + (e.message || e.code); } }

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
  const jobs0 = ids.map(i => ({sample: i, request: labelOf(i).request, facts: S.data.facts[i] || ""}));
  if (own) jobs0.push({sample: "X" + hash(own).slice(0, 4), request: own});
  if (!jobs0.length) { $("#runState").textContent = "Select a sample or write a request."; return; }
  const reps = +$("#reps").value, tier = $("#tier").value, mode = $("#qmode").value;
  const cfg = {...S.cfg}; const cid = hash(KEYS.map(k => cfg[k]).join("\u0000"));
  const name = $("#bname").value.trim() || `Run ${new Date().toLocaleString([], {month: "short", day: "numeric", hour: "2-digit", minute: "2-digit"})}`;
  const batch = {id: "b" + Date.now().toString(36), name, at: Date.now(), tier, reps, mode, config: cid, edited: KEYS.filter(k => cfg[k] !== S.repoCfg[k])};
  S.busy = true; S.stop = false; S.ac = new AbortController(); $("#runBtn").disabled = true; $("#stopBtn").hidden = false;
  S.configs[cid] = cfg;
  if (S.db) { try { await S.db.doc("configs/" + cid).set(cfg); await S.db.doc("batches/" + batch.id).set(batch); } catch (e) {} }
  S.batches.unshift(batch); S.openBatch = batch.id;
  const jobs = jobs0.flatMap(j => Array.from({length: reps}, (_, n) => ({...j, n})));
  let done = 0; const prog = () => $("#runState").textContent = `${done} of ${jobs.length} runs done${S.stop ? " · stopped" : ""}`; prog(); renderRuns();
  const worker = async () => {
    while (jobs.length && !S.stop) {
      const j = jobs.shift();
      const r = {id: `${batch.id}.${j.sample}.${j.n}`, batch: batch.id, sample: j.sample, n: j.n, model: tier, request: j.request, facts: j.facts, config: cid, at: Date.now()};
      try {
        await clarify(r, cfg, tier, S.ac.signal);
        if (r.clarify.questions.length && mode === "ask") r.waiting = true;
        else { r.clarify.questions.forEach(q => r.clarify.answers[q.id] = {by: "open"}); await finish(r, cfg, tier, S.ac.signal); }
      } catch (e) { r.error = (e.code ? e.code + ": " : "") + (e.message || String(e)); if (e.code === "rate_limited" || e.code === "not_granted") S.stop = true; }
      S.runs.push(r); done++; prog(); renderRuns(); await saveRun(r);
    }
  };
  await Promise.all([worker(), worker(), worker()]);
  S.busy = false; $("#runBtn").disabled = false; $("#stopBtn").hidden = true; prog(); renderRuns();
}
document.addEventListener("click", async e => {
  const b = e.target.closest("[data-answer]"); if (!b) return;
  const r = S.runs.find(x => x.id === b.dataset.answer); if (!r || !S.sample) return;
  const box = b.closest(".qform");
  r.clarify.questions.forEach(q => { const own = box.querySelector(`[data-q="${q.id}"]`).value.trim(); const pick = box.querySelector(`input[name="q_${r.id}_${q.id}"]:checked`)?.value; r.clarify.answers[q.id] = own ? {answer: own, by: "you"} : pick && pick !== "__open" ? {answer: pick, by: "you"} : {by: "open"}; });
  b.disabled = true; b.textContent = "Running...";
  const cfg = S.configs[r.config] || S.cfg;
  try { delete r.waiting; delete r._score; await finish(r, cfg, r.model, new AbortController().signal); } catch (er) { r.error = (er.code ? er.code + ": " : "") + (er.message || String(er)); }
  delete r._score; renderRuns(); await saveRun(r);
});

const ord = id => { const i = S.data.samples.findIndex(s => s.id === id); return i < 0 ? 999 : i; };
const TESTS = ["systems", "links", "provider", "changed", "reused", "new"];
function renderRuns() {
  const all = allRuns(); const bl = [...S.batches, ...BASE];
  const rows = bl.map(b => { const rs = all.filter(r => r.batch === b.id); const t = batchStats(rs);
    return [`<button class="lnk" data-open="${esc(b.id)}">${esc(b.name)}</button>`, esc(b.tier), `<span class="num">${t.runs}${t.err ? ` (${t.err} failed)` : ""}${t.wait ? ` (${t.wait} wait)` : ""}</span>`, `<span class="num">${pct(t.chk, t.ok)}</span>`, `<span class="num">${pct(t.all, t.gN)}</span>`, `<span class="num">${pct(t.hit, t.tot)}</span>`, `<span class="num">${t.multi ? t.shapeSame + "/" + t.multi : "-"}</span>`, b.edited.length ? chip("warn", b.edited.length + " edited") : chip("ok", "repository")]; });
  $("#batchTable").innerHTML = table(["Batch", "Model", "Runs", "Checks pass", "All gold", "Step recall", "Same levels", "Config"], rows);
  const b = bl.find(x => x.id === S.openBatch) || bl[0];
  const rs = all.filter(r => r.batch === b.id).sort((x, y) => ord(x.sample) - ord(y.sample) || String(x.model).localeCompare(y.model) || x.n - y.n);
  $("#batchHead").textContent = `${b.name} · ${rs.length} runs`;
  $("#runList").innerHTML = rs.map(runItem).join("") || `<p class="src">No runs yet.</p>`;
  fitAll();
}
document.addEventListener("click", e => { const o = e.target.closest("[data-open]")?.dataset.open; if (o) { S.openBatch = o; renderRuns(); $("#batchHead").scrollIntoView({behavior: "smooth", block: "start"}); } });
const stepsText = b => b.compose.map(c => `${c.feature}:\n` + c.steps.map(x => `  - ${x.op}: ${x.arg}${x.lines.length ? "   # " + x.lines.join(", ") : ""}`).join("\n")).join("\n");
function questionsHTML(r) {
  const c = r.clarify; if (!c) return "";
  const facts = c.facts ? `<p class="src">Facts: ${esc(c.facts)}</p>` : "";
  if (r.waiting) return `<div class="qform"><div class="lbl">Questions · the spec waits for your answers</div>${facts}${c.questions.map(q => `<fieldset class="qa"><legend><b>${esc(q.id)}</b> ${esc(q.question)} ${chip("info", "changes " + q.changes)}</legend>${(q.options || []).map((o, i) => `<label class="opt"><input type="radio" name="q_${esc(r.id)}_${esc(q.id)}" value="${esc(o)}"> ${esc(o)}</label>`).join("")}<label class="opt"><input type="radio" name="q_${esc(r.id)}_${esc(q.id)}" value="__open" checked> Keep open: support each option</label><input type="text" data-q="${esc(q.id)}" placeholder="Or write your own answer"></fieldset>`).join("")}<button class="btn" data-answer="${esc(r.id)}" ${S.sample ? "" : "disabled"}>Continue with these answers</button></div>`;
  const rows = c.questions.map(q => { const a = c.answers?.[q.id] || {}; const by = a.by || "default"; return [`<code>${esc(q.id)}</code>`, esc(q.question), by === "open" ? esc("Open: " + (q.options || []).join(" | ")) : esc(a.answer ?? q.default_answer), chip(by === "you" ? "ok" : by === "open" ? "warn" : "info", by)]; });
  return `<div><div class="lbl">Questions · ${c.questions.length}</div>${facts}${rows.length ? table(["ID", "Question", "Answer", "By"], rows) : "<p>No questions.</p>"}${c.assumptions.length ? `<ul class="src">${c.assumptions.map(a => `<li>${esc(a)}</li>`).join("")}</ul>` : ""}</div>`;
}
function runItem(r) {
  const s = scoreRun(r); const req = r.request || labelOf(r.sample)?.request || "";
  const head = (sum, chips) => `<summary><span class="id">${esc(r.sample)}</span><span class="tt"><b>${esc(r.model)} · run ${(r.n ?? 0) + 1}${sum}</b><small>${esc(req.split("\n")[0])}</small></span><span class="chips">${chips}</span></summary>`;
  if (s.waiting) return `<details open>${head(" · waits for answers", chip("warn", "waits for you"))}<div class="body"><p class="pre">${esc(req)}</p>${questionsHTML(r)}</div></details>`;
  if (s.error) return `<details>${head("", chip("bad", "error"))}<div class="body"><p class="pre">${esc(req)}</p><p>${esc(s.error)}</p>${questionsHTML(r)}</div></details>`;
  const miss = s.g ? TESTS.filter(k => !s.g.tests[k]) : null;
  const gchip = !s.g ? chip("info", "no labels") : miss.length ? chip("warn", miss.length + " gold miss") : chip("ok", "gold pass");
  const cchip = s.fails.length ? chip("bad", s.fails.length + " check fail") : chip("ok", "checks pass");
  const b = r.blocks, sp = r.spec;
  const feats = b.features.map(f => [esc(f.system), `<code>${esc(f.id)}</code>`, chip(f.status === "new" ? "ok" : f.status === "changed" ? "info" : "warn", f.status), esc(f.lines.join(", ") || "-")]);
  const scope = `systems:\n${b.scope.systems.map(x => `  - ${x.id}: ${x.role}, ${x.change}`).join("\n")}\nlinks:\n${b.scope.links.map(l => `  - ${l.from} -> ${l.to}.${l.uses}`).join("\n") || "  []"}${b.choose.length ? "\nchoose:\n" + b.choose.map(c => `  - ${c.feature}: ${c.pick}   # ${c.rule}: ${c.reason}`).join("\n") : ""}`;
  return `<details>${head(` · ${esc(sp.change_type)} → ${esc(sp.target)}`, cchip + gchip)}<div class="body">
    <div><div class="lbl">Request</div><p class="pre">${esc(req)}</p></div>
    ${questionsHTML(r)}
    <div><div class="lbl">Spec · ${sp.requirements.length} EARS lines</div>${table(["ID", "Line"], sp.requirements.map(q => [`<code>${esc(q.id)}</code>`, esc(q.text)]))}</div>
    <div><div class="lbl">Level 1 · scope and provider</div>${cb("scope.yaml", "YAML", scope)}</div>
    <div><div class="lbl">Level 2 · features</div>${table(["System", "Feature", "Status", "Lines"], feats)}</div>
    <div><div class="lbl">Level 3 · steps</div>${cb("compose.yaml", "YAML", stepsText(b))}</div>
    ${b.drafts.primitives.length || b.drafts.systems.length ? `<div><div class="lbl">Drafts</div>${cb("drafts.yaml", "YAML", yml(b.drafts))}</div>` : ""}
    <div><div class="lbl">Checks</div>${s.fails.length ? `<ul>${s.fails.map(f => `<li>${esc(f)}</li>`).join("")}</ul>` : "<p>All checks pass.</p>"}</div>
    ${s.g ? `<div><div class="lbl">Gold tests · steps ${s.g.hit} of ${s.g.tot} found, ${s.g.nOps} given</div><p>${TESTS.map(k => chip(s.g.tests[k] ? "ok" : "bad", k)).join(" ")}</p></div>` : ""}
    <details class="raw"><summary>Full JSON output</summary>${cb(r.id + ".json", "JSON", JSON.stringify({clarify: r.clarify, spec: sp, blocks: b}, null, 2))}</details>
  </div></details>`;
}

/* ---------- start ---------- */
(async () => {
  try { S.data = await (await fetch("data.json")).json(); } catch (e) { $("#boot").textContent = "The data file did not load."; return; }
  S.repoCfg = {...S.data.config}; S.cfg = {...S.data.config};
  $("#boot").hidden = true; renderFlow(); renderRunForm(); renderRuns(); show();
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
    for (const id of new Set(S.batches.map(b => b.config))) { const c = await db.doc("configs/" + id).get(); if (c.exists) S.configs[id] = c.data(); }
    const rs = await db.collection("runs").limit(1000).get();
    S.runs = rs.docs.map(d => JSON.parse(JSON.stringify(d.data())));
    if (S.batches.length) S.openBatch = S.batches[0].id;
  } catch (e) { $("#saveState").textContent = "The database did not answer: " + (e.message || e.code); }
  renderFlow(); renderRuns(); show();
})();
}
