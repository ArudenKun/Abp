using System;
using System.Collections.Generic;

namespace TemplateApp
{
    /// <summary>
    /// Template-time UI theme and icon pack selection. The token values are
    /// replaced by the dotnet new template engine (basic|adminlte, font-awesome|bootstrap-icons|both).
    /// </summary>
    public static class TemplatePrefixTheme
    {
        public const string UiTheme = "TemplateUiTheme";
        public const string IconPack = "TemplateIconPack";

        public static bool IsAdminLte => string.Equals(UiTheme, "adminlte", StringComparison.OrdinalIgnoreCase);
        public static bool IsBasic => !IsAdminLte;
        public static bool HasFontAwesome => string.Equals(IconPack, "font-awesome", StringComparison.OrdinalIgnoreCase) || string.Equals(IconPack, "both", StringComparison.OrdinalIgnoreCase);
        public static bool HasBootstrapIcons => string.Equals(IconPack, "bootstrap-icons", StringComparison.OrdinalIgnoreCase) || string.Equals(IconPack, "both", StringComparison.OrdinalIgnoreCase);
        public static bool NeedsFontAwesomeCompatibilityShim => HasBootstrapIcons && !HasFontAwesome;

        private static readonly Dictionary<string, string> FontAwesomeIcons = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["plus"] = "fa fa-plus",
            ["edit"] = "fa fa-edit",
            ["trash"] = "fa fa-trash",
            ["users"] = "fa fa-users",
            ["userTag"] = "fa fa-user-tag",
            ["key"] = "fa fa-key",
            ["book"] = "fa fa-book",
            ["signIn"] = "fa fa-sign-in-alt",
            ["signOut"] = "fa fa-sign-out-alt",
            ["home"] = "fa fa-home",
            ["save"] = "fa fa-save",
            ["gauge"] = "fa fa-gauge",
            ["upload"] = "fa fa-upload",
            ["download"] = "fa fa-download",
            ["bell"] = "fa fa-bell",
            ["paperPlane"] = "fa fa-paper-plane",
            ["check"] = "fa fa-check",
            ["externalLink"] = "fa fa-arrow-up-right-from-square",
            ["chevronRight"] = "fa fa-chevron-right",
            ["menu"] = "fa fa-bars",
            ["user"] = "fa fa-user-circle",
            ["cloud"] = "fa fa-cloud-arrow-up",
            ["folder"] = "fa fa-folder-open",
            ["broadcast"] = "fa fa-broadcast-tower",
            ["bolt"] = "fa fa-bolt"
        };

        private static readonly Dictionary<string, string> BootstrapIcons = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["plus"] = "bi bi-plus-lg",
            ["edit"] = "bi bi-pencil-square",
            ["trash"] = "bi bi-trash",
            ["users"] = "bi bi-people-fill",
            ["userTag"] = "bi bi-person-badge",
            ["key"] = "bi bi-key-fill",
            ["book"] = "bi bi-book",
            ["signIn"] = "bi bi-box-arrow-in-right",
            ["signOut"] = "bi bi-box-arrow-right",
            ["home"] = "bi bi-house-door-fill",
            ["save"] = "bi bi-save",
            ["gauge"] = "bi bi-speedometer2",
            ["upload"] = "bi bi-upload",
            ["download"] = "bi bi-download",
            ["bell"] = "bi bi-bell-fill",
            ["paperPlane"] = "bi bi-send",
            ["check"] = "bi bi-check",
            ["externalLink"] = "bi bi-box-arrow-up-right",
            ["chevronRight"] = "bi bi-chevron-right",
            ["menu"] = "bi bi-list",
            ["user"] = "bi bi-person-circle",
            ["cloud"] = "bi bi-cloud-arrow-up",
            ["folder"] = "bi bi-folder2-open",
            ["broadcast"] = "bi bi-broadcast",
            ["bolt"] = "bi bi-lightning-charge-fill"
        };

        public static string Icon(string name)
        {
            var map = IconPack == "bootstrap-icons" ? BootstrapIcons : FontAwesomeIcons;
            return map.TryGetValue(name, out var iconClass) ? iconClass : string.Empty;
        }
    }
}
