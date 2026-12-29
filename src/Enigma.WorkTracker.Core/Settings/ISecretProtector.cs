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
