# Tredjepartssoftware

Bliks egen kildekode udgives under [MIT-licensen](LICENSE).

## .NET til Windows

Den selvstændige Windows-udgivelse indeholder Microsofts .NET 8 Desktop Runtime, inklusive WinForms. [Licenstekster og tredjepartsnotitser](licenses/) er inkluderet som ressourcer i Blik.exe og findes også i udgivelsens ZIP. Filerne kommer fra de officielle .NET 8.0.33-runtimepakker og de tilsvarende WinForms-, WPF- og runtimeudgivelser. [Microsofts oversigt over licenser til .NET](https://github.com/dotnet/core/blob/main/license-information.md).

## FFmpeg

Blik kalder FFmpeg som et separat program til videooptagelse. Bliks repo og release-assets indeholder ingen FFmpeg-binærfil. Blik kan efter brugerens godkendelse hente FFmpeg 8.0.1 Essentials fra [GyanDs udgivelse](https://github.com/GyanD/codexffmpeg/releases/tag/8.0.1). Arkivet verificeres med SHA-256 før udpakning. Den udgave er bygget med GPLv3-aktiverede komponenter, herunder x264. FFmpegs licens fra arkivet installeres sammen med programmet. [FFmpegs licensvejledning](https://ffmpeg.org/legal.html).
