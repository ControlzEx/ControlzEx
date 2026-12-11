using Cake.Common;
using Cake.Common.Diagnostics;
using Cake.Common.IO;
using Cake.Core;
using Cake.Core.IO;

public static class Signing
{
    private sealed record KeyVaultSecrets(string Url, string ClientId, string TenantId, string ClientSecret, string Certificate);

    public static void SignFiles(BuildContext context, IEnumerable<FilePath> files, string description)
    {
        var secrets = GetKeyVaultSecrets(context);
        if (secrets is null)
        {
            return;
        }

        var azureSignTool = context.Tools.Resolve("azuresigntool.exe");

        var arguments = new ProcessArgumentBuilder()
            .Append("sign");

        foreach (var file in files)
        {
            arguments.AppendQuoted(context.MakeAbsolute(file).FullPath);
        }

        arguments
            .AppendSwitchQuoted("--file-digest", "sha256")
            .AppendSwitchQuoted("--description", description)
            .AppendSwitchQuoted("--description-url", "https://github.com/ControlzEx/ControlzEx")
            .Append("--no-page-hashing")
            .AppendSwitchQuoted("--timestamp-rfc3161", "http://timestamp.digicert.com")
            .AppendSwitchQuoted("--timestamp-digest", "sha256");
        AppendKeyVaultArguments(arguments, secrets);

        ExecuteProcess(context, azureSignTool, arguments);
    }

    public static void SignNuGetPackages(BuildContext context, IEnumerable<FilePath> files)
    {
        var secrets = GetKeyVaultSecrets(context);
        if (secrets is null)
        {
            return;
        }

        var signTool = context.Tools.Resolve("NuGetKeyVaultSignTool.exe");

        foreach (var file in files)
        {
            context.Information($"Sign file: {file}");

            var arguments = new ProcessArgumentBuilder()
                .Append("sign")
                .AppendQuoted(context.MakeAbsolute(file).FullPath)
                .Append("--force")
                .AppendSwitchQuoted("--file-digest", "sha256")
                .AppendSwitchQuoted("--timestamp-rfc3161", "http://timestamp.digicert.com")
                .AppendSwitchQuoted("--timestamp-digest", "sha256");
            AppendKeyVaultArguments(arguments, secrets);

            ExecuteProcess(context, signTool, arguments);
        }
    }

    private static KeyVaultSecrets? GetKeyVaultSecrets(ICakeContext context)
    {
        string? Get(string name, string description)
        {
            var value = context.EnvironmentVariable(name);
            if (string.IsNullOrWhiteSpace(value))
            {
                context.Error($"Could not resolve signing {description}.");
                return null;
            }

            return value;
        }

        var url = Get("azure-key-vault-url", "url");
        if (url is null) return null;

        var clientId = Get("azure-key-vault-client-id", "client id");
        if (clientId is null) return null;

        var tenantId = Get("azure-key-vault-tenant-id", "client tenant id");
        if (tenantId is null) return null;

        var clientSecret = Get("azure-key-vault-client-secret", "client secret");
        if (clientSecret is null) return null;

        var certificate = Get("azure-key-vault-certificate", "certificate");
        if (certificate is null) return null;

        return new KeyVaultSecrets(url, clientId, tenantId, clientSecret, certificate);
    }

    private static void AppendKeyVaultArguments(ProcessArgumentBuilder arguments, KeyVaultSecrets secrets)
    {
        arguments
            .AppendSwitchQuoted("--azure-key-vault-url", secrets.Url)
            .AppendSwitchQuotedSecret("--azure-key-vault-client-id", secrets.ClientId)
            .AppendSwitchQuotedSecret("--azure-key-vault-tenant-id", secrets.TenantId)
            .AppendSwitchQuotedSecret("--azure-key-vault-client-secret", secrets.ClientSecret)
            .AppendSwitchQuotedSecret("--azure-key-vault-certificate", secrets.Certificate);
    }

    private static void ExecuteProcess(ICakeContext context, FilePath? fileName, ProcessArgumentBuilder arguments, string? workingDirectory = null)
    {
        if (fileName is null || !context.FileExists(fileName))
        {
            throw new Exception($"File not found: {fileName}");
        }

        var processSettings = new ProcessSettings
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            Arguments = arguments
        };

        if (!string.IsNullOrEmpty(workingDirectory))
        {
            processSettings.WorkingDirectory = workingDirectory;
        }

        context.Information($"Arguments: {arguments.RenderSafe()}");

        using var process = context.StartAndReturnProcess(fileName, processSettings);
        process.WaitForExit();

        var standardOutput = process.GetStandardOutput().ToList();
        if (standardOutput.Count > 0)
        {
            context.Information($"Output:{Environment.NewLine} {string.Join(Environment.NewLine, standardOutput)}");
        }

        var standardError = process.GetStandardError().ToList();
        if (standardError.Count > 0)
        {
            throw new Exception($"Errors occurred:{Environment.NewLine} {string.Join(Environment.NewLine, standardError)}");
        }

        // This should output 0 as valid arguments supplied
        var exitCode = process.GetExitCode();
        context.Information($"Exit code: {exitCode}");

        if (exitCode > 0)
        {
            throw new Exception($"Exit code: {exitCode}");
        }
    }
}
