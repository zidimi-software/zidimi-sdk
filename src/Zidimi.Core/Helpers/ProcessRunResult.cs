namespace Zidimi.Core.Helpers;

public sealed record ProcessRunResult(
    int ExitCode,
    string StandardOutput,
    string StandardError);
