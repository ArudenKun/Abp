using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;
using Volo.Abp.AspNet.Mvc.DynamicForms;
using Volo.Abp.AspNet.Mvc.UI;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

public class FormControlHelperTests
{
    public enum FormStatus
    {
        Draft = 1,
        Published = 2
    }

    public class FormSampleModel : Volo.Abp.ObjectExtending.ExtensibleObject
    {
        [Required]
        [StringLength(30, MinimumLength = 2)]
        [RegularExpression("^[A-Za-z]+$")]
        [Display(Name = "User name")]
        public string UserName { get; set; } = "jane";

        [ReadOnlyInput]
        public string ReadOnlyCode { get; set; } = "RO";

        [DisabledInput]
        public string DisabledCode { get; set; } = "DIS";

        [FormControlSize(AbpFormControlSize.Large)]
        public string LargeName { get; set; } = "large";

        [DisplayFormat(DataFormatString = "{0:yyyy/MM/dd}")]
        public DateTime FormattedDate { get; set; } = new DateTime(2026, 3, 4);

        [AutoFocus]
        public string Focused { get; set; } = "focus";

        [Range(1, 50)]
        public int Quantity { get; set; } = 5;

        public DateTime StartDate { get; set; } = new DateTime(2026, 1, 1);

        public DateTime EndDate { get; set; } = new DateTime(2026, 1, 31);

        public bool Active { get; set; } = true;

        public FormStatus Status { get; set; } = FormStatus.Published;

        public List<string> Tags { get; set; } = new() { "one" };

        public List<SelectListItem> TagItems { get; set; } = new()
        {
            new SelectListItem { Text = "One", Value = "one" },
            new SelectListItem { Text = "Two", Value = "two" }
        };

        public string Description { get; set; } = "desc";

        public DateTime BirthDate { get; set; } = new DateTime(2026, 2, 3);

        public string DateRange { get; set; } = "2026-01-01 - 2026-01-31";

        public string Lookup { get; set; } = "42";
    }

    private sealed class TestViewDataContainer : IViewDataContainer
    {
        public TestViewDataContainer(ViewDataDictionary viewData)
        {
            ViewData = viewData;
        }

        public ViewDataDictionary ViewData { get; set; }
    }

    private static HtmlHelper<FormSampleModel> CreateHtmlHelper(FormSampleModel model)
    {
        var httpContext = MvcTestHttpContextFactory.Create(OwinTestHelper.CreateContext(), out _);
        var viewData = new ViewDataDictionary<FormSampleModel>(model);
        var viewContext = new ViewContext
        {
            HttpContext = httpContext,
            RouteData = new System.Web.Routing.RouteData(),
            ViewData = viewData
        };

        return new HtmlHelper<FormSampleModel>(viewContext, new TestViewDataContainer(viewData));
    }

    [Fact]
    public void AbpInputFor_Should_Render_Label_Validation_And_Input_Attributes()
    {
        var htmlHelper = CreateHtmlHelper(new FormSampleModel());

        var html = htmlHelper.AbpInputFor(
            model => model.UserName,
            new AbpFieldOptions
            {
                Placeholder = "Enter name",
                InfoText = "User name help",
                ColumnSize = 6
            }
        ).ToHtmlString();

        Assert.Contains("col-12 col-sm-6", html);
        Assert.Contains("<label", html);
        Assert.Contains("for=\"UserName\"", html);
        Assert.Contains(">User name", html);
        Assert.Contains("name=\"UserName\"", html);
        Assert.Contains("value=\"jane\"", html);
        Assert.Contains("placeholder=\"Enter name\"", html);
        Assert.Contains("required=\"required\"", html);
        Assert.Contains("maxlength=\"30\"", html);
        Assert.Contains("aria-describedby=\"UserNameInfoText\"", html);
        Assert.Contains("User name help", html);
    }

    [Fact]
    public void AbpInputFor_Should_Support_SuppressLabel_And_Encode_Values()
    {
        var model = new FormSampleModel
        {
            UserName = "\"><script>alert(1)</script>"
        };
        var htmlHelper = CreateHtmlHelper(model);

        var html = htmlHelper.AbpInputFor(
            m => m.UserName,
            new AbpFieldOptions { SuppressLabel = true }
        ).ToHtmlString();

        Assert.DoesNotContain("<label", html);
        Assert.DoesNotContain("<script>", html);
        Assert.Contains("&lt;script>", html);
    }

    [Fact]
    public void Form_Controls_Should_Render_Checkbox_Select_Radio_And_Date_Widgets()
    {
        var htmlHelper = CreateHtmlHelper(new FormSampleModel());

        var checkbox = htmlHelper.AbpCheckboxFor(m => m.Active).ToHtmlString();
        Assert.Contains("type=\"checkbox\"", checkbox);
        Assert.Contains("checked=\"checked\"", checkbox);
        Assert.Contains("name=\"Active\"", checkbox);
        Assert.Contains("type=\"hidden\"", checkbox);

        var select = htmlHelper.AbpSelectFor(m => m.Status).ToHtmlString();
        Assert.Contains("name=\"Status\"", select);
        Assert.Contains(">Published</option>", select);
        Assert.Contains("selected=\"selected\"", select);

        var multiSelect = htmlHelper.AbpSelectFor(
            m => m.Tags,
            htmlHelper.ViewData.Model.TagItems
        ).ToHtmlString();
        Assert.Contains("multiple=\"multiple\"", multiSelect);
        Assert.Contains("form-control", multiSelect);

        var radio = htmlHelper.AbpRadioGroupFor(
            m => m.Status,
            htmlHelper.ViewData.Model.TagItems,
            new AbpFieldOptions { InlineRadio = true }
        ).ToHtmlString();
        Assert.Contains("type=\"radio\"", radio);
        Assert.Contains("form-check-inline", radio);

        var date = htmlHelper.AbpDatePickerFor(m => m.BirthDate).ToHtmlString();
        Assert.Contains("<abp-date-picker", date);
        Assert.Contains("type=\"text\"", date);
        Assert.Contains("data-date=\"2026-02-03T00:00:00.0000000\"", date);
        Assert.Contains("name=\"BirthDate\"", date);
        Assert.Contains("id=\"BirthDate\"", date);
        Assert.Contains("value=\"2026-02-03\"", date);
        Assert.Contains("data-hidden-datepicker=\"true\"", date);
        Assert.Contains("data-valmsg-for=\"BirthDate\"", date);

        var dateRange = htmlHelper.AbpDateRangePickerFor(m => m.DateRange).ToHtmlString();
        Assert.Contains("<abp-date-range-picker", dateRange);
        Assert.Contains("data-start-date=\"2026-01-01\"", dateRange);
        Assert.Contains("data-end-date=\"2026-01-31\"", dateRange);
        Assert.Contains("name=\"DateRange\"", dateRange);
    }

    [Fact]
    public void Form_Controls_Should_Render_TextArea_And_AutoComplete_And_Raw_Helpers()
    {
        var htmlHelper = CreateHtmlHelper(new FormSampleModel());

        var textarea = htmlHelper.AbpTextAreaFor(
            m => m.Description,
            new AbpFieldOptions { Rows = 5 }
        ).ToHtmlString();
        Assert.Contains("<textarea", textarea);
        Assert.Contains("rows=\"5\"", textarea);
        Assert.Contains("desc", textarea);

        var autoComplete = htmlHelper.AbpAutoCompleteSelectFor(
            m => m.Lookup,
            new AbpAutoCompleteSelectOptions
            {
                ApiUrl = "/api/lookup",
                ItemsPropertyName = "items",
                DisplayPropertyName = "text",
                ValuePropertyName = "id",
                FilterParamName = "filter",
                AllowClear = true,
                Placeholder = "Search"
            }
        ).ToHtmlString();
        Assert.Contains("auto-complete-select", autoComplete);
        Assert.Contains("data-autocomplete-api-url=\"/api/lookup\"", autoComplete);
        Assert.Contains("data-autocomplete-display-property=\"text\"", autoComplete);
        Assert.Contains("data-autocomplete-allow-clear=\"true\"", autoComplete);
        Assert.Contains("value=\"42\"", autoComplete);

        var raw = htmlHelper.AbpInput(
            "ExtraProperties[Isbn]",
            "978-1",
            new AbpFieldOptions { Label = "ISBN", Required = true }
        ).ToHtmlString();
        Assert.Contains("name=\"ExtraProperties[Isbn]\"", raw);
        Assert.Contains("id=\"ExtraProperties_Isbn\"", raw);
        Assert.Contains("value=\"978-1\"", raw);
        Assert.Contains(">ISBN", raw);
        Assert.Contains("required=\"required\"", raw);
    }

    [Fact]
    public void Form_Controls_Should_Respect_ReadOnly_Disabled_Size_Format_And_AutoFocus()
    {
        var htmlHelper = CreateHtmlHelper(new FormSampleModel());

        var readOnly = htmlHelper.AbpInputFor(m => m.ReadOnlyCode).ToHtmlString();
        Assert.Contains("readonly=\"readonly\"", readOnly);
        Assert.DoesNotContain("disabled=\"disabled\"", readOnly);

        var disabled = htmlHelper.AbpInputFor(m => m.DisabledCode).ToHtmlString();
        Assert.Contains("disabled=\"disabled\"", disabled);
        Assert.DoesNotContain("readonly=\"readonly\"", disabled);
        Assert.DoesNotContain("required=\"required\"", disabled);

        var large = htmlHelper.AbpInputFor(m => m.LargeName).ToHtmlString();
        Assert.Contains("form-control-lg", large);

        var formatted = htmlHelper.AbpInputFor(m => m.FormattedDate).ToHtmlString();
        Assert.Contains("value=\"2026/03/04\"", formatted);

        var focused = htmlHelper.AbpInputFor(m => m.Focused).ToHtmlString();
        Assert.Contains("autofocus=\"autofocus\"", focused);

        var overridden = htmlHelper.AbpInputFor(
            m => m.LargeName,
            new AbpFieldOptions
            {
                Id = "custom-id",
                Name = "custom.name",
                Format = "{0:000}",
                AutoFocus = true
            }
        ).ToHtmlString();
        Assert.Contains("id=\"custom-id\"", overridden);
        Assert.Contains("name=\"custom.name\"", overridden);
        Assert.Contains("autofocus=\"autofocus\"", overridden);

        var formattedOption = htmlHelper.AbpInputFor(
            m => m.Quantity,
            new AbpFieldOptions { Format = "0000" }
        ).ToHtmlString();
        Assert.Contains("value=\"0005\"", formattedOption);
    }

    [Fact]
    public void Form_Controls_Should_Render_Unobtrusive_Validation_Data_Attributes()
    {
        var htmlHelper = CreateHtmlHelper(new FormSampleModel());

        var userName = htmlHelper.AbpInputFor(m => m.UserName).ToHtmlString();
        Assert.Contains("data-val=\"true\"", userName);
        Assert.Contains("data-val-required=\"The User name field is required.\"", userName);
        Assert.Contains("data-val-length-max=\"30\"", userName);
        Assert.Contains("data-val-length-min=\"2\"", userName);
        Assert.Contains("data-val-regex-pattern=\"^[A-Za-z]+$\"", userName);
        Assert.Contains("data-val-length=", userName);
        Assert.Contains("data-val-regex=", userName);

        var quantity = htmlHelper.AbpInputFor(m => m.Quantity).ToHtmlString();
        Assert.Contains("data-val-range-min=\"1\"", quantity);
        Assert.Contains("data-val-range-max=\"50\"", quantity);
        Assert.Contains("data-val-range=", quantity);
        Assert.Contains("type=\"number\"", quantity);
    }

    [Fact]
    public void DateRange_StartEnd_Overloads_Should_Render_Paired_Inputs()
    {
        var htmlHelper = CreateHtmlHelper(new FormSampleModel());

        var strongTyped = htmlHelper.AbpDateRangePickerFor(
            m => m.StartDate,
            m => m.EndDate,
            new AbpFieldOptions { Label = "Period" }
        ).ToHtmlString();

        Assert.Contains(">Period", strongTyped);
        Assert.Contains("<abp-date-range-picker", strongTyped);
        Assert.Contains("data-start-date=\"2026-01-01T00:00:00.0000000\"", strongTyped);
        Assert.Contains("data-end-date=\"2026-01-31T00:00:00.0000000\"", strongTyped);
        Assert.Contains("type=\"hidden\"", strongTyped);
        Assert.Contains("data-start-date=\"true\"", strongTyped);
        Assert.Contains("data-end-date=\"true\"", strongTyped);
        Assert.Contains("id=\"StartDate\"", strongTyped);
        Assert.Contains("name=\"StartDate\"", strongTyped);
        Assert.Contains("value=\"2026-01-01\"", strongTyped);
        Assert.Contains("id=\"EndDate\"", strongTyped);
        Assert.Contains("name=\"EndDate\"", strongTyped);
        Assert.Contains("value=\"2026-01-31\"", strongTyped);

        var raw = htmlHelper.AbpDateRangePicker(
            "From",
            "To",
            new DateTime(2026, 2, 1),
            new DateTime(2026, 2, 28),
            new AbpFieldOptions { Label = "Range" }
        ).ToHtmlString();

        Assert.Contains(">Range", raw);
        Assert.Contains("<abp-date-range-picker", raw);
        Assert.Contains("data-start-date=\"2026-02-01T00:00:00.0000000\"", raw);
        Assert.Contains("data-end-date=\"2026-02-28T00:00:00.0000000\"", raw);
        Assert.Contains("name=\"From\"", raw);
        Assert.Contains("value=\"2026-02-01\"", raw);
        Assert.Contains("name=\"To\"", raw);
        Assert.Contains("value=\"2026-02-28\"", raw);
    }
}
