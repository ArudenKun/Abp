using Volo.Abp.Modularity;

namespace Volo.Abp.AspNet.Tests;

/// <summary>
/// Test module without configured localization languages, used to verify culture fallback behavior.
/// </summary>
[DependsOn(typeof(AbpAspNetModule))]
public class AbpAspNetNoLanguageTestModule : AbpModule
{
}
