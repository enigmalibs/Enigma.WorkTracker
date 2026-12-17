using System;
using System.Runtime.Versioning;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.Storage;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Settings;

public sealed class SecretProtectorTests
{
    [Fact]
    public void Plain_RoundTrips_WithItsPrefix()
    {
        PlainSecretProtector protector = new();

        string stored = protector.Protect("Host=db;Password=p");

        Assert.Equal("plain:Host=db;Password=p", stored);
        Assert.Equal("Host=db;Password=p", protector.Unprotect(stored));
        Assert.False(protector.IsEncrypted);
    }

    [Theory]
    [InlineData("Host=db")]
    [InlineData("secret:abc")]
    public void Plain_RejectsAnUnknownPrefix(string value)
    {
        Assert.Throws<StorageException>(() => new PlainSecretProtector().Unprotect(value));
    }

    [Fact]
    public void Plain_CannotReadADpapiValue()
    {
        Assert.Throws<StorageException>(() => new PlainSecretProtector().Unprotect("dpapi:AAAA"));
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public void Dpapi_RoundTrips_OnWindows()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "DPAPI exists on Windows only.");

        DpapiSecretProtector protector = new();

        string stored = protector.Protect("Host=db;Password=p");

        Assert.StartsWith("dpapi:", stored, StringComparison.Ordinal);
        Assert.DoesNotContain("Password", stored, StringComparison.Ordinal);
        Assert.Equal("Host=db;Password=p", protector.Unprotect(stored));
        Assert.Equal("Host=db", protector.Unprotect("plain:Host=db"));
        Assert.True(protector.IsEncrypted);
        Assert.Throws<StorageException>(() => protector.Unprotect("dpapi:bm90IGVuY3J5cHRlZA=="));
        Assert.Throws<StorageException>(() => protector.Unprotect("Host=db"));
    }

    [Fact]
    public void IsProtected_RecognisesBothPrefixes()
    {
        Assert.True(SecretFormat.IsProtected("dpapi:x"));
        Assert.True(SecretFormat.IsProtected("plain:x"));
        Assert.False(SecretFormat.IsProtected("Host=db"));
        Assert.False(SecretFormat.IsProtected(null));
    }
}
