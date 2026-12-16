// REA 引擎可用性测试：open Unity.exe → list_strings/search_strings 查 gravity 文档串。
// 用法：node rea-open-test.mjs [binary-path]
import { spawn } from "node:child_process";
import { join } from "node:path";

const entry = join(process.env.APPDATA, "npm", "node_modules", "rea-agents", "scripts", "rea.mjs");
const target = process.argv[2] || "D:\\Soft\\Work\\Unity\\UnityEditor\\2022.3.62f3c1\\Editor\\Unity.exe";

const child = spawn(process.execPath, [entry, "--mcp"], { stdio: ["pipe", "pipe", "pipe"] });
let buf = "";
const pending = new Map();
let nextId = 1;
function send(method, params, timeoutMs = 120000) {
  const id = nextId++;
  child.stdin.write(JSON.stringify({ jsonrpc: "2.0", id, method, params }) + "\n");
  return new Promise((resolve, reject) => {
    pending.set(id, { resolve, reject });
    setTimeout(() => { if (pending.has(id)) { pending.delete(id); reject(new Error("timeout " + method)); } }, timeoutMs);
  });
}
function notify(method, params) { child.stdin.write(JSON.stringify({ jsonrpc: "2.0", method, params }) + "\n"); }
child.stdout.on("data", (d) => {
  buf += d.toString();
  let nl;
  while ((nl = buf.indexOf("\n")) >= 0) {
    const line = buf.slice(0, nl).trim(); buf = buf.slice(nl + 1);
    if (!line) continue;
    let msg; try { msg = JSON.parse(line); } catch { continue; }
    if (msg.id !== undefined && pending.has(msg.id)) {
      const p = pending.get(msg.id); pending.delete(msg.id);
      if (msg.error) p.reject(new Error(JSON.stringify(msg.error).slice(0, 400)));
      else p.resolve(msg.result);
    }
  }
});
child.stderr.on("data", () => {});

function textOf(result) {
  if (!result) return "";
  if (typeof result === "string") return result;
  if (result.content && Array.isArray(result.content)) return result.content.map((c) => c.text || "").join("\n");
  return JSON.stringify(result).slice(0, 800);
}

try {
  await send("initialize", { protocolVersion: "2024-11-05", capabilities: {}, clientInfo: { name: "rea-open-test", version: "0.0.1" } }, 60000);
  notify("notifications/initialized", {});
  const tools = await send("tools/list", {});
  const schemas = {};
  for (const t of tools.tools || []) schemas[t.name] = t.inputSchema;
  console.log("open_binary schema:", JSON.stringify(schemas["open_binary"] || {}).slice(0, 400));
  console.log("search_strings schema:", JSON.stringify(schemas["search_strings"] || {}).slice(0, 400));

  const openRes = await send("tools/call", { name: "open_binary", arguments: { path: target } });
  console.log("OPEN:", textOf(openRes).slice(0, 600));

  const ss = await send("tools/call", { name: "search_strings", arguments: { pattern: "gravity applied to all rigid bodies", mode: "literal" } });
  console.log("SEARCH:", textOf(ss).slice(0, 600));

  const close = await send("tools/call", { name: "close_binary", arguments: {} });
  console.log("CLOSE:", textOf(close).slice(0, 200));
} catch (e) {
  console.error("TEST ERROR:", e.message);
} finally {
  child.kill();
  process.exit(0);
}
