namespace Enigma.WorkTracker.Core.Exchange;

/// <summary>What an import wrote.</summary>
/// <param name="Created">The items whose id was unknown, now created.</param>
/// <param name="Updated">The items whose id was stored, now replaced by the imported version.</param>
public sealed record ImportResult(ExchangeCounts Created, ExchangeCounts Updated);
