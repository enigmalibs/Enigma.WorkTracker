using System;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using Enigma.WorkTracker.Core.Storage;

namespace Enigma.WorkTracker.Core.Settings;

/// <summary>Windows DPAPI, current-user scope: <c>"dpapi:" + base64</c>.</summary>
[SupportedOSPlatform("windows")]
public sealed class DpapiSecretProtector : ISecretProtector
{
    public bool IsEncrypted => true;

    public string Protect(string plainText)
    {
        ArgumentNullException.ThrowIfNull(plainText);
        byte[] encrypted = ProtectedData.Protect(Encoding.UTF8.GetBytes(plainText), optionalEntropy: null, DataProtectionScope.CurrentUser);
        return SecretFormat.DpapiPrefix + Convert.ToBase64String(encrypted);
    }

    public string Unprotect(string protectedText)
    {
        ArgumentNullException.ThrowIfNull(protectedText);
        if (protectedText.StartsWith(SecretFormat.PlainPrefix, StringComparison.Ordinal))
        {
            return protectedText[SecretFormat.PlainPrefix.Length..];
        }

        if (!protectedText.StartsWith(SecretFormat.DpapiPrefix, StringComparison.Ordinal))
        {
            throw SecretFormat.UnknownFormat();
        }

        try
        {
            byte[] encrypted = Convert.FromBase64String(protectedText[SecretFormat.DpapiPrefix.Length..]);
            return Encoding.UTF8.GetString(ProtectedData.Unprotect(encrypted, optionalEntropy: null, DataProtectionScope.CurrentUser));
        }
        catch (Exception exception) when (exception is CryptographicException or FormatException)
        {
            throw new StorageException("The stored secret could not be decrypted for the current Windows user.", exception);
        }
    }
}
