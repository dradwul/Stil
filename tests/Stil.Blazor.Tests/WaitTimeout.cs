using System.Runtime.CompilerServices;
using Bunit;

namespace Stil.Blazor.Tests;

internal static class WaitTimeout
{
    /// <summary>
    /// How long WaitForAssertion and the like wait before a test fails. bUnit's own second is too
    /// short when the computer is busy with other test projects. A test that passes is not slower.
    /// </summary>
    [ModuleInitializer]
    internal static void Set() => BunitContext.DefaultWaitTimeout = TimeSpan.FromSeconds(30);
}
