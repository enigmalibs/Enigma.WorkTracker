using System;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using Enigma.WorkTracker.Core.Storage;

namespace Enigma.WorkTracker.Core.Settings;

/// <summary>Protects a secret before it is written to the settings file.</summary>
public interface ISecretProtector
{
    /// <summary><see langword="true"/> when <see cref="Protect"/> encrypts; <see langword="false"/> when it stores the text as-is.</summary>
    bool IsEncrypted { get; }

    /// <summary>The prefixed, protected form of <paramref name="plainText"/>.</summary>
    string Protect(string plainText);

    /// <summary>The plain text of a protected value; <see cref="StorageException"/> when it cannot be read.</summary>
    string Unprotect(string protectedText);
}

/// <summary>The prefixes that mark a protected value.</summary>
public static class SecretFormat
{
    public const string DpapiPrefix = "dpapi:";
    public const string PlainPrefix = "plain:";

    /// <summary><see langword="true"/> when the value carries one of the known prefixes.</summary>
    public static bool IsProtected(string? value)
        => value is not null
           && (value.StartsWith(DpapiPrefix, StringComparison.Ordinal) || value.StartsWith(PlainPrefix, StringComparison.Ordinal));

    internal static StorageException UnknownFormat() => new("The stored secret has an unknown format.");
}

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

/// <summary>No encryption, for systems without DPAPI: <c>"plain:" + text</c>.</summary>
public sealed class PlainSecretProtector : ISecretProtector
{
    public bool IsEncrypted => false;

    public string Protect(string plainText)
    {
        ArgumentNullException.ThrowIfNull(plainText);
        return SecretFormat.PlainPrefix + plainText;
    }

    public string Unprotect(string protectedText)
    {
        ArgumentNullException.ThrowIfNull(protectedText);
        if (protectedText.StartsWith(SecretFormat.PlainPrefix, StringComparison.Ordinal))
        {
            return protectedText[SecretFormat.PlainPrefix.Length..];
        }

        if (protectedText.StartsWith(SecretFormat.DpapiPrefix, StringComparison.Ordinal))
        {
            throw new StorageException("The stored secret was encrypted with Windows DPAPI and cannot be read on this system. Enter it again.");
        }

        throw SecretFormat.UnknownFormat();
    }
}
