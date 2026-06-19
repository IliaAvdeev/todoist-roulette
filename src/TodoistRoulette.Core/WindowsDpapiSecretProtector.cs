using System.Runtime.InteropServices;
using System.Text;

namespace TodoistRoulette.Core;

public sealed class WindowsDpapiSecretProtector : ISecretProtector
{
    private const int CryptProtectUiForbidden = 0x1;

    public string Protect(string plaintext)
    {
        ArgumentNullException.ThrowIfNull(plaintext);
        var bytes = Encoding.UTF8.GetBytes(plaintext);
        var protectedBytes = ProtectOrUnprotect(bytes, protect: true);
        return Convert.ToBase64String(protectedBytes);
    }

    public string Unprotect(string protectedValue)
    {
        ArgumentNullException.ThrowIfNull(protectedValue);
        var bytes = Convert.FromBase64String(protectedValue);
        var plaintextBytes = ProtectOrUnprotect(bytes, protect: false);
        return Encoding.UTF8.GetString(plaintextBytes);
    }

    private static byte[] ProtectOrUnprotect(byte[] bytes, bool protect)
    {
        var inputHandle = IntPtr.Zero;
        var outputBlob = new DataBlob();

        try
        {
            inputHandle = Marshal.AllocHGlobal(bytes.Length);
            Marshal.Copy(bytes, 0, inputHandle, bytes.Length);

            var inputBlob = new DataBlob
            {
                cbData = bytes.Length,
                pbData = inputHandle
            };

            var success = protect
                ? CryptProtectData(ref inputBlob, null, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, CryptProtectUiForbidden, ref outputBlob)
                : CryptUnprotectData(ref inputBlob, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, CryptProtectUiForbidden, ref outputBlob);

            if (!success)
            {
                throw new InvalidOperationException($"DPAPI failed with Win32 error {Marshal.GetLastWin32Error()}.");
            }

            var output = new byte[outputBlob.cbData];
            Marshal.Copy(outputBlob.pbData, output, 0, outputBlob.cbData);
            return output;
        }
        finally
        {
            if (inputHandle != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(inputHandle);
            }

            if (outputBlob.pbData != IntPtr.Zero)
            {
                LocalFree(outputBlob.pbData);
            }
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DataBlob
    {
        public int cbData;
        public IntPtr pbData;
    }

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CryptProtectData(
        ref DataBlob pDataIn,
        string? szDataDescr,
        IntPtr pOptionalEntropy,
        IntPtr pvReserved,
        IntPtr pPromptStruct,
        int dwFlags,
        ref DataBlob pDataOut);

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CryptUnprotectData(
        ref DataBlob pDataIn,
        IntPtr ppszDataDescr,
        IntPtr pOptionalEntropy,
        IntPtr pvReserved,
        IntPtr pPromptStruct,
        int dwFlags,
        ref DataBlob pDataOut);

    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr hMem);
}
