using System.Collections.Generic;
using System.Windows.Forms;
using ShortP2P.Auth;
using ShortP2P.Client.Services;
using TorgLink.Groups;
using TorgLink.Localization;

namespace TorgLink.WinForms;

/// <summary>
/// Active-member group chat stub (owner/approved): local text + voice/image/video
/// gated by attachment policy. Pending/Rejected must not open.
/// </summary>
public sealed partial class GroupChatForm : Form
{
    private readonly IGroupService _groups;
    private readonly IGroupAttachmentCompressOffer _compressOffer;
    private readonly AuthService _auth;
    private readonly ChatRepository _chats;
    private readonly Guid _groupId;
    private readonly ListBox _list = new() { Dock = DockStyle.Fill, IntegralHeight = false };
    private readonly TextBox _composer = new() { Dock = DockStyle.Fill };
    private readonly Button _send = new() { AutoSize = true };
    private readonly Button _info = new() { AutoSize = true };
    private readonly Button _invite = new() { AutoSize = true, Visible = false, Text = "+" };
    private readonly Button _voice = new() { AutoSize = true };
    private readonly Button _image = new() { AutoSize = true };
    private readonly Button _video = new() { AutoSize = true };
    private readonly PictureBox _groupAvatar = GroupAvatarAssets.CreateDefaultPicture(40);
    private readonly Label _groupName = new()
    {
        AutoSize = true,
        Font = new Font("Segoe UI", 12f, FontStyle.Bold),
        Margin = new Padding(4, 10, 8, 0)
    };
    private readonly Label _syncStatus = new() { AutoSize = true };
    private readonly ToolTip _toolTips = new();
    private readonly List<GroupLocalMessage> _messages = new();

    public GroupChatForm(
        IGroupService groups,
        IGroupAttachmentCompressOffer compressOffer,
        AuthService auth,
        ChatRepository chats,
        Guid groupId)
    {
        _groups = groups;
        _compressOffer = compressOffer;
        _auth = auth;
        _chats = chats;
        _groupId = groupId;
        Width = 560;
        Height = 520;
        StartPosition = FormStartPosition.CenterParent;

        var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8) };
        top.Controls.Add(_groupAvatar);
        top.Controls.Add(_groupName);
        top.Controls.Add(_syncStatus);

        var media = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(8, 0, 8, 0)
        };
        media.Controls.Add(_voice);
        media.Controls.Add(_image);
        media.Controls.Add(_video);
        media.Controls.Add(_info);
        media.Controls.Add(_invite);

        var bottom = new TableLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 40,
            ColumnCount = 2,
            Padding = new Padding(8)
        };
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        bottom.Controls.Add(_composer, 0, 0);
        bottom.Controls.Add(_send, 1, 0);

        Controls.Add(_list);
        Controls.Add(bottom);
        Controls.Add(media);
        Controls.Add(top);

        _send.Click += (_, _) => OnSend();
        _voice.Click += (_, _) => OnAttachVoice();
        _image.Click += async (_, _) => await OnAttachImageAsync().ConfigureAwait(true);
        _video.Click += async (_, _) => await OnAttachVideoAsync().ConfigureAwait(true);
        _list.DoubleClick += (_, _) => OpenSelectedAttachment();
        _info.Click += (_, _) =>
        {
            using var info = new GroupInfoForm(_groups, _auth, _chats, _groupId);
            info.ShowDialog(this);
        };
        _invite.Click += (_, _) =>
        {
            using var invite = new InviteMembersForm(_groups, _auth, _chats, _groupId);
            invite.ShowDialog(this);
        };
        Load += (_, _) => OnLoadForm();
    }

    private void OnLoadForm()
    {
        Text = LocalizationUtils.GetStringByKey("groups.chat.title");
        _send.Text = LocalizationUtils.GetStringByKey("chat.send");
        _voice.Text = LocalizationUtils.GetStringByKey("groups.policy.voice");
        _image.Text = LocalizationUtils.GetStringByKey("groups.policy.photo");
        _video.Text = LocalizationUtils.GetStringByKey("groups.policy.video");

        if (_auth.CurrentUser != null)
            _groups.SetLocalIdentity(_auth.CurrentUser.NetworkIdShort, _auth.CurrentUser.Nickname);

        var summary = _groups.GetGroupAsync(_groupId).GetAwaiter().GetResult();
        if (summary == null || !summary.CanOpenGroupChat)
        {
            MessageBox.Show(
                this,
                summary?.IsRejected == true
                    ? LocalizationUtils.GetStringByKey("groups.chat.blocked_rejected")
                    : LocalizationUtils.GetStringByKey("groups.chat.blocked_pending"),
                LocalizationUtils.GetStringByKey("groups.chat.title"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            Close();
            return;
        }

        Text = summary.Name;
        _groupName.Text = summary.Name;
        // U+2699 GEAR / U+2139 INFORMATION SOURCE (text-style, same role split as MAUI icons).
        _info.Text = summary.MyRole is GroupMemberRole.Owner or GroupMemberRole.Admin
            ? "\u2699"
            : "\u2139";
        _info.Font = new Font("Segoe UI Symbol", 12f);
        _invite.Text = "+";
        _invite.Font = new Font("Segoe UI", 14f, FontStyle.Bold);
        _invite.Visible = summary.MyStatus == GroupMemberStatus.Active &&
                          summary.MyRole is GroupMemberRole.Owner or GroupMemberRole.Admin;
        _toolTips.SetToolTip(_invite, LocalizationUtils.GetStringByKey("groups.invite.members"));
        _groups.LocalMessagesChanged -= OnLocalMessagesChanged;
        _groups.LocalMessagesChanged += OnLocalMessagesChanged;
        _groups.SyncStatusChanged -= OnSyncStatusChanged;
        _groups.SyncStatusChanged += OnSyncStatusChanged;
        FormClosed += (_, _) =>
        {
            _groups.LocalMessagesChanged -= OnLocalMessagesChanged;
            _groups.SyncStatusChanged -= OnSyncStatusChanged;
        };
        ReloadMessages();
        RefreshSyncStatus();
    }

    private void OnLocalMessagesChanged(Guid groupId)
    {
        if (groupId != _groupId || IsDisposed)
            return;
        if (InvokeRequired)
        {
            BeginInvoke(new Action(() =>
            {
                ReloadMessages();
                RefreshSyncStatus();
            }));
            return;
        }

        ReloadMessages();
        RefreshSyncStatus();
    }

    private void OnSyncStatusChanged(Guid groupId)
    {
        if (groupId != _groupId || IsDisposed)
            return;
        if (InvokeRequired)
        {
            BeginInvoke(new Action(RefreshSyncStatus));
            return;
        }

        RefreshSyncStatus();
    }

    private void ReloadMessages()
    {
        _messages.Clear();
        _messages.AddRange(_groups.ListLocalMessagesAsync(_groupId).GetAwaiter().GetResult());
        _list.Items.Clear();
        if (_messages.Count == 0)
        {
            _list.Items.Add(LocalizationUtils.GetStringByKey("groups.chat.empty"));
            return;
        }

        foreach (var m in _messages)
            _list.Items.Add(m.FormatListLine());
    }

    private void RefreshSyncStatus()
    {
        var status = _groups.GetSyncStatusAsync(_groupId).GetAwaiter().GetResult();
        if (status == GroupSyncUiStatus.Working)
        {
            _syncStatus.Text = LocalizationUtils.GetStringByKey("groups.chat.working");
            _syncStatus.ForeColor = Color.FromArgb(0, 200, 83);
        }
        else
        {
            _syncStatus.Text = LocalizationUtils.GetStringByKey("groups.chat.sync_in_progress");
            _syncStatus.ForeColor = SystemColors.GrayText;
        }
    }

    private void OnSend()
    {
        var text = (_composer.Text ?? "").Trim();
        if (text.Length == 0)
            return;
        var nick = _auth.CurrentUser?.Nickname ?? "Me";
        _groups.AppendLocalMessageAsync(_groupId, new GroupLocalMessage
        {
            Kind = GroupLocalMessageKind.Text,
            SenderDisplayName = nick,
            SenderNetworkId = _auth.CurrentUser?.NetworkIdShort,
            Text = text,
            IsOutgoing = true
        }).GetAwaiter().GetResult();
        _composer.Clear();
        ReloadMessages();
    }
}
