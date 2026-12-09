using System.Threading;
using System.Threading.Tasks;
using RunicArtifex.DevKit.VisualStudio.Commands;
using RunicArtifex.DevKit.VisualStudio.Core;

namespace RunicArtifex.DevKit.VisualStudio.ToolWindow;

/// <summary>View → Other Windows → Runic, and Tools → Runic → Runic.</summary>
internal sealed class ShowToolWindowCommand : RaxCommandHandler
{
    public override int Id => RaxCommandIds.ShowToolWindow;

    public override Task ExecuteAsync(RaxPackage package, CancellationToken cancellationToken)
        => package.ShowToolWindowAsync(typeof(RaxToolWindow), 0, create: true, cancellationToken);
}
