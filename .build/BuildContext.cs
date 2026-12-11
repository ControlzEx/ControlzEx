using Cake.Common;
using Cake.Common.Build;
using Cake.Common.Tools.DotNet;
using Cake.Common.Tools.GitVersion;
using Cake.Core;
using Cake.Core.Diagnostics;
using Cake.Core.IO;
using Cake.Frosting;

public class BuildContext : FrostingContext
{
    public BuildContext(ICakeContext context)
        : base(context)
    {
        this.BuildConfiguration = context.Argument("configuration", "Release");
        this.Verbosity = context.Log.Verbosity;
        this.DotNetVerbosity = context.Argument("dotNetVerbosity", DotNetVerbosity.Minimal);

        this.BaseDir = context.Environment.WorkingDirectory;
        this.SrcDir = this.BaseDir.Combine("src");
        this.Solution = this.SrcDir.CombineWithFilePath("ControlzEx.sln");
        this.PublishDir = this.BaseDir.Combine("Publish");
        this.TestResultsDir = this.BaseDir.Combine("TestResults");

        var buildSystem = context.BuildSystem();
        this.IsLocalBuild = buildSystem.IsLocalBuild;
        this.IsPullRequest =
            (buildSystem.GitHubActions.IsRunningOnGitHubActions && buildSystem.GitHubActions.Environment.PullRequest.IsPullRequest)
            || (buildSystem.AppVeyor.IsRunningOnAppVeyor && buildSystem.AppVeyor.Environment.PullRequest.IsPullRequest);
    }

    public string RepoName => "ControlzEx";

    public string BuildConfiguration { get; }

    public Verbosity Verbosity { get; }

    public DotNetVerbosity DotNetVerbosity { get; }

    public DirectoryPath BaseDir { get; }

    public DirectoryPath SrcDir { get; }

    public FilePath Solution { get; }

    public DirectoryPath PublishDir { get; }

    public DirectoryPath TestResultsDir { get; }

    public bool IsLocalBuild { get; }

    public bool IsPullRequest { get; }

    public bool IsPrerelease { get; private set; }

    public GitVersion GitVersion { get; private set; } = null!;

    public void SetGitVersion(GitVersion gitVersion)
    {
        this.GitVersion = gitVersion;
        this.IsPrerelease = gitVersion.FullSemVer.Contains('-');
    }
}
