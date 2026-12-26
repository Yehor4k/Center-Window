param(
    [string]$TaskName = "Center Window",
    [string]$TaskPath = "\",
    [string]$ExeName = "CenterWindow.exe",
    [string]$AppDir = $PSScriptRoot,
    [string]$XmlTemplatePath = (Join-Path $PSScriptRoot "Center Window.xml"),
    [switch]$SetWorkingDirectory,
    [switch]$Uninstall
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

if ($Uninstall) {
    Unregister-ScheduledTask -TaskName $TaskName -TaskPath $TaskPath -Confirm:$false -ErrorAction SilentlyContinue
    Write-Host "Removed scheduled task '$TaskPath$TaskName'."
    exit 0
}

$exePath = Join-Path $AppDir $ExeName
if (-not (Test-Path -LiteralPath $exePath)) {
    throw "Executable not found: $exePath"
}

$nsUri = "http://schemas.microsoft.com/windows/2004/02/mit/task"

if (Test-Path -LiteralPath $XmlTemplatePath) {
    [xml]$xml = Get-Content -LiteralPath $XmlTemplatePath -Raw
    $ns = New-Object System.Xml.XmlNamespaceManager($xml.NameTable)
    $ns.AddNamespace("t", $nsUri)

    # Remove stale machine SID so Windows binds to the current interactive user
    $userIdNode = $xml.SelectSingleNode("//t:Principals/t:Principal/t:UserId", $ns)
    if ($null -ne $userIdNode) {
        $null = $userIdNode.ParentNode.RemoveChild($userIdNode)
    }

    # Update executable path (quoted to match your exported XML)
    foreach ($exec in $xml.SelectNodes("//t:Actions/t:Exec", $ns)) {
        $cmdNode = $exec.SelectSingleNode("t:Command", $ns)
        if ($null -ne $cmdNode) {
            $cmdNode.InnerText = '"' + $exePath + '"'
        }

        $wdNode = $exec.SelectSingleNode("t:WorkingDirectory", $ns)
        if ($SetWorkingDirectory) {
            if ($null -eq $wdNode) {
                $wdNode = $xml.CreateElement("WorkingDirectory", $nsUri)
                $null = $exec.AppendChild($wdNode)
            }
            $wdNode.InnerText = $AppDir
        } elseif ($null -ne $wdNode) {
            $null = $exec.RemoveChild($wdNode)
        }
    }

    $tempXml = Join-Path $env:TEMP ("CenterWindowTask_" + [guid]::NewGuid().ToString("N") + ".xml")
    $xml.Save($tempXml)

    try {
        Register-ScheduledTask -TaskName $TaskName -TaskPath $TaskPath -Xml (Get-Content -LiteralPath $tempXml -Raw) -Force | Out-Null
    } finally {
        if (Test-Path -LiteralPath $tempXml) {
            Remove-Item -LiteralPath $tempXml -Force
        }
    }
} else {
    # Fallback if Center Window.xml is not present next to the script
    $action = New-ScheduledTaskAction -Execute $exePath
    $trigger = New-ScheduledTaskTrigger -AtLogOn
    $principal = New-ScheduledTaskPrincipal -UserId $env:USERNAME -LogonType Interactive -RunLevel Highest
    $settings = New-ScheduledTaskSettingsSet `
        -AllowStartIfOnBatteries `
        -DontStopIfGoingOnBatteries `
        -ExecutionTimeLimit (New-TimeSpan -Seconds 0) `
        -MultipleInstances IgnoreNew

    Register-ScheduledTask `
        -TaskName $TaskName `
        -TaskPath $TaskPath `
        -Action $action `
        -Trigger $trigger `
        -Principal $principal `
        -Settings $settings `
        -Force | Out-Null
}

Write-Host "Registered '$TaskPath$TaskName' pointing to '$exePath'."