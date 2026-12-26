using TorgLink.Localization;

namespace TorgLink.WinForms.Localization;

/// <summary>3×2 flag tiles for language selection / settings.</summary>
internal sealed partial class LanguageTilesPanel : Panel
{
    private AppLanguage _selected;
    private Action<AppLanguage>? _onSelected;
    private readonly Dictionary<AppLanguage, Panel> _tiles = new();

    public LanguageTilesPanel()
    {
        InitializeComponent();
    }

    public LanguageTilesPanel(AppLanguage selected, Action<AppLanguage>? onSelected = null)
        : this()
    {
        Initialize(selected, onSelected);
    }

    /// <summary>Bind the designer tiles to the current selection and callback.</summary>
    public void Initialize(AppLanguage selected, Action<AppLanguage>? onSelected = null)
    {
        _selected = selected;
        _onSelected = onSelected;
        _tiles.Clear();
        _tiles[AppLanguage.Russian] = _tileRu;
        _tiles[AppLanguage.English] = _tileEn;
        _tiles[AppLanguage.Spanish] = _tileEs;
        _tiles[AppLanguage.German] = _tileDe;
        _tiles[AppLanguage.French] = _tileFr;
        _tiles[AppLanguage.ChineseSimplified] = _tileZh;

        // 256-color / High Contrast: language names only, no flag bitmaps.
        var showFlags = !UiMetrics.IsLowColor;
        SetFlagVisible(_flagRu, _labelRu, showFlags);
        SetFlagVisible(_flagEn, _labelEn, showFlags);
        SetFlagVisible(_flagEs, _labelEs, showFlags);
        SetFlagVisible(_flagDe, _labelDe, showFlags);
        SetFlagVisible(_flagFr, _labelFr, showFlags);
        SetFlagVisible(_flagZh, _labelZh, showFlags);
        HighlightSelected();
    }

    public void SetSelected(AppLanguage language)
    {
        _selected = language;
        HighlightSelected();
    }

    private static void SetFlagVisible(PictureBox? flag, Label label, bool visible)
    {
        flag?.Visible = visible;
        if (label.Top != (visible ? 52 : 26))
            label.Top = visible ? 52 : 26;
    }

    private void OnTileClick(object? sender, EventArgs e)
    {
        if (sender is not Control control || control.Tag is not AppLanguage language)
            return;
        _selected = language;
        HighlightSelected();
        _onSelected?.Invoke(language);
    }

    private void HighlightSelected()
    {
        foreach (var kv in _tiles)
        {
            var selected = kv.Key == _selected;
            kv.Value.BackColor = selected ? Color.FromArgb(220, 235, 255) : SystemColors.Control;
            kv.Value.Padding = new Padding(selected ? 2 : 0);
            kv.Value.BorderStyle = selected ? BorderStyle.FixedSingle : BorderStyle.None;
        }
    }
}
