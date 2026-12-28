using TorgLink.Groups;
using TorgLink.Localization;

namespace TorgLink.WinForms;

/// <summary>TRL-94: mandatory BanReasonCode 1–15 + optional ≤30 comment.</summary>
public sealed partial class GroupBanForm : AppForm
{
    private readonly IGroupService _groups;
    private readonly Guid _groupId;
    private readonly GroupMemberView _target;
    private readonly BanReasonCode[] _codes = BanReasonCatalog.SelectableCodes;

    /// <summary>Parameterless constructor for the WinForms designer.</summary>
    public GroupBanForm()
        : this(null!, Guid.Empty, null!)
    {
    }

    public GroupBanForm(IGroupService groups, Guid groupId, GroupMemberView target)
    {
        _groups = groups;
        _groupId = groupId;
        _target = target;
        InitializeComponent();
        Text = LocalizationUtils.GetStringByKey("groups.ban.title");

        foreach (var c in _codes)
            _reason.Items.Add(LocalizationUtils.GetStringByKey(BanReasonCatalog.LocalizationKey(c)));
        _reason.SelectedIndex = 0;
        _comment.TextChanged += (_, _) => UpdateCounter();

        _ok.Text = LocalizationUtils.GetStringByKey("groups.ban.confirm");
        _cancel.Text = LocalizationUtils.GetStringByKey("cancel");
        _reasonLabel.Text = LocalizationUtils.GetStringByKey("groups.ban.reason_required");
        _commentLabel.Text = LocalizationUtils.GetStringByKey("groups.ban.comment");
        if (target != null)
            _targetLabel.Text = LocalizationUtils.GetStringByKeyWithFormat("groups.ban.target", target.DisplayName);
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
            MessageBox.Show(
                this,
                LocalizationUtils.GetStringByKey("groups.pending.waiting"),
                LocalizationUtils.GetStringByKey("groups.pending.title"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, LocalizationUtils.GetStringByKey("error"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
