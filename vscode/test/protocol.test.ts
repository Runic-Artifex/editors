import { test, expect } from "bun:test";
import { ServerCommands, advertisedCommands, commandSource, initializationOptions, refactoringRoute, renameOffset, raxProtocol, serverNames, serverNamespace, type Refactoring } from "../src/protocol.js";
import { librarySchemes } from "../src/libraries.js";
import { isContentModified, outdatedActionMessage, refusedActionMessage, resolveOutdatedOnce, retryContentModified, unlistedActionMessage, untilFound, untilListed } from "../src/refactor-retry.js";

// The initialize results of Translations 0.13 (no experimental.rax) and 0.14 with the opt-in, as the servers send them.
const commands = ["rax.extractGroup", "rax.inlineResource", "rax.markReviewed", "rax.preview", "rax.renameInput", "rax.renameSlot", "rax.renameResource", "rax.renderPreview"];
const v1 = { capabilities: { renameProvider: true, executeCommandProvider: { commands } }, serverInfo: { name: "Runic Artifex RAMF2", version: "1" } };
const v2 = { capabilities: { renameProvider: { prepareProvider: true }, executeCommandProvider: { commands },
  experimental: { rax: { protocol: 2, commands, requests: ["rax/documentInfo", "rax/libraryCatalogs", "rax/libraryDocument", "rax/message"] } } },
  serverInfo: { name: "Runic Artifex RAMF2", version: "0.14.0" } };

// Translations 0.16, the language server of a 0.24 project, answers in the former spelling only; its initialize result as
// v0.16.0's language server writes it (D101.1). Translations 0.17 answers v2 above when the client sends both spellings.
const formerCommands = ["runic.extractGroup", "runic.inlineResource", "runic.markReviewed", "runic.preview", "runic.renameInput", "runic.renameSlot", "runic.renameResource", "runic.renderPreview"];  // rax-rename: keep
const formerRequests = ["runic/documentInfo", "runic/libraryCatalogs", "runic/libraryDocument", "runic/message"];  // rax-rename: keep
const v016 = { capabilities: { renameProvider: { prepareProvider: true }, executeCommandProvider: { commands: formerCommands },
  experimental: { "runic": { protocol: 2, commands: formerCommands, requests: formerRequests } } } };  // rax-rename: keep

test("the client sends its initialization options in both spellings, for Translations 0.17 and 0.16 (D101.1)", () => {
  expect(initializationOptions()).toEqual({ raxConfigurationSync: true, raxProtocol: 2, "runicConfigurationSync": true, "runicProtocol": 2 });  // rax-rename: keep
});

test("the client uses the spelling the server advertises: experimental.rax (Translations 0.17) or the former one (0.16)", () => {
  expect(serverNamespace(v2)).toBe("rax");
  expect(serverNamespace(v016)).toBe("runic");  // rax-rename: keep
  expect(raxProtocol(v016)).toBe(2);
  expect(advertisedCommands(v016)).toEqual(formerCommands);
  // Both advertised: the current one. Neither (Translations 0.13): the spelling of its commands, else the current one.
  expect(serverNamespace({ capabilities: { experimental: { rax: { protocol: 2 }, "runic": { protocol: 2 } } } })).toBe("rax");  // rax-rename: keep
  expect(serverNamespace(v1)).toBe("rax");
  expect(serverNamespace({ capabilities: { executeCommandProvider: { commands: formerCommands } } })).toBe("runic");  // rax-rename: keep
  expect(serverNamespace({ capabilities: { experimental: { "runic": true } } })).toBe("rax");  // rax-rename: keep
  expect(serverNamespace(undefined)).toBe("rax");
});

test("every request and command the client sends is one the server advertises, in either spelling", () => {
  const current = serverNames(serverNamespace(v2)), former = serverNames(serverNamespace(v016));
  expect([current.request("message"), current.command("preview"), current.libraryScheme]).toEqual(["rax/message", "rax.preview", "rax-library"]);
  expect([former.request("message"), former.command("preview"), former.libraryScheme]).toEqual(["runic/message", "runic.preview", "runic-library"]);  // rax-rename: keep
  for (const [result, names] of [[v2, current], [v016, former]] as const) {
    const advertised = (result.capabilities.experimental as Record<string, { requests: string[] }>)[names.namespace];
    for (const request of ["documentInfo", "libraryCatalogs", "libraryDocument", "message"]) expect(advertised.requests).toContain(names.request(request));
    for (const command of ["preview", "renderPreview", "renameInput", "renameSlot", "renameResource", "extractGroup", "inlineResource"]) expect(advertisedCommands(result)).toContain(names.command(command));
    expect(librarySchemes).toContain(names.libraryScheme);
  }
  expect(refactoringRoute(1, "renameInput", former)).toEqual({ kind: "command", command: "runic.renameInput" });  // rax-rename: keep
  expect(refactoringRoute(1, "renameInput", current)).toEqual({ kind: "command", command: "rax.renameInput" });
});

test("the protocol is experimental.rax.protocol, and 1 for a server that advertises none", () => {
  expect(raxProtocol(v2)).toBe(2);
  expect(raxProtocol(v1)).toBe(1);
  expect(raxProtocol(undefined)).toBe(1);
  expect(raxProtocol({ capabilities: {} })).toBe(1);
  // A later revision is reported as such; malformed values fall back to protocol 1.
  expect(raxProtocol({ capabilities: { experimental: { rax: { protocol: 3 } } } })).toBe(3);
  for (const protocol of ["2", 0, 1.5, null, -2]) expect(raxProtocol({ capabilities: { experimental: { rax: { protocol } } } })).toBe(1);
  expect(raxProtocol({ capabilities: { experimental: { rax: true } } })).toBe(1);
  expect(raxProtocol({ capabilities: { experimental: "rax" } })).toBe(1);
});

test("advertised commands are the executeCommandProvider's strings", () => {
  expect(advertisedCommands(v1)).toEqual(commands);
  expect(advertisedCommands(v2)).toEqual(commands);
  expect(advertisedCommands({ capabilities: { executeCommandProvider: { commands: ["rax.preview", 3, null] } } })).toEqual(["rax.preview"]);
  expect(advertisedCommands({ capabilities: {} })).toEqual([]);
  expect(advertisedCommands(undefined)).toEqual([]);
});

test("protocol 1 runs the rax.* commands; protocol 2 uses rename and the code action of each kind", () => {
  const all: Refactoring[] = ["renameInput", "renameSlot", "renameResource", "extractGroup", "inlineResource"];
  for (const refactoring of all) expect(refactoringRoute(1, refactoring)).toEqual({ kind: "command", command: `rax.${refactoring}` });
  for (const protocol of [2, 3]) {
    expect(refactoringRoute(protocol, "renameInput")).toEqual({ kind: "rename" });
    expect(refactoringRoute(protocol, "renameSlot")).toEqual({ kind: "rename" });
    expect(refactoringRoute(protocol, "renameResource")).toEqual({ kind: "rename" });
    expect(refactoringRoute(protocol, "extractGroup")).toEqual({ kind: "codeAction", codeActionKind: "refactor.extract", apply: "first" });
    expect(refactoringRoute(protocol, "inlineResource")).toEqual({ kind: "codeAction", codeActionKind: "refactor.inline", apply: "ifSingle" });
  }
});

test("the rename position is the first character of an input or slot name", () => {
  const message = "payment =\n  .input {$count :integer}\n  .input {$counter :string}\n  * {{{#action ref=retry}Retry{/action} {#icon ref=|retry-later|/} {#link ref = terms}x{/link} $count.total {$count}}}";
  const at = (part: "Input" | "Slot", name: string) => { const offset = renameOffset(message, part, name); return offset === undefined ? undefined : message.slice(offset, offset + name.length + 1); };
  expect(at("Input", "count")).toBe("count ");
  expect(renameOffset(message, "Input", "count")).toBe(message.indexOf("$count") + 1);
  expect(at("Input", "counter")).toBe("counter ");
  expect(renameOffset(message, "Input", "missing")).toBeUndefined();
  // A slot is an option value of ref=, quoted or not; `retry` is not `retry-later`.
  expect(renameOffset(message, "Slot", "retry")).toBe(message.indexOf("ref=retry") + 4);
  expect(renameOffset(message, "Slot", "retry-later")).toBe(message.indexOf("|retry-later|") + 1);
  expect(renameOffset(message, "Slot", "terms")).toBe(message.indexOf("terms}"));
  expect(renameOffset("{#a xref=retry}", "Slot", "retry")).toBeUndefined();
  expect(renameOffset("{$x :string ref=$retry}", "Slot", "retry")).toBeUndefined();
  // Names are matched literally.
  expect(renameOffset("{$a.b} {$aXb}", "Input", "a.b")).toBe(2);
  expect(renameOffset("{$aXb}", "Input", "a.b")).toBeUndefined();
});

test("server commands are registered once across clients and route by their source URI", async () => {
  const registered: string[] = [];
  const handlers = new Map<string, (...args: unknown[]) => Promise<unknown>>();
  let disposed = 0;
  const routed: [string, unknown[]][] = [];
  const registry = new ServerCommands((command, run) => {
    if (handlers.has(command)) throw new Error(`command '${command}' already exists`);
    registered.push(command); handlers.set(command, run);
    return { dispose: () => { disposed++; handlers.delete(command); } };
  }, async (command, args) => { routed.push([command, args]); return commandSource(args); });
  // Two workspace folders, each with its own client, advertise the same commands.
  registry.add(advertisedCommands(v1));
  registry.add(advertisedCommands(v2));
  expect(registry.add(["rax.preview", "rax.future"])).toEqual([]);
  expect(registered).toEqual([...commands, "rax.future"]);
  expect(registry.commands).toEqual([...commands, "rax.future"].sort());
  expect(await handlers.get("rax.markReviewed")!("file:///b/de.ramf2", "payment", "de")).toBe("file:///b/de.ramf2");
  expect(routed).toEqual([["rax.markReviewed", ["file:///b/de.ramf2", "payment", "de"]]]);
  registry.dispose();
  expect(disposed).toBe(commands.length + 1);
  expect(registry.commands).toEqual([]);
  // After a dispose (deactivation), registering again starts over without a duplicate.
  registry.add(["rax.preview"]);
  expect(handlers.has("rax.preview")).toBe(true);
});

test("a command another extension registered is reported, and the others are registered", () => {
  const taken = new Set(["rax.preview"]);
  const registry = new ServerCommands(command => {
    if (taken.has(command)) throw new Error(`command '${command}' already exists`);
    taken.add(command);
    return { dispose: () => taken.delete(command) };
  }, async () => undefined);
  expect(registry.add(["rax.preview", "rax.markReviewed"])).toEqual(["rax.preview: command 'rax.preview' already exists"]);
  expect(registry.commands).toEqual(["rax.markReviewed"]);
});

test("a command without a source URI is refused", () => {
  expect(() => commandSource([])).toThrow("names no source document");
  expect(() => commandSource([3])).toThrow("names no source document");
  expect(commandSource(["file:///a/en.ramf2", ["shop"]])).toBe("file:///a/en.ramf2");
});

// A code action resolve the server rejects as outdated (#32): once more, then a warning instead of a silent no-op.
class Outdated extends Error {}
const action = { title: "Inline into ../en.ramf2" };
function host() {
  const warnings: string[] = [];
  return { warnings, outdated: (error: unknown) => error instanceof Outdated, warn: (message: string) => { warnings.push(message); }, pause: 1 };
}

test("an outdated resolve runs once more and its result is used", async () => {
  const h = host(); let calls = 0;
  const resolved = await resolveOutdatedOnce(action, async () => { if (++calls === 1) throw new Outdated(); return { ...action, edit: true }; }, h);
  expect(resolved).toEqual({ ...action, edit: true });
  expect(calls).toBe(2);
  expect(h.warnings).toEqual([]);
});

test("a resolve that stays outdated warns with the action's title and applies nothing", async () => {
  const h = host(); let calls = 0;
  const resolved = await resolveOutdatedOnce(action, async () => { calls++; throw new Outdated(); }, h);
  expect(resolved).toBe(action);
  expect(calls).toBe(2);
  expect(h.warnings).toEqual([outdatedActionMessage(action.title)]);
  expect(h.warnings[0]).toContain('"Inline into ../en.ramf2" was not applied');
});

test("a refused resolve warns at once with the server's reason and applies nothing (#38)", async () => {
  const h = host(); let calls = 0;
  // vscode-languageclient rethrows the server's ResponseError (RequestFailed, -32803) of codeAction/resolve.
  const refusal = Object.assign(new Error("Every locale must define the group 'orphan' before it can be extracted."), { code: -32803 });
  const resolved = await resolveOutdatedOnce({ title: "Extract group 'orphan' to orphan/en.ramf2" }, async () => { calls++; throw refusal; }, h);
  expect(resolved).toEqual({ title: "Extract group 'orphan' to orphan/en.ramf2" });
  expect(calls).toBe(1);
  expect(h.warnings).toEqual([`Runic Artifex: "Extract group 'orphan' to orphan/en.ramf2" was not applied: Every locale must define the group 'orphan' before it can be extracted.`]);
  // A host with its own refusal channel gets the refusal there, and a plain JSON-RPC error object reads the same.
  const refused: string[] = [];
  await resolveOutdatedOnce(action, async () => { throw { code: -32602, message: "Use an identifier." }; }, { ...h, refused: message => { refused.push(message); } });
  expect(refused).toEqual([refusedActionMessage(action.title, new Error("Use an identifier."))]);
  expect(refused[0]).toBe('Runic Artifex: "Inline into ../en.ramf2" was not applied: Use an identifier.');
  expect(refusedActionMessage(action.title, new Error(""))).toBe('Runic Artifex: "Inline into ../en.ramf2" was not applied.');
});

test("a read the server answers with ContentModified is sent again, other errors are not (#40)", async () => {
  let calls = 0;
  expect(await retryContentModified(async () => { if (++calls < 3) throw { code: -32801, message: "Document content changed while the request was pending." }; return "info"; }, 4, 1)).toBe("info");
  expect(calls).toBe(3);
  calls = 0;
  // vscode-languageclient can also reject with an Error that carries only the server's message.
  await expect(retryContentModified(async () => { calls++; throw new Error("Document content changed while the request was pending."); }, 3, 1)).rejects.toThrow("content changed");
  expect(calls).toBe(3);
  calls = 0;
  const refusal = new Error("Place the cursor in a Runic Artifex MF2 resource.");
  await expect(retryContentModified(async () => { calls++; throw refusal; }, 4, 1)).rejects.toBe(refusal);
  expect(calls).toBe(1);
});

test("an empty code action listing is asked for again, briefly (#40)", async () => {
  let calls = 0;
  expect(await untilListed(async () => ++calls < 3 ? [] : ["Inline into ../en.ramf2"], 6, 1)).toEqual(["Inline into ../en.ramf2"]);
  expect(calls).toBe(3);
  calls = 0;
  expect(await untilListed(async () => { calls++; return undefined; }, 4, 1)).toEqual([]);
  expect(calls).toBe(4);
});

test("an outline read as empty after a save is read again, within its bound (#40)", async () => {
  let calls = 0;
  // CI: the documentSymbol answer was ContentModified, which the client reads as an empty outline.
  const outline = async () => ++calls < 3 ? [] : [{ detail: "profile" }];
  expect(await untilFound(async () => (await outline()).find(item => item.detail === "profile"), 12, 1)).toEqual({ detail: "profile" });
  expect(calls).toBe(3);
  calls = 0;
  expect(await untilFound(async () => { calls++; return undefined; }, 5, 1)).toBeUndefined();
  expect(calls).toBe(5);
  expect(unlistedActionMessage("Extract Group")).toBe("Runic Artifex: Extract Group is not available here: the language server listed no such action at the cursor. Run it again once the server has read the file.");
});

test("a cancellation is rethrown without a message, and a first-time success passes through", async () => {
  const h = host(); let calls = 0;
  const cancellation = new Error("Canceled");
  await expect(resolveOutdatedOnce(action, async () => { calls++; throw cancellation; }, { ...h, cancelled: error => error === cancellation })).rejects.toBe(cancellation);
  expect(calls).toBe(1);
  expect(await resolveOutdatedOnce(action, async () => undefined, h)).toBe(action);
  expect(h.warnings).toEqual([]);
});

test("ContentModified is the JSON-RPC code -32801", () => {
  expect(isContentModified({ code: -32801, message: "Document content changed while the request was pending." })).toBe(true);
  expect(isContentModified({ code: -32803 })).toBe(false);
  expect(isContentModified(new Error("x"))).toBe(false);
  expect(isContentModified(undefined)).toBe(false);
});
