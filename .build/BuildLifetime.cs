using Cake.Common;
using Cake.Common.Diagnostics;
using Cake.Common.Tools.GitVersion;
using Cake.Core;
using Cake.Core.Diagnostics;
using Cake.Frosting;
using Spectre.Console;

public sealed class BuildLifetime : FrostingLifetime<BuildContext>
{
    public override void Setup(BuildContext context, ISetupContext info)
    {
        if (!context.IsRunningOnWindows())
        {
            throw new NotImplementedException($"{context.RepoName} will only build on Windows because it's not possible to target WPF and Windows Forms from UNIX.");
        }

        AnsiConsole.Write(new FigletText(context.RepoName));

        // Set build version for CI
        if (context.IsLocalBuild == false || context.Verbosity >= Verbosity.Verbose)
        {
            context.GitVersion(new GitVersionSettings { OutputType = GitVersionOutput.BuildServer });
        }

        context.SetGitVersion(context.GitVersion(new GitVersionSettings { OutputType = GitVersionOutput.Json }));

        context.Information("Branch                 : {0}", context.GitVersion.BranchName);
        context.Information("Configuration          : {0}", context.BuildConfiguration);
        context.Information("IsLocalBuild           : {0}", context.IsLocalBuild);
        context.Information("IsPrerelease           : {0}", context.IsPrerelease);
        context.Information("Informational   Version: {0}", context.GitVersion.InformationalVersion);
        context.Information("SemVer          Version: {0}", context.GitVersion.SemVer);
        context.Information("FullSemVer      Version: {0}", context.GitVersion.FullSemVer);
        context.Information("AssemblySemVer  Version: {0}", context.GitVersion.AssemblySemVer);
        context.Information("MajorMinorPatch Version: {0}", context.GitVersion.MajorMinorPatch);
        context.Information("Verbosity              : {0}", context.Verbosity);
        context.Information("Publish folder         : {0}", context.PublishDir);
    }

    public override void Teardown(BuildContext context, ITeardownContext info)
    {
    }
}
