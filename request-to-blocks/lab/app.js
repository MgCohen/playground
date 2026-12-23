{
/* Request to blocks lab. Data: data.json (repository config, schemas, samples, labels, v0 and v1 runs).
   Runs and edited config: db (configs/current, configs/<hash>, batches/<id>, runs/<id>). Model: sample. */
const $ = s => document.querySelector(s);
const esc = v => String(v ?? "").replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;").replace(/"/g, "&quot;").replace(/'/g, "&#39;");
const S = {data: null, cfg: null, repoCfg: null, configs: {}, db: null, sample: null, batches: [], runs: [], busy: false, stop: false, openBatch: "v11"};
const KEYS = ["split_prompt", "clarify_prompt", "stage1_prompt", "stage1_context", "stage2_prompt", "systems", "primitives"];
const BASE = [{id: "v11", name: "v11 · Opus 5.6, Sonnet 5.6 and Fable 5.2", tier: "claude -p: claude-opus-5-6 3, claude-sonnet-5-6 3, claude-fable-5-2 1", at: 12, edited: []}, {id: "v10", name: "v10 · a note field in each step (stage 2 only, on the v9 specs)", tier: "claude -p: opus 3, sonnet 3", at: 11, edited: []}, {id: "v9", name: "v9 · a called provider feature is not modified", tier: "claude -p: opus 3, sonnet 3", at: 10, edited: []}, {id: "v8", name: "v8 · one change for each intent, behaviours in the spec", tier: "claude -p: opus 3, sonnet 3", at: 9, edited: []}, {id: "v7", name: "v7 · stage 2 reads the spec capabilities (stage 2 only, on the v6 specs)", tier: "claude -p: opus 3, sonnet 3", at: 8, edited: []}, {id: "v6", name: "v6 · repository runs, test user answers, 3 runs for each model", tier: "claude -p: opus 3, sonnet 3", at: 7, edited: []}, {id: "v5", name: "v5 · repository runs, facts for each change, free split size", tier: "claude -p: opus 1, sonnet 3", at: 6, edited: []}, {id: "v4", name: "v4 · repository runs, split and OpenSpec rules", tier: "claude -p: opus 1, sonnet 3", at: 5, edited: []}, {id: "v3", name: "v3 · repository runs, confidence out of the spec", tier: "claude -p: opus 1, sonnet 3", at: 4, edited: []}, {id: "v2", name: "v2 · repository runs, facts and open points", tier: "claude -p: opus 1, sonnet 3", at: 3, edited: []}, {id: "v1", name: "v1 · repository runs, default answers", tier: "claude -p: opus 1, sonnet 3", at: 2, edited: []}, {id: "v0", name: "v0 · repository runs, no questions", tier: "claude -p: opus 1, sonnet 3", at: 1, edited: []}];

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

/* ---------- tabs: #overview, #shapes, #shapes-<sub>, #flow, #samples, #runs ---------- */
const show = () => {
  const h = location.hash.slice(1) || "overview"; let top = h.split("-")[0]; if (!["overview", "shapes", "flow", "samples", "runs"].includes(top)) top = "overview";
  document.querySelectorAll("section.tab").forEach(s => s.hidden = s.dataset.p !== top);
  document.querySelectorAll("#tabs button").forEach(b => b.setAttribute("aria-selected", b.dataset.t === top ? "true" : "false"));
  if (top === "shapes") { S.sub = SHAPES.find(x => "shapes-" + x.id === h)?.id || SHAPES[0].id; renderShapes(); }
  if (top === "flow") drawMermaid($("#flowGraph"));
  if (top === "samples") renderSamples();
  if (top === "overview") drawMermaid(document.querySelector('section[data-p="overview"]'));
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
/* A block-store sample uses the block-store context pack and system catalog (label field "app"). */
const appCfg = (cfg, sid) => { const a = S.data.samples.find(x => x.id === sid)?.app; const p = a && S.data.apps?.[a]; return p ? {...cfg, stage1_context: p.context, systems: p.systems} : cfg; };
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
  /* from v8: each behaviour has an EARS line, and each line names a behaviour of the spec (as checks() in score.py) */
  if (spec.behaviors) { const bids = new Set(spec.behaviors.map(x => x.id));
    spec.behaviors.forEach(x => { if (!(spec.requirements || []).some(r => r.behavior === x.id)) f.push(`behaviour with no line: ${x.id}`); });
    (spec.requirements || []).forEach(r => { if (!bids.has(r.behavior)) f.push(`line with no behaviour: ${r.id}`); }); }
  /* from v7: a modified capability of the spec is a changed feature in the blocks (as checks() in score.py) */
  const chg = new Set(b.features.filter(x => x.status === "changed").map(x => x.system + "." + x.id));
  (spec.capabilities || []).forEach(c => { if (c.status === "modified" && CAT[c.system] && c.id in (CAT[c.system].features || {}) && !chg.has(c.system + "." + c.id)) f.push(`modified capability not changed: ${c.system}.${c.id}`); });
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
  if (r.asked) return {asked: true};
  if (!r.blocks || !r.spec) return r._score = {error: r.error || "no output"};
  const cfg = r.config ? (S.configs[r.config] || S.repoCfg) : S.repoCfg;
  const fails = checks(r.spec, r.blocks, catOf(appCfg(cfg, r.sample)), schemaFor(r)).filter(x => !x.startsWith("draft"));
  const lab = r.cid ? (r.part ? labelOf(r.part) : null) : labelOf(r.sample); /* a change with no labelled part has no gold */
  return r._score = {fails, g: lab ? gold(lab, r.mergedBlocks || r.blocks) : null};
}
/* v4: one record for each change. assignParts gives each change its part (as units() in score.py) */
/* the split size is free: a sample without parts is scored on the merged blocks of all its changes (as merge() in score.py) */
function mergeBlocks(bs) {
  const rank = {none: 0, extend: 1, change: 2, new: 3}, order = {reused: 0, changed: 1, new: 2};
  const sys = {}, links = {}, choose = {}, feats = {}; let compose = [];
  bs.forEach(b => { b.scope.systems.forEach(s => { if (!sys[s.id] || (rank[s.change] || 0) > (rank[sys[s.id].change] || 0)) sys[s.id] = s; });
    b.scope.links.forEach(l => links[`${l.from}>${l.to}:${l.uses}`] = l); b.choose.forEach(c => choose[c.feature] ||= c);
    b.features.forEach(f => { const k = f.system + "." + f.id; if (!feats[k] || order[f.status] > order[feats[k].status]) feats[k] = f; }); compose = compose.concat(b.compose); });
  return {scope: {systems: Object.values(sys), links: Object.values(links)}, choose: Object.values(choose), features: Object.values(feats), compose, drafts: {primitives: [], systems: []}};
}
function assignParts(runs) {
  const groups = {}; runs.filter(r => r.cid).forEach(r => (groups[r.rk] ||= []).push(r));
  Object.values(groups).forEach(g => { const lab = labelOf(g[0].sample); g.forEach(r => { delete r.part; delete r._score; delete r.mergedBlocks; delete r.unitHead; }); if (!lab) return;
    if (!lab.parts) { if (g.every(r => r.blocks && r.spec)) { const mb = g.length > 1 ? mergeBlocks(g.map(r => r.blocks)) : null; g.forEach((r, i) => { r.part = lab.id; r.unitHead = i === 0; if (mb) r.mergedBlocks = mb; }); } return; }
    /* the split size is free in X samples too: try each assignment of changes to parts, keep the one with the most gold tests that pass (as units() in score.py) */
    const left = g.filter(r => r.blocks && r.spec), parts = lab.parts.map(labelOf).filter(Boolean); let best = null, bestKey = null;
    const n = Math.pow(parts.length, left.length);
    for (let code = 0; code < n; code++) { let c = code; const pick = left.map(() => { const i = c % parts.length; c = Math.floor(c / parts.length); return i; });
      const groups = parts.map((_, k) => left.filter((_, j) => pick[j] === k)); const key = [0, 0, 0];
      groups.forEach((gr, k) => { if (!gr.length) return; const s = gold(parts[k], gr.length > 1 ? mergeBlocks(gr.map(r => r.blocks)) : gr[0].blocks);
        key[0] += TESTS.filter(x => !INFO.includes(x) && s.tests[x]).length; key[1]++; key[2] += s.hit; });
      if (!bestKey || key[0] > bestKey[0] || (key[0] === bestKey[0] && (key[1] > bestKey[1] || (key[1] === bestKey[1] && key[2] > bestKey[2])))) { best = groups; bestKey = key; } }
    (best || []).forEach((gr, k) => { const mb = gr.length > 1 ? mergeBlocks(gr.map(r => r.blocks)) : null; gr.forEach((r, i) => { r.part = parts[k].id; r.unitHead = i === 0; if (mb) r.mergedBlocks = mb; }); });
    g.coveredParts = (best || []).filter(gr => gr.length).length; });
  return groups;
}
function batchStats(runs) {
  const groups = assignParts(runs);
  const t = {runs: runs.filter(r => !r.cid).length + Object.keys(groups).length, err: 0, wait: 0, chk: 0, gN: 0, all: 0, hit: 0, tot: 0, ok: 0, gr: 0, split: 0}; const by = {};
  Object.values(groups).forEach(g => { const lab = labelOf(g[0].sample); if (!lab) return; t.gr++; t.split += !lab.parts || g.coveredParts === lab.parts.length; });
  runs.forEach(r => { const s = scoreRun(r); if (s.waiting || s.asked) { t.wait++; return; } if (s.error) { t.err++; return; } t.ok++; t.chk += !s.fails.length;
    if (s.g && r.unitHead !== false) { t.gN++; t.all += goldPass(s.g); t.hit += s.g.hit; t.tot += s.g.tot; }
    (by[r.sample + "|" + r.model] ||= []).push(r); });
  const multi = Object.values(by).filter(a => a.length > 1);
  t.shapeSame = multi.filter(a => new Set(a.map(r => shape(r.blocks))).size === 1).length; t.multi = multi.length; return t;
}
const pct = (a, b) => b ? Math.round(100 * a / b) + "%" : "-";
function allRuns() {
  S.base ||= S.data.baseline.flatMap(r => { const rk = `${r.batch}.${r.id}.${r.model}.${r.n}`;
    return r.changes ? r.changes.map(c => ({...c, cid: c.id, id: rk + "." + c.id, rk, batch: r.batch, sample: r.id, model: r.model, n: r.n, nChanges: r.changes.length, asked: c.asks})) : [{...r, sample: r.id, id: rk, rk}]; });
  return [...S.base, ...S.runs];
}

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

/* ---------- Shapes tab: the artifacts that a person writes or reads. Template and one filled example. ---------- */
const sub = (sch, key) => key.split(".").reduce((s, k) => s.properties[k], sch);
const EX = "P1"; /* the example sample */
const SHAPES = [
  {id: "levels", name: "Levels"},
  {id: "system", name: "System", time: "config", made: "A person, at config time", read: "Clarify, spec and blocks steps", note: "One entry of the system catalog: what the system owns, publishes and gives.", tpl: () => schemaNode(S.data.schemas.system, "<system-id>", "$"), inst: () => { try { const c = catOf(S.cfg); return valueNode(c["smtp-mailer"], "smtp-mailer", "$"); } catch (e) { return null; } }, ex: "Example: the smtp-mailer entry of the catalog"},
  {id: "request", name: "Request", time: "author", made: "A person, at authoring time", read: "Clarify and spec steps", note: "Free text: one change.", tpl: () => ({key: "request", path: "$.request", type: "string", note: "Free text, or an issue with a title and a body"}), inst: r => valueNode(labelOf(EX)?.request, "request", "$.request")},
  {id: "changes", name: "Changes", time: "author", made: "Split step", read: "Clarify step for each change, and a person for review", note: "The request cut into changes, one for each intent. Each change then goes through clarify, spec and blocks.", tpl: () => schemaNode(S.data.schemas.split, "split", "$"), inst: () => { const g = allRuns().filter(r => r.batch === "v5" && r.sample === "X2" && r.model === "sonnet" && r.n === 0); return g.length ? valueNode({changes: g.map(r => ({id: r.cid, title: r.title, request: r.request, facts: r.facts || "", depends_on: r.depends_on || []}))}, "split", "$") : null; }, ex: "Example: sample X2, \"Two things for the notes app...\""},
  {id: "spec", name: "Spec", time: "author", made: "Spec step", read: "Blocks step, and a person for review", note: "The change type, the target and the EARS lines. It has no open questions and no confidence: the run record keeps the confidence.", tpl: () => schemaNode(S.data.schemas.spec, "spec", "$"), inst: r => r.spec && valueNode(specOnly(r.spec), "spec", "$")},
  {id: "scope", name: "Scope", level: 1, time: "author", made: "Blocks step", read: "Code checks, and a person for review", note: "Which systems the request touches, and the links between them.", tpl: () => schemaNode(sub(S.data.schemas.blocks, "scope"), "scope", "$.scope"), inst: r => r.blocks && valueNode(r.blocks.scope, "scope", "$.scope")},
  {id: "provider", name: "Provider", level: 1, time: "author", made: "Blocks step", read: "Code checks, and a person for review", note: "One provider for each needed feature that two or more systems give.", tpl: () => schemaNode(sub(S.data.schemas.blocks, "choose"), "choose", "$.choose"), inst: r => r.blocks && valueNode(r.blocks.choose, "choose", "$.choose")},
  {id: "features", name: "Features", level: 2, time: "author", made: "Blocks step", read: "Code checks, and a person for review", note: "What each system does for this request: new, changed or reused features.", tpl: () => schemaNode(sub(S.data.schemas.blocks, "features"), "features", "$.features"), inst: r => r.blocks && valueNode(r.blocks.features, "features", "$.features")},
  {id: "steps", name: "Steps", level: 3, time: "author", made: "Blocks step", read: "Code checks, and a person for review", note: "How each new or changed feature works, as primitive steps.", tpl: () => schemaNode(sub(S.data.schemas.blocks, "compose"), "compose", "$.compose"), inst: r => r.blocks && valueNode(r.blocks.compose, "compose", "$.compose")},
  {id: "drafts", name: "Drafts", time: "author", made: "Blocks step", read: "A person, to approve or refuse", note: "A step kind or a system that the catalogs do not have yet.", tpl: () => schemaNode(sub(S.data.schemas.blocks, "drafts"), "drafts", "$.drafts"), inst: r => r.blocks && valueNode(r.blocks.drafts, "drafts", "$.drafts")},
];
const specOnly = sp => { const {confidence, ...rest} = sp; return rest; }; /* runs before v3 kept confidence in the spec */
const asPlain = n => n.kids ? Object.fromEntries(n.kids.map(k => [k.key, asPlain(k)])) : n.vals ? n.vals.join(" | ") : n.val !== undefined ? n.val : n.type;
const exampleRun = () => { const all = allRuns().filter(r => r.sample === EX && r.blocks && r.spec); for (const b of ["v11", "v10", "v9", "v8", "v7", "v6", "v5", "v4", "v3", "v2"]) { const r = all.find(x => x.batch === b && x.model.includes("sonnet")); if (r) return r; } return all[0]; };

function renderShapes() {
  const sh = SHAPES.find(x => x.id === S.sub) || SHAPES[0];
  const btn = x => `<button role="tab" data-t="shapes-${x.id}" aria-selected="${x.id === sh.id}">${x.name}${x.level ? ` <small>L${x.level}</small>` : ""}</button>`;
  $("#subtabs").innerHTML = btn(SHAPES[0]) + `<small style="align-self:center">Config</small>` + SHAPES.filter(x => x.time === "config").map(btn).join("") + `<small style="align-self:center">Authoring</small>` + SHAPES.filter(x => x.time === "author").map(btn).join("");
  if (sh.id === "levels") { $("#shapeBody").innerHTML = $("#levelsTpl").innerHTML; drawMermaid($("#shapeBody")); fitAll(); return; }
  const r = exampleRun(); const t = sh.tpl(); const inst = sh.inst(r || {});
  const exLine = sh.ex || `Example: sample ${EX}, "${(labelOf(EX)?.request || "").split("\n")[0]}"`;
  $("#shapeBody").innerHTML = `<div class="card"><h2>${esc(sh.name)}${sh.level ? ` · level ${sh.level}` : ""}</h2><p>${esc(sh.note)}</p>
    ${table(["Made by", "Read by"], [[esc(sh.made), esc(sh.read)]])}</div>
    <div class="pair">
    <div class="card"><h2>Template</h2>${tree(t, 3)}<details class="raw"><summary>Text</summary>${cb(sh.id + ".template.yaml", "YAML", yml(asPlain(t)))}</details></div>
    <div class="card"><h2>Example</h2><p class="src">${esc(exLine)}</p>
      ${inst ? tree(inst, 2) + `<details class="raw"><summary>Text</summary>${cb(`${sh.id}.example.yaml`, "YAML", yml(asPlain(inst)))}</details>` : `<p class="src">No example yet.</p>`}</div></div>`;
  fitAll();
}
$("#subtabs").addEventListener("click", e => { const b = e.target.closest("button"); if (b) location.hash = b.dataset.t; });

/* ---------- Flow tab: graph, then steps with editable instructions ---------- */
/* inside each step: what happens, in order */
const INNER = {
  s0: `flowchart TB
  I["Request, facts, context pack"] --> A["Find the intents: one goal each"]
  A --> B{"Same goal?"}
  B -->|yes| C["Keep in one change<br/>behaviors stay together"]
  B -->|"no, or other kind of work"| D["One change for each intent"]
  C --> E["Give each change its part of the request"]
  D --> E
  E --> F["Copy the facts that belong to each change"]
  F --> G["Set depends_on"]
  G --> O["Changes C1..Cn"]`,
  s1: `flowchart TB
  I["One change, its facts,<br/>other changes, catalogs"] --> A["List the gaps"]
  A --> B{"Does the gap change the scope<br/>or the main behavior?"}
  B -->|"yes: material"| Q["Question with options<br/>and a recommended option"]
  B -->|"no: minor"| S["Assumption, recorded"]
  Q --> O["Questions and assumptions"]
  S --> O`,
  s2: `flowchart TB
  I["Questions"] --> B{"Any question?"}
  B -->|no| O["Go to Spec"]
  B -->|yes| W{"Who answers?"}
  W -->|"browser"| P["You pick an option<br/>or write an answer"]
  W -->|"repository runner"| T["Test user: answer sheet<br/>or recommended option"]
  P --> A["Answers"]
  T --> A
  A --> O`,
  s3: `flowchart TB
  I["Change, facts, answers,<br/>assumptions, catalogs"] --> A["Read: actors, actions, data"]
  A --> B["Capabilities: new or modified<br/>a called feature is not listed"]
  B --> C["Target and change type"]
  C --> D["Behaviors: what the user sees<br/>B1..Bn"]
  D --> E["EARS lines R1..Rn<br/>each names a behavior and a capability"]
  E --> O["Spec, and confidence beside it"]`,
  s4: `flowchart TB
  I["Spec, system catalog,<br/>primitive catalog"] --> A["Scope: owner system,<br/>integration systems, links"]
  A --> B["Choose a provider for a shared feature<br/>forced_by, then in_use, then preference"]
  B --> C["Features from capabilities<br/>modified: changed, new: new, called: reused"]
  C --> D["Steps for each new or changed feature<br/>arg: name only, note: free text"]
  D --> E{"Primitive or system missing?"}
  E -->|yes| F["Draft"]
  E -->|no| O["Blocks"]
  F --> O`,
  s5: `flowchart TB
  I["Spec, blocks, system catalog"] --> A["Schema"]
  A --> B["Catalog: systems, features, calls"]
  B --> C["Coverage: each EARS line has a feature,<br/>each behavior has a line"]
  C --> D["Modified capability is a changed feature"]
  D --> E["Events and links: each on has a publisher,<br/>each call has a link"]
  E --> F["Provider rules"]
  F --> O["Failed checks, or none"]`,
  s6: `flowchart TB
  I["Blocks of all changes, labels"] --> B{"Sample with parts?"}
  B -->|no| M["Merge all changes into one unit"]
  B -->|yes| P["Give each change the part where it fits best,<br/>merge the changes of each part"]
  M --> T["Tests: systems, links, provider,<br/>changed, reused"]
  P --> T
  T --> R["Step recall, new count (information)"]
  R --> O["Pass or fail for each unit"]`,
};
const FLOW = [
  {id: "s0", name: "Split", by: "Model", in: "Request, context pack, system catalog", out: "Changes: one for each intent", edit: [["split_prompt", "Instructions", "split/prompt.md"]]},
  {id: "s1", name: "Clarify", by: "Model", in: "One change, facts, other changes, context pack, system catalog", out: "Questions on material gaps, assumptions on minor gaps", edit: [["clarify_prompt", "Instructions", "clarify/prompt.md"]]},
  {id: "s2", name: "Answers", by: "You, or the test user", in: "Questions with options; answer sheet (test user only)", out: "An answer for each question", list: ["The rule comes from OpenSpec: ask about each material gap before the spec. A minor gap gets a recorded assumption.", "The flow never answers a question itself. The change waits on the Runs tab: select an option or write your own answer.", "A recommended option is a hint from the context and the facts. It is not an answer.", "In the browser, you answer. The repository runner (from v6) has a test user instead: one fixed model (answer/prompt.md) answers from a hand-written answer sheet for each sample (samples/answers.json), or gives the recommended option. So each model under test gets the same answers. In v4 and v5, a change with a question stopped and was not scored."]},
  {id: "s3", name: "Spec", by: "Model", in: "One change, facts, answers, context pack, system catalog", out: "Spec: capabilities, change type, target, EARS lines", edit: [["stage1_prompt", "Instructions", "stage1/prompt.md"], ["stage1_context", "Context pack", "stage1/notes-app.md"]]},
  {id: "s4", name: "Blocks", by: "Model", in: "Request, spec, both catalogs", out: "Scope, provider, features, steps, drafts", edit: [["stage2_prompt", "Instructions", "stage2/prompt.md"], ["systems", "System catalog", "catalog/systems.yaml"], ["primitives", "Primitive catalog", "catalog/primitives.yaml"]]},
  {id: "s5", name: "Code checks", by: "Code", in: "Spec, blocks, system catalog", out: "Failed checks", list: ["The output obeys the blocks schema.", "Each system, changed feature, reused feature and call is in the catalog.", "Each spec capability with status modified is a changed feature in the blocks (from v7).", "Each EARS line goes to a new or changed feature.", "Each new or changed feature has steps. A reused feature has none.", "Each call has a link, and each link has a call.", "Each on step has an event that a step or a catalog system publishes.", "Each provider choice obeys the rules. Code calculates in_use and preference again."]},
  {id: "s6", name: "Gold tests", by: "Code", in: "Blocks, hand labels", out: "Pass or fail for each test, step recall", list: ["Systems: the labelled systems, with an accepted change, and no other system.", "Links: the labelled links, plus only accepted links.", "Provider: the labelled pick for each choice.", "Changed: one of the expected changed features, and no other.", "Reused: the labelled reused features.", "New count: the number of new features is in the labelled range. Shown for information only: it is not part of All gold, because the number of new features follows how finely the model cuts them.", "Step recall: the labelled steps that the output has. A gold step can accept alternatives (move|transform).", "Split size is free: the number of changes follows the size of the request. A sample with one intent is scored on the merged blocks of all its changes.", "A sample with parts (X1 to X3): each change goes to the part where it fits best, and a part is scored on the merged blocks of its changes. Split right: each part gets at least one change."]},
];
function renderFlow() {
  $("#flowBody").innerHTML = `<div class="fl">${FLOW.map((f, i) => `<details id="step-${f.id}"><summary><span class="id">${i + 1}</span><span class="tt"><b>${esc(f.name)}</b><small>${esc(f.by)} · ${esc(f.in)} → ${esc(f.out)}</small></span>${f.edit && f.edit.some(([k]) => S.cfg[k] !== S.repoCfg[k]) ? chip("warn", "edited") : ""}</summary><div class="body">
    ${INNER[f.id] ? `<div class="mm"><div class="cap">Inside the step · in order</div><pre class="mermaid">${esc(INNER[f.id])}</pre></div>` : ""}
    ${f.edit ? f.edit.map(([k, label, file]) => `<div class="ed"><div class="edh"><span class="lbl">${esc(label)} · <code>${esc(file)}</code></span>${S.cfg[k] !== S.repoCfg[k] ? chip("warn", "edited") : chip("ok", "as in repository")}<button class="btn sm" data-reset="${k}">Reset</button></div><textarea id="ed_${k}" spellcheck="false" rows="12">${esc(S.cfg[k])}</textarea></div>`).join("") : `<ul>${f.list.map(x => `<li>${esc(x)}</li>`).join("")}</ul>`}
  </div></details>`).join("")}</div>`;
  $("#saveState").textContent = S.db ? "Edits save for all your devices. Each run keeps a copy of the text that it used." : "Edits stay in this view: the database is not available.";
}
document.addEventListener("toggle", e => { if (e.target.open && e.target.id?.startsWith("step-")) drawMermaid(e.target); }, true);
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
const stage1Schema = () => { const o = JSON.parse(JSON.stringify(S.data.schemas.stage1_out)); o.properties.spec = S.data.schemas.spec; return o; };
const context = cfg => `${cfg.stage1_context}\n## System catalog\n\n${cfg.systems}`;
const answersText = c => [...c.questions.map(q => `${q.id} ${q.question} -> ${c.answers?.[q.id]?.answer ?? ""}`), ...c.assumptions.map(a => `Assumption: ${a}`)].join("\n") || "No questions.";
async function split(request, facts, cfg, tier, signal) { return (await ask(cfg.split_prompt, S.data.schemas.split, `CONTEXT:\n${context(cfg)}\nREQUEST:\n${request}\nFACTS:\n${facts || "None."}`, tier, signal)).value.changes; }
async function clarify(r, cfg, tier, signal) { r.clarify = (await ask(cfg.clarify_prompt, S.data.schemas.clarify, `CONTEXT:\n${context(cfg)}\nREQUEST:\n${r.request}\nFACTS:\n${r.facts || "None."}\nOTHER CHANGES:\n${r.others || "None."}`, tier, signal)).value; r.clarify.facts = r.facts || ""; r.clarify.answers = {}; }
async function finish(r, cfg, tier, signal) {
  const out1 = (await ask(cfg.stage1_prompt, stage1Schema(), `CONTEXT:\n${context(cfg)}\nREQUEST:\n${r.request}\nFACTS:\n${r.facts || "None."}\nOTHER CHANGES:\n${r.others || "None."}\nANSWERS:\n${answersText(r.clarify)}`, tier, signal)).value;
  r.spec = out1.spec; r.stage1 = {confidence: out1.confidence}; /* only the spec goes to the blocks step */
  const b = await ask(cfg.stage2_prompt, S.data.schemas.blocks, `REQUEST:\n${r.request}\nSPEC:\n${JSON.stringify(r.spec, null, 2)}\nSYSTEM CATALOG:\n${cfg.systems}\nPRIMITIVE CATALOG:\n${cfg.primitives}`, tier, signal);
  r.blocks = b.value; r.modelApplied = b.model;
}
async function saveRun(r) { if (!S.db) return; try { const {_score, ...doc} = r; await S.db.doc("runs/" + r.id).set(JSON.parse(JSON.stringify(doc))); } catch (e) { r.error = (r.error ? r.error + "; " : "") + "not saved: " + (e.message || e.code); } }

/* ---------- Samples tab: each request and its expected result (label), for review ---------- */
const APP_NAME = {notes: "Notes app", blockstore: "Block store"};
const codes = xs => xs && xs.length ? xs.map(x => `<code>${esc(x)}</code>`).join(" ") : "None";
function sampleItem(l) {
  const one = l.request.split("\n")[0];
  const f0 = S.data.facts[l.id] || ""; let sheet = S.data.answer_sheets[l.id] || "";
  if (f0 && sheet.startsWith(f0)) sheet = sheet.slice(f0.length).trim(); /* the facts have their own line */
  const head = `<summary><span class="id">${esc(l.id)}</span><span class="tt"><b>${esc(one)}</b><small>${esc(l.note || "")}</small></span></summary>`;
  const req = `<div><div class="lbl">Request</div><p class="pre">${esc(l.request)}</p></div>`;
  const facts = S.data.facts[l.id] ? `<div><div class="lbl">Facts (given with the request)</div><p>${esc(S.data.facts[l.id])}</p></div>` : "";
  const ans = sheet ? `<div><div class="lbl">Answer sheet, more than the facts (the test user answers from it)</div><p>${esc(sheet)}</p></div>` : "";
  if (l.parts) return `<details>${head}<div class="body">${req}${facts}${ans}<div><div class="lbl">Expected result</div><p>One change or more for each part. Each part is scored with its own expected result: ${codes(l.parts)}.</p></div></div></details>`;
  const sys = Object.entries(l.systems).map(([k, v]) => `${k} (${v.join(" or ")})`);
  const rows = [
    ["Systems", codes(sys)], ["Optional systems", codes(l.optional_systems)], ["Links", codes(l.links)], ["Optional links", codes(l.links_ok)],
    ["Provider", codes(Object.entries(l.choose).map(([f, p]) => `${f}: ${p}`))], ["Changed, one of", codes(l.changed_any)], ["Changed, allowed", codes(l.changed_ok)],
    ["Reused", codes(l.reused)], ["New features", `<span class="num">${l.new_count[0] === l.new_count[1] ? l.new_count[0] : l.new_count.join(" to ")}</span> (information only)`], ["Gold steps", codes(l.ops)]];
  const beh = l.behaviors ? `<div><div class="lbl">Behaviors (user-visible)</div><ul>${l.behaviors.map(b => `<li>${esc(b)}</li>`).join("")}</ul></div>` : "";
  return `<details>${head}<div class="body">${req}${facts}${ans}${beh}<div><div class="lbl">Expected result</div>${table(["Test", "Expected"], rows)}</div></div></details>`;
}
function renderSamples() {
  const L = S.data.samples; const app = l => l.app || "notes";
  const groups = [["blockstore", "seen"], ["blockstore", "unseen"], ["notes", "seen"]].map(([a, st]) => [a, st, L.filter(l => app(l) === a && (l.set || "seen") === st)]).filter(g => g[2].length);
  const bs = L.filter(l => app(l) === "blockstore");
  $("#sampleTiles").innerHTML = [[bs.length, "block-store samples"], [bs.filter(l => l.set === "unseen").length, "unseen: never used to tune prompts"], [L.length - bs.length, "Notes app samples"]].map(([v, t]) => `<div class="stat"><b>${v}</b><span>${t}</span></div>`).join("");
  $("#sampleList").innerHTML = `<div class="fl">${groups.map(([a, st, ls], i) => `<details${i === 0 ? " open" : ""}><summary><span class="tt"><b>${APP_NAME[a]}: ${st} samples</b><small>${ls.length} samples</small></span></summary><div class="body"><div class="fl">${ls.map(sampleItem).join("")}</div></div></details>`).join("")}</div>`;
}

/* ---------- Runs tab ---------- */
function renderRunForm() {
  $("#samplePick").innerHTML = S.data.samples.map(s => `<label class="ck"><input type="checkbox" value="${esc(s.id)}" ${["P1", "M1", "N6"].includes(s.id) ? "checked" : ""}> <b>${esc(s.id)}</b> <span>${esc(s.request.split("\n")[0])}</span></label>`).join("");
  $("#runState").textContent = S.sample ? "" : "Runs need the model and the database. Open this page in Claude to run.";
  $("#runBtn").disabled = !S.sample || S.busy; optLine();
}
function optLine() {
  const n = document.querySelectorAll("#samplePick input:checked").length + ($("#ownReq").value.trim() ? 1 : 0);
  $("#optLine").textContent = `${n} sample${n === 1 ? "" : "s"} · ${$("#tier").selectedOptions[0].text} model · ${$("#reps").value} run${$("#reps").value === "1" ? "" : "s"} each`;
}
$("#optDd").addEventListener("change", optLine); $("#optDd").addEventListener("input", optLine);
/* progress of the running batch: one share bar, with a count for each state */
function showProg(jobsN) {
  const rs = S.runs.filter(r => r.batch === S.openBatch); assignParts(rs); const c = {pass: 0, miss: 0, fail: 0, wait: 0};
  rs.forEach(r => { const s = scoreRun(r); if (s.waiting) c.wait++; else if (s.error) c.fail++; else if (!s.fails.length && (!s.g || goldPass(s.g))) c.pass++; else c.miss++; });
  const todo = Math.max(jobsN - new Set(rs.map(r => r.rk)).size, 0); const sec = Math.round((Date.now() - S.t0) / 1000);
  const parts = [["pass", c.pass, "var(--ok)", "all pass"], ["miss", c.miss, "var(--warn)", "check fail or gold miss"], ["fail", c.fail, "var(--bad)", "error"], ["wait", c.wait, "var(--accent)", "waits for you"], ["todo", todo, "var(--line)", "runs to do"]];
  $("#prog").hidden = false;
  $("#progBar").innerHTML = parts.filter(x => x[1]).map(x => `<i style="flex:${x[1]};background:${x[2]}"></i>`).join("");
  $("#progTally").innerHTML = parts.map(x => `<span><i style="background:${x[2]}"></i>${x[3]} ${x[1]}</span>`).join("") + `<span>${sec} s</span>`;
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
  const reps = +$("#reps").value, tier = $("#tier").value;
  const cfg = {...S.cfg}; const cid = hash(KEYS.map(k => cfg[k]).join("\u0000"));
  const name = $("#bname").value.trim() || `Run ${new Date().toLocaleString([], {month: "short", day: "numeric", hour: "2-digit", minute: "2-digit"})}`;
  const batch = {id: "b" + Date.now().toString(36), name, at: Date.now(), tier, reps, config: cid, edited: KEYS.filter(k => cfg[k] !== S.repoCfg[k])};
  S.busy = true; S.stop = false; S.ac = new AbortController(); $("#runBtn").disabled = true; $("#stopBtn").hidden = false;
  S.configs[cid] = cfg;
  if (S.db) { try { await S.db.doc("configs/" + cid).set(cfg); await S.db.doc("batches/" + batch.id).set(batch); } catch (e) {} }
  S.batches.unshift(batch); S.openBatch = batch.id;
  const jobs = jobs0.flatMap(j => Array.from({length: reps}, (_, n) => ({...j, n})));
  const total = jobs.length; let done = 0; S.t0 = Date.now(); $("#optDd").open = false;
  const prog = () => { $("#runState").textContent = `${done} of ${total} runs done${S.stop ? " · stopped" : ""}`; showProg(total); }; prog(); renderRuns();
  const worker = async () => {
    while (jobs.length && !S.stop) {
      const j = jobs.shift();
      const rk = `${batch.id}.${j.sample}.${j.n}`; const base = {rk, batch: batch.id, sample: j.sample, n: j.n, model: tier, facts: j.facts, config: cid, at: Date.now()};
      let changes;
      const jc = appCfg(cfg, j.sample);
      try { changes = await split(j.request, j.facts, jc, tier, S.ac.signal); }
      catch (e) { const r = {...base, id: rk + ".C0", cid: "C0", title: "split", request: j.request, nChanges: 0, error: (e.code ? e.code + ": " : "") + (e.message || String(e))}; if (e.code === "rate_limited" || e.code === "not_granted") S.stop = true; S.runs.push(r); done++; prog(); renderRuns(); await saveRun(r); continue; }
      await Promise.all(changes.map(async ch => {
        const r = {...base, id: `${rk}.${ch.id}`, cid: ch.id, title: ch.title, request: ch.request, facts: ch.facts || "", depends_on: ch.depends_on, nChanges: changes.length, others: changes.filter(o => o !== ch).map(o => `- ${o.title}: ${o.request}`).join("\n")};
        try {
          await clarify(r, jc, tier, S.ac.signal);
          if (r.clarify.questions.length) r.waiting = true; /* OpenSpec rule: a material gap goes to you before the spec */
          else await finish(r, jc, tier, S.ac.signal);
        } catch (e) { r.error = (e.code ? e.code + ": " : "") + (e.message || String(e)); if (e.code === "rate_limited" || e.code === "not_granted") S.stop = true; }
        S.runs.push(r); renderRuns(); await saveRun(r);
      }));
      done++; prog(); renderRuns();
    }
  };
  await Promise.all([worker(), worker(), worker()]);
  S.busy = false; $("#runBtn").disabled = false; $("#stopBtn").hidden = true; prog(); renderRuns();
}
document.addEventListener("click", async e => {
  const b = e.target.closest("[data-answer]"); if (!b) return;
  const r = S.runs.find(x => x.id === b.dataset.answer); if (!r || !S.sample) return;
  const box = b.closest(".qform");
  r.clarify.questions.forEach(q => { const own = box.querySelector(`[data-q="${q.id}"]`).value.trim(); const pick = box.querySelector(`input[name="q_${r.id}_${q.id}"]:checked`)?.value; r.clarify.answers[q.id] = {answer: own || pick || q.recommended || q.options?.[0] || "", by: "you"}; });
  b.disabled = true; b.textContent = "Running...";
  const cfg = S.configs[r.config] || S.cfg;
  try { delete r.waiting; delete r._score; await finish(r, appCfg(cfg, r.sample), r.model, new AbortController().signal); } catch (er) { r.error = (er.code ? er.code + ": " : "") + (er.message || String(er)); }
  delete r._score; renderRuns(); await saveRun(r);
});

const ord = id => { const i = S.data.samples.findIndex(s => s.id === id); return i < 0 ? 999 : i; };
const TESTS = ["systems", "links", "provider", "changed", "reused", "new"];
const INFO = ["new"];
function goldPass(g) { return TESTS.every(k => INFO.includes(k) || g.tests[k]); } /* shown, not in "All gold": the number of new features depends on how finely the model cuts them */
function renderRuns() {
  const all = allRuns(); const bl = [...S.batches, ...BASE];
  const st = Object.fromEntries(bl.map(b => [b.id, batchStats(all.filter(r => r.batch === b.id))]));
  const rows = bl.map(b => { const t = st[b.id];
    return [`<button class="lnk" data-open="${esc(b.id)}">${esc(b.name)}</button>`, esc(b.tier), `<span class="num">${t.runs}${t.err ? ` (${t.err} failed)` : ""}${t.wait ? ` (${t.wait} wait)` : ""}</span>`, `<span class="num">${pct(t.chk, t.ok)}</span>`, `<span class="num">${pct(t.all, t.gN)}</span>`, `<span class="num">${pct(t.hit, t.tot)}</span>`, `<span class="num">${t.multi ? t.shapeSame + "/" + t.multi : "-"}</span>`, b.edited.length ? chip("warn", b.edited.length + " edited") : chip("ok", "repository")]; });
  $("#batchTable").innerHTML = table(["Batch", "Model", "Runs", "Checks pass", "All gold", "Step recall", "Same levels", "Config"], rows);
  $("#trend").innerHTML = bl.slice().sort((x, y) => (x.at || 0) - (y.at || 0)).map(b => { const t = st[b.id]; const v = t.gN ? Math.round(100 * t.all / t.gN) : 0;
    return `<div class="bar"><button class="lnk" data-open="${esc(b.id)}" style="font-size:13px;overflow:hidden;text-overflow:ellipsis;white-space:nowrap">${b.id === S.openBatch ? "▸ " : ""}${esc(b.name.split(" · ")[0])}</button><i style="width:${Math.max(v, 1)}%"></i><span class="num">${t.gN ? v + "%" : "-"}</span></div>`; }).join("");
  const b = bl.find(x => x.id === S.openBatch) || bl[0]; const t = st[b.id];
  const rs = all.filter(r => r.batch === b.id).sort((x, y) => ord(x.sample) - ord(y.sample) || String(x.model).localeCompare(y.model) || x.n - y.n);
  $("#batchHead").textContent = b.name;
  $("#batchStats").innerHTML = [[t.runs, "runs"], ...(t.gr ? [[pct(t.split, t.gr), "split right"]] : []), [pct(t.chk, t.ok), "checks pass"], [pct(t.all, t.gN), "all gold tests pass"], [pct(t.hit, t.tot), "gold steps found"]].map(([v, l]) => `<div class="stat"><b>${v}</b><span>${l}</span></div>`).join("");
  $("#runList").innerHTML = rs.map(runItem).join("") || `<p class="src">No runs yet.</p>`;
  fitAll();
}
document.addEventListener("click", e => { const o = e.target.closest("[data-open]")?.dataset.open; if (o) { S.openBatch = o; renderRuns(); $("#batchHead").scrollIntoView({behavior: "smooth", block: "start"}); } });
const stepsText = b => b.compose.map(c => `${c.feature}:\n` + c.steps.map(x => `  - ${x.op}: ${x.arg}${x.note ? "  (note: " + x.note + ")" : ""}${x.lines.length ? "   # " + x.lines.join(", ") : ""}`).join("\n")).join("\n");
function questionsHTML(r) {
  const c = r.clarify; if (!c) return "";
  const facts = c.facts ? `<p class="src">Facts: ${esc(c.facts)}</p>` : "";
  if (r.waiting) return `<div class="qform"><div class="lbl">Questions · the spec waits for your answers</div>${facts}${c.questions.map(q => `<fieldset class="qa"><legend><b>${esc(q.id)}</b> ${esc(q.question)}${q.why ? ` <span class="src">${esc(q.why)}</span>` : ""}</legend>${(q.options || []).map((o, i) => `<label class="opt"><input type="radio" name="q_${esc(r.id)}_${esc(q.id)}" value="${esc(o)}" ${o === q.recommended || (!q.recommended && !i) ? "checked" : ""}> ${esc(o)}${o === q.recommended ? " (recommended)" : ""}</label>`).join("")}<input type="text" data-q="${esc(q.id)}" placeholder="Or write your own answer"></fieldset>`).join("")}<button class="btn" data-answer="${esc(r.id)}" ${S.sample ? "" : "disabled"}>Continue with these answers</button></div>`;
  if (r.asked) return `<div><div class="lbl">Questions · the spec waits for the user</div>${facts}${table(["ID", "Question", "Options"], c.questions.map(q => [`<code>${esc(q.id)}</code>`, esc(q.question), esc((q.options || []).join(" | "))]))}</div>`;
  const rows = c.questions.map(q => { const tu = (r.answers || []).find(x => x.id === q.id); const a = c.answers?.[q.id] || (tu ? {answer: tu.answer, by: "test user"} : {}); const by = a.by || "default"; return [`<code>${esc(q.id)}</code>`, esc(q.question), by === "open" ? esc("Open: " + (q.options || []).join(" | ")) : esc(a.answer ?? q.default_answer), chip(by === "you" || by === "test user" ? "ok" : by === "open" ? "warn" : "info", by)]; });
  return `<div><div class="lbl">Questions · ${c.questions.length}</div>${facts}${rows.length ? table(["ID", "Question", "Answer", "By"], rows) : "<p>No questions.</p>"}${c.assumptions.length ? `<ul class="src">${c.assumptions.map(a => `<li>${esc(a)}</li>`).join("")}</ul>` : ""}</div>`;
}
function runItem(r) {
  const s = scoreRun(r); const req = r.request || labelOf(r.sample)?.request || "";
  const sub = r.cid ? `${r.cid} of ${r.nChanges}: ${r.title}${r.part && r.part !== r.sample ? ` (${r.part})` : ""}` : req.split("\n")[0];
  const head = (sum, chips) => `<summary><span class="id">${esc(r.sample)}</span><span class="tt"><b>${esc(r.model)} · run ${(r.n ?? 0) + 1}${sum}</b><small>${esc(sub)}</small></span><span class="chips">${chips}</span></summary>`;
  if (r.asked) return `<details>${head(" · asks the user", chip("warn", "asks the user"))}<div class="body"><p class="pre">${esc(req)}</p>${questionsHTML(r)}</div></details>`;
  if (s.waiting) return `<details open>${head(" · waits for answers", chip("warn", "waits for you"))}<div class="body"><p class="pre">${esc(req)}</p>${questionsHTML(r)}</div></details>`;
  if (s.error) return `<details>${head("", chip("bad", "error"))}<div class="body"><p class="pre">${esc(req)}</p><p>${esc(s.error)}</p>${questionsHTML(r)}</div></details>`;
  const miss = s.g ? TESTS.filter(k => !s.g.tests[k] && !INFO.includes(k)) : null;
  const mg = r.mergedBlocks ? " (all changes)" : "";
  const gchip = !s.g ? chip("info", r.cid ? "no labelled part" : "no labels") : miss.length ? chip("warn", miss.length + " gold miss" + mg) : chip("ok", "gold pass" + mg);
  const cchip = s.fails.length ? chip("bad", s.fails.length + " check fail") : chip("ok", "checks pass");
  const b = r.blocks, sp = r.spec;
  const feats = b.features.map(f => [esc(f.system), `<code>${esc(f.id)}</code>`, chip(f.status === "new" ? "ok" : f.status === "changed" ? "info" : "warn", f.status), esc(f.lines.join(", ") || "-")]);
  const scope = `systems:\n${b.scope.systems.map(x => `  - ${x.id}: ${x.role}, ${x.change}`).join("\n")}\nlinks:\n${b.scope.links.map(l => `  - ${l.from} -> ${l.to}.${l.uses}`).join("\n") || "  []"}${b.choose.length ? "\nchoose:\n" + b.choose.map(c => `  - ${c.feature}: ${c.pick}   # ${c.rule}: ${c.reason}`).join("\n") : ""}`;
  return `<details>${head(` · ${esc(sp.change_type)} → ${esc(sp.target)}`, cchip + gchip)}<div class="body">
    <div><div class="lbl">Request</div><p class="pre">${esc(req)}</p></div>
    ${questionsHTML(r)}
    <div><div class="lbl">Spec · ${sp.requirements.length} EARS lines${(r.stage1?.confidence ?? sp.confidence) != null ? ` · confidence ${r.stage1?.confidence ?? sp.confidence}` : ""}</div>${table(["ID", "Line"], sp.requirements.map(q => [`<code>${esc(q.id)}</code>`, esc(q.text)]))}</div>
    <div><div class="lbl">Level 1 · scope and provider</div>${cb("scope.yaml", "YAML", scope)}</div>
    <div><div class="lbl">Level 2 · features</div>${table(["System", "Feature", "Status", "Lines"], feats)}</div>
    <div><div class="lbl">Level 3 · steps</div>${cb("compose.yaml", "YAML", stepsText(b))}</div>
    ${b.drafts.primitives.length || b.drafts.systems.length ? `<div><div class="lbl">Drafts</div>${cb("drafts.yaml", "YAML", yml(b.drafts))}</div>` : ""}
    <div><div class="lbl">Checks</div>${s.fails.length ? `<ul>${s.fails.map(f => `<li>${esc(f)}</li>`).join("")}</ul>` : "<p>All checks pass.</p>"}</div>
    ${s.g ? `<div><div class="lbl">Gold tests · steps ${s.g.hit} of ${s.g.tot} found, ${s.g.nOps} given</div><p>${TESTS.map(k => chip(s.g.tests[k] ? "ok" : "bad", k)).join(" ")}</p></div>` : ""}
    <details class="raw"><summary>Full JSON output</summary>${cb(r.id + ".json", "JSON", JSON.stringify({clarify: r.clarify, spec: sp, stage1: r.stage1, blocks: b}, null, 2))}</details>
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
