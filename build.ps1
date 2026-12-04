param(
    [switch]$EnableBinLog,
    [ValidateSet('Debug','Release')][string]$Configuration = 'Debug'
)

$progressPreference = 'SilentlyContinue'

# `dotnet.cmd` is both a batch file and a shell script without a shebang line, so outside of Windows PowerShell can't
# execute it directly (it either fails with "Exec format error" or hands the file over to `xdg-open`), and it has to be
# run through `sh` instead.
$isWindowsHost = [Environment]::OSVersion.Platform -eq [PlatformID]::Win32NT

function Invoke-DotNet {
    if ($isWindowsHost) {
        & .\dotnet.cmd @args
    }
    else {
        & sh ./dotnet.cmd @args
    }
}

Invoke-DotNet --version

Push-Location -Path Protocol
Try {
    .\gradlew
    $code = $LastExitCode
    Write-Host "Gradle finished: $code"
    if ($code -ne 0) { throw "Error: Unable to generate protocol model: gradlew exit code $code" }
}
Finally {
    Pop-Location
}

function Build-Project {
    param(
        [Parameter(Mandatory)][string]$Project
    )

    if ($EnableBinLog) {
        $binLogArg = "/bl:$($Project)_log.binlog"
    }
    else {
        $binLogArg = $null
    }

    Invoke-DotNet build $binLogArg "/p:Configuration=$Configuration" $Project

    if ($LASTEXITCODE -ne 0) {
        throw "Could not build $Project (exit code $LASTEXITCODE)"
    }
}

Write-Host "Building EnvDTE.Processor"

Build-Project -Project 'EnvDTE.Processor'

Write-Host "Building projects (Configuration=$Configuration, BinLog=$($EnableBinLog.IsPresent))"

Build-Project -Project 'EnvDTE100.Interfaces'
Build-Project -Project 'Shell.Interop'
Build-Project -Project 'Designer.Interfaces'
Build-Project -Project 'EnvDTE.Host'
Build-Project -Project 'EnvDTE.Client'
Build-Project -Project 'VisualStudio.Interop.Interfaces'
