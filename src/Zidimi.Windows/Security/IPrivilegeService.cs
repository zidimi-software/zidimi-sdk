namespace Zidimi.Windows.Security;

public interface IPrivilegeService
{
    bool IsAdministrator();

    PrivilegeOperationResult StartElevatedProcess(
        string? executablePath = null,
        string? arguments = null);

    PrivilegeOperationResult EnablePrivilege(string privilegeName);
}
