using System.Runtime.InteropServices;
using System.Security;
using SmartDiskCleanup.Core.Interfaces;
using SmartDiskCleanup.Infrastructure.Helpers;

namespace SmartDiskCleanup.Infrastructure.Services;

/// <summary>
/// Sends files to the Windows Recycle Bin via the Shell SHFileOperationW API
/// (FO_DELETE + FOF_ALLOWUNDO). Never falls back to permanent deletion.
/// </summary>
public sealed class WindowsRecycleBinService : IRecycleBinService
{
    private const uint FO_DELETE = 0x0003;
    private const ushort FOF_SILENT = 0x0004;
    private const ushort FOF_NOCONFIRMATION = 0x0010;
    private const ushort FOF_ALLOWUNDO = 0x0040;
    private const ushort FOF_NOERRORUI = 0x0400;

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, EntryPoint = "SHFileOperationW", SetLastError = true)]
    private static extern int SHFileOperation(ref SHFILEOPSTRUCT fileOp);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SHFILEOPSTRUCT
    {
        public IntPtr hwnd;
        public uint wFunc;
        public IntPtr pFrom;
        public IntPtr pTo;
        public ushort fFlags;
        public int fAnyOperationsAborted;
        public IntPtr hNameMappings;
        public IntPtr lpszProgressTitle;
    }

    public bool TrySendToRecycleBin(string path, out string? error)
    {
        error = null;

        if (!OperatingSystem.IsWindows())
        {
            error = "Recycle Bin integration requires Windows.";
            return false;
        }

        if (!CleanupEligibilityRules.IsSafeLocalFilePath(path, out var fullPath))
        {
            error = "Unsafe or non-local path rejected before Recycle Bin operation.";
            return false;
        }

        try
        {
            if (!File.Exists(fullPath))
            {
                error = "File is missing or is not a regular file.";
                return false;
            }

            // SHFileOperation expects a double-null-terminated list of paths.
            var pathBuffer = Marshal.StringToHGlobalUni(fullPath + "\0");
            try
            {
                var operation = new SHFILEOPSTRUCT
                {
                    hwnd = IntPtr.Zero,
                    wFunc = FO_DELETE,
                    pFrom = pathBuffer,
                    pTo = IntPtr.Zero,
                    fFlags = FOF_ALLOWUNDO | FOF_NOCONFIRMATION | FOF_SILENT | FOF_NOERRORUI,
                    fAnyOperationsAborted = 0
                };

                var result = SHFileOperation(ref operation);
                if (result != 0)
                {
                    error = DescribeShellError(result);
                    return false;
                }

                if (operation.fAnyOperationsAborted != 0)
                {
                    error = "Windows cancelled the Recycle Bin operation.";
                    return false;
                }

                // Confirm the file was actually removed from its original location.
                if (File.Exists(fullPath) || Directory.Exists(fullPath))
                {
                    error = "File still exists after Recycle Bin operation; not reported as success.";
                    return false;
                }

                return true;
            }
            finally
            {
                Marshal.FreeHGlobal(pathBuffer);
            }
        }
        catch (Exception ex) when (SafeDirectoryTraversal.IsRecoverableFileSystemException(ex))
        {
            error = ex switch
            {
                UnauthorizedAccessException => "Access denied by Windows permissions.",
                SecurityException => "Security policy denied access.",
                PathTooLongException => "Path is too long.",
                FileNotFoundException or DirectoryNotFoundException => "File is missing.",
                IOException => "File is locked or in use.",
                _ => ex.Message
            };
            return false;
        }
    }

    private static string DescribeShellError(int code) => code switch
    {
        0x4C7 => "Windows cancelled the Recycle Bin operation (0x4C7).",
        0x2 => "File was not found (0x2).",
        0x5 => "Access denied by Windows permissions (0x5).",
        0x20 => "Sharing violation; file is in use (0x20).",
        0x51 => "File is in use or locked (0x51).",
        _ => $"Windows Shell Recycle Bin operation failed (0x{code:X4})."
    };
}
