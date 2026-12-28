using ShortP2P.Auth;
using ShortP2P.Client.Services;
using TorgLink.Groups;
using TorgLink.Localization;

namespace TorgLink.WinForms;

/// <summary>TRL-93/94/95: members, DM, ban/unban, policy.</summary>
public sealed partial class GroupInfoForm : AppForm
{
    private readonly IGroupService _groups;
    private readonly AuthService _auth;
    private readonly ChatRepository _chats;
    private readonly Guid _groupId;
    private List<GroupMemberView> _members = new();
    private GroupSummary? _summary;

    /// <summary>Parameterless constructor for the WinForms designer.</summary>
    public GroupInfoForm()
        : this(null!, null!, null!, Guid.Empty)
    {
    }

    public GroupInfoForm(IGroupService groups, AuthService auth, ChatRepository chats, Guid groupId)
    {
        _groups = groups;
        _auth = auth;
        _chats = chats;
        _groupId = groupId;
        InitializeComponent();

        _dm.Click += (_, _) => OnDm();
        _ban.Click += (_, _) => OnBan();
        _policy.Click += (_, _) =>
        {
            using var f = new GroupAttachmentPolicyForm(_groups, _auth, _groupId);
            if (f.ShowDialog(this) == DialogResult.OK)
                Reload();
        };
        _invite.Click += (_, _) => OnInvite();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _dm.Text = LocalizationUtils.GetStringByKey("groups.members.open_dm");
        _ban.Text = LocalizationUtils.GetStringByKey("groups.ban.action");
        _policy.Text = LocalizationUtils.GetStringByKey("groups.policy.open");
        _invite.Text = LocalizationUtils.GetStringByKey("groups.invite.members");
        if (_auth.CurrentUser != null)
            _groups.SetLocalIdentity(_auth.CurrentUser.NetworkIdShort, _auth.CurrentUser.Nickname);
        Reload();
    }

    private void Reload()
    {
        _summary = _groups.GetGroupAsync(_groupId).GetAwaiter().GetResult();
        Text = _summary?.Name ?? LocalizationUtils.GetStringByKey("groups.info.title");
        _groupName.Text = _summary?.Name ?? LocalizationUtils.GetStringByKey("groups.info.title");
        _hint.Text = _summary?.MyStatus == GroupMemberStatus.Banned
            ? LocalizationUtils.GetStringByKey("groups.banned.can_dm_staff")
            : LocalizationUtils.GetStringByKey("groups.delivery.aggregate_only");
        _policy.Visible = _summary?.MyRole == GroupMemberRole.Owner && _summary.MyStatus == GroupMemberStatus.Active;
        _invite.Visible = _summary?.MyStatus == GroupMemberStatus.Active &&
                          _summary.MyRole is GroupMemberRole.Owner or GroupMemberRole.Admin;

        var policy = _groups.GetAttachmentPolicyAsync(_groupId).GetAwaiter().GetResult();
        _attachmentPolicy.Text = GroupAttachmentPolicyInfoFormatter.FormatSummary(
            policy,
            LocalizationUtils.GetStringByKey,
            (key, args) => LocalizationUtils.GetStringByKeyWithFormat(key, args));

        _members = _groups.GetVisibleMembersAsync(_groupId).GetAwaiter().GetResult().ToList();
        _list.Items.Clear();
        foreach (var m in _members)
        {
            var role = m.Role switch
            {
                GroupMemberRole.Owner => LocalizationUtils.GetStringByKey("groups.role.owner"),
                GroupMemberRole.Admin => LocalizationUtils.GetStringByKey("groups.role.admin"),
                _ => LocalizationUtils.GetStringByKey("groups.role.member")
            };
            var status = m.Status == GroupMemberStatus.Banned
                ? LocalizationUtils.GetStringByKey("groups.status.banned")
                : LocalizationUtils.GetStringByKey("groups.status.active");
            var title = m.DisplayName + (m.IsBot ? " (" + LocalizationUtils.GetStringByKey("contact.bot_mark") + ")" : "");
            var item = new ListViewItem(new[] { title, role, status, m.NetworkId }) { Tag = m };
            _list.Items.Add(item);
        }
    }

    private void OnInvite()
    {
        if (_summary == null)
            return;
        using var f = new InviteMembersForm(_groups, _auth, _chats, _groupId);
        f.ShowDialog(this);
        Reload();
    }

    private GroupMemberView? Selected()
    {
        if (_list.SelectedItems.Count == 0)
            return null;
        return _list.SelectedItems[0].Tag as GroupMemberView;
    }

    private void OnDm()
    {
        var m = Selected();
        if (m == null || _summary == null || !_groups.CanOpenDirectChat(m, _summary.MyStatus))
        {
            MessageBox.Show(this, LocalizationUtils.GetStringByKey("groups.members.open_dm_denied"),
                LocalizationUtils.GetStringByKey("groups.members.open_dm"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        MessageBox.Show(this,
            LocalizationUtils.GetStringByKeyWithFormat("groups.members.open_dm_hint", m.DisplayName, m.NetworkId),
            LocalizationUtils.GetStringByKey("groups.members.open_dm"), MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void OnBan()
    {
        var m = Selected();
        if (m == null || _summary == null)
            return;
        var canModerate = _summary.MyStatus == GroupMemberStatus.Active &&
                          _summary.MyRole is GroupMemberRole.Owner or GroupMemberRole.Admin &&
                          m.Role == GroupMemberRole.Member && !m.IsBot;
        if (!canModerate)
        {
            MessageBox.Show(this, LocalizationUtils.GetStringByKey("groups.ban.denied"),
                LocalizationUtils.GetStringByKey("groups.ban.title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (m.Status == GroupMemberStatus.Banned)
        {
            try
            {
                _groups.UnbanMemberAsync(new UnbanMemberRequest
                {
                    GroupId = _groupId,
                    TargetNetworkId = m.NetworkId
                }).GetAwaiter().GetResult();
                MessageBox.Show(
                    this,
                    LocalizationUtils.GetStringByKey("groups.pending.waiting"),
                    LocalizationUtils.GetStringByKey("groups.pending.title"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                Reload();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, LocalizationUtils.GetStringByKey("error"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            return;
        }

        using var ban = new GroupBanForm(_groups, _groupId, m);
        if (ban.ShowDialog(this) == DialogResult.OK)
            Reload();
    }
}
