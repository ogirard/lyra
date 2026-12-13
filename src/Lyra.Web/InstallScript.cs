namespace Lyra.Web;

/// <summary>
/// The script behind "irm https://lyra.familiegirard.ch/install.ps1 | iex". It copies Lyra.exe to
/// %LOCALAPPDATA%\Programs\Lyra, writes the update address, and adds shortcuts. A download by
/// PowerShell has no mark of the web, so SmartScreen does not block the first start.
/// </summary>
public static class InstallScript
{
    public static string Build(string baseUrl, string version) =>
        Template
            .Replace("{{BASE}}", baseUrl.TrimEnd('/'))
            .Replace("{{VERSION}}", version)
            .ReplaceLineEndings("\r\n");

    private const string Template = """
        # Lyra {{VERSION}} installer. Source: {{BASE}}/install.ps1
        $ErrorActionPreference = 'Stop'
        $ProgressPreference = 'SilentlyContinue'
        $base = '{{BASE}}'
        $dir = Join-Path $env:LOCALAPPDATA 'Programs\Lyra'
        $exe = Join-Path $dir 'Lyra.exe'
        $lyraHome = Join-Path $env:LOCALAPPDATA 'Lyra'

        Write-Host ''
        Write-Host '  Lyra {{VERSION}}' -ForegroundColor Cyan
        Write-Host ''

        if (Get-Process -Name 'Lyra' -ErrorAction SilentlyContinue) {
            Write-Host '  Lyra is running. Close Lyra and start the installer again.' -ForegroundColor Yellow
            Write-Host '  Lyra laeuft. Schliesse Lyra und starte die Installation noch einmal.' -ForegroundColor Yellow
            return
        }

        New-Item -ItemType Directory -Force -Path $dir | Out-Null
        New-Item -ItemType Directory -Force -Path $lyraHome | Out-Null

        $info = Invoke-RestMethod -Uri "$base/api/info" -TimeoutSec 20
        $tmp = Join-Path $dir 'Lyra.download'
        Write-Host "  Download Lyra $($info.version) ($([math]::Round($info.bytes / 1MB, 1)) MB) ..."
        Invoke-WebRequest -Uri "$base/download/$($info.file)" -OutFile $tmp -UseBasicParsing
        $hash = (Get-FileHash -Algorithm SHA256 -Path $tmp).Hash.ToLowerInvariant()
        if ($hash -ne $info.sha256) {
            Remove-Item $tmp -Force
            throw "The download is damaged (SHA-256 $hash). Try again."
        }
        Move-Item -Force -Path $tmp -Destination $exe
        Set-Content -Path (Join-Path $lyraHome 'source.txt') -Value $base -Encoding UTF8

        $shell = New-Object -ComObject WScript.Shell
        $menu = Join-Path ([Environment]::GetFolderPath('Programs')) 'Lyra.lnk'
        $desk = Join-Path ([Environment]::GetFolderPath('Desktop')) 'Lyra.lnk'
        foreach ($path in @($menu, $desk)) {
            $link = $shell.CreateShortcut($path)
            $link.TargetPath = $exe
            $link.WorkingDirectory = $dir
            $link.Description = 'Lyra'
            $link.Save()
        }

        Write-Host ''
        Write-Host "  Lyra $($info.version) is installed: $exe" -ForegroundColor Green
        Write-Host '  Lyra ist installiert. Du findest Lyra im Startmenue und auf dem Desktop.' -ForegroundColor Green
        Write-Host ''
        Start-Process -FilePath $exe
        """;
}
