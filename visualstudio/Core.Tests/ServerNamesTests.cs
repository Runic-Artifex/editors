using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TUnit.Core;

namespace RunicArtifex.DevKit.VisualStudio.Core.Tests;

/// <summary>
/// The language server's spelling (D101.1): DevKit 0.25 talks to Translations 0.17 (<c>experimental.rax</c>) and to the
/// Translations 0.16 server of a 0.24 project (the former spelling), reading which one from the initialize response.
/// </summary>
public class ServerNamesTests
{
    private static byte[] Frame(string json)
    {
        byte[] body = Encoding.UTF8.GetBytes(json);
        return Encoding.ASCII.GetBytes($"Content-Length: {body.Length}\r\n\r\n").Concat(body).ToArray();
    }

    // The initialize responses as the servers write them: 0.17 when the client sends both spellings, and 0.16 (v0.16.0's
    // language server), which knows only the former names. The former ones are plain literals on marked lines.
    private const string Translations017 = """{"jsonrpc":"2.0","id":0,"result":{"capabilities":{"executeCommandProvider":{"commands":["rax.extractGroup","rax.inlineResource","rax.markReviewed","rax.preview","rax.renameInput","rax.renameSlot","rax.renameResource","rax.renderPreview"]},"experimental":{"rax":{"protocol":2,"commands":["rax.preview"],"requests":["rax/documentInfo","rax/libraryCatalogs","rax/libraryDocument","rax/message"]}}},"serverInfo":{"name":"Runic Artifex RAMF2","version":"0.17.0"}}}""";
    private const string Translations016 = "{\"jsonrpc\":\"2.0\",\"id\":0,\"result\":{\"capabilities\":{\"executeCommandProvider\":{\"commands\":[\"runic.extractGroup\",\"runic.inlineResource\",\"runic.markReviewed\",\"runic.preview\",\"runic.renameInput\",\"runic.renameSlot\",\"runic.renameResource\",\"runic.renderPreview\"]},\"experimental\":{\"runic\":{\"protocol\":2,\"commands\":[\"runic.preview\"],\"requests\":[\"runic/documentInfo\",\"runic/libraryCatalogs\",\"runic/libraryDocument\",\"runic/message\"]}}},\"serverInfo\":{\"name\":\"Runic RMF2\",\"version\":\"0.16.0\"}}}";  // rax-rename: keep

    [Test]
    public void The_client_sends_its_initialization_options_in_both_spellings()
    {
        var options = ServerNames.InitializationOptions();
        Check.Same(new[] { "raxConfigurationSync", "raxProtocol", "runicConfigurationSync", "runicProtocol" }, options.Keys.OrderBy(key => key, StringComparer.Ordinal));  // rax-rename: keep
        Check.Equal(true, options["raxConfigurationSync"]); Check.Equal(2, options["raxProtocol"]);
        Check.Equal(true, options["runicConfigurationSync"]); Check.Equal(2, options["runicProtocol"]);  // rax-rename: keep
    }

    [Test]
    public void The_connection_reads_the_spelling_the_server_advertises_at_every_trace_level()
    {
        foreach (var (response, expected) in new[] { (Translations017, "rax"), (Translations016, "runic") })  // rax-rename: keep
        {
            var names = new ServerNames();
            var lines = new List<string>();
            var tracer = new LspTracer(() => LspTraceLevel.Off, lines.Add, names: names);
            Check.Equal("rax", names.Namespace, "the current spelling until the server has answered");
            byte[] initialize = Frame("""{"jsonrpc":"2.0","id":0,"method":"initialize","params":{"capabilities":{}}}""");
            tracer.Feed(LspDirection.Sending, initialize, 0, initialize.Length);
            // A notification before the response does not decide; the response arrives in small chunks.
            byte[] received = Frame("""{"jsonrpc":"2.0","method":"window/logMessage","params":{"type":3,"message":"starting"}}""").Concat(Frame(response)).ToArray();
            for (int offset = 0; offset < received.Length; offset += 5) tracer.Feed(LspDirection.Received, received, offset, Math.Min(5, received.Length - offset));
            Check.True(names.Known, expected);
            Check.Equal(expected, names.Namespace);
            Check.Equal(0, lines.Count, "trace off writes nothing");
            // Later messages do not change it, until the next connection.
            byte[] later = Frame(expected == "rax" ? Translations016 : Translations017);
            tracer.Feed(LspDirection.Received, later, 0, later.Length);
            Check.Equal(expected, names.Namespace, "read once per connection");
            names.Reset();
            Check.True(!names.Known && names.Namespace == "rax", "a restart reads it again");
        }
    }

    [Test]
    public void Requests_commands_and_the_library_scheme_follow_the_servers_spelling()
    {
        var current = new ServerNames(); current.Observe(Translations017);
        var former = new ServerNames(); former.Observe(Translations016);
        Check.Same(new[] { "rax/message", "rax.preview", "rax-library" }, new[] { current.Request("message"), current.Command("preview"), current.LibraryScheme });
        Check.Same(new[] { "runic/message", "runic.preview", "runic-library" }, new[] { former.Request("message"), former.Command("preview"), former.LibraryScheme });  // rax-rename: keep
        // Every request and command DevKit sends is one the server advertises.
        foreach (var (names, response) in new[] { (current, Translations017), (former, Translations016) })
        {
            foreach (string request in new[] { "documentInfo", "libraryCatalogs", "libraryDocument", "message" }) Check.True(response.Contains('"' + names.Request(request) + '"'), names.Request(request));
            foreach (string command in new[] { "preview", "renderPreview", "renameInput", "renameSlot", "renameResource", "extractGroup", "inlineResource" }) Check.True(response.Contains('"' + names.Command(command) + '"'), names.Command(command));
            Check.True(LibraryCatalogs.Schemes.Contains(names.LibraryScheme), names.LibraryScheme);
        }
    }

    [Test]
    public void A_server_that_advertises_neither_is_read_by_its_commands()
    {
        var both = Json.Object(Json.Parse("{\"experimental\":{\"rax\":{},\"runic\":{}}}"))!;  // rax-rename: keep
        Check.Equal("rax", ServerNames.FromCapabilities(both));
        Check.Equal("runic", ServerNames.FromCapabilities(Json.Object(Json.Parse("{\"executeCommandProvider\":{\"commands\":[\"runic.preview\"]}}"))!));  // rax-rename: keep
        Check.Equal("rax", ServerNames.FromCapabilities(Json.Object(Json.Parse("""{"executeCommandProvider":{"commands":["rax.preview"]}}"""))!));
        Check.Equal("rax", ServerNames.FromCapabilities(Json.Object(Json.Parse("""{}"""))!));
        var names = new ServerNames();
        Check.True(!names.Observe("""{"jsonrpc":"2.0","id":3,"result":null}""") && !names.Observe("not json") && !names.Known, "only an initialize response decides");
    }

    [Test]
    public void The_preview_and_library_documents_take_both_families()
    {
        Check.Same(new[] { "strong", "strong", "br" }, new[] { ServerNames.BuiltInMarkup("rax:strong")!, ServerNames.BuiltInMarkup("runic:strong")!, ServerNames.BuiltInMarkup("runic:br")! });  // rax-rename: keep
        Check.Equal(null, ServerNames.BuiltInMarkup("shop:badge"));
        Check.Equal(null, ServerNames.BuiltInMarkup(null));
        const string project = "file:///work/shop/translations/runic.json";  // rax-rename: keep
        string current = "rax-library:/acme.table/translations/de.ramf2?project=" + Uri.EscapeDataString(project);
        string former = "runic-library:/acme.table/translations/de.ramf2?project=" + Uri.EscapeDataString(project);  // rax-rename: keep
        string root = Path.Combine(Path.GetTempPath(), "RaxDevKit", "library");
        Check.True(LibraryCatalogs.IsLibraryUri(current) && LibraryCatalogs.IsLibraryUri(former), "both schemes");
        Check.Equal(LibraryCatalogs.DocumentPath(root, current), LibraryCatalogs.DocumentPath(root, former));
        Check.True(LibraryCatalogs.DocumentPath(root, former)!.EndsWith(Path.Combine("acme.table", "translations", "de.ramf2"), StringComparison.Ordinal), "the former scheme's copy");
    }
}
