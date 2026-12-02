using System.Runtime.InteropServices;
using Xunit;

namespace NuGetizer.Tests;

public class RuntimeFactAttribute : FactAttribute
{
    /// <summary>
    /// Use <c>nameof(OSPlatform.Windows|Linux|OSX|FreeBSD)</c>
    /// </summary>
    public RuntimeFactAttribute(string osPlatform)
    {
        if (!RuntimePlatform.Is(osPlatform))
            Skip = $"Only running on {osPlatform}.";
    }

    public RuntimeFactAttribute(Architecture architecture)
    {
        if (RuntimeInformation.ProcessArchitecture != architecture)
            Skip = $"Requires {architecture} but was {RuntimeInformation.ProcessArchitecture}.";
    }

    /// <summary>
    /// Empty constructor for use in combination with RuntimeIdentifier property.
    /// </summary>
    public RuntimeFactAttribute() { }

#if !NET472
    /// <summary>
    /// Sets the runtime identifier the test requires to run.
    /// </summary>
    public string? RuntimeIdentifier
    {
        get => RuntimeInformation.RuntimeIdentifier;
        set
        {
            if (value != null && RuntimeInformation.RuntimeIdentifier != value)
                Skip += $"Requires {value} but was {RuntimeInformation.RuntimeIdentifier}.";
        }
    }
#endif
}

public class RuntimeTheoryAttribute : TheoryAttribute
{
    /// <summary>
    /// Use <c>nameof(OSPlatform.Windows|Linux|OSX|FreeBSD)</c>
    /// </summary>
    public RuntimeTheoryAttribute(string osPlatform)
    {
        if (!RuntimePlatform.Is(osPlatform))
            Skip = $"Only running on {osPlatform}.";
    }

    public RuntimeTheoryAttribute(Architecture architecture)
    {
        if (RuntimeInformation.ProcessArchitecture != architecture)
            Skip = $"Requires {architecture} but was {RuntimeInformation.ProcessArchitecture}.";
    }

    /// <summary>
    /// Empty constructor for use in combination with RuntimeIdentifier property.
    /// </summary>
    public RuntimeTheoryAttribute() { }

#if !NET472
    /// <summary>
    /// Sets the runtime identifier the test requires to run.
    /// </summary>
    public string? RuntimeIdentifier
    {
        get => RuntimeInformation.RuntimeIdentifier;
        set
        {
            if (value != null && RuntimeInformation.RuntimeIdentifier != value)
                Skip += $"Requires {value} but was {RuntimeInformation.RuntimeIdentifier}.";
        }
    }
#endif
}

static class RuntimePlatform
{
    /// <summary>
    /// Checks the OS platform case-insensitively: .NET Framework compares names as given
    /// and only knows the upper-case ones (<c>WINDOWS</c>), unlike .NET.
    /// </summary>
    public static bool Is(string osPlatform)
        => osPlatform == null || RuntimeInformation.IsOSPlatform(OSPlatform.Create(osPlatform.ToUpperInvariant()));
}
