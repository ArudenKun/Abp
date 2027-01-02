using System;
using System.Runtime.CompilerServices;

namespace System.Runtime.CompilerServices
{
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    internal sealed class ModuleInitializerAttribute : Attribute
    {
    }
}

namespace Volo.Abp.AspNet.SettingManagement.Tests
{
    internal static class TestAssemblyInitializer
    {
        [ModuleInitializer]
        internal static void Initialize()
        {
            Effort.Provider.EffortProviderConfiguration.RegisterProvider();
        }
    }
}
