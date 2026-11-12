# Runs the arbitration experiment on a test machine and saves the output to results\arbitration.txt.
# Run from an elevated PowerShell in this folder, with WfpLab.exe published next to this script:
#   dotnet publish WfpLab -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o .
#
# It turns on failure auditing for "Filtering Platform Connection" so that Windows logs event 5157 for each
# blocked connection, and restores the previous setting afterwards. The experiment's filters live in dynamic
# WFP sessions and match only WfpLab's own connection to the target, so they disappear when it exits.
param([string] $Target = '1.1.1.1:443')

$ErrorActionPreference = 'Stop'
$connection = '{0CCE9226-69AE-11D9-BED3-505054503030}'   # Filtering Platform Connection

$before = (auditpol /get /subcategory:$connection /r | ConvertFrom-Csv).'Inclusion Setting'
auditpol /set /subcategory:$connection /failure:enable | Out-Null
try
{
    New-Item -ItemType Directory -Force results | Out-Null
    & .\WfpLab.exe arbitration $Target | Tee-Object -FilePath results\arbitration.txt
}
finally
{
    if ($before -notmatch 'Failure') { auditpol /set /subcategory:$connection /failure:disable | Out-Null }
    Write-Host "Audit setting restored to: $before"
}
