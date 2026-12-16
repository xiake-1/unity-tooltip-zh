// REA 能力探针：直接 stdio 驱动 rea-agents MCP server，列工具并尝试一次无引擎调用。
// 用法：node rea-probe.mjs
import { spawn } from "node:child_process";
import { readFileSync } from "node:fs";
import { join } from "node:path";

const entry = join(process.env.APPDATA, "npm", "node_modules", "rea-agents", "scripts", "rea.mjs");
const child = spawn(process.execPath, [entry, "--mcp"], { stdio: ["pipe", "pipe", "pipe"] });

let buf = "";
const pending = new Map();
let nextId = 1;

function send(method, params) {
  const id = nextId++;
  const msg = { jsonrpc: "2.0", id, method, params };
  child.stdin.write(JSON.stringify(msg) + "\n");
  return new Promise((resolve, reject) => {
    pending.set(id, { resolve, reject });
    setTimeout(() => { if (pending.has(id)) { pending.delete(id); reject(new Error("timeout " + method)); } }, 60000);
  });
}
function notify(method, params) {
  child.stdin.write(JSON.stringify({ jsonrpc: "2.0", method, params }) + "\n");
}

child.stdout.on("data", (d) => {
  buf += d.toString();
  let nl;
  while ((nl = buf.indexOf("\n")) >= 0) {
    const line = buf.slice(0, nl).trim();
    buf = buf.slice(nl + 1);
    if (!line) continue;
    let msg;
    try { msg = JSON.parse(line); } catch { continue; }
    if (msg.id !== undefined && pending.has(msg.id)) {
      const p = pending.get(msg.id);
      pending.delete(msg.id);
      if (msg.error) p.reject(new Error(JSON.stringify(msg.error)));
      else p.resolve(msg.result);
    }
  }
});
child.stderr.on("data", (d) => {
  const s = d.toString().trim();
  if (s) console.error("[rea stderr]", s.slice(0, 300));
});

try {
  const init = await send("initialize", {
    protocolVersion: "2024-11-05",
    capabilities: {},
    clientInfo: { name: "rea-probe", version: "0.0.1" },
  });
  console.log("server:", JSON.stringify(init.serverInfo || init.capabilities || {}).slice(0, 200));
  notify("notifications/initialized", {});
  const tools = await send("tools/list", {});
  const names = (tools.tools || []).map((t) => t.name);
  console.log("tool count:", names.length);
  const groups = {};
  for (const n of names) {
    const g = n.split("_")[0] || n;
    groups[g] = (groups[g] || 0) + 1;
  }
  console.log("groups:", JSON.stringify(groups));
  const { writeFileSync } = await import("node:fs");
  writeFileSync(new URL("./rea-tools.json", import.meta.url), JSON.stringify(names, null, 1));
  console.log("saved rea-tools.json; relevant names:", names.filter((n) => /open|load|analyze|string|binary|identify/.test(n)).join(", "));
} catch (e) {
  console.error("PROBE ERROR:", e.message);
} finally {
  child.kill();
  process.exit(0);
}
