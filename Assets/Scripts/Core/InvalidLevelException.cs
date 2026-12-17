using System;
using System.Collections.Generic;

namespace BlockEscape.Core
{
    public sealed class InvalidLevelException : Exception
    {
        public InvalidLevelException(IReadOnlyList<string> errors)
            : base("Invalid level:\n" + string.Join("\n", errors))
        {
            Errors = errors;
        }

        public IReadOnlyList<string> Errors { get; }
    }
}
