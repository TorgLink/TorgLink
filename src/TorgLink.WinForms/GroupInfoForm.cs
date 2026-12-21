using ShortP2P.Auth;
using ShortP2P.Client.Services;
using TorgLink.Groups;
using TorgLink.Localization;

namespace TorgLink.WinForms;

/// <summary>TRL-93/94/95: members, DM, ban/unban, policy.</summary>
public sealed class GroupInfoForm : Form
{
    private readonly IGroupService _groups;
    private readonly AuthService _auth;
    private readonly ChatRepository _chats;
    private readonly Guid _groupId;
    private readonly ListView _list = new()
    {
        Dock = DockStyle.Fill,
        View = View.Details,
        FullRowSelect = true,
        MultiSelect = false
    };
    private readonly Button _dm = new() { AutoSize = true };
    private readonly Button _ban = new() { AutoSize = true };
    private readonly Button _policy = new() { AutoSize = true };
    private readonly Button _invite = new() { AutoSize = true };
    private readonly PictureBox _groupAvatar = GroupAvatarAssets.CreateDefaultPicture(64);
    private readonly Label _groupName = new()
    {
        AutoSize = true,
        Font = new Font("Segoe UI", 14f, FontStyle.Bold),
        Anchor = AnchorStyles.Left
    };
    private readonly Label _attachmentPolicy = new()
    {
        AutoSize = false,
        Dock = DockStyle.Fill,
        Padding = new Padding(8, 4, 8, 4)
    };
    private readonly Label _hint = new() { AutoSize = true };
    private List<GroupMemberView> _members = new();
    private GroupSummary? _summary;

    public GroupInfoForm(IGroupService groups, AuthService auth, ChatRepository chats, Guid groupId)
    {
        _groups = groups;
        _auth = auth;
        _chats = chats;
        _groupId = groupId;
        Width = 640;
        Height = 420;
        StartPosition = FormStartPosition.CenterParent;

        _list.Columns.Add("Name", 180);
        _list.Columns.Add("Role", 80);
        _list.Columns.Add("Status", 80);
        _list.Columns.Add("NetworkId", 200);

        var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8) };
        top.Controls.Add(_dm);
        top.Controls.Add(_ban);
        top.Controls.Add(_policy);
        top.Controls.Add(_invite);
        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(8, 4, 8, 0)
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.Controls.Add(_groupAvatar, 0, 0);
        header.Controls.Add(_groupName, 1, 0);
        var policyPanel = new Panel { Dock = DockStyle.Top, Height = 96, Padding = new Padding(0) };
        policyPanel.Controls.Add(_attachmentPolicy);
        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 28, Padding = new Padding(8, 4, 8, 4) };
        bottom.Controls.Add(_hint);
        Controls.Add(_list);
        Controls.Add(bottom);
        Controls.Add(policyPanel);
        Controls.Add(top);
        Controls.Add(header);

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
