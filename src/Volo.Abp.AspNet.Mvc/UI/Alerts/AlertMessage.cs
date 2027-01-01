using System;
using Volo.Abp;

namespace Volo.Abp.AspNet.Mvc.UI.Alerts;

/// <summary>
/// A single page alert rendered into the layout after the request completes.
/// </summary>
[Serializable]
public class AlertMessage
{
    private string _text = default!;

    public string Text
    {
        get => _text;
        set => _text = Check.NotNullOrWhiteSpace(value, nameof(value));
    }

    public AlertType Type { get; set; }

    public string? Title { get; set; }

    public bool Dismissible { get; set; }

    public AlertMessage(AlertType type, string text, string? title = null, bool dismissible = true)
    {
        Type = type;
        Text = Check.NotNullOrWhiteSpace(text, nameof(text));
        Title = title;
        Dismissible = dismissible;
    }
}
