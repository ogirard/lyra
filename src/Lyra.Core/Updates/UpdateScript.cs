namespace Lyra.Core.Updates;

/// <summary>
/// The PowerShell script that replaces the EXE after Lyra quits. It waits for the process to
/// end, keeps the old EXE as a copy, puts the new EXE in place, and starts it. After an error
/// it puts the old EXE back, writes the error file, and starts the old EXE.
/// </summary>
public static class UpdateScript
{
    public static string Build(
        int processId,
        string newExe,
        string targetExe,
        string errorFile,
        string logFile
    )
    {
        static string Q(string s) => "'" + s.Replace("'", "''") + "'";
        return $$"""
            $ErrorActionPreference = 'Stop'
            $pidToWait = {{processId}}
            $newExe = {{Q(newExe)}}
            $target = {{Q(targetExe)}}
            $backup = $target + '.old'
            $errorFile = {{Q(errorFile)}}
            $log = {{Q(logFile)}}
            function Write-Log($m) { Add-Content -Path $log -Value ((Get-Date).ToString('s') + ' ' + $m) }
            Write-Log "Update started. Waiting for process $pidToWait."
            $deadline = (Get-Date).AddSeconds(60)
            while ((Get-Process -Id $pidToWait -ErrorAction SilentlyContinue) -and ((Get-Date) -lt $deadline)) { Start-Sleep -Milliseconds 250 }
            try {
                if (Test-Path $backup) { Remove-Item $backup -Force }
                if (Test-Path $target) { Move-Item $target $backup -Force }
                Move-Item $newExe $target -Force
                Write-Log 'New version in place.'
                Start-Process -FilePath $target
            } catch {
                Write-Log ('Update failed: ' + $_)
                Set-Content -Path $errorFile -Value ('' + $_)
                if ((-not (Test-Path $target)) -and (Test-Path $backup)) { Move-Item $backup $target -Force }
                Start-Process -FilePath $target
            }
            """;
    }
}
