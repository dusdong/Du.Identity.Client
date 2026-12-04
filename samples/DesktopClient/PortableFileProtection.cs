using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;

internal static class PortableFileProtection
{
    private const UnixFileMode PrivateFile = UnixFileMode.UserRead | UnixFileMode.UserWrite;
    private const UnixFileMode PrivateDirectory = PrivateFile | UnixFileMode.UserExecute;

    internal static void CreateDirectory(string path)
    {
        RequirePath(Path.GetDirectoryName(path)!);
        if (OperatingSystem.IsWindows())
        {
            if (!WindowsCreateDirectory(path, IntPtr.Zero))
                throw new IOException(new Win32Exception(Marshal.GetLastPInvokeError()).Message);
            ProtectWindowsDirectory(path);
        }
        else if (OperatingSystem.IsMacOS() || OperatingSystem.IsLinux())
        {
            if (Mkdir(path, (uint)PrivateDirectory) != 0)
                throw new IOException(new Win32Exception(Marshal.GetLastPInvokeError()).Message);
        }
        else
        {
            throw new PlatformNotSupportedException();
        }
        Require(path, directory: true);
    }

    internal static FileStream CreateFile(string path)
    {
        var file = OperatingSystem.IsWindows()
            ? CreateWindowsFile(path)
            : new FileStream(path, new FileStreamOptions
            {
                Mode = FileMode.CreateNew, Access = FileAccess.Write, UnixCreateMode = PrivateFile,
            });
        try
        {
            Require(path, directory: false);
            return file;
        }
        catch
        {
            file.Dispose();
            throw;
        }
    }

    internal static void RequirePath(string path)
    {
        for (var current = new DirectoryInfo(path); current is not null; current = current.Parent)
        {
            if ((current.Attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != FileAttributes.Directory)
                throw new IOException("PORTABLE_PATH_INVALID");
        }
        Require(path, directory: true);
    }

    internal static void Require(string path, bool directory)
    {
        var attributes = File.GetAttributes(path);
        if (attributes.HasFlag(FileAttributes.ReparsePoint) || directory != attributes.HasFlag(FileAttributes.Directory))
            throw new IOException("PORTABLE_PATH_INVALID");

        if (OperatingSystem.IsWindows())
        {
            RequireWindowsAccess(path, directory);
            return;
        }

        if (!OperatingSystem.IsMacOS() && !OperatingSystem.IsLinux())
            throw new PlatformNotSupportedException();

        var info = OperatingSystem.IsMacOS() ? MacStat(path) : LinuxStat(path);
        if (info.Owner != GetEffectiveUserId() || (info.Mode & 0xf000) != (directory ? 0x4000 : 0x8000) ||
            (!directory && info.Links != 1) || File.GetUnixFileMode(path) != (directory ? PrivateDirectory : PrivateFile))
            throw new UnauthorizedAccessException("PORTABLE_OWNER_OR_MODE_INVALID");

        if (OperatingSystem.IsMacOS())
            RequireNoMacAcl(path);
    }

    [SupportedOSPlatform("windows")]
    private static FileStream CreateWindowsFile(string path)
    {
        using var identity = WindowsIdentity.GetCurrent();
        var user = identity.User ?? throw new UnauthorizedAccessException();
        // 令牌的默认文件所有者可能是 Administrators，必须在创建时指定当前 SID。
        var security = new FileSecurity();
        security.SetOwner(user);
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.AddAccessRule(new FileSystemAccessRule(user, FileSystemRights.FullControl, AccessControlType.Allow));
        return new FileInfo(path).Create(FileMode.CreateNew, FileSystemRights.FullControl, FileShare.None, 4096,
            FileOptions.None, security);
    }

    [SupportedOSPlatform("windows")]
    private static void ProtectWindowsDirectory(string path)
    {
        using var identity = WindowsIdentity.GetCurrent();
        var user = identity.User ?? throw new UnauthorizedAccessException();
        var security = new DirectorySecurity();
        security.SetOwner(user);
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.AddAccessRule(new FileSystemAccessRule(user, FileSystemRights.FullControl,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        new DirectoryInfo(path).SetAccessControl(security);
    }

    [SupportedOSPlatform("windows")]
    private static void RequireWindowsAccess(string path, bool directory)
    {
        using var identity = WindowsIdentity.GetCurrent();
        var user = identity.User ?? throw new UnauthorizedAccessException();
        var security = directory ? (FileSystemSecurity)new DirectoryInfo(path).GetAccessControl() : new FileInfo(path).GetAccessControl();
        if (!user.Equals(security.GetOwner(typeof(SecurityIdentifier))))
            throw new UnauthorizedAccessException("PORTABLE_OWNER_INVALID");

        // 只接受当前 SID，且当前对象须继承或直接拥有访问权限。
        var rules = security.GetAccessRules(includeExplicit: true, includeInherited: true, typeof(SecurityIdentifier))
            .OfType<FileSystemAccessRule>().ToArray();
        if (rules.Length == 0 || rules.Any(rule => !user.Equals(rule.IdentityReference) || rule.AccessControlType != AccessControlType.Allow) ||
            !rules.Any(rule => (rule.PropagationFlags & PropagationFlags.InheritOnly) == 0 &&
                (rule.FileSystemRights & FileSystemRights.FullControl) == FileSystemRights.FullControl))
            throw new UnauthorizedAccessException("PORTABLE_ACL_INVALID");
    }

    private static (uint Owner, ushort Mode, uint Links) MacStat(string path)
    {
        var result = RuntimeInformation.ProcessArchitecture == Architecture.X64
            ? DarwinStatIntel(path, out var stat)
            : DarwinStat(path, out stat);
        if (result != 0)
            throw new IOException("PORTABLE_STAT_FAILED");
        return (stat.Owner, stat.Mode, stat.Links);
    }

    private static void RequireNoMacAcl(string path)
    {
        const int extendedAcl = 0x100;
        const int noAcl = 2; // Darwin 对没有扩展 ACL 的对象返回 ENOENT。
        var acl = ReadAcl(path, extendedAcl);
        if (acl == IntPtr.Zero)
        {
            if (Marshal.GetLastPInvokeError() != noAcl)
                throw new IOException("PORTABLE_ACL_UNAVAILABLE");
            return;
        }
        try
        {
            // Darwin 返回 0 表示成功读到一条 ACL。空 ACL 返回 EINVAL。
            if (ReadAclEntry(acl, 0, out _) == 0 || Marshal.GetLastPInvokeError() != 22)
                throw new UnauthorizedAccessException("PORTABLE_ACL_INVALID");
        }
        finally { FreeAcl(acl); }
    }

    private static (uint Owner, ushort Mode, uint Links) LinuxStat(string path)
    {
        const int currentDirectory = -100;
        const int noFollow = 0x100;
        const uint required = 0x0f; // STATX_TYPE、STATX_MODE、STATX_NLINK、STATX_UID
        if (Statx(currentDirectory, path, noFollow, required, out var stat) != 0 ||
            (stat.Valid & required) != required)
            throw new IOException("PORTABLE_STAT_FAILED");
        return (stat.Owner, stat.Mode, stat.Links);
    }

    [StructLayout(LayoutKind.Explicit, Size = 144)]
    private struct DarwinFileInfo
    {
        [FieldOffset(4)] public ushort Mode;
        [FieldOffset(6)] public ushort Links;
        [FieldOffset(16)] public uint Owner;
    }

    [StructLayout(LayoutKind.Explicit, Size = 256)]
    private struct LinuxFileInfo
    {
        [FieldOffset(0)] public uint Valid;
        [FieldOffset(16)] public uint Links;
        [FieldOffset(20)] public uint Owner;
        [FieldOffset(28)] public ushort Mode;
    }

    [DllImport("libc", EntryPoint = "mkdir", SetLastError = true)]
    private static extern int Mkdir([MarshalAs(UnmanagedType.LPUTF8Str)] string path, uint mode);

    [DllImport("libc", EntryPoint = "geteuid")]
    private static extern uint GetEffectiveUserId();

    [DllImport("libc", EntryPoint = "lstat", SetLastError = true)]
    private static extern int DarwinStat([MarshalAs(UnmanagedType.LPUTF8Str)] string path, out DarwinFileInfo info);

    [DllImport("libc", EntryPoint = "lstat$INODE64", SetLastError = true)]
    private static extern int DarwinStatIntel([MarshalAs(UnmanagedType.LPUTF8Str)] string path, out DarwinFileInfo info);

    [DllImport("libc", EntryPoint = "acl_get_file", SetLastError = true)]
    private static extern IntPtr ReadAcl([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int type);

    [DllImport("libc", EntryPoint = "acl_get_entry", SetLastError = true)]
    private static extern int ReadAclEntry(IntPtr acl, int entry, out IntPtr result);

    [DllImport("libc", EntryPoint = "acl_free")]
    private static extern int FreeAcl(IntPtr acl);

    [DllImport("libc", EntryPoint = "statx", SetLastError = true)]
    private static extern int Statx(int directory, [MarshalAs(UnmanagedType.LPUTF8Str)] string path, int flags,
        uint mask, out LinuxFileInfo info);

    [DllImport("kernel32.dll", EntryPoint = "CreateDirectoryW", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WindowsCreateDirectory(string path, IntPtr security);
}
