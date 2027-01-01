namespace Abp.AspNet.SampleApp;

public static class SampleAppUi
{
    public static string IsAdminLte => "true";

    public static string Icon(string name)
    {
        switch (name)
        {
            case "plus": return "bi bi-plus-lg";
            case "edit": return "bi bi-pencil-square";
            case "trash": return "bi bi-trash";
            case "download": return "bi bi-download";
            case "book": return "bi bi-book";
            case "userTag": return "bi bi-person-badge";
            case "users": return "bi bi-people-fill";
            case "key": return "bi bi-key-fill";
            case "home": return "bi bi-house-door-fill";
            case "signIn": return "bi bi-box-arrow-in-right";
            case "signOut": return "bi bi-box-arrow-right";
            case "chevronRight": return "bi bi-chevron-right";
            case "gauge": return "bi bi-speedometer2";
            case "menu": return "bi bi-list";
            case "user": return "bi bi-person-circle";
            case "cloud": return "bi bi-cloud-arrow-up";
            case "folder": return "bi bi-folder2-open";
            case "broadcast": return "bi bi-broadcast";
            case "bolt": return "bi bi-lightning-charge-fill";
            default: return string.Empty;
        }
    }
}
