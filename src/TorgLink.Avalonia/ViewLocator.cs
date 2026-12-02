using System;
using System.Diagnostics.CodeAnalysis;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using TorgLink.Avalonia.ViewModels;

namespace TorgLink.Avalonia;

/// <summary>
/// Maps <c>TorgLink.Avalonia.ViewModels.XViewModel</c> → <c>TorgLink.Avalonia.Views.XView</c>.
/// </summary>
[RequiresUnreferencedCode(
    "Default implementation of ViewLocator involves reflection which may be trimmed away.",
    Url = "https://docs.avaloniaui.net/docs/concepts/view-locator")]
public class ViewLocator : IDataTemplate
{
    public Control? Build(object? param)
    {
        if (param is null)
            return null;

        var fullName = param.GetType().FullName;
        if (string.IsNullOrEmpty(fullName))
            return new TextBlock { Text = "Not Found: (unnamed view model)" };

        var viewName = fullName
            .Replace(".ViewModels.", ".Views.", StringComparison.Ordinal)
            .Replace("ViewModel", "View", StringComparison.Ordinal);

        var type = Type.GetType(viewName) ?? param.GetType().Assembly.GetType(viewName);
        if (type != null)
            return (Control)Activator.CreateInstance(type)!;

        return new TextBlock { Text = "Not Found: " + viewName };
    }

    public bool Match(object? data) => data is ViewModelBase;
}
