namespace Abp.AspNet.SampleApp;

public static class SampleAppUi
{
    public static string IsAdminLte => "false";

    public static string Icon(string name)
    {
        switch (name)
        {
            case "plus": return "fa fa-plus";
            case "edit": return "fa fa-edit";
            case "trash": return "fa fa-trash";
            case "download": return "fa fa-download";
            case "book": return "fa fa-book";
            case "userTag": return "fa fa-user-tag";
            case "users": return "fa fa-users";
            case "key": return "fa fa-key";
            case "home": return "fa fa-home";
            case "signIn": return "fa fa-sign-in-alt";
            case "signOut": return "fa fa-sign-out-alt";
            case "chevronRight": return "fa fa-chevron-right";
            case "gauge": return "fa fa-gauge";
            case "user": return "fa fa-user-circle";
            case "cloud": return "fa fa-cloud-arrow-up";
            case "folder": return "fa fa-folder-open";
            case "broadcast": return "fa fa-broadcast-tower";
            case "bolt": return "fa fa-bolt";
            default: return string.Empty;
        }
    }
}
