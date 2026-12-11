using Cake.Frosting;

return new CakeHost()
    .UseContext<BuildContext>()
    .UseLifetime<BuildLifetime>()
    .UseWorkingDirectory(GetRepositoryRoot())
    .UseCakeSetting("Settings_ShowProcessCommandLine", "true")
    .InstallTool(new Uri("dotnet:?package=NuGetKeyVaultSignTool&version=3.2.3"))
    .InstallTool(new Uri("dotnet:?package=AzureSignTool&version=4.0.1"))
    .InstallTool(new Uri("dotnet:?package=GitReleaseManager.Tool&version=0.15.0"))
    .InstallTool(new Uri("dotnet:?package=GitVersion.Tool&version=6.5.1"))
    .Run(NormalizeArguments(args));

/// <summary>
/// Allows calling the build with the target as the first positional argument (e.g. "build.cmd CI"),
/// which gets translated to "--target CI".
/// </summary>
static string[] NormalizeArguments(string[] args)
{
    if (args.Length > 0
        && args[0].StartsWith('-') == false)
    {
        return new[] { "--target", args[0] }.Concat(args.Skip(1)).ToArray();
    }

    return args;
}

static string GetRepositoryRoot()
{
    var directory = new DirectoryInfo(Environment.CurrentDirectory);

    while (directory is not null)
    {
        if (File.Exists(Path.Combine(directory.FullName, "global.json"))
            && File.Exists(Path.Combine(directory.FullName, "src", "ControlzEx.sln")))
        {
            return directory.FullName;
        }

        directory = directory.Parent;
    }

    return Environment.CurrentDirectory;
}
