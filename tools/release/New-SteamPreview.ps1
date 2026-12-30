param(
    [Parameter(Mandatory=$true)][ValidateRange(1,4294967295)][long]$AppId,
    [Parameter(Mandatory=$true)][ValidateRange(1,4294967295)][long]$DepotId,
    [string]$Source=(Join-Path $PSScriptRoot '../10-Windows-고지포함/OrbitSweeper-steam'),
    [string]$OutputDirectory=(Join-Path $PSScriptRoot 'SteamPreview')
)
$ErrorActionPreference='Stop'
$path=(Resolve-Path -LiteralPath $Source).Path.TrimEnd('\')
if((Split-Path -Leaf $path) -ne 'OrbitSweeper-steam'){throw 'Point to OrbitSweeper-steam'}
$manifest=@(Import-Csv -LiteralPath "$path.manifest.csv" -Encoding UTF8)
$files=@(Get-ChildItem -LiteralPath $path -Recurse -File -Force)
if($files.Count -ne $manifest.Count -or !($manifest.File -contains 'OrbitSweeper.exe') -or !($manifest.File -contains 'ThirdPartyNotices.txt')){throw 'Unexpected package layout'}
$map=@{}
foreach($item in $manifest){$map[$item.File.Replace('\','/')]=$item.SHA256}
foreach($file in $files){
    $local=$file.FullName.Substring($path.Length+1).Replace('\','/')
    if($map[$local] -ne (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash){throw "Unverified file $local"}
}
$out=[IO.Path]::GetFullPath($OutputDirectory)
if($out.StartsWith($path,[StringComparison]::OrdinalIgnoreCase)){throw 'Keep Steam metadata outside the depot'}
$cache=Join-Path $out 'cache'
[IO.Directory]::CreateDirectory($cache)|Out-Null
$content=$path.Replace('\','/')
$cache=$cache.Replace('\','/')
$vdf=@"
"AppBuild"
{
    "AppID" "$AppId"
    "Desc" "Orbit Sweeper Win64 - preview only"
    "Preview" "1"
    "ContentRoot" "$content"
    "BuildOutput" "$cache"
    "Depots"
    {
        "$DepotId"
        {
            "FileMapping"
            {
                "LocalPath" "*"
                "DepotPath" "."
                "Recursive" "1"
            }
        }
    }
}
"@
$fileName=Join-Path $out "app_$AppId-$DepotId-preview.vdf"
[IO.File]::WriteAllText($fileName,$vdf,[Text.UTF8Encoding]::new($false))
"Verified $($files.Count) files. Preview script only. No upload. $fileName"
