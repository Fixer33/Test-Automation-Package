using System;

namespace Fixer33.TestAutomation
{
    /// <summary>A test step failed (timeout, stuck player, missing preset). The message says why.</summary>
    public sealed class TestAutomationException : Exception
    {
        public TestAutomationException(string message) : base(message) { }
    }
}
