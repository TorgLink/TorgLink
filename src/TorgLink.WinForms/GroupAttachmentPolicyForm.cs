using TorgLink.Groups;
using TorgLink.Localization;

namespace TorgLink.WinForms;

/// <summary>TRL-95: owner SetAttachmentPolicy UI.</summary>
public sealed class GroupAttachmentPolicyForm : Form
{
    private readonly IGroupService _groups;
    private readonly ShortP2P.Auth.AuthService _auth;
    private readonly Guid _groupId;
    private readonly CheckBox _photo = new();
    private readonly CheckBox _video = new();
    private readonly CheckBox _voice = new();
    private readonly CheckBox _other = new();
    private readonly NumericUpDown _maxPhoto = new() { Minimum = 1, Maximum = 102400, Width = 80 };
    private readonly NumericUpDown _maxVideo = new() { Minimum = 1, Maximum = 102400, Width = 80 };
    private readonly NumericUpDown _maxVoice = new() { Minimum = 1, Maximum = 102400, Width = 80 };
    private readonly NumericUpDown _maxOther = new() { Minimum = 1, Maximum = 102400, Width = 80 };

    public GroupAttachmentPolicyForm(IGroupService groups, ShortP2P.Auth.AuthService auth, Guid groupId)
    {
        _groups = groups;
        _auth = auth;
        _groupId = groupId;
        Width = 420;
        Height = 320;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Text = LocalizationUtils.GetStringByKey("groups.policy.title");

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 5,
            Padding = new Padding(8)
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        AddRow(table, 0, LocalizationUtils.GetStringByKey("groups.policy.photo"), _photo, _maxPhoto);
        AddRow(table, 1, LocalizationUtils.GetStringByKey("groups.policy.video"), _video, _maxVideo);
        AddRow(table, 2, LocalizationUtils.GetStringByKey("groups.policy.voice"), _voice, _maxVoice);
        AddRow(table, 3, LocalizationUtils.GetStringByKey("groups.policy.other"), _other, _maxOther);

        var hint = new Label
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(8),
            Text = LocalizationUtils.GetStringByKey("groups.policy.hint")
        };
        var ok = new Button { Text = LocalizationUtils.GetStringByKey("groups.policy.save"), AutoSize = true };
        var cancel = new Button { Text = LocalizationUtils.GetStringByKey("cancel"), DialogResult = DialogResult.Cancel, AutoSize = true };
        ok.Click += OnSave;
        var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Padding = new Padding(8) };
        bottom.Controls.Add(cancel);
        bottom.Controls.Add(ok);

        Controls.Add(table);
        Controls.Add(hint);
        Controls.Add(bottom);
    }

    private static void AddRow(TableLayoutPanel table, int row, string title, CheckBox box, NumericUpDown kib)
    {
        box.Text = title;
        box.AutoSize = true;
        var kibLabel = new Label { Text = "KiB", AutoSize = true, Anchor = AnchorStyles.Left };
        table.Controls.Add(box, 0, row);
        table.Controls.Add(kib, 1, row);
        table.Controls.Add(kibLabel, 2, row);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (_groups is StubGroupService stub && _auth.CurrentUser != null)
            stub.SetLocalIdentity(_auth.CurrentUser.NetworkIdShort, _auth.CurrentUser.Nickname);
        var p = _groups.GetAttachmentPolicyAsync(_groupId).GetAwaiter().GetResult();
        _photo.Checked = p.AllowPhoto;
        _video.Checked = p.AllowVideo;
        _voice.Checked = p.AllowVoice;
        _other.Checked = p.AllowOtherBinary;
        _maxPhoto.Value = Math.Max(1, p.MaxPhotoBytes / 1024);
        _maxVideo.Value = Math.Max(1, p.MaxVideoBytes / 1024);
        _maxVoice.Value = Math.Max(1, p.MaxVoiceBytes / 1024);
        _maxOther.Value = Math.Max(1, p.MaxOtherBinaryBytes / 1024);
    }

    private void OnSave(object? sender, EventArgs e)
    {
        try
        {
            _groups.SetAttachmentPolicyAsync(new SetAttachmentPolicyRequest
            {
                GroupId = _groupId,
                Policy = new GroupAttachmentPolicy
                {
                    AllowPhoto = _photo.Checked,
                    AllowVideo = _video.Checked,
                    AllowVoice = _voice.Checked,
                    AllowOtherBinary = _other.Checked,
                    MaxPhotoBytes = (int)_maxPhoto.Value * 1024,
                    MaxVideoBytes = (int)_maxVideo.Value * 1024,
                    MaxVoiceBytes = (int)_maxVoice.Value * 1024,
                    MaxOtherBinaryBytes = (int)_maxOther.Value * 1024
                }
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
