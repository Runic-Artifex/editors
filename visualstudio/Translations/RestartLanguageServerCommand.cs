using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.ComponentModelHost;
using RunicArtifex.DevKit.VisualStudio.Commands;
using RunicArtifex.DevKit.VisualStudio.Core;

namespace RunicArtifex.DevKit.VisualStudio.Translations;

/// <summary>Tools → Runic Artifex → Restart Language Server (<c>RunicArtifex.RestartLanguageServer</c>).</summary>
internal sealed class RestartLanguageServerCommand : RaxCommandHandler
{
    public override int Id => RaxCommandIds.RestartLanguageServer;

    public override async Task ExecuteAsync(RaxPackage package, CancellationToken cancellationToken)
    {
        await package.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        var components = await package.GetServiceAsync(typeof(SComponentModel)) as IComponentModel
            ?? throw new InvalidOperationException("Visual Studio component service is unavailable.");
        await components.GetService<RaxLanguageClient>().RestartAsync();
    }
}
