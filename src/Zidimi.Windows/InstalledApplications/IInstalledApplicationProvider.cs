namespace Zidimi.Windows.InstalledApplications;

public interface IInstalledApplicationProvider
{
    IReadOnlyList<InstalledApplication> GetInstalledApplications(
        bool includeSystemComponents = false);
}
