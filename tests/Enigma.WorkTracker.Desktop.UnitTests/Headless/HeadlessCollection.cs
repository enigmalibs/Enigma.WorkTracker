using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Headless;

/// <summary>The tests that need Avalonia's UI thread: they never run beside the others.</summary>
/// <remarks>
/// Avalonia starts anew for each of them, and the first thread to make an Avalonia object then becomes the UI thread.
/// The other tests make some too, a <c>CollectionViewSource</c> for instance, on whatever thread they run on.
/// </remarks>
[CollectionDefinition(DisableParallelization = true)]
public sealed class HeadlessCollection : ICollectionFixture<HeadlessSession>;
