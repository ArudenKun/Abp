using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;
using Volo.Abp.AspNet.Mvc.DynamicForms;
using Volo.Abp.ObjectExtending;
using Volo.Abp.ObjectExtending.Modularity;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

public class DynamicFormTests
{
    public enum DynamicFormStatus
    {
        Draft = 1,
        Published = 2
    }

    public class NestedDynamicModel
    {
        [Required]
        public string Code { get; set; } = "N-1";
    }

    public class DynamicFormTestModel : ExtensibleObject
    {
        [Required]
        [StringLength(50)]
        [Display(Name = "Title")]
        [Placeholder("Enter title")]
        [DisplayOrder(1)]
        public string Title { get; set; } = "Hello";

        [TextArea(Rows = 4)]
        [InputInfoText("Describe the item")]
        [DisplayOrder(2)]
        public string Description { get; set; } = string.Empty;

        [DisplayOrder(3)]
        public bool IsActive { get; set; } = true;

        [DisplayOrder(4)]
        public DynamicFormStatus Status { get; set; } = DynamicFormStatus.Published;

        [DisplayOrder(5)]
        [AbpRadioButton(Inline = true)]
        public DynamicFormStatus RadioStatus { get; set; } = DynamicFormStatus.Draft;

        [DisplayOrder(6)]
        [SelectItems(nameof(OptionList))]
        public string SelectedOption { get; set; } = "b";

        [DisplayOrder(7)]
        [SelectItems(nameof(TagList))]
        public List<string> Tags { get; set; } = new() { "one" };

        [DisplayOrder(8)]
        [Range(1, 100)]
        public int Count { get; set; } = 5;

        [DisplayOrder(9)]
        [DataType(DataType.Date)]
        public DateTime PublishDate { get; set; } = new DateTime(2026, 1, 2);

        [DisplayOrder(10)]
        [AutoCompleteSelect(
            ApiUrl = "/api/items",
            ItemsPropertyName = "items",
            DisplayPropertyName = "text",
            ValuePropertyName = "id",
            FilterParamName = "filter",
            Placeholder = "Search")]
        public string LookupValue { get; set; } = "7";

        [DisplayOrder(11)]
        [DateRangePicker]
        public string DateRange { get; set; } = "2026-01-01 - 2026-01-31";

        [DisplayOrder(12)]
        public NestedDynamicModel Nested { get; set; } = new();

        [DisplayOrder(13)]
        [ReadOnlyInput]
        public string ReadOnlyValue { get; set; } = "read-only";

        [DisplayOrder(14)]
        [DisabledInput]
        public string DisabledValue { get; set; } = "disabled";

        [DisplayOrder(15)]
        [FormControlSize(AbpFormControlSize.Small)]
        public string SmallValue { get; set; } = "small";

        [DisplayOrder(16)]
        [DisplayFormat(DataFormatString = "{0:yyyy/MM/dd}")]
        public DateTime FormattedDate { get; set; } = new DateTime(2026, 5, 6);

        [DisplayOrder(17)]
        [AutoFocus]
        public string AutoFocused { get; set; } = "focus";

        [DynamicFormIgnore]
        public string Ignored { get; set; } = "hidden";

        [ScaffoldColumn(false)]
        public string HiddenByScaffold { get; set; } = "hidden";

        public List<SelectListItem> OptionList { get; set; } = new()
        {
            new SelectListItem { Text = "Alpha", Value = "a" },
            new SelectListItem { Text = "Beta", Value = "b" }
        };

        public List<SelectListItem> TagList { get; set; } = new()
        {
            new SelectListItem { Text = "One", Value = "one" },
            new SelectListItem { Text = "Two", Value = "two" }
        };
    }

    private sealed class TestViewDataContainer : IViewDataContainer
    {
        public TestViewDataContainer(ViewDataDictionary viewData)
        {
            ViewData = viewData;
        }

        public ViewDataDictionary ViewData { get; set; }
    }

    private static HtmlHelper CreateHtmlHelper(object model)
    {
        var httpContext = MvcTestHttpContextFactory.Create(OwinTestHelper.CreateContext(), out _);
        var viewData = new ViewDataDictionary(model);
        var viewContext = new ViewContext
        {
            HttpContext = httpContext,
            RouteData = new System.Web.Routing.RouteData(),
            ViewData = viewData
        };

        return new HtmlHelper(viewContext, new TestViewDataContainer(viewData));
    }

    [Fact]
    public void DynamicFormFields_Should_Render_Model_Properties_And_Widget_Hooks()
    {
        ObjectExtensionManager.Instance.Modules().ConfigureModule<ModuleExtensionConfiguration>(
            "DynamicFormTestModule",
            module =>
            {
                module.ConfigureEntity(
                    "Item",
                    entity =>
                    {
                        entity.AddOrUpdateProperty<string>(
                            "Isbn",
                            property => property.Attributes.Add(new StringLengthAttribute(20))
                        );
                    }
                );
            }
        );

        var model = new DynamicFormTestModel();
        model.ExtraProperties["Isbn"] = "978-1";
        var htmlHelper = CreateHtmlHelper(model);

        var result = htmlHelper.AbpDynamicFormFields(model, new AbpDynamicFormOptions
        {
            ModuleName = "DynamicFormTestModule",
            EntityName = "Item",
            ColumnSize = 6,
            ExcludedProperties = { "Excluded" }
        });

        var html = result.ToHtmlString();

        Assert.Contains("class=\"row\"", html);
        Assert.Contains("col-12 col-sm-6", html);
        Assert.Contains("for=\"Title\"", html);
        Assert.Contains(">Title", html);
        Assert.Contains("name=\"Title\"", html);
        Assert.Contains("placeholder=\"Enter title\"", html);
        Assert.Contains("required", html);
        Assert.Contains("maxlength=\"50\"", html);
        Assert.Contains("<textarea", html);
        Assert.Contains("name=\"Description\"", html);
        Assert.Contains("rows=\"4\"", html);
        Assert.Contains("Describe the item", html);
        Assert.Contains("type=\"checkbox\"", html);
        Assert.Contains("value=\"true\"", html);
        Assert.Contains("checked=\"checked\"", html);
        Assert.Contains("name=\"Status\"", html);
        Assert.Contains("value=\"2\"", html);
        Assert.Contains("selected=\"selected\"", html);
        Assert.Contains(">Published</option>", html);
        Assert.Contains("type=\"radio\"", html);
        Assert.Contains("form-check-inline", html);
        Assert.Contains("name=\"SelectedOption\"", html);
        Assert.Contains("name=\"Tags\"", html);
        Assert.Contains("multiple=\"multiple\"", html);
        Assert.Contains("name=\"Count\"", html);
        Assert.DoesNotContain("HiddenByScaffold", html);
        Assert.Contains("min=\"1\"", html);
        Assert.Contains("max=\"100\"", html);
        Assert.Contains("<abp-date-picker", html);
        Assert.Contains("data-date=\"2026-01-02T00:00:00.0000000\"", html);
        Assert.Contains("name=\"PublishDate\"", html);
        Assert.Contains("data-hidden-datepicker=\"true\"", html);
        Assert.Contains("data-date=\"true\"", html);
        Assert.Contains("auto-complete-select", html);
        Assert.Contains("data-autocomplete-api-url=\"/api/items\"", html);
        Assert.Contains("data-autocomplete-display-property=\"text\"", html);
        Assert.Contains("<abp-date-range-picker", html);
        Assert.Contains("data-start-date=\"2026-01-01\"", html);
        Assert.Contains("data-end-date=\"2026-01-31\"", html);
        Assert.Contains("name=\"Nested.Code\"", html);
        Assert.Contains("name=\"ExtraProperties[Isbn]\"", html);
        Assert.Contains("value=\"978-1\"", html);
        Assert.Contains("maxlength=\"20\"", html);
        Assert.DoesNotContain("name=\"Ignored\"", html);
        Assert.DoesNotContain("name=\"Excluded\"", html);
        Assert.DoesNotContain("name=\"OptionList\"", html);
        Assert.DoesNotContain("name=\"TagList\"", html);
    }

    [Fact]
    public void DynamicFormFields_Should_Render_Attribute_Based_State_Format_And_Validation()
    {
        var model = new DynamicFormTestModel();
        var htmlHelper = CreateHtmlHelper(model);

        var html = htmlHelper.AbpDynamicFormFields(model).ToHtmlString();

        Assert.Contains("id=\"ReadOnlyValue\"", html);
        Assert.Contains("readonly=\"readonly\"", html);
        Assert.Contains("id=\"DisabledValue\"", html);
        Assert.Contains("disabled=\"disabled\"", html);
        Assert.Contains("form-control-sm", html);
        Assert.Contains("data-date=\"2026-05-06T00:00:00.0000000\"", html);
        Assert.Contains("value=\"2026-05-06\"", html);
        Assert.Contains("autofocus=\"autofocus\"", html);
        Assert.Contains("data-val=\"true\"", html);
        Assert.Contains("data-val-required=", html);
        Assert.Contains("data-val-length-max=\"50\"", html);
        Assert.Contains("data-val-range-min=\"1\"", html);
        Assert.Contains("data-val-range-max=\"100\"", html);
    }

    [Fact]
    public void DynamicForm_Should_Support_Form_Content_Placement()
    {
        var model = new DynamicFormTestModel();
        var htmlHelper = CreateHtmlHelper(model);

        var form = htmlHelper.AbpDynamicForm(
            model,
            new AbpDynamicFormOptions
            {
                BeforeFieldsHtml = "<div id=\"before-fields\">Before</div>",
                AfterFieldsHtml = "<div id=\"after-fields\">After</div>",
                SubmitButton = false,
                ExcludedProperties = { "Nested" }
            }
        ).ToHtmlString();

        Assert.Contains("<form", form);
        Assert.Contains("id=\"before-fields\"", form);
        Assert.Contains("id=\"after-fields\"", form);
        Assert.True(
            form.IndexOf("id=\"before-fields\"", StringComparison.Ordinal) <
            form.IndexOf("name=\"Title\"", StringComparison.Ordinal)
        );
        Assert.True(
            form.IndexOf("name=\"Title\"", StringComparison.Ordinal) <
            form.IndexOf("id=\"after-fields\"", StringComparison.Ordinal)
        );

        var content = htmlHelper.AbpFormContent(model, new AbpDynamicFormOptions
        {
            ExcludedProperties = { "Nested" }
        }).ToHtmlString();
        Assert.Contains("name=\"Title\"", content);
        Assert.DoesNotContain("<form", content);
    }

    [Fact]
    public void DynamicForm_DateRangePicker_Attribute_Should_Render_Configuration_Data()
    {
        var model = new DateRangeAttributeModel();
        var htmlHelper = CreateHtmlHelper(model);

        var html = htmlHelper.AbpDynamicFormFields(model).ToHtmlString();

        Assert.Contains("<abp-date-range-picker", html);
        Assert.Contains("id=\"MyPicker\"", html);
        Assert.Contains("data-start-date=\"2026-01-01T00:00:00.0000000\"", html);
        Assert.Contains("data-end-date=\"2026-01-31T00:00:00.0000000\"", html);
        Assert.Contains("data-start-date=\"true\"", html);
        Assert.Contains("data-end-date=\"true\"", html);
        Assert.Contains("name=\"StartDate\"", html);
        Assert.Contains("name=\"EndDate\"", html);
    }

    private class DateRangeAttributeModel
    {
        [DateRangePicker("MyPicker", true)]
        public DateTime StartDate { get; set; } = new DateTime(2026, 1, 1);

        [DateRangePicker("MyPicker", false)]
        public DateTime EndDate { get; set; } = new DateTime(2026, 1, 31);
    }

    [Fact]
    public void DynamicFormFields_Should_Respect_Field_Ordering_And_ReadOnly()
    {
        var model = new DynamicFormTestModel();
        var htmlHelper = CreateHtmlHelper(model);

        var html = htmlHelper.AbpDynamicFormFields(model, new AbpDynamicFormOptions
        {
            ReadOnly = true
        }).ToHtmlString();

        Assert.True(html.IndexOf("name=\"Title\"", StringComparison.Ordinal) <
                    html.IndexOf("name=\"Description\"", StringComparison.Ordinal));
        Assert.True(html.IndexOf("name=\"Description\"", StringComparison.Ordinal) <
                    html.IndexOf("name=\"IsActive\"", StringComparison.Ordinal));
        Assert.Contains("readonly", html);
        Assert.Contains("type=\"checkbox\"", html);
        Assert.Contains("checked=\"checked\"", html);
        Assert.Contains("disabled=\"disabled\"", html);
    }
}
