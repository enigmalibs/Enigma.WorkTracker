using System;
using Enigma.WorkTracker.Core.Storage;

namespace Enigma.WorkTracker.Core.Settings;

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
