<#
.SYNOPSIS
Creates or reuses a current-user self-signed code-signing certificate and signs the local EXE.

.DESCRIPTION
This is an explicit local setup tool. It is intentionally not called by the app on startup.
Trusted store writes happen only when -TrustCurrentUser is passed.

.EXAMPLE
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Install-LocalCodeSigning.ps1 -TrustCurrentUser

.EXAMPLE
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Install-LocalCodeSigning.ps1 -TrustCurrentUser -WhatIf
#>
[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'Medium')]
param(
    [Parameter()]
    [string] $ExePath,

    [Parameter()]
    [string] $Subject = 'CN=Todoist Roulette Local',

    [Parameter()]
    [string] $CertificateExportPath,

    [Parameter()]
    [switch] $TrustCurrentUser,

    [Parameter()]
    [switch] $ForceNewCertificate,

    [Parameter()]
    [ValidateRange(1, 20)]
    [int] $YearsValid = 3
)

Set-StrictMode -Version 3.0
$ErrorActionPreference = 'Stop'

$scriptRoot = if (-not [string]::IsNullOrWhiteSpace($PSScriptRoot)) {
    $PSScriptRoot
}
else {
    Split-Path -Parent $MyInvocation.MyCommand.Path
}
$repoRoot = Split-Path -Parent $scriptRoot

if ([string]::IsNullOrWhiteSpace($ExePath)) {
    $ExePath = Join-Path $repoRoot 'dist\TodoistRoulette.exe'
}

if ([string]::IsNullOrWhiteSpace($CertificateExportPath)) {
    $CertificateExportPath = Join-Path $repoRoot 'todoist-roulette-local.cer'
}

function Resolve-FullPath {
    param([string] $Path)

    if ([System.IO.Path]::IsPathRooted($Path)) {
        return [System.IO.Path]::GetFullPath($Path)
    }

    return [System.IO.Path]::GetFullPath((Join-Path (Get-Location).Path $Path))
}

function Get-ExistingCodeSigningCertificate {
    param([string] $CertificateSubject)

    $now = Get-Date
    Get-ChildItem -Path Cert:\CurrentUser\My |
        Where-Object {
            $_.Subject -eq $CertificateSubject -and
            $_.HasPrivateKey -and
            $_.NotAfter -gt $now -and
            ($_.EnhancedKeyUsageList | Where-Object {
                $_.FriendlyName -eq 'Code Signing' -or $_.Value -eq '1.3.6.1.5.5.7.3.3'
            })
        } |
        Sort-Object -Property NotAfter -Descending |
        Select-Object -First 1
}

function Test-TargetIsCurrentProcess {
    param([string] $ResolvedExePath)

    $currentProcessPath = [System.Diagnostics.Process]::GetCurrentProcess().MainModule.FileName
    return [string]::Equals(
        [System.IO.Path]::GetFullPath($ResolvedExePath),
        [System.IO.Path]::GetFullPath($currentProcessPath),
        [System.StringComparison]::OrdinalIgnoreCase)
}

$resolvedExePath = (Resolve-Path -LiteralPath $ExePath).Path
$resolvedExportPath = Resolve-FullPath -Path $CertificateExportPath

if (Test-TargetIsCurrentProcess -ResolvedExePath $resolvedExePath) {
    throw "Refusing to sign the currently running process: $resolvedExePath"
}

if ($WhatIfPreference) {
    [pscustomobject]@{
        Mode = 'WhatIf'
        ExePath = $resolvedExePath
        Subject = $Subject
        CertificateExportPath = $resolvedExportPath
        WouldCreateOrReuseCertificate = $true
        WouldTrustCurrentUser = [bool]$TrustCurrentUser
        WouldSignExe = $true
    }
    return
}

$certificate = $null
if (-not $ForceNewCertificate) {
    $certificate = Get-ExistingCodeSigningCertificate -CertificateSubject $Subject
}

if ($null -eq $certificate) {
    if ($PSCmdlet.ShouldProcess('Cert:\CurrentUser\My', "create self-signed code-signing certificate $Subject")) {
        $certificate = New-SelfSignedCertificate `
            -Type CodeSigningCert `
            -Subject $Subject `
            -CertStoreLocation 'Cert:\CurrentUser\My' `
            -KeyAlgorithm RSA `
            -KeyLength 3072 `
            -HashAlgorithm SHA256 `
            -KeyUsage DigitalSignature `
            -NotAfter (Get-Date).AddYears($YearsValid)
    }
}

if ($null -eq $certificate) {
    throw "No signing certificate was created or selected."
}

$exportDirectory = Split-Path -Parent $resolvedExportPath
if (-not [string]::IsNullOrWhiteSpace($exportDirectory)) {
    New-Item -ItemType Directory -Force -Path $exportDirectory | Out-Null
}

if ($PSCmdlet.ShouldProcess($resolvedExportPath, "export public certificate $($certificate.Thumbprint)")) {
    Export-Certificate -Cert $certificate -FilePath $resolvedExportPath -Force | Out-Null
}

if ($TrustCurrentUser) {
    foreach ($store in @('Cert:\CurrentUser\Root', 'Cert:\CurrentUser\TrustedPublisher')) {
        if ($PSCmdlet.ShouldProcess($store, "import public certificate $($certificate.Thumbprint)")) {
            Import-Certificate -FilePath $resolvedExportPath -CertStoreLocation $store | Out-Null
        }
    }
}
else {
    Write-Warning 'Certificate was not imported into CurrentUser\Root or CurrentUser\TrustedPublisher. Use -TrustCurrentUser for local trust.'
}

if ($PSCmdlet.ShouldProcess($resolvedExePath, "sign with $Subject")) {
    Set-AuthenticodeSignature -FilePath $resolvedExePath -Certificate $certificate -HashAlgorithm SHA256 | Out-Null
}

$signature = Get-AuthenticodeSignature -FilePath $resolvedExePath
if ($null -eq $signature.SignerCertificate -or $signature.SignerCertificate.Thumbprint -ne $certificate.Thumbprint) {
    throw "The EXE was not signed with the expected certificate."
}

if ($TrustCurrentUser -and $signature.Status -ne 'Valid') {
    throw "The EXE is signed, but the signature status is $($signature.Status), not Valid."
}

[pscustomobject]@{
    Mode = 'Signed'
    ExePath = $resolvedExePath
    Subject = $certificate.Subject
    Thumbprint = $certificate.Thumbprint
    CertificateExportPath = $resolvedExportPath
    TrustedCurrentUser = [bool]$TrustCurrentUser
    SignatureStatus = $signature.Status
}
