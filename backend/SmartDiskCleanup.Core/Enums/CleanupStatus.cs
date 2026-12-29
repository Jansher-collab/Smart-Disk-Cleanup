namespace SmartDiskCleanup.Core.Enums;

public enum CleanupStatus
{
    Pending = 0,
    Running = 1,
    Completed = 2,
    Cancelled = 3,
    Failed = 4,
    PartiallyCompleted = 5
}
