using System.Diagnostics;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace TodoistRoulette.WinForms;

internal enum LocalCodeSigningOfferState
{
    Offer,
    AlreadySigned,
    PromptDisabled,
    DeclinedForThisExecutable,
    UnsupportedExecutable
}

internal static class LocalCodeSigningSetup
{
    public const string DisablePromptEnvironmentVariable = "TODOIST_ROULETTE_DISABLE_LOCAL_SIGNING_PROMPT";
    private const string CertificateSubject = "CN=Todoist Roulette Local";
    private const string AppDataFolderName = "TodoistRoulette";
    private const string DeclineMarkerFileName = "local-signing-declined.sha256";
    private const string HelperScriptFileName = "local-signing-helper.ps1";
    private const string PublicCertificateFileName = "TodoistRouletteLocal.cer";
    private const string LogFileName = "local-signing-setup.log";

    internal static string ConsentPromptText =>
        "Windows \u043f\u043e\u043a\u0430\u0437\u044b\u0432\u0430\u0435\u0442 \u043f\u0440\u0435\u0434\u0443\u043f\u0440\u0435\u0436\u0434\u0435\u043d\u0438\u0435 \"\u041d\u0435\u043f\u0440\u043e\u0432\u0435\u0440\u0435\u043d\u043d\u044b\u0439 \u0438\u0437\u0434\u0430\u0442\u0435\u043b\u044c\", \u043f\u043e\u0442\u043e\u043c\u0443 \u0447\u0442\u043e \u044d\u0442\u043e\u0442 EXE \u043d\u0435 \u043f\u043e\u0434\u043f\u0438\u0441\u0430\u043d.\n\n" +
        "\u0423\u0441\u0442\u0430\u043d\u043e\u0432\u0438\u0442\u044c \u043b\u043e\u043a\u0430\u043b\u044c\u043d\u044b\u0439 self-signed \u0441\u0435\u0440\u0442\u0438\u0444\u0438\u043a\u0430\u0442 \u0434\u043b\u044f \u0442\u0435\u043a\u0443\u0449\u0435\u0433\u043e \u043f\u043e\u043b\u044c\u0437\u043e\u0432\u0430\u0442\u0435\u043b\u044f, \u0434\u043e\u0431\u0430\u0432\u0438\u0442\u044c \u0435\u0433\u043e \u0432 \u0434\u043e\u0432\u0435\u0440\u0435\u043d\u043d\u044b\u0435 \u0441\u0435\u0440\u0442\u0438\u0444\u0438\u043a\u0430\u0442\u044b \u044d\u0442\u043e\u0439 Windows \u0438 \u043f\u043e\u0434\u043f\u0438\u0441\u0430\u0442\u044c \u044d\u0442\u043e\u0442 EXE?\n\n" +
        "\u042d\u0442\u043e \u0434\u0435\u0439\u0441\u0442\u0432\u0443\u0435\u0442 \u0442\u043e\u043b\u044c\u043a\u043e \u043d\u0430 \u044d\u0442\u043e\u043c \u041f\u041a \u0438 \u0434\u043b\u044f \u0441\u043b\u0435\u0434\u0443\u044e\u0449\u0438\u0445 \u0437\u0430\u043f\u0443\u0441\u043a\u043e\u0432. \u041f\u0440\u0438\u043b\u043e\u0436\u0435\u043d\u0438\u0435 \u0437\u0430\u043a\u0440\u043e\u0435\u0442\u0441\u044f, \u043f\u043e\u0434\u043f\u0438\u0448\u0435\u0442 \u0444\u0430\u0439\u043b \u0438 \u043e\u0442\u043a\u0440\u043e\u0435\u0442\u0441\u044f \u0441\u043d\u043e\u0432\u0430.";

    public static bool PromptAndStartIfNeeded(IWin32Window owner)
    {
        var executablePath = Application.ExecutablePath;
        var appDataDirectory = GetAppDataDirectory();
        var offerState = GetOfferState(
            executablePath,
            appDataDirectory,
            IsAuthenticodeSigned(executablePath),
            IsPromptDisabled());

        if (offerState != LocalCodeSigningOfferState.Offer)
        {
            return false;
        }

        var result = MessageBox.Show(
            owner,
            ConsentPromptText,
            "Todoist Roulette",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2);

        if (result != DialogResult.Yes)
        {
            try
            {
                RememberDeclineForExecutable(executablePath, appDataDirectory);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or CryptographicException)
            {
                // A failed decline marker should not block the normal app startup.
            }

            return false;
        }

        try
        {
            StartSetupHelper(executablePath, appDataDirectory, Environment.ProcessId);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            MessageBox.Show(
                owner,
                $"\u041d\u0435 \u0443\u0434\u0430\u043b\u043e\u0441\u044c \u0437\u0430\u043f\u0443\u0441\u0442\u0438\u0442\u044c \u043f\u043e\u043c\u043e\u0449\u043d\u0438\u043a \u043b\u043e\u043a\u0430\u043b\u044c\u043d\u043e\u0439 \u043f\u043e\u0434\u043f\u0438\u0441\u0438.\n\n{ex.Message}",
                "Todoist Roulette",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return false;
        }
    }

    internal static LocalCodeSigningOfferState GetOfferState(
        string executablePath,
        string appDataDirectory,
        bool isAuthenticodeSigned,
        bool isPromptDisabled)
    {
        if (isPromptDisabled)
        {
            return LocalCodeSigningOfferState.PromptDisabled;
        }

        if (isAuthenticodeSigned)
        {
            return LocalCodeSigningOfferState.AlreadySigned;
        }

        if (!File.Exists(executablePath) ||
            !string.Equals(Path.GetExtension(executablePath), ".exe", StringComparison.OrdinalIgnoreCase))
        {
            return LocalCodeSigningOfferState.UnsupportedExecutable;
        }

        var executableHash = ComputeSha256(executablePath);
        var declinedHash = ReadDeclinedHash(appDataDirectory);
        return string.Equals(executableHash, declinedHash, StringComparison.OrdinalIgnoreCase)
            ? LocalCodeSigningOfferState.DeclinedForThisExecutable
            : LocalCodeSigningOfferState.Offer;
    }

    internal static bool IsPromptDisabled()
    {
        var value = Environment.GetEnvironmentVariable(DisablePromptEnvironmentVariable);
        return string.Equals(value, "1", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(value, "true", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(value, "yes", StringComparison.OrdinalIgnoreCase);
    }

    internal static bool IsAuthenticodeSigned(string executablePath)
    {
        if (!File.Exists(executablePath))
        {
            return false;
        }

        try
        {
#pragma warning disable SYSLIB0057
            using var certificate = X509Certificate.CreateFromSignedFile(executablePath);
#pragma warning restore SYSLIB0057
            return certificate is not null;
        }
        catch (CryptographicException)
        {
            return false;
        }
    }

    internal static void RememberDeclineForExecutable(string executablePath, string appDataDirectory)
    {
        Directory.CreateDirectory(appDataDirectory);
        File.WriteAllText(
            GetDeclineMarkerPath(appDataDirectory),
            ComputeSha256(executablePath),
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    internal static string BuildHelperScript()
    {
        return """
param(
    [Parameter(Mandatory = $true)]
    [string] $ExePath,

    [Parameter(Mandatory = $true)]
    [int] $WaitForProcessId,

    [Parameter(Mandatory = $true)]
    [string] $AppDataDirectory
)

Set-StrictMode -Version 3.0
$ErrorActionPreference = 'Stop'

$subject = 'CN=Todoist Roulette Local'
$publicCertificatePath = Join-Path $AppDataDirectory 'TodoistRouletteLocal.cer'
$logPath = Join-Path $AppDataDirectory 'local-signing-setup.log'

function Write-SetupLog {
    param([string] $Message)

    $line = '{0:o} {1}' -f (Get-Date), $Message
    Add-Content -Path $logPath -Value $line -Encoding UTF8
}

try {
    New-Item -ItemType Directory -Force -Path $AppDataDirectory | Out-Null
    Write-SetupLog "START ExePath=$ExePath WaitForProcessId=$WaitForProcessId"

    if (Get-Process -Id $WaitForProcessId -ErrorAction SilentlyContinue) {
        Wait-Process -Id $WaitForProcessId -Timeout 60 -ErrorAction SilentlyContinue
    }

    $currentProcessPath = [System.Diagnostics.Process]::GetCurrentProcess().MainModule.FileName
    if ([string]::Equals(
        [System.IO.Path]::GetFullPath($ExePath),
        [System.IO.Path]::GetFullPath($currentProcessPath),
        [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to sign the currently running process: $ExePath"
    }

    $now = Get-Date
    $certificate = Get-ChildItem -Path Cert:\CurrentUser\My |
        Where-Object {
            $_.Subject -eq $subject -and
            $_.HasPrivateKey -and
            $_.NotAfter -gt $now -and
            ($_.EnhancedKeyUsageList | Where-Object {
                $_.FriendlyName -eq 'Code Signing' -or $_.Value -eq '1.3.6.1.5.5.7.3.3'
            })
        } |
        Sort-Object -Property NotAfter -Descending |
        Select-Object -First 1

    if ($null -eq $certificate) {
        $certificate = New-SelfSignedCertificate `
            -Type CodeSigningCert `
            -Subject $subject `
            -CertStoreLocation 'Cert:\CurrentUser\My' `
            -KeyAlgorithm RSA `
            -KeyLength 3072 `
            -HashAlgorithm SHA256 `
            -KeyUsage DigitalSignature `
            -NotAfter (Get-Date).AddYears(3)
        Write-SetupLog "CERT_CREATED Thumbprint=$($certificate.Thumbprint)"
    }
    else {
        Write-SetupLog "CERT_REUSED Thumbprint=$($certificate.Thumbprint)"
    }

    Export-Certificate -Cert $certificate -FilePath $publicCertificatePath -Force | Out-Null
    Import-Certificate -FilePath $publicCertificatePath -CertStoreLocation Cert:\CurrentUser\Root | Out-Null
    Import-Certificate -FilePath $publicCertificatePath -CertStoreLocation Cert:\CurrentUser\TrustedPublisher | Out-Null

    Set-AuthenticodeSignature -FilePath $ExePath -Certificate $certificate -HashAlgorithm SHA256 | Out-Null
    $signature = Get-AuthenticodeSignature -FilePath $ExePath
    if ($null -eq $signature.SignerCertificate -or $signature.SignerCertificate.Thumbprint -ne $certificate.Thumbprint) {
        throw "The EXE was not signed with the expected certificate."
    }

    if ($signature.Status -ne 'Valid') {
        throw "The EXE is signed, but the signature status is $($signature.Status), not Valid."
    }

    Write-SetupLog "SIGNED Status=$($signature.Status) Thumbprint=$($certificate.Thumbprint)"
    Start-Process -FilePath $ExePath
}
catch {
    Write-SetupLog "ERROR $($_.Exception.Message)"
}
""";
    }

    internal static string GetAppDataDirectory()
    {
        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            AppDataFolderName);
    }

    internal static string GetDeclineMarkerPath(string appDataDirectory)
    {
        return Path.Combine(appDataDirectory, DeclineMarkerFileName);
    }

    private static void StartSetupHelper(string executablePath, string appDataDirectory, int processId)
    {
        Directory.CreateDirectory(appDataDirectory);

        var helperScriptPath = Path.Combine(appDataDirectory, HelperScriptFileName);
        File.WriteAllText(
            helperScriptPath,
            BuildHelperScript(),
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

        var powerShellPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.System),
            "WindowsPowerShell",
            "v1.0",
            "powershell.exe");
        if (!File.Exists(powerShellPath))
        {
            powerShellPath = "powershell.exe";
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = powerShellPath,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        startInfo.ArgumentList.Add("-NoProfile");
        startInfo.ArgumentList.Add("-ExecutionPolicy");
        startInfo.ArgumentList.Add("Bypass");
        startInfo.ArgumentList.Add("-File");
        startInfo.ArgumentList.Add(helperScriptPath);
        startInfo.ArgumentList.Add("-ExePath");
        startInfo.ArgumentList.Add(executablePath);
        startInfo.ArgumentList.Add("-WaitForProcessId");
        startInfo.ArgumentList.Add(processId.ToString());
        startInfo.ArgumentList.Add("-AppDataDirectory");
        startInfo.ArgumentList.Add(appDataDirectory);

        if (Process.Start(startInfo) is null)
        {
            throw new InvalidOperationException("\u041d\u0435 \u0443\u0434\u0430\u043b\u043e\u0441\u044c \u0437\u0430\u043f\u0443\u0441\u0442\u0438\u0442\u044c \u043f\u043e\u043c\u043e\u0449\u043d\u0438\u043a \u043b\u043e\u043a\u0430\u043b\u044c\u043d\u043e\u0439 \u043f\u043e\u0434\u043f\u0438\u0441\u0438.");
        }
    }

    private static string ComputeSha256(string executablePath)
    {
        using var stream = File.OpenRead(executablePath);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    private static string? ReadDeclinedHash(string appDataDirectory)
    {
        var markerPath = GetDeclineMarkerPath(appDataDirectory);
        return File.Exists(markerPath)
            ? File.ReadAllText(markerPath).Trim()
            : null;
    }
}
