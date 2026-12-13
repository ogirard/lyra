namespace Lyra.Core.Backup;

public enum BackupProblem
{
    NotABackup,
    FormatTooNew,
    DataTooNew,
    Damaged,
}

public sealed class BackupException(BackupProblem problem, string message) : Exception(message)
{
    public BackupProblem Problem { get; } = problem;
}
