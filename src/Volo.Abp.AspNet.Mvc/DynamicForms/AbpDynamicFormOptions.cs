using System.Collections.Generic;
using System.Web.Mvc;

namespace Volo.Abp.AspNet.Mvc.DynamicForms;

public class AbpDynamicFormOptions
{
    public string? Action { get; set; }

    public string? Controller { get; set; }

    public string? Area { get; set; }

    public string Method { get; set; } = "post";

    public Dictionary<string, object?> RouteValues { get; } = new();

    public Dictionary<string, string> HtmlAttributes { get; } = new();

    public bool SubmitButton { get; set; } = true;

    public string SubmitButtonText { get; set; } = "Submit";

    public string? BeforeFieldsHtml { get; set; }

    public string? AfterFieldsHtml { get; set; }

    public bool RequiredSymbols { get; set; } = true;

    public int? ColumnSize { get; set; }

    public bool ReadOnly { get; set; }

    public bool IsEditForm { get; set; }

    public string? HtmlFieldPrefix { get; set; }

    public string? ModuleName { get; set; }

    public string? EntityName { get; set; }

    public bool IncludeExtraProperties { get; set; } = true;

    public bool IncludeModelProperties { get; set; } = true;

    public HashSet<string> ExcludedProperties { get; } = new(System.StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, IEnumerable<SelectListItem>> Items { get; } =
        new(System.StringComparer.OrdinalIgnoreCase);
}
