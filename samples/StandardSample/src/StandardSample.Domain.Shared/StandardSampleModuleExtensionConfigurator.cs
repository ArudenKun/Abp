using System.ComponentModel.DataAnnotations;
using Volo.Abp.Identity;
using Volo.Abp.ObjectExtending;
using Volo.Abp.Threading;

namespace StandardSample;

public static class StandardSampleModuleExtensionConfigurator
{
    private static readonly OneTimeRunner OneTimeRunner = new();

    public static void Configure()
    {
        OneTimeRunner.Run(() =>
        {
            ConfigureExistingProperties();
            ConfigureExtraProperties();
        });
    }

    private static void ConfigureExistingProperties()
    {
        /* You can change max lengths for properties of the
         * entities defined in the modules used by your application.
         *
         * Example: Change user and role name max lengths
         *
         * AbpUserConsts.MaxNameLength = 99;
         * IdentityRoleConsts.MaxNameLength = 99;
         *
         * Notice: It is not suggested to change property lengths
         * unless you really need it.
         */
    }

    private static void ConfigureExtraProperties()
    {
        /* You can configure extra properties for the
         * entities defined in the modules used by your application.
         *
         * Example: Add a new property to the user entity of the identity module
         *
         * ObjectExtensionManager.Instance.Modules()
         *     .ConfigureIdentity(identity =>
         *     {
         *         identity.ConfigureUser(user =>
         *         {
         *             user.AddOrUpdateProperty<string>(
         *                 "SocialSecurityNumber",
         *                 property =>
         *                 {
         *                     property.Attributes.Add(new RequiredAttribute());
         *                     property.Attributes.Add(new StringLengthAttribute(64) { MinimumLength = 4 });
         *                 }
         *             );
         *         });
         *     });
         */
    }
}
