# Blik

[English](README.md)

Et Windows-værktøj til screenshots, skærmoptagelse og lange sagsdialoger. Hent Windows x64-versionen under [Releases](https://github.com/Oybes/Blik/releases) og åbn Blik.exe. Filerne gemmes i Dokumenter\Blik.

Vælg **Genveje…** øverst i Blik, klik i et felt, og tryk din nye kombination med Ctrl eller Alt. Vælg f.eks. Ctrl+Shift+5 for at tilføje et udsnit uden en F-tast. Blik gemmer valgene og viser dem i kontrolpanelet og menuen ved uret. Tabellen viser standardgenvejene.

| Standardgenvej | Handling |
| --- | --- |
| Ctrl+Shift+F1 | Markér et område og gem som PNG |
| Ctrl+Shift+F2 | Gem skærmen under musen eller den skærm, du har valgt |
| Ctrl+Shift+F3 | Start eller stop skærmoptagelse |
| Ctrl+Shift+F4 | Markér området til et langt screenshot |
| Ctrl+Shift+F5 | Tilføj næste udsnit efter at have rullet |
| Ctrl+Shift+F6 | Gem det lange screenshot |

For at bruge **Print Screen** til et områdescreenshot skal du vælge den under **Genveje…** og gemme. Hvis Print Screen åbner Windows' skærmklip, kan du slå den funktion fra under **Windows-indstillinger → Tilgængelighed → Tastatur**. **Win+Shift+S** åbner fortsat Windows' skærmklip.

## Lang sagsdialog

Markér den del, som ruller. Hold faste overskrifter, scrollbar og skrivefelt uden for markeringen. Rul omtrent en halv rude ned eller til siden, og brug Tilføj udsnit (som standard Ctrl+Shift+F5). Hold overlap, og rul kun vandret eller lodret mellem to udsnit. Til en bred tabel kan du gå rækkevis: rul til højre, rul ned, og rul så tilbage mod venstre. Dæk hele det rektangel, du vil gemme. Når du er færdig, brug Gem langt screenshot (som standard Ctrl+Shift+F6). Blik samler teksten og billederne i én PNG. Med automatisk kopiering slået til kan du indsætte billedet med Ctrl+V i et program, der understøtter indsætning af billeder.

## Video

Første gang du bruger video eller lydvalg, kan Blik efter din godkendelse hente FFmpeg fra GyanD på GitHub. Du kan også lægge din egen kompatible ffmpeg.exe ved siden af Blik.exe. Vælg område eller skærm, billedfrekvens og om markøren skal med. Optagelsen er MP4. Vælg **Lyd: Fra** under Indstillinger for at slå lyd til og vælge en mikrofon eller en optageenhed som Stereomix, hvis Windows viser den. Lyd starter slået fra, når du åbner Blik. Det røde Blik-ikon ved uret markerer, at du optager. Du kan også stoppe ved at højreklikke på ikonet.

## Byg fra kildekoden

Kræver .NET SDK med Windows Forms. Byg en selvstændig Windows x64-version fra projektmappen.

```powershell
dotnet publish src -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -o app
```

## Sprog

Blik følger Windows' visningssprog. Vælg **Dansk** eller **English** under **Indstillinger → App**, og genstart Blik for at skifte sprog.

## Start med Windows og kør i baggrunden

Åbn **Indstillinger → App** i Blik. Du kan vælge at starte Blik ved Windows-login og at skjule vinduet fra proceslinjen, når du minimerer. Begge valg er slået fra til at begynde med. Genvejene virker også, mens Blik er skjult. Dobbeltklik på Blik-ikonet ved uret for at vise vinduet, eller højreklik og vælg **Afslut Blik** for at stoppe appen.

## Opdateringer

Vælg **Opdateringer** øverst i Blik. Appen spørger GitHub efter den seneste udgivelse i `Oybes/Blik`. Vælger du **Opdater**, henter Blik den nye exe, kontrollerer dens SHA-256 mod GitHubs release-data, opdaterer `Blik.exe` og genstarter. Den forrige udgave ligger som `Blik.exe.previous` efter en gennemført opdatering. Brug en mappe, hvor din Windows-bruger har skriverettighed.

Screenshots, optagelser og genvejsvalg gemmes lokalt. Blik sender ikke optagelser til GitHub. Blik kontakter GitHub ved et opdateringstjek eller når du beder den hente FFmpeg.

## Licenser

Bliks egen kode udgives under [MIT](LICENSE). Se [tredjepartsnotitser](THIRD-PARTY-NOTICES.md) for .NET og FFmpeg.
