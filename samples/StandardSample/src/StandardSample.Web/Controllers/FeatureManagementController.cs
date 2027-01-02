using System.Net;
using System.Threading.Tasks;
using System.Web.Mvc;
using Microsoft.Extensions.Localization;
using StandardSample.Localization;
using Volo.Abp;
using Volo.Abp.AspNet.Mvc.Authorization;
using Volo.Abp.AspNet.Mvc.Controllers;
using Volo.Abp.FeatureManagement;
using Volo.Abp.FeatureManagement.Localization;
using Volo.Abp.Features;
using Volo.Abp.Localization;

namespace StandardSample.Controllers;

public class FeatureManagementModalModel
{
    public string ProviderName { get; set; } = string.Empty;

    public string? ProviderKey { get; set; }

    public string? ProviderKeyDisplayName { get; set; }

    public GetFeatureListResultDto FeatureListResultDto { get; set; } = null!;

    public IStringLocalizerFactory? StringLocalizerFactory { get; set; }

    public virtual bool IsDisabled(FeatureDto feature)
    {
        return feature.Value != null &&
               feature.Provider?.Name != null &&
               feature.Provider.Name != ProviderName &&
               feature.Provider.Name != DefaultValueFeatureValueProvider.ProviderName;
    }

    public virtual string GetShownName(FeatureDto featureDto)
    {
        return !IsDisabled(featureDto)
            ? featureDto.DisplayName ?? featureDto.Name
            : $"{featureDto.DisplayName ?? featureDto.Name} ({featureDto.Provider?.Name})";
    }

    public virtual string Localize(string? resourceName, string name)
    {
        if (string.IsNullOrWhiteSpace(resourceName) || StringLocalizerFactory == null)
        {
            return name;
        }

        var localizer = StringLocalizerFactory.CreateByResourceNameOrNull(resourceName!);
        return localizer == null ? name : localizer.GetString(name).Value;
    }
}

[AbpMvcAuthorize]
public class FeatureManagementController : AbpController
{
    private readonly IFeatureAppService _featureAppService;
    private readonly IStringLocalizerFactory _stringLocalizerFactory;

    public FeatureManagementController(
        IFeatureAppService featureAppService,
        IStringLocalizerFactory stringLocalizerFactory
    )
    {
        LocalizationResource = typeof(StandardSampleResource);
        _featureAppService = Check.NotNull(featureAppService, nameof(featureAppService));
        _stringLocalizerFactory = Check.NotNull(
            stringLocalizerFactory,
            nameof(stringLocalizerFactory)
        );
    }

    [HttpGet]
    public virtual async Task<ActionResult> FeatureManagementModal(
        string? providerName,
        string? providerKey,
        string? providerKeyDisplayName
    )
    {
        if (string.IsNullOrWhiteSpace(providerName))
        {
            return new HttpStatusCodeResult(
                HttpStatusCode.BadRequest,
                "Provider name is required."
            );
        }

        var featureList = await _featureAppService.GetAsync(providerName!, providerKey);
        return PartialView(
            "FeatureManagementModal",
            new FeatureManagementModalModel
            {
                ProviderName = providerName!,
                ProviderKey = providerKey,
                ProviderKeyDisplayName = providerKeyDisplayName,
                FeatureListResultDto = featureList,
                StringLocalizerFactory = _stringLocalizerFactory
            }
        );
    }
}
