param(
    [ValidateSet('win-x64','win-arm64')][string]$Runtime='win-x64',
    [string]$IsccPath='C:\Program Files (x86)\Inno Setup 6\ISCC.exe',
    [string]$OutputDirectory=(Join-Path $PSScriptRoot '..\output\release')
)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$publish=Join-Path $OutputDirectory "publish-$Runtime"
New-Item -ItemType Directory -Force $OutputDirectory | Out-Null
& dotnet publish (Join-Path $root 'src\MTKGOS.WinForms') -c Release -r $Runtime --self-contained true -p:PublishReadyToRun=true -p:DebugType=None -o $publish
if($LASTEXITCODE -ne 0){throw 'Yayın üretilemedi.'}
if(-not (Test-Path $IsccPath)){throw "Inno Setup derleyicisi bulunamadı: $IsccPath. -IsccPath ile konum veriniz."}
& $IsccPath "/DPublishDir=$publish" "/DOutputDir=$OutputDirectory" "/DTargetRid=$Runtime" (Join-Path $root 'installer\MTKGOS.iss')
if($LASTEXITCODE -ne 0){throw 'Kurulum üretilemedi.'}
