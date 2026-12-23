using TorgLink.Groups;
using TorgLink.Localization;

namespace TorgLink.WinForms;

/// <summary>TRL-94: mandatory BanReasonCode 1–15 + optional ≤30 comment.</summary>
public sealed class GroupBanForm : Form
{
    private readonly IGroupService _groups;
    private readonly Guid _groupId;
    private readonly GroupMemberView _target;
    private readonly ComboBox _reason = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Top };
    private readonly TextBox _comment = new() { Dock = DockStyle.Top, MaxLength = BanReasonCatalog.CommentMaxChars };
    private readonly Label _counter = new() { Dock = DockStyle.Top, AutoSize = true };
    private readonly BanReasonCode[] _codes = BanReasonCatalog.SelectableCodes;

    public GroupBanForm(IGroupService groups, Guid groupId, GroupMemberView target)
    {
        _groups = groups;
        _groupId = groupId;
        _target = target;
        Width = 440;
        Height = 260;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Text = LocalizationUtils.GetStringByKey("groups.ban.title");

        foreach (var c in _codes)
            _reason.Items.Add(LocalizationUtils.GetStringByKey(BanReasonCatalog.LocalizationKey(c)));
        _reason.SelectedIndex = 0;
        _comment.TextChanged += (_, _) => UpdateCounter();

        var ok = new Button { Text = LocalizationUtils.GetStringByKey("groups.ban.confirm"), AutoSize = true };
        var cancel = new Button { Text = LocalizationUtils.GetStringByKey("cancel"), DialogResult = DialogResult.Cancel, AutoSize = true };
        ok.Click += OnOk;
        var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Padding = new Padding(8) };
        bottom.Controls.Add(cancel);
        bottom.Controls.Add(ok);

        var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
        var targetLabel = new Label
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            Text = LocalizationUtils.GetStringByKeyWithFormat("groups.ban.target", target.DisplayName)
        };
        var reasonLabel = new Label
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            Text = LocalizationUtils.GetStringByKey("groups.ban.reason_required")
        };
        var commentLabel = new Label
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            Text = LocalizationUtils.GetStringByKey("groups.ban.comment")
        };
        // Add in reverse dock order for Top stacking.
        panel.Controls.Add(_counter);
        panel.Controls.Add(_comment);
        panel.Controls.Add(commentLabel);
        panel.Controls.Add(_reason);
        panel.Controls.Add(reasonLabel);
        panel.Controls.Add(targetLabel);

        Controls.Add(panel);
        Controls.Add(bottom);
        UpdateCounter();
    }

    private void UpdateCounter()
    {
        _counter.Text = LocalizationUtils.GetStringByKeyWithFormat(
            "groups.ban.comment_max", _comment.TextLength, BanReasonCatalog.CommentMaxChars);
    }

    private void OnOk(object? sender, EventArgs e)
    {
        if (_reason.SelectedIndex < 0)
        {
            MessageBox.Show(this, LocalizationUtils.GetStringByKey("groups.ban.reason_required"),
                Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        var code = _codes[_reason.SelectedIndex];
        try
        {
            _groups.BanMemberAsync(new BanMemberRequest
            {
                GroupId = _groupId,
                TargetNetworkId = _target.NetworkId,
                Reason = code,
                Comment = BanReasonCatalog.ClampComment(_comment.Text)
            }).GetAwaiter().GetResult();
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, LocalizationUtils.GetStringByKey("error"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
