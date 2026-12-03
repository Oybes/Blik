using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;

namespace Blik;

internal static class AppUpdates
{
    private const string Repository = "Oybes/Blik";
    private const string AssetName = "Blik.exe";
    private const long MaximumSize = 160 * 1024 * 1024;
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(3) };
    public static Version Current => typeof(AppUpdates).Assembly.GetName().Version!;
    internal sealed record Release(Version Version, Uri Download, long Size, string Digest);

    public static async Task<Release?> CheckAsync()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get,
            $"https://api.github.com/repos/{Repository}/releases/latest");
        request.Headers.UserAgent.ParseAdd("Blik/" + Current.ToString(3));
        request.Headers.Accept.ParseAdd("application/vnd.github+json");
        using var response = await Http.SendAsync(request);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return Parse(await response.Content.ReadAsStringAsync(), Current);
    }

    internal static Release? Parse(string json, Version current)
    {
        using var document = JsonDocument.Parse(json);
        var release = document.RootElement;
        string? tag = release.GetProperty("tag_name").GetString();
        if (tag == null || !tag.StartsWith('v') || !Version.TryParse(tag[1..], out var version) ||
            version.Build < 0 || version.Revision >= 0)
            throw new InvalidDataException("Udgivelsen har et ukendt versionsnummer.");
        if (version <= new Version(current.Major, current.Minor, Math.Max(0, current.Build))) return null;

        var expected = new Uri($"https://github.com/{Repository}/releases/download/{tag}/{AssetName}");
        foreach (var asset in release.GetProperty("assets").EnumerateArray())
        {
            if (asset.GetProperty("name").GetString() != AssetName) continue;
            string? url = asset.GetProperty("browser_download_url").GetString();
            long size = asset.GetProperty("size").GetInt64();
            string? digest = asset.TryGetProperty("digest", out var value) ? value.GetString() : null;
            if (url == expected.AbsoluteUri && size is > 0 and <= MaximumSize &&
                digest is { Length: 71 } && digest.StartsWith("sha256:", StringComparison.Ordinal) &&
                digest[7..].All(Uri.IsHexDigit))
                return new Release(version, expected, size, digest[7..]);
        }
        throw new InvalidDataException("Udgivelsen mangler en verificerbar Blik.exe.");
    }

    public static async Task StageAndStartAsync(Release release)
    {
        string installed = Environment.ProcessPath ?? throw new InvalidOperationException("Blik kunne ikke finde sin installationsmappe.");
        if (!Path.GetFileName(installed).Equals(AssetName, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Opdatering kræver, at Blik startes fra Blik.exe.");

        string probe = Path.Combine(Path.GetDirectoryName(installed)!, $".blik-{Guid.NewGuid():N}.tmp");
        using (new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose)) { }

        string directory = Directory.CreateTempSubdirectory("Blik-update-").FullName;
        string next = Path.Combine(directory, AssetName);
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3));
            using var response = await Http.GetAsync(release.Download, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            response.EnsureSuccessStatusCode();
            await using var input = await response.Content.ReadAsStreamAsync(timeout.Token);
            await using (var output = new FileStream(next, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536, useAsync: true))
                await VerifyAndCopy(input, output, release.Size, release.Digest, timeout.Token);

            var start = new ProcessStartInfo(next) { UseShellExecute = false };
            start.ArgumentList.Add("--apply-update");
            start.ArgumentList.Add(Environment.ProcessId.ToString());
            start.ArgumentList.Add(installed);
            using var process = Process.Start(start) ?? throw new InvalidOperationException("Opdateringen kunne ikke startes.");
        }
        catch
        {
            RemoveStaged(next);
            throw;
        }
    }

    internal static async Task VerifyAndCopy(Stream input, Stream output, long size, string digest, CancellationToken token)
    {
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[65536];
        long total = 0;
        int count;
        while ((count = await input.ReadAsync(buffer, token)) != 0)
        {
            total += count;
            if (total > size) throw new InvalidDataException("Den hentede fil har forkert størrelse.");
            sha.AppendData(buffer, 0, count);
            await output.WriteAsync(buffer.AsMemory(0, count), token);
        }
        if (total != size ||
            !Convert.ToHexString(sha.GetHashAndReset()).Equals(digest, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Den hentede fil består ikke integritetskontrollen.");
    }

    public static void Apply(int parentId, string installed)
    {
        string staged = Environment.ProcessPath!;
        string pending = installed + "." + Guid.NewGuid().ToString("N") + ".update";
        string backup = installed + ".previous";
        bool replaced = false;
        try
        {
            if (!IsStaged(staged) || !Path.IsPathFullyQualified(installed) ||
                !Path.GetFileName(installed).Equals(AssetName, StringComparison.OrdinalIgnoreCase) ||
                staged.Equals(installed, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Placeringen af Blik.exe kunne ikke bekræftes.");
            WaitForExit(parentId, 20000);
            File.Copy(staged, pending);
            File.Replace(pending, installed, backup);
            replaced = true;

            var start = new ProcessStartInfo(installed) { UseShellExecute = false };
            start.ArgumentList.Add("--cleanup-update");
            start.ArgumentList.Add(Environment.ProcessId.ToString());
            start.ArgumentList.Add(staged);
            using var process = Process.Start(start) ?? throw new InvalidOperationException("Den nye Blik kunne ikke startes.");
        }
        catch (Exception ex)
        {
            try
            {
                if (replaced && File.Exists(backup)) File.Replace(backup, installed, null);
                if (File.Exists(pending)) File.Delete(pending);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
            MessageBox.Show(ex.Message, "Blik · Opdatering", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    public static void Cleanup(int helperId, string staged)
    {
        if (!IsStaged(staged)) return;
        try { WaitForExit(helperId, 5000); }
        catch (TimeoutException) { return; }
        RemoveStaged(staged);
    }

    private static void WaitForExit(int processId, int timeout)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            if (!process.WaitForExit(timeout)) throw new TimeoutException("Luk Blik, og prøv at opdatere igen.");
        }
        catch (ArgumentException) { } // The other process has already exited.
    }

    private static bool IsStaged(string path)
    {
        var directory = Path.GetDirectoryName(path);
        return directory != null && Path.GetFileName(path) == AssetName &&
            Path.GetFileName(directory).StartsWith("Blik-update-", StringComparison.Ordinal) &&
            string.Equals(Path.GetDirectoryName(directory), Path.TrimEndingDirectorySeparator(Path.GetTempPath()),
                StringComparison.OrdinalIgnoreCase);
    }

    private static void RemoveStaged(string path)
    {
        try { File.Delete(path); Directory.Delete(Path.GetDirectoryName(path)!); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}

internal sealed class UpdateDialog : BlikDialog
{
    public UpdateDialog(Version version)
        : base("Opdater Blik", $"Version {version} er klar. Hent og genstart Blik nu?", new Size(480, 148))
    {
        var cancel = AddButton("Senere", new Rectangle(188, 94, 116, 36), result: DialogResult.Cancel);
        CancelButton = cancel;
        AddButton("Opdater", new Rectangle(316, 94, 140, 36), BlikButtonVariant.Primary, DialogResult.OK);
        Shown += (_, _) => cancel.Focus();
    }
}
