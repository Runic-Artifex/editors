using System;
using System.Collections.Generic;
using System.Linq;

namespace RunicArtifex.DevKit.VisualStudio.Core;

/// <summary>
/// The spelling of the Runic Artifex protocol's names (D101.1), with the rules of VS Code's <c>vscode/src/protocol.ts</c>.
/// Translations 0.17 answers <c>rax/…</c> requests and <c>rax.…</c> commands and advertises <c>experimental.rax</c>.
/// Translations 0.16, which the tool manifest of a 0.24 project starts, answers only the former spelling
/// (<see cref="FormerNamespace"/>: its requests, commands and library scheme) and advertises it under
/// <c>experimental</c>. The client sends its initialization options in both spellings, then uses the one the server
/// advertises, through 1.0.x (D079.13, D093.5); Translations 0.17 reads either and answers in the current one when both
/// are sent (D096.5). Visual Studio's client does not hand the initialize result to the extension, so the connection's
/// <see cref="LspTracer"/> passes the server's messages to <see cref="Observe"/> until it has read it.
/// </summary>
public sealed class ServerNames
{
    public const string CurrentNamespace = "rax";
    public const string FormerNamespace = "runic";  // rax-rename: keep
    private const string FormerProtocolOption = "runicProtocol";  // rax-rename: keep
    private const string FormerConfigurationSyncOption = "runicConfigurationSync";  // rax-rename: keep
    /// <summary>The built-in markup's namespaces: the current one, and the former one of a 0.24 project's messages.</summary>
    private static readonly string[] BuiltInMarkupPrefixes = { "rax:", "runic:" };  // rax-rename: keep

    private volatile string current = CurrentNamespace;
    private volatile bool known;

    /// <summary>The spelling the server advertised; the current one until its initialize result is read.</summary>
    public string Namespace => current;
    /// <summary>Whether the server's initialize result was read.</summary>
    public bool Known => known;
    public string Request(string name) => Namespace + "/" + name;
    public string Command(string name) => Namespace + "." + name;
    public string LibraryScheme => Namespace + "-library";

    /// <summary>The initialization options, in both spellings: the configuration synchronization opt-in and the protocol.</summary>
    public static IReadOnlyDictionary<string, object> InitializationOptions(int protocol = 2) => new Dictionary<string, object>
    {
        ["raxConfigurationSync"] = true, ["raxProtocol"] = protocol,
        [FormerConfigurationSyncOption] = true, [FormerProtocolOption] = protocol,
    };

    /// <summary>A new connection: the spelling is read again from its initialize result.</summary>
    public void Reset() { current = CurrentNamespace; known = false; }

    /// <summary>
    /// A message the server sent. The initialize response (a <c>result</c> with <c>capabilities</c>) sets the spelling;
    /// every other message is ignored. True when it was the initialize response.
    /// </summary>
    public bool Observe(string json)
    {
        Dictionary<string, object?>? message;
        try { message = Json.Object(Json.Parse(json)); }
        catch (Exception error) when (error is FormatException or InvalidOperationException or ArgumentException) { return false; }
        if (message == null || message.ContainsKey("method") || Json.Object(Json.Get(message, "result")) is not { } result) return false;
        if (Json.Object(Json.Get(result, "capabilities")) is not { } capabilities) return false;
        current = FromCapabilities(capabilities);
        known = true;
        return true;
    }

    /// <summary>
    /// The spelling a server's capabilities advertise: <c>experimental.rax</c>, else the former entry. A server that
    /// advertises neither (Translations 0.13) is read by the spelling of its advertised commands, else the current one.
    /// </summary>
    public static string FromCapabilities(Dictionary<string, object?> capabilities)
    {
        var experimental = Json.Object(Json.Get(capabilities, "experimental"));
        if (Json.Object(Json.Get(experimental, CurrentNamespace)) != null) return CurrentNamespace;
        if (Json.Object(Json.Get(experimental, FormerNamespace)) != null) return FormerNamespace;
        var commands = Json.Array(Json.Get(Json.Object(Json.Get(capabilities, "executeCommandProvider")), "commands")) ?? new List<object?>();
        return commands.OfType<string>().Any(command => command.StartsWith(FormerNamespace + ".", StringComparison.Ordinal)) ? FormerNamespace : CurrentNamespace;
    }

    /// <summary>A built-in markup name without its namespace (<c>strong</c> for <c>rax:strong</c>), or null for other markup.</summary>
    public static string? BuiltInMarkup(string? name)
    {
        if (name == null) return null;
        string? prefix = BuiltInMarkupPrefixes.FirstOrDefault(candidate => name.StartsWith(candidate, StringComparison.Ordinal));
        return prefix == null ? null : name.Substring(prefix.Length);
    }
}
