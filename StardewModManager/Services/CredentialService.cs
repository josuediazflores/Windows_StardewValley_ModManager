using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace StardewModManager.Services;

public static class CredentialService
{
    private const string CredentialTarget = "StardewModManager_NexusAPIKey";
    private static readonly string FallbackFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "StardewModManager",
        "credentials.dat"
    );

    public static void SaveApiKey(string apiKey)
    {
        if (TrySaveToCredentialManager(apiKey))
            return;

        SaveToFallbackFile(apiKey);
    }

    public static string? LoadApiKey()
    {
        var key = TryLoadFromCredentialManager();
        if (key != null)
            return key;

        return LoadFromFallbackFile();
    }

    public static void DeleteApiKey()
    {
        TryDeleteFromCredentialManager();
        DeleteFallbackFile();
    }

    // --- Windows Credential Manager via P/Invoke ---

    private static bool TrySaveToCredentialManager(string apiKey)
    {
        try
        {
            var byteArray = Encoding.UTF8.GetBytes(apiKey);

            var credential = new CREDENTIAL
            {
                Type = CRED_TYPE_GENERIC,
                TargetName = CredentialTarget,
                CredentialBlobSize = (uint)byteArray.Length,
                CredentialBlob = Marshal.AllocHGlobal(byteArray.Length),
                Persist = CRED_PERSIST_LOCAL_MACHINE,
                UserName = "NexusApiKey"
            };

            Marshal.Copy(byteArray, 0, credential.CredentialBlob, byteArray.Length);

            try
            {
                return CredWrite(ref credential, 0);
            }
            finally
            {
                Marshal.FreeHGlobal(credential.CredentialBlob);
            }
        }
        catch
        {
            return false;
        }
    }

    private static string? TryLoadFromCredentialManager()
    {
        try
        {
            if (!CredRead(CredentialTarget, CRED_TYPE_GENERIC, 0, out var credPointer))
                return null;

            try
            {
                var credential = Marshal.PtrToStructure<CREDENTIAL>(credPointer);
                if (credential.CredentialBlob == IntPtr.Zero || credential.CredentialBlobSize == 0)
                    return null;

                var byteArray = new byte[credential.CredentialBlobSize];
                Marshal.Copy(credential.CredentialBlob, byteArray, 0, (int)credential.CredentialBlobSize);
                return Encoding.UTF8.GetString(byteArray);
            }
            finally
            {
                CredFree(credPointer);
            }
        }
        catch
        {
            return null;
        }
    }

    private static void TryDeleteFromCredentialManager()
    {
        try
        {
            CredDelete(CredentialTarget, CRED_TYPE_GENERIC, 0);
        }
        catch
        {
            // Ignore - credential may not exist
        }
    }

    // --- Fallback: encrypted file in AppData ---

    private static void SaveToFallbackFile(string apiKey)
    {
        var dir = Path.GetDirectoryName(FallbackFilePath)!;
        Directory.CreateDirectory(dir);

        var plainBytes = Encoding.UTF8.GetBytes(apiKey);
        var encryptedBytes = ProtectedData.Protect(plainBytes, null, DataProtectionScope.CurrentUser);

        var data = new EncryptedCredential
        {
            Data = Convert.ToBase64String(encryptedBytes)
        };

        var json = JsonSerializer.Serialize(data);
        File.WriteAllText(FallbackFilePath, json);
    }

    private static string? LoadFromFallbackFile()
    {
        if (!File.Exists(FallbackFilePath))
            return null;

        try
        {
            var json = File.ReadAllText(FallbackFilePath);
            var data = JsonSerializer.Deserialize<EncryptedCredential>(json);

            if (data?.Data == null)
                return null;

            var encryptedBytes = Convert.FromBase64String(data.Data);
            var plainBytes = ProtectedData.Unprotect(encryptedBytes, null, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(plainBytes);
        }
        catch
        {
            return null;
        }
    }

    private static void DeleteFallbackFile()
    {
        if (File.Exists(FallbackFilePath))
        {
            try { File.Delete(FallbackFilePath); } catch { }
        }
    }

    private class EncryptedCredential
    {
        public string? Data { get; set; }
    }

    // --- P/Invoke declarations for Windows Credential Manager ---

    private const int CRED_TYPE_GENERIC = 1;
    private const int CRED_PERSIST_LOCAL_MACHINE = 2;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct CREDENTIAL
    {
        public int Flags;
        public int Type;
        public string TargetName;
        public string Comment;
        public long LastWritten;
        public uint CredentialBlobSize;
        public IntPtr CredentialBlob;
        public int Persist;
        public int AttributeCount;
        public IntPtr Attributes;
        public string TargetAlias;
        public string UserName;
    }

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CredWrite(ref CREDENTIAL credential, int flags);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CredRead(string target, int type, int flags, out IntPtr credential);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CredDelete(string target, int type, int flags);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern void CredFree(IntPtr buffer);
}
