using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;

namespace Lantern.Api.Tests.Infrastructure;

internal static class LocalStack
{
    private const string SolutionFile = "Lantern.slnx";

    public static string Image(string registryPrefix)
    {
        var compose = File.ReadAllText(Path.Combine(RepositoryRoot().FullName, "deploy", "local", "docker-compose.yml"));
        var match = Regex.Match(compose, $@"image:\s*(?<image>{Regex.Escape(registryPrefix)}\S+)");

        return match.Success
            ? match.Groups["image"].Value
            : throw new InvalidOperationException($"deploy/local/docker-compose.yml names no {registryPrefix} image.");
    }

    public static async Task DockerAsync(params string[] arguments)
    {
        var startInfo = new ProcessStartInfo("docker", arguments) { RedirectStandardOutput = true, RedirectStandardError = true };

        using var docker = Process.Start(startInfo) ?? throw new InvalidOperationException("Could not start 'docker'. The test stores run in Docker.");
        var error = await docker.StandardError.ReadToEndAsync();
        await docker.WaitForExitAsync();

        if (docker.ExitCode != 0)
        {
            throw new InvalidOperationException($"docker {arguments[0]} failed: {error}");
        }
    }

    public static void RemoveContainer(string name)
    {
        using var remove = Process.Start("docker", ["rm", "-f", name]);
        remove?.WaitForExit(10_000);
    }

    public static int FreeTcpPort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();

        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    private static DirectoryInfo RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, SolutionFile)))
        {
            directory = directory.Parent;
        }

        return directory ?? throw new InvalidOperationException($"No {SolutionFile} above {AppContext.BaseDirectory}.");
    }
}
