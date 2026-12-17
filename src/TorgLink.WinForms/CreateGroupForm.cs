using TorgLink.Groups;
using TorgLink.Localization;

namespace TorgLink.WinForms;

public sealed class CreateGroupForm : Form
{
    private readonly IGroupService _groups;
    private readonly ShortP2P.Auth.AuthService _auth;
    private readonly TextBox _name = new() { Dock = DockStyle.Top };
    private readonly TextBox _desc = new() { Dock = DockStyle.Fill, Multiline = true };
    private readonly Button _ok = new() { DialogResult = DialogResult.None, AutoSize = true };
    private readonly Button _cancel = new() { DialogResult = DialogResult.Cancel, AutoSize = true };
    private bool _busy;

    public GroupSummary? Created { get; private set; }

    public CreateGroupForm(IGroupService groups, ShortP2P.Auth.AuthService auth)
    {
        _groups = groups;
        _auth = auth;
        Width = 420;
        Height = 280;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Padding = new Padding(8) };
        bottom.Controls.Add(_cancel);
        bottom.Controls.Add(_ok);
        var namePanel = new Panel { Dock = DockStyle.Top, Height = 56, Padding = new Padding(8) };
        var nameLabel = new Label { Dock = DockStyle.Top, AutoSize = true };
        namePanel.Controls.Add(_name);
        namePanel.Controls.Add(nameLabel);
        var descPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
        var descLabel = new Label { Dock = DockStyle.Top, AutoSize = true };
        descPanel.Controls.Add(_desc);
        descPanel.Controls.Add(descLabel);
        Controls.Add(descPanel);
        Controls.Add(namePanel);
        Controls.Add(bottom);

        Text = LocalizationUtils.GetStringByKey("groups.create.title");
        nameLabel.Text = LocalizationUtils.GetStringByKey("groups.create.name");
        descLabel.Text = LocalizationUtils.GetStringByKey("groups.create.description");
        _ok.Text = LocalizationUtils.GetStringByKey("groups.create.action");
        _cancel.Text = LocalizationUtils.GetStringByKey("cancel");
        _ok.Click += async (_, _) => await OnOkAsync().ConfigureAwait(true);
    }

    private async Task OnOkAsync()
    {
        if (_busy)
            return;
        _busy = true;
        _ok.Enabled = false;
        try
        {
            if (_auth.CurrentUser != null)
                _groups.SetLocalIdentity(_auth.CurrentUser.NetworkIdShort, _auth.CurrentUser.Nickname);
            Created = await _groups.CreateGroupAsync(new CreateGroupRequest
            {
                Name = _name.Text,
                Description = _desc.Text
            }).ConfigureAwait(true);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, LocalizationUtils.GetStringByKey("error"), MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            _busy = false;
            _ok.Enabled = true;
        }
    }
}
