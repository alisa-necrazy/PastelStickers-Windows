# PowerShell 7, Windows. Use only on the release machine.
param([string]$KeyName='PastelStickers.Release.1')
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$exe=Get-Item -LiteralPath 'Стикеры.exe'
$version=([version]$exe.VersionInfo.FileVersion).ToString(3)
$key=[Security.Cryptography.CngKey]::Open($KeyName)
$rsa=[Security.Cryptography.RSACng]::new($key)
try {
 $pub=[Convert]::ToBase64String($rsa.ExportParameters($false).Modulus)
 if(![IO.File]::ReadAllText((Resolve-Path 'Updates.cs')).Contains($pub)){throw 'Key does not match the release channel'}
 $hash=(Get-FileHash $exe.FullName -Algorithm SHA256).Hash
 $message="PastelStickers/Windows/v1`n$version`n$hash"
 $sig=$rsa.SignData([Text.Encoding]::ASCII.GetBytes($message),[Security.Cryptography.HashAlgorithmName]::SHA256,[Security.Cryptography.RSASignaturePadding]::Pkcs1)
 $out=(New-Item -ItemType Directory -Force ../release).FullName
 Copy-Item $exe.FullName "$out/PastelStickers.exe"
 [IO.File]::WriteAllText("$out/update.txt",$message+"`n"+[Convert]::ToBase64String($sig),[Text.Encoding]::ASCII)
 "Signed v$version"
} finally { $rsa.Dispose();$key.Dispose() }

