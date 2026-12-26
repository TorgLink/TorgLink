namespace TorgLink.WinForms;

/// <summary>
/// TRL-10: modal password prompt — one secure field, or two for "new password + confirm".
/// Returns the entered password, or null when cancelled.
/// </summary>
public sealed partial class PasswordPromptForm : AppForm
{
    private readonly bool _confirmRequired;

    /// <summary>Parameterless constructor for the WinForms designer.</summary>
    public PasswordPromptForm()
        : this(string.Empty, string.Empty, string.Empty, null)
    {
    }

    private PasswordPromptForm(string title, string message, string caption, string? confirmCaption)
    {
        _confirmRequired = confirmCaption != null;
        InitializeComponent();
        Text = title;
        _messageLabel.Text = message;
        _captionLabel.Text = caption;
        _confirmLabel.Visible = confirmCaption != null;
        _confirm.Visible = confirmCaption != null;
        if (confirmCaption != null)
            _confirmLabel.Text = confirmCaption;
        _ok.Click += (_, _) => OnOk();
    }

    /// <summary>Single password entry. Null when the user cancels.</summary>
    public static string? Prompt(IWin32Window owner, string title, string message, string caption)
    {
        using var form = new PasswordPromptForm(title, message, caption, confirmCaption: null);
        return form.ShowDialog(owner) == DialogResult.OK ? form._password.Text : null;
    }

    /// <summary>Two entries that must match (new master password). Null when the user cancels.</summary>
    public static string? PromptNew(
        IWin32Window owner,
        string title,
        string message,
        string caption,
        string confirmCaption)
    {
        using var form = new PasswordPromptForm(title, message, caption, confirmCaption);
        return form.ShowDialog(owner) == DialogResult.OK ? form._password.Text : null;
    }

    private void OnOk()
    {
        if (string.IsNullOrEmpty(_password.Text))
        {
            ShowError("Введите пароль.");
            return;
        }

        if (_confirmRequired && !string.Equals(_password.Text, _confirm.Text, StringComparison.Ordinal))
        {
            ShowError("Пароли не совпадают.");
            return;
        }

        DialogResult = DialogResult.OK;
        Close();
    }

    private void ShowError(string text)
    {
        _error.Text = text;
        _error.Visible = true;
    }
}
