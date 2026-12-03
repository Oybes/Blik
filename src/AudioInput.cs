using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace Blik;

internal sealed record AudioInput(string Name, string Identifier)
{
    public override string ToString() => Name;

    public static async Task<IReadOnlyList<AudioInput>> ListAsync(string encoder)
    {
        var start = new ProcessStartInfo(encoder)
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardError = true, StandardErrorEncoding = Encoding.UTF8
        };
        foreach (var argument in new[] { "-hide_banner", "-list_devices", "true", "-f", "dshow", "-i", "dummy" })
            start.ArgumentList.Add(argument);

        using var process = Process.Start(start) ?? throw new InvalidOperationException("FFmpeg kunne ikke startes.");
        var log = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        try { await process.WaitForExitAsync(timeout.Token); }
        catch (OperationCanceledException)
        {
            if (!process.HasExited) process.Kill();
            await process.WaitForExitAsync();
            throw new InvalidOperationException("Windows svarede ikke, da Blik søgte efter lydenheder.");
        }

        return Parse(await log);
    }

    internal static IReadOnlyList<AudioInput> Parse(string log)
    {
        var inputs = new List<AudioInput>();
        string? pending = null;
        foreach (var line in log.Split('\n'))
        {
            var device = Regex.Match(line, """^\[dshow [^\]]+\] "(.*)" \(audio\)\s*$""");
            var alternative = Regex.Match(line, """^\[dshow [^\]]+\]\s+Alternative name "(.*)"\s*$""");
            if (pending != null)
            {
                inputs.Add(new AudioInput(pending, alternative.Success ? alternative.Groups[1].Value : pending));
                pending = null;
            }
            if (device.Success) pending = device.Groups[1].Value;
        }
        if (pending != null) inputs.Add(new AudioInput(pending, pending));
        return inputs;
    }
}
