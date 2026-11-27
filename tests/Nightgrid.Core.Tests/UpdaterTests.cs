using System.Formats.Tar;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using Nightgrid.Host.Updates;
using Xunit;

namespace Nightgrid.Core.Tests;

public class UpdaterTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "nightgrid-upd-" + Guid.NewGuid().ToString("N")[..8]);

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private const string Base = "https://github.com/TheRoben-Dev/Nightgrid-template/releases/download/v0.2.0/";

    private static string ReleaseJson(string tag = "v0.2.0", string host = "github.com", bool prerelease = false) => $$"""
        {"tag_name":"{{tag}}","draft":false,"prerelease":{{(prerelease ? "true" : "false")}},"body":"notes",
         "assets":[{"name":"Nightgrid-linux-x86_64.tar.gz","size":10,"browser_download_url":"https://{{host}}/TheRoben-Dev/Nightgrid-template/releases/download/{{tag}}/Nightgrid-linux-x86_64.tar.gz"},
                   {"name":"Nightgrid-windows-x86_64.zip","size":12,"browser_download_url":"https://{{host}}/TheRoben-Dev/Nightgrid-template/releases/download/{{tag}}/Nightgrid-windows-x86_64.zip"},
                   {"name":"Nightgrid-macos-universal.zip","size":14,"browser_download_url":"https://{{host}}/TheRoben-Dev/Nightgrid-template/releases/download/{{tag}}/Nightgrid-macos-universal.zip"},
                   {"name":"SHA256SUMS","browser_download_url":"https://{{host}}/TheRoben-Dev/Nightgrid-template/releases/download/{{tag}}/SHA256SUMS"}]}
        """;

    [Theory]
    [InlineData("v0.2.0", "0.2.0")]
    [InlineData("0.1.1+abc123", "0.1.1")]
    [InlineData("1.2", "1.2.0")]
    [InlineData("nightly", null)]
    public void ParsesVersions(string s, string? expected) =>
        Assert.Equal(expected, AppUpdater.ParseVersion(s) is { } v ? AppUpdater.DisplayVersion(v) : null);

    [Fact]
    public void ParsesReleaseAndRejectsForeignHostsAndPrereleases()
    {
        var r = AppUpdater.ParseRelease(ReleaseJson(), UpdatePackage.Linux);
        Assert.NotNull(r);
        Assert.Equal(new Version(0, 2, 0), r!.Version);
        Assert.Null(AppUpdater.ParseRelease(ReleaseJson(host: "evil.example"), UpdatePackage.Linux));
        Assert.Null(AppUpdater.ParseRelease(ReleaseJson(prerelease: true), UpdatePackage.Linux));
    }

    [Fact]
    public void TestBuildsNeedTheTestChannelAndOrderBeforeTheirRelease()
    {
        var test = ReleaseJson("v0.2.0-test.57", prerelease: true);
        Assert.Null(AppUpdater.ParseRelease(test, UpdatePackage.Linux));
        var r = AppUpdater.ParseRelease(test, UpdatePackage.Linux, allowTest: true)!;
        Assert.Equal(57, r.TestBuild);
        Assert.Equal("0.2.0 test 57", r.Display);
        // Old commit-named pre-releases and test tags not marked pre-release are ignored.
        Assert.Null(AppUpdater.ParseRelease(ReleaseJson("test-4ed53c3", prerelease: true), UpdatePackage.Linux, allowTest: true));
        Assert.Null(AppUpdater.ParseRelease(ReleaseJson("v0.2.0-test.57"), UpdatePackage.Linux, allowTest: true));
        Assert.Equal(57, AppUpdater.ParseTestBuild("0.2.0-test.57+4ed53c3"));
        Assert.Null(AppUpdater.ParseTestBuild("0.2.0+4ed53c3"));
        var v = new Version(0, 2, 0);
        Assert.True(AppUpdater.IsNewer(v, 58, v, 57));
        Assert.True(AppUpdater.IsNewer(v, null, v, 57));
        Assert.False(AppUpdater.IsNewer(v, 99, v, null));
        Assert.True(AppUpdater.IsNewer(new Version(0, 2, 1), 1, v, null));
    }

    [Fact]
    public async Task TestChannelPicksTheNewestBuild()
    {
        var list = "[" + string.Join(",", ReleaseJson("v0.2.0-test.58", prerelease: true), ReleaseJson("v0.2.0-test.60", prerelease: true),
            ReleaseJson("v0.1.1"), ReleaseJson("test-abc1234", prerelease: true)) + "]";
        var http = new HttpClient(new Fake(new()
        {
            [AppUpdater.ReleasesApi] = System.Text.Encoding.UTF8.GetBytes(list),
            [AppUpdater.LatestApi] = System.Text.Encoding.UTF8.GetBytes(ReleaseJson("v0.1.1")),
        }));
        var onTest = new AppUpdater(http, _root, new Version(0, 2, 0), UpdatePackage.Linux, currentTest: 58);
        Assert.True(onTest.IsTestBuild && onTest.TestChannel);
        Assert.Equal(60, (await onTest.CheckAsync())!.TestBuild);
        Assert.Null(await new AppUpdater(http, _root, new Version(0, 2, 0), UpdatePackage.Linux, currentTest: 60).CheckAsync());
        // A release build stays on releases unless the test channel is chosen.
        var release = new AppUpdater(http, _root, new Version(0, 1, 1), UpdatePackage.Linux);
        Assert.False(release.TestChannel);
        Assert.Null(await release.CheckAsync());
        release.TestChannel = true;
        Assert.Equal("0.2.0 test 60", (await release.CheckAsync())!.Display);
    }

    [Fact]
    public async Task OnlyNewerReleasesAreOffered()
    {
        var http = new HttpClient(new Fake(new() { [AppUpdater.LatestApi] = System.Text.Encoding.UTF8.GetBytes(ReleaseJson()) }));
        Assert.NotNull(await new AppUpdater(http, _root, new Version(0, 1, 1), UpdatePackage.Linux).CheckAsync());
        Assert.Null(await new AppUpdater(http, _root, new Version(0, 2, 0), UpdatePackage.Linux).CheckAsync());
    }

    [Fact]
    public async Task InstallsSwapsKeepsPreviousAndRollsBack()
    {
        var install = Path.Combine(_root, "Applications", "Nightgrid");
        Directory.CreateDirectory(install);
        File.WriteAllText(Path.Combine(install, "Nightgrid.x86_64"), "old");
        File.WriteAllText(Path.Combine(install, "nightgrid"), "old");

        var tarball = MakeTarball("new");
        var sums = $"{Convert.ToHexString(SHA256.HashData(tarball)).ToLowerInvariant()}  Nightgrid-linux-x86_64.tar.gz\n";
        var http = new HttpClient(new Fake(new()
        {
            [Base + "Nightgrid-linux-x86_64.tar.gz"] = tarball,
            [Base + "SHA256SUMS"] = System.Text.Encoding.UTF8.GetBytes(sums),
        }));
        var u = new AppUpdater(http, install, new Version(0, 1, 1), UpdatePackage.Linux);
        Assert.True(u.CanSelfUpdate);
        var release = AppUpdater.ParseRelease(ReleaseJson(), UpdatePackage.Linux)!;

        var exe = await u.InstallAsync(release);
        Assert.Equal("new", File.ReadAllText(exe));
        if (!OperatingSystem.IsWindows())
        {
            Assert.True((File.GetUnixFileMode(exe) & UnixFileMode.UserExecute) != 0);
        }
        Assert.Equal("old", File.ReadAllText(Path.Combine(u.PreviousDir, "Nightgrid.x86_64")));
        Assert.Empty(Directory.EnumerateDirectories(Path.GetDirectoryName(install)!, ".nightgrid-update-*"));

        u.Rollback();
        Assert.Equal("old", File.ReadAllText(Path.Combine(install, "Nightgrid.x86_64")));
        Assert.Equal("new", File.ReadAllText(Path.Combine(u.PreviousDir, "Nightgrid.x86_64")));
    }

    [Fact]
    public void PicksThePackageForEachOs()
    {
        Assert.EndsWith("/Nightgrid-linux-x86_64.tar.gz", AppUpdater.ParseRelease(ReleaseJson(), UpdatePackage.Linux)!.TarballUrl);
        var win = AppUpdater.ParseRelease(ReleaseJson(), UpdatePackage.Windows)!;
        Assert.EndsWith("/Nightgrid-windows-x86_64.zip", win.TarballUrl);
        Assert.Equal(12, win.Size);
        var mac = AppUpdater.ParseRelease(ReleaseJson(), UpdatePackage.MacOS)!;
        Assert.EndsWith("/Nightgrid-macos-universal.zip", mac.TarballUrl);
        Assert.Equal(14, mac.Size);
    }

    [Fact]
    public async Task InstallsTheMacBundleAndReadsThePreviousVersion()
    {
        var install = Path.Combine(_root, "Applications", "Nightgrid.app");
        Directory.CreateDirectory(Path.Combine(install, "Contents", "MacOS"));
        Directory.CreateDirectory(Path.Combine(install, "Contents", "Resources"));
        File.WriteAllText(Path.Combine(install, "Contents", "MacOS", "Nightgrid"), "old");
        File.WriteAllText(Path.Combine(install, "Contents", "MacOS", "nightgrid-cli"), "old");
        File.WriteAllText(Path.Combine(install, "Contents", "Resources", "README.txt"), "Nightgrid 0.1.1 (macOS universal)\n");

        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, text) in new[] { ("Nightgrid.app/Contents/MacOS/Nightgrid", "new"), ("Nightgrid.app/Contents/MacOS/nightgrid-cli", "new"), ("Nightgrid.app/Contents/Resources/README.txt", "Nightgrid 0.2.0 (macOS universal)\n") })
            {
                using var w = new StreamWriter(zip.CreateEntry(name).Open());
                w.Write(text);
            }
        }
        var bytes = ms.ToArray();
        var sums = $"{Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant()}  Nightgrid-macos-universal.zip\n";
        var http = new HttpClient(new Fake(new()
        {
            [Base + "Nightgrid-macos-universal.zip"] = bytes,
            [Base + "SHA256SUMS"] = System.Text.Encoding.UTF8.GetBytes(sums),
        }));
        var u = new AppUpdater(http, install, new Version(0, 1, 1), UpdatePackage.MacOS);
        Assert.True(u.CanSelfUpdate);
        var exe = await u.InstallAsync(AppUpdater.ParseRelease(ReleaseJson(), UpdatePackage.MacOS)!);
        Assert.Equal(Path.Combine(install, "Contents/MacOS/Nightgrid"), exe);
        Assert.Equal("new", File.ReadAllText(exe));
        Assert.Equal("0.1.1", u.PreviousVersion);
        Assert.True(u.CanRollback);
    }

    [Fact]
    public async Task InstallsTheWindowsZip()
    {
        var install = Path.Combine(_root, "Programs", "Nightgrid");
        Directory.CreateDirectory(install);
        File.WriteAllText(Path.Combine(install, "Nightgrid.exe"), "old");
        File.WriteAllText(Path.Combine(install, "nightgrid-cli.exe"), "old");
        byte[] zip;
        using (var ms = new MemoryStream())
        {
            using (var z = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
            {
                foreach (var name in new[] { "Nightgrid/Nightgrid.exe", "Nightgrid/nightgrid-cli.exe", "Nightgrid/data_Nightgrid.App_windows_x86_64/Nightgrid.App.dll" })
                {
                    using var w = new StreamWriter(z.CreateEntry(name).Open());
                    w.Write("new");
                }
            }
            zip = ms.ToArray();
        }
        var sums = $"{Convert.ToHexString(SHA256.HashData(zip)).ToLowerInvariant()}  Nightgrid-windows-x86_64.zip\n";
        var http = new HttpClient(new Fake(new()
        {
            [Base + "Nightgrid-windows-x86_64.zip"] = zip,
            [Base + "SHA256SUMS"] = System.Text.Encoding.UTF8.GetBytes(sums),
        }));
        var u = new AppUpdater(http, install, new Version(0, 1, 1), UpdatePackage.Windows);
        Assert.True(u.CanSelfUpdate);
        var exe = await u.InstallAsync(AppUpdater.ParseRelease(ReleaseJson(), UpdatePackage.Windows)!);
        Assert.Equal(Path.Combine(install, "Nightgrid.exe"), exe);
        Assert.Equal("new", File.ReadAllText(Path.Combine(install, "data_Nightgrid.App_windows_x86_64", "Nightgrid.App.dll")));
        Assert.Equal("old", File.ReadAllText(Path.Combine(u.PreviousDir, "Nightgrid.exe")));
        u.Rollback();
        Assert.Equal("old", File.ReadAllText(Path.Combine(install, "Nightgrid.exe")));
        Assert.False(Directory.Exists(Path.Combine(install, "data_Nightgrid.App_windows_x86_64")));
    }

    [Fact]
    public void MoveTreeMovesFilesIntoAnExistingFolder()
    {
        var from = Path.Combine(_root, "from");
        var to = Path.Combine(_root, "to");
        Directory.CreateDirectory(Path.Combine(from, "sub"));
        Directory.CreateDirectory(Path.Combine(to, "sub"));  // left over, empty, from an earlier swap
        File.WriteAllText(Path.Combine(from, "a.exe"), "a");
        File.WriteAllText(Path.Combine(from, "sub", "b.dll"), "b");
        AppUpdater.MoveTree(from, to);
        Assert.Equal("b", File.ReadAllText(Path.Combine(to, "sub", "b.dll")));
        Assert.Equal("a", File.ReadAllText(Path.Combine(to, "a.exe")));
        Assert.False(Directory.Exists(from));
    }

    [Fact]
    public async Task BadChecksumChangesNothing()
    {
        var install = Path.Combine(_root, "Applications", "Nightgrid");
        Directory.CreateDirectory(install);
        File.WriteAllText(Path.Combine(install, "Nightgrid.x86_64"), "old");
        File.WriteAllText(Path.Combine(install, "nightgrid"), "old");
        var http = new HttpClient(new Fake(new()
        {
            [Base + "Nightgrid-linux-x86_64.tar.gz"] = MakeTarball("new"),
            [Base + "SHA256SUMS"] = System.Text.Encoding.UTF8.GetBytes(new string('0', 64) + "  Nightgrid-linux-x86_64.tar.gz\n"),
        }));
        var u = new AppUpdater(http, install, new Version(0, 1, 1), UpdatePackage.Linux);
        await Assert.ThrowsAsync<InvalidDataException>(() => u.InstallAsync(AppUpdater.ParseRelease(ReleaseJson(), UpdatePackage.Linux)!));
        Assert.Equal("old", File.ReadAllText(Path.Combine(install, "Nightgrid.x86_64")));
        Assert.False(u.CanRollback);
        Assert.Empty(Directory.EnumerateDirectories(Path.GetDirectoryName(install)!, ".nightgrid-update-*"));
    }

    private static byte[] MakeTarball(string content, string folder = "Nightgrid", string binary = "Nightgrid.x86_64", string launcher = "nightgrid")
    {
        using var ms = new MemoryStream();
        using (var gz = new GZipStream(ms, CompressionLevel.Fastest, leaveOpen: true))
        using (var tar = new TarWriter(gz))
        {
            tar.WriteEntry(new PaxTarEntry(TarEntryType.Directory, folder + "/") { Mode = (UnixFileMode)0b111_101_101 });
            foreach (var name in new[] { binary, launcher })
            {
                tar.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, folder + "/" + name)
                {
                    Mode = (UnixFileMode)0b111_101_101,
                    DataStream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(content)),
                });
            }
        }
        return ms.ToArray();
    }

    private sealed class Fake(Dictionary<string, byte[]> responses) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromResult(responses.TryGetValue(request.RequestUri!.ToString(), out var body)
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(body) }
                : new HttpResponseMessage(HttpStatusCode.NotFound));
    }
}
