# Build TapCue on Windows

Use a Windows x64 PC with the .NET 10 SDK. Run these PowerShell commands from the repository root.

```powershell
dotnet restore src/TapCue.csproj --locked-mode -r win-x64
dotnet publish src/TapCue.csproj --no-restore -c Release -r win-x64 --self-contained true -o dist -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true
Get-FileHash dist/TapCue.exe -Algorithm SHA256
```

The executable bundles .NET and the OpenCvSharp Windows runtime. If native loading fails, check the [Microsoft Visual C++ x64 runtime](https://aka.ms/vs/17/release/vc_redist.x64.exe).

## Local tests

The standard build excludes the test harness. Use a separate build to enable these checks.

```powershell
dotnet build src/TapCue.csproj --no-restore -c Release -p:EnableQA=true
$app = Resolve-Path src/bin/Release/net10.0-windows10.0.19041.0/win-x64/TapCue.exe
& $app --verify | Out-Null
Get-Content QA/verify.txt
& $app --ui-check | Out-Null
Get-Content QA/editor.txt
```

The first check uses synthetic images. The second opens the editor and renders four languages. To test actual mouse input separately, run `& $app --test-window | Out-Null` on an unlocked desktop. Focus the practice window and keep it unobstructed. The test requests a 32:9 client area on sufficiently wide displays. It sends two clicks using window capture and two using monitor capture, all restricted to the same practice window. It then checks cancellation and scene changes without further input. See `QA/windows.txt`.

## Data and dependencies

Profiles contain reference images. Recent work, language preferences and optional logs are stored locally under the current user’s application data folder. Do not attach profiles or logs to public issues without reviewing them. The support buttons open the selected public links in your browser.

See [third-party notices](src/Notices/) and the About panel for component licenses.
