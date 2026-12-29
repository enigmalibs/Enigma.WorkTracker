using Enigma.WorkTracker.Core.Settings;

namespace Enigma.WorkTracker.Desktop.ViewModels.Settings;

/// <summary>One entry of the provider list, with the connection-string example shown as a watermark.</summary>
public sealed record StorageProviderOption(StorageProviderKind Kind, string Label, string Watermark)
{
    public override string ToString() => Label;
}
