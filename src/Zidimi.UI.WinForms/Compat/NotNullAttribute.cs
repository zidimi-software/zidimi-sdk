namespace System.Diagnostics.CodeAnalysis;

/// <summary>
/// Polyfill for System.Diagnostics.CodeAnalysis.NotNullAttribute (.NET Standard 2.1+).
/// </summary>
[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Property | AttributeTargets.ReturnValue, AllowMultiple = false, Inherited = false)]
internal sealed class NotNullAttribute : Attribute { }