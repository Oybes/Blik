using System.IO.Compression;

namespace Blik;

internal static class EncoderSetup
{
    private const string Build = "ffmpeg-8.0.1-essentials_build";
    private static readonly Uri Download = new($"https://github.com/GyanD/codexffmpeg/releases/download/8.0.1/{Build}.zip");
    private const long ArchiveSize = 106259850;
    private const string ArchiveDigest = "e2aaeaa0fdbc397d4794828086424d4aaa2102cef1fb6874f6ffd29c0b88b673";
    private static readonly string Install = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Blik", Build);
    private static readonly HttpClient Http = new();

    public static string? Find()
    {
        string local = Path.Combine(AppContext.BaseDirectory, "ffmpeg.exe");
        if (File.Exists(local)) return local;
        string downloaded = Path.Combine(Install, "bin", "ffmpeg.exe");
        return File.Exists(downloaded) ? downloaded : null;
    }

    public static async Task<string> DownloadAsync()
    {
        string parent = Path.GetDirectoryName(Install)!;
        Directory.CreateDirectory(parent);
        string staging = Path.Combine(parent, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(staging);
        try
        {
            string zip = Path.Combine(staging, "ffmpeg.zip");
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3));
            using var response = await Http.GetAsync(Download, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            response.EnsureSuccessStatusCode();
            await using var input = await response.Content.ReadAsStreamAsync(timeout.Token);
            await using (var output = new FileStream(zip, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536, useAsync: true))
                await AppUpdates.VerifyAndCopy(input, output, ArchiveSize, ArchiveDigest, timeout.Token);

            return await Task.Run(() =>
            {
                string payload = Path.Combine(staging, "payload");
                Directory.CreateDirectory(Path.Combine(payload, "bin"));
                using var archive = ZipFile.OpenRead(zip);
                foreach (string file in new[] { "bin/ffmpeg.exe", "LICENSE", "README.txt" })
                {
                    var entry = archive.GetEntry($"{Build}/{file}");
                    if (entry == null)
                    {
                        if (file == "README.txt") continue;
                        throw new InvalidDataException("FFmpeg-arkivet mangler de forventede filer.");
                    }
                    entry.ExtractToFile(Path.Combine(payload, file));
                }
                if (!Directory.Exists(Install)) Directory.Move(payload, Install);
                return Find() ?? throw new IOException("FFmpeg kunne ikke installeres.");
            });
        }
        finally
        {
            try { Directory.Delete(staging, recursive: true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }
}

internal sealed class EncoderSetupDialog : BlikDialog
{
    public EncoderSetupDialog()
        : base("Klargør videooptagelse", "Hent FFmpeg fra GyanD på GitHub? Downloaden fylder ca. 101 MiB.",
            new Size(600, 148))
    {
        var cancel = AddButton("Senere", new Rectangle(277, 94, 135, 36), result: DialogResult.Cancel);
        CancelButton = cancel;
        AddButton("Hent FFmpeg", new Rectangle(424, 94, 152, 36),
            BlikButtonVariant.Primary, DialogResult.OK);
        Shown += (_, _) => cancel.Focus();
    }
}
