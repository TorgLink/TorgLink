using TorgLink.Localization;
using TorgLink.WinForms.Localization;

namespace TorgLink.WinForms;

/// <summary>First-launch language picker (shown when language has not been chosen yet).</summary>
public sealed partial class LanguageSelectForm : AppForm
{
    private AppLanguage _selected = AppLanguage.Russian;

    public LanguageSelectForm()
    {
        InitializeComponent();
        _tiles.Initialize(_selected, lang =>
        {
            _selected = lang;
            // Preview UI in the chosen language; persist only on Continue (markChosen).
            LanguageService.Set(lang, markChosen: false);
        });
        _continue.Click += (_, _) =>
        {
            LanguageService.Set(_selected, markChosen: true);
            DialogResult = DialogResult.OK;
            Close();
        };
        ApplyLocalizedUi();
        RefreshWarning();
    }

    protected override void ApplyLocalizedUi()
    {
        Text = LocalizationUtils.GetStringByKey("lang.title");
        _title.Text = LocalizationUtils.GetStringByKey("lang.choose");
        _continue.Text = LocalizationUtils.GetStringByKey("lang.continue");
        RefreshWarning();
    }

    private void RefreshWarning()
    {
        var warn = LanguageService.TranslationWarning(_selected);
        _warning.Text = warn;
        _warning.Visible = !string.IsNullOrEmpty(warn);
    }
}
