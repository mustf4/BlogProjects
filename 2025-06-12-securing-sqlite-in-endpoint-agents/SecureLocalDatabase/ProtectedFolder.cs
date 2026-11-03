using System.Security.AccessControl;
using System.Security.Principal;

public static class ProtectedFolder
{
    private static readonly SecurityIdentifier LocalSystem = new(WellKnownSidType.LocalSystemSid, null);
    private static readonly SecurityIdentifier Administrators = new(WellKnownSidType.BuiltinAdministratorsSid, null);

    // SYSTEM and Administrators only, with nothing inherited from ProgramData.
    public static DirectoryInfo Create(string path)
    {
        DirectorySecurity security = new DirectorySecurity();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.SetOwner(Administrators);
        foreach (SecurityIdentifier sid in new[] { LocalSystem, Administrators })
        {
            security.AddAccessRule(new FileSystemAccessRule(sid, FileSystemRights.FullControl,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        }
        return security.CreateDirectory(path);
    }

    // Returns false when anyone other than SYSTEM and Administrators can write to the folder.
    public static bool IsProtected(string path)
    {
        const FileSystemRights writeRights = FileSystemRights.WriteData | FileSystemRights.AppendData
            | FileSystemRights.WriteAttributes | FileSystemRights.WriteExtendedAttributes | FileSystemRights.Delete
            | FileSystemRights.DeleteSubdirectoriesAndFiles | FileSystemRights.ChangePermissions | FileSystemRights.TakeOwnership;
        const int genericWriteOrAll = 0x40000000 | 0x10000000;

        DirectorySecurity security = new DirectoryInfo(path).GetAccessControl();
        foreach (FileSystemAccessRule rule in security.GetAccessRules(true, true, typeof(SecurityIdentifier)))
        {
            SecurityIdentifier sid = (SecurityIdentifier)rule.IdentityReference;
            bool canWrite = (rule.FileSystemRights & writeRights) != 0 || ((int)rule.FileSystemRights & genericWriteOrAll) != 0;
            if (rule.AccessControlType == AccessControlType.Allow && canWrite && sid != LocalSystem && sid != Administrators)
                return false;
        }
        return security.GetOwner(typeof(SecurityIdentifier)) is SecurityIdentifier owner && (owner == LocalSystem || owner == Administrators);
    }
}
