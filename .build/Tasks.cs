using Cake.Common;
using Cake.Common.Diagnostics;
using Cake.Common.IO;
using Cake.Common.Tools.DotNet;
using Cake.Common.Tools.DotNet.Build;
using Cake.Common.Tools.DotNet.MSBuild;
using Cake.Common.Tools.DotNet.Pack;
using Cake.Common.Tools.DotNet.Test;
using Cake.Common.Tools.GitReleaseManager;
using Cake.Common.Tools.GitReleaseManager.Create;
using Cake.Core;
using Cake.Core.IO;
using Cake.Frosting;

[TaskName("Clean")]
[ContinueOnError]
public sealed class CleanTask : FrostingTask<BuildContext>
{
    public override void Run(BuildContext context)
    {
        var filesToDelete = context.GetFiles("**/*_wpftmp.csproj");
        context.DeleteFiles(filesToDelete);

        var directoriesToDelete = context.GetDirectories("src/**/obj")
            .Concat(context.GetDirectories("src/**/bin"))
            .Concat(context.GetDirectories("./**/Publish"));
        context.DeleteDirectories(directoriesToDelete, new DeleteDirectorySettings { Recursive = true, Force = true });
    }
}

[TaskName("Restore")]
public sealed class RestoreTask : FrostingTask<BuildContext>
{
    public override void Run(BuildContext context)
    {
        context.DotNetRestore(context.Solution.FullPath);
    }
}

[TaskName("Build")]
[IsDependentOn(typeof(RestoreTask))]
public sealed class BuildTask : FrostingTask<BuildContext>
{
    public override void Run(BuildContext context)
    {
        var msbuildSettings = new DotNetMSBuildSettings
        {
            MaxCpuCount = 0,
            Version = context.GitVersion.FullSemVer,
            AssemblyVersion = context.GitVersion.AssemblySemVer,
            FileVersion = context.GitVersion.AssemblySemFileVer,
            InformationalVersion = context.GitVersion.InformationalVersion,
            ContinuousIntegrationBuild = true,
            ArgumentCustomization = args => args.Append("/m").Append("/nr:false") // The /nr switch tells msbuild to quit once it's done
        };

        var settings = new DotNetBuildSettings
        {
            MSBuildSettings = msbuildSettings,
            Configuration = context.BuildConfiguration,
            Verbosity = context.DotNetVerbosity,
            NoRestore = true
        };

        context.DotNetBuild(context.Solution.FullPath, settings);
    }
}

[TaskName("Pack")]
[IsDependentOn(typeof(BuildTask))]
public sealed class PackTask : FrostingTask<BuildContext>
{
    public override void Run(BuildContext context)
    {
        context.EnsureDirectoryExists(context.PublishDir);

        var msbuildSettings = new DotNetMSBuildSettings
            {
                MaxCpuCount = 0,
                Version = context.GitVersion.FullSemVer,
                AssemblyVersion = context.GitVersion.AssemblySemVer,
                FileVersion = context.GitVersion.AssemblySemFileVer,
                InformationalVersion = context.GitVersion.InformationalVersion
            }
            .WithProperty("IncludeBuildOutput", "true")
            .WithProperty("RepositoryBranch", context.GitVersion.BranchName)
            .WithProperty("RepositoryCommit", context.GitVersion.Sha);

        var settings = new DotNetPackSettings
        {
            Configuration = context.BuildConfiguration,
            OutputDirectory = context.PublishDir,
            MSBuildSettings = msbuildSettings,
            NoBuild = true,
            NoRestore = true
        };

        context.DotNetPack(context.SrcDir.CombineWithFilePath("ControlzEx/ControlzEx.csproj").FullPath, settings);
    }
}

[TaskName("Sign")]
[ContinueOnError]
public sealed class SignTask : FrostingTask<BuildContext>
{
    public override bool ShouldRun(BuildContext context) => !context.IsPullRequest;

    public override void Run(BuildContext context)
    {
        var files = context.GetFiles(context.SrcDir.FullPath + "/**/ControlzEx.dll");
        Signing.SignFiles(context, files, "ControlzEx is a library with some shared Controls for WPF.");

        files = context.GetFiles(context.SrcDir.FullPath + "/**/ControlzEx.Showcase.exe");
        Signing.SignFiles(context, files, "Demo application of ControlzEx, a library with some shared Controls for WPF.");
    }
}

[TaskName("SignNuGet")]
[ContinueOnError]
public sealed class SignNuGetTask : FrostingTask<BuildContext>
{
    public override bool ShouldRun(BuildContext context) => !context.IsPullRequest && context.DirectoryExists(context.PublishDir);

    public override void Run(BuildContext context)
    {
        Signing.SignNuGetPackages(context, context.GetFiles(context.PublishDir.FullPath + "/*.nupkg"));
    }
}

[TaskName("Zip")]
public sealed class ZipTask : FrostingTask<BuildContext>
{
    public override void Run(BuildContext context)
    {
        var zipDir = context.SrcDir.Combine($"bin/{context.BuildConfiguration}/ControlzEx.Showcase");
        if (!context.DirectoryExists(zipDir))
        {
            context.Information("Could not zip any artifact! Folder doesn't exist: " + zipDir);
        }
        else
        {
            context.Zip(zipDir, context.PublishDir.CombineWithFilePath($"ControlzEx.Showcase.v{context.GitVersion.FullSemVer}.zip"));
        }
    }
}

[TaskName("Test")]
public sealed class TestTask : FrostingTask<BuildContext>
{
    public override void Run(BuildContext context)
    {
        context.CleanDirectory(context.TestResultsDir);

        var settings = new DotNetTestSettings
        {
            Configuration = context.BuildConfiguration,
            NoBuild = true,
            NoRestore = true,
            Loggers = new[] { "trx" },
            ResultsDirectory = context.TestResultsDir,
            Verbosity = context.DotNetVerbosity
        };

        context.DotNetTest(context.Solution.FullPath, settings);
    }
}

[TaskName("CreateRelease")]
public sealed class CreateReleaseTask : FrostingTask<BuildContext>
{
    public override bool ShouldRun(BuildContext context) => !context.IsPullRequest;

    public override void Run(BuildContext context)
    {
        var token = context.EnvironmentVariable("GITHUB_TOKEN");
        if (string.IsNullOrEmpty(token))
        {
            throw new Exception("The GITHUB_TOKEN environment variable is not defined.");
        }

        context.GitReleaseManagerCreate(token, context.RepoName, context.RepoName, new GitReleaseManagerCreateSettings
        {
            Milestone = context.GitVersion.MajorMinorPatch,
            Name = context.GitVersion.AssemblySemFileVer,
            Prerelease = context.IsPrerelease,
            TargetCommitish = context.GitVersion.BranchName,
            WorkingDirectory = "."
        });
    }
}

///////////////////////////////////////////////////////////////////////////////
// TASK TARGETS
///////////////////////////////////////////////////////////////////////////////

[TaskName("Default")]
[IsDependentOn(typeof(CleanTask))]
[IsDependentOn(typeof(BuildTask))]
public sealed class DefaultTask : FrostingTask<BuildContext>
{
}

[TaskName("CI")]
[IsDependentOn(typeof(DefaultTask))]
[IsDependentOn(typeof(TestTask))]
[IsDependentOn(typeof(SignTask))]
[IsDependentOn(typeof(PackTask))]
[IsDependentOn(typeof(SignNuGetTask))]
[IsDependentOn(typeof(ZipTask))]
public sealed class CITask : FrostingTask<BuildContext>
{
}
