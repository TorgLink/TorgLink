using ShortP2P.Auth;
using ShortP2P.Client.Services;
using TorgLink.Groups;
using TorgLink.Localization;

namespace TorgLink.WinForms;

/// <summary>Pick known contacts to invite into a group (TRL-100).</summary>
public sealed class InviteMembersForm : Form
{
    private readonly IGroupService _groups;
    private readonly AuthService _auth;
    private readonly ChatRepository _chats;
    private readonly Guid _groupId;
    private readonly CheckedListBox _list = new()
    {
        Dock = DockStyle.Fill,
        CheckOnClick = true
    };
    private readonly Button _send = new() { AutoSize = true, DialogResult = DialogResult.None };
    private readonly Label _hint = new() { AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(8) };
    private readonly List<(string NetworkId, string Title)> _contacts = [];

    public InviteMembersForm(IGroupService groups, AuthService auth, ChatRepository chats, Guid groupId)
    {
        _groups = groups;
        _auth = auth;
        _chats = chats;
        _groupId = groupId;
        Width = 420;
        Height = 480;
        StartPosition = FormStartPosition.CenterParent;

        var bottom = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(8)
        };
        bottom.Controls.Add(_send);
        Controls.Add(_list);
        Controls.Add(bottom);
        Controls.Add(_hint);
        _send.Click += (_, _) => OnSend();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Text = LocalizationUtils.GetStringByKey("groups.invite.members_title");
        _hint.Text = LocalizationUtils.GetStringByKey("groups.invite.members_hint");
        _send.Text = LocalizationUtils.GetStringByKey("groups.invite.members_send");
        Reload();
    }

    private void Reload()
    {
        _list.Items.Clear();
        _contacts.Clear();
        var user = _auth.CurrentUser;
        if (user == null)
            return;

        var chats = _chats.ListChatsAsync(user.Id).GetAwaiter().GetResult();
        var members = _groups.GetVisibleMembersAsync(_groupId).GetAwaiter().GetResult();
        var memberIds = new HashSet<string>(
            members.Where(m => m.Status == GroupMemberStatus.Active).Select(m => m.NetworkId),
            StringComparer.Ordinal);

        foreach (var c in chats.OrderBy(c => c.PeerNickname, StringComparer.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(c.PeerNetworkIdShort) ||
                string.IsNullOrWhiteSpace(c.PeerRsaPublicJson) ||
                memberIds.Contains(c.PeerNetworkIdShort) ||
                string.Equals(c.PeerNetworkIdShort, user.NetworkIdShort, StringComparison.Ordinal))
                continue;

            var title = string.IsNullOrWhiteSpace(c.PeerNickname) ? c.PeerNetworkIdShort : c.PeerNickname;
            _contacts.Add((c.PeerNetworkIdShort, title));
            _list.Items.Add(title);
        }

        if (_contacts.Count == 0)
            _hint.Text = LocalizationUtils.GetStringByKey("groups.invite.members_none");
    }

    private void OnSend()
    {
        var selected = new List<string>();
        for (var i = 0; i < _list.Items.Count; i++)
        {
            if (_list.GetItemChecked(i))
                selected.Add(_contacts[i].NetworkId);
        }

        if (selected.Count == 0)
            return;

        try
        {
            _groups.InviteMembersAsync(new InviteMembersRequest
            {
                GroupId = _groupId,
                TargetNetworkIds = selected
            }).GetAwaiter().GetResult();
            MessageBox.Show(
                this,
                LocalizationUtils.GetStringByKey("groups.invite.sent"),
                LocalizationUtils.GetStringByKey("groups.invite.members_title"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
