using System;
using System.Collections.Generic;
using System.Linq;

namespace Enigma.WorkTracker.Core.Domain;

/// <summary>Thrown when a change breaks a domain rule; lists every broken rule.</summary>
public sealed class DomainValidationException : Exception
{
    public DomainValidationException(IEnumerable<string> errors)
        : this(errors.ToArray())
    {
    }

    public DomainValidationException(string error)
        : this([error])
    {
    }

    private DomainValidationException(string[] errors)
        : base(string.Join(" ", errors))
    {
        Errors = errors;
    }

    public IReadOnlyList<string> Errors { get; }
}
