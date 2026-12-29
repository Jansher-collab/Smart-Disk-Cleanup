using SmartDiskCleanup.Core.Exceptions;

namespace SmartDiskCleanup.Infrastructure.Helpers;

public static class DriveNameParser
{
    public static string Normalize(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            throw new ValidationException("A drive name is required (for example, 'C:').");

        var trimmed = input.Trim().Replace("/", "\\");
        if (trimmed.Length == 1 && char.IsLetter(trimmed[0]))
            trimmed += ":";
        if (trimmed.EndsWith("\\", StringComparison.Ordinal))
            trimmed = trimmed.TrimEnd('\\');

        if (trimmed.Length != 2 || !char.IsLetter(trimmed[0]) || trimmed[1] != ':')
            throw new ValidationException("Invalid drive name. Use a Windows drive letter such as 'C:'.");

        return char.ToUpperInvariant(trimmed[0]) + ":";
    }
}
