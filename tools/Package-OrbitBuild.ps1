# Package an existing WinBuild result into a new folder, then hash the exact player files.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Source,
    [Parameter(Mandatory)][string]$Destination,
    [ValidateSet('standalone','steam','stove')][string]$Channel='standalone',
    [string]$Revision
)
$ErrorActionPreference='Stop'
$src=(Resolve-Path -LiteralPath $Source).ProviderPath
$dst=[IO.Path]::GetFullPath($Destination)
if ((Test-Path -LiteralPath $dst) -or $dst.StartsWith($src+'\',[StringComparison]::OrdinalIgnoreCase)) { throw 'Use an unused folder outside the input build.' }
foreach ($name in 'OrbitSweeper.exe','UnityPlayer.dll','Galmuri-OFL.txt','OrbitSweeper_Data/app.info','OrbitSweeper_Data/Managed/SalvageRun.dll') {
    if(!(Test-Path -LiteralPath (Join-Path $src $name) -PathType Leaf)){throw "Missing $name"}
}
$info=Get-Content -LiteralPath "$src/OrbitSweeper_Data/app.info"
if ($info[0] -ne 'jooco' -or $info[1] -ne 'Orbit Sweeper') {throw 'Unexpected company or product'}
$bytes=[IO.File]::ReadAllBytes("$src/OrbitSweeper_Data/Managed/SalvageRun.dll")
if ([Text.Encoding]::UTF8.GetString($bytes) -match 'PressCamera|RcProbe|StartupAudit') {throw 'QA script in player'}
$heap=[Text.Encoding]::Unicode.GetString($bytes)+[Text.Encoding]::Unicode.GetString($bytes,1,$bytes.Length-1)
$profiles=@([regex]::Matches($heap,'standalone|stove|steam') |ForEach-Object Value |Sort-Object -Unique)
if ($profiles.Count -ne 1 -or $profiles[0] -ne $Channel){throw "Unexpected profile $profiles"}
if (!$Revision) { $Revision=git rev-parse HEAD }
New-Item -ItemType Directory -Path $dst |Out-Null
& robocopy $src $dst /E /R:1 /W:1 /XD '*DoNotShip*' '*BackUpThisFolder*' /XF '*.pdb' /NJH /NJS /NDL /NFL /NP |Out-Null
if ($LASTEXITCODE -ge 8){ throw 'Packaging failed' }
$records=@(foreach($item in (Get-ChildItem -LiteralPath $dst -File -Recurse -Force |Sort-Object FullName)) {
    $rel=[IO.Path]::GetRelativePath($dst,$item.FullName)
    if($rel -match 'DoNotShip|BackupThisFolder|TestRunner|\.tsv$|\.log$|\.pdb$|\.cs$|progress\.json$|previous\.json$|\.dmp$|\.bak$'){throw "Unexpected release file $rel"}
    $hash=(Get-FileHash -LiteralPath $item.FullName -Algorithm SHA256).Hash
    if($hash -ne (Get-FileHash -LiteralPath (Join-Path $src $rel) -Algorithm SHA256).Hash){throw "Hash mismatch $rel"}
    [pscustomobject]@{File=$rel; Bytes=$item.Length; SHA256=$hash}
})
$records |Export-Csv -NoTypeInformation -Encoding utf8 -Path "$dst.manifest.csv"
$total=($records |Measure-Object -Property Bytes -Sum).Sum
[pscustomobject]@{Revision=$Revision;Profile=$Channel;Files=$records.Count;Bytes=$total;MiB=[Math]::Round($total/1MB,1);ExeHash=($records |Where-Object File -eq 'OrbitSweeper.exe').SHA256} |ConvertTo-Json |Tee-Object -FilePath "$dst.info.json"
