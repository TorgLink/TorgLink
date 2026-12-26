using TorgLink.Localization;

namespace TorgLink.WinForms;

/// <summary>
/// TRL-24 (Win7 / WinForms): share a prepared <c>.tlp</c> via email or by copying the file path.
/// </summary>
internal sealed partial class ProfileShareForm : AppForm
{
    private readonly string _filePath;

    /// <summary>Parameterless constructor for the WinForms designer.</summary>
    public ProfileShareForm()
        : this("profile.tlp")
    {
    }

    public ProfileShareForm(string filePath)
    {
        _filePath = Path.GetFullPath(filePath);
        InitializeComponent();

        Text = LocalizationUtils.GetStringByKey("profilex.share_title");
        _warn.Text = LocalizationUtils.GetStringByKey("profilex.share_channel_warn");
        _fileLabel.Text = LocalizationUtils.GetStringByKeyWithFormat("profilex.share_file", _filePath);
        _email.Text = LocalizationUtils.GetStringByKey("profilex.share_email");
        _copy.Text = LocalizationUtils.GetStringByKey("profilex.share_copy_path");
        _close.Text = LocalizationUtils.GetStringByKey("close");
        _email.Click += (_, _) => OnEmail();
        _copy.Click += (_, _) => OnCopyPath();
    }

    private void OnEmail()
    {
        if (SimpleMapiMail.TrySendWithAttachment(
                this,
                LocalizationUtils.GetStringByKey("profilex.share_title"),
                LocalizationUtils.GetStringByKey("profilex.share_channel_warn"),
                _filePath,
                out _))
            return;

        MessageBox.Show(this,
            LocalizationUtils.GetStringByKey("profilex.share_email_fail"),
            LocalizationUtils.GetStringByKey("profilex.share_title"),
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning);
    }

    private void OnCopyPath()
    {
        try
        {
            Clipboard.SetText("\"" + _filePath + "\"");
            MessageBox.Show(this,
                LocalizationUtils.GetStringByKey("profilex.share_path_copied"),
                LocalizationUtils.GetStringByKey("profilex.share_title"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message,
                LocalizationUtils.GetStringByKey("profilex.share_title"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }
}
