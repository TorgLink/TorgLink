using TorgLink.Groups;
using TorgLink.Localization;

namespace TorgLink.WinForms;

public sealed class JoinGroupForm : Form
{
    private readonly IGroupService _groups;
    private readonly ShortP2P.Auth.AuthService _auth;
    private readonly TextBox _id = new() { Dock = DockStyle.Top };
    private readonly Button _ok = new() { AutoSize = true };
    private readonly Button _cancel = new() { DialogResult = DialogResult.Cancel, AutoSize = true };

    public JoinGroupForm(IGroupService groups, ShortP2P.Auth.AuthService auth)
    {
        _groups = groups;
        _auth = auth;
        Width = 420;
        Height = 160;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Padding = new Padding(8) };
        bottom.Controls.Add(_cancel);
        bottom.Controls.Add(_ok);
        var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
        var label = new Label { Dock = DockStyle.Top, AutoSize = true };
        panel.Controls.Add(_id);
        panel.Controls.Add(label);
        Controls.Add(panel);
        Controls.Add(bottom);

        Text = LocalizationUtils.GetStringByKey("groups.join.title");
        label.Text = LocalizationUtils.GetStringByKey("groups.join.id");
        _ok.Text = LocalizationUtils.GetStringByKey("groups.join.action");
        _cancel.Text = LocalizationUtils.GetStringByKey("cancel");
        _ok.Click += OnOk;
    }

    private void OnOk(object? sender, EventArgs e)
    {
        try
        {
            if (_groups is StubGroupService stub && _auth.CurrentUser != null)
                stub.SetLocalIdentity(_auth.CurrentUser.NetworkIdShort, _auth.CurrentUser.Nickname);
            if (!Guid.TryParse(_id.Text.Trim(), out var groupId) || groupId == Guid.Empty)
                groupId = Guid.NewGuid();
            var summary = _groups.RequestJoinAsync(new JoinGroupRequest { GroupId = groupId }).GetAwaiter().GetResult();
            using var pending = new GroupPendingForm(_groups, summary.GroupId);
            pending.ShowDialog(this);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, LocalizationUtils.GetStringByKey("error"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
