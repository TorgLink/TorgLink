using System.Collections.Generic;
using System.Linq;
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
public sealed partial class GroupChatForm : AppForm
{
    private readonly IGroupService _groups;
    private readonly IGroupAttachmentCompressOffer _compressOffer;
    private readonly AuthService _auth;
    private readonly ChatRepository _chats;
    private readonly Guid _groupId;
    private readonly ToolTip _toolTips = new() { ShowAlways = true };
    private readonly List<GroupLocalMessage> _messages = new();
    private Guid? _editingMessageId;
    private string _groupTitle = "";
    private ContextMenuStrip? _messageMenu;

    /// <summary>Parameterless constructor for the WinForms designer.</summary>
    public GroupChatForm()
        : this(null!, null!, null!, null!, Guid.Empty)
    {
    }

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
        InitializeComponent();

        _send.Click += (_, _) => OnSend();
        _voice.Click += (_, _) => OnAttachVoice();
        _image.Click += async (_, _) => await OnAttachImageAsync().ConfigureAwait(true);
        _video.Click += async (_, _) => await OnAttachVideoAsync().ConfigureAwait(true);
        _list.DoubleClick += (_, _) => OpenSelectedAttachment();
        _list.MouseUp += OnListMouseUp;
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
        ToolbarIcons.ApplyButton(_send, ToolbarGlyph.Send,
            LocalizationUtils.GetStringByKey("chat.send"), _toolTips);
        ToolbarIcons.ApplyButton(_voice, ToolbarGlyph.Voice,
            LocalizationUtils.GetStringByKey("groups.policy.voice"), _toolTips);
        ToolbarIcons.ApplyButton(_image, ToolbarGlyph.Photo,
            LocalizationUtils.GetStringByKey("groups.policy.photo"), _toolTips);
        ToolbarIcons.ApplyButton(_video, ToolbarGlyph.Video,
            LocalizationUtils.GetStringByKey("groups.policy.video"), _toolTips);
        ToolbarIcons.ApplyButton(_invite, ToolbarGlyph.Invite,
            LocalizationUtils.GetStringByKey("groups.invite.members"), _toolTips);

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

        _groupTitle = summary.Name;
        Text = _groupTitle;
        _groupName.Text = summary.Name;
        // Owners/admins manage the group (gear); members open read-only group info.
        ToolbarIcons.ApplyButton(_info,
            summary.MyRole is GroupMemberRole.Owner or GroupMemberRole.Admin
                ? ToolbarGlyph.Settings
                : ToolbarGlyph.Info,
            LocalizationUtils.GetStringByKey("groups.info.title"), _toolTips);
        _invite.Visible = summary.MyStatus == GroupMemberStatus.Active &&
                          summary.MyRole is GroupMemberRole.Owner or GroupMemberRole.Admin;
        _groups.LocalMessagesChanged -= OnLocalMessagesChanged;
        _groups.LocalMessagesChanged += OnLocalMessagesChanged;
        _groups.SyncStatusChanged -= OnSyncStatusChanged;
        _groups.SyncStatusChanged += OnSyncStatusChanged;
        FormClosed += (_, _) =>
        {
            _groups.LocalMessagesChanged -= OnLocalMessagesChanged;
            _groups.SyncStatusChanged -= OnSyncStatusChanged;
            _toolTips.Dispose();
            _messageMenu?.Dispose();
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
        if (_editingMessageId is { } editingId &&
            !_messages.Any(m => m.MessageId == editingId && !m.IsDeletePending))
        {
            _editingMessageId = null;
            _composer.Clear();
            Text = _groupTitle;
        }
        _list.Items.Clear();
        if (_messages.Count == 0)
        {
            _list.Items.Add(LocalizationUtils.GetStringByKey("groups.chat.empty"));
            return;
        }

        var editedLabel = LocalizationUtils.GetStringByKey("groups.message.edited");
        var pendingLabel = LocalizationUtils.GetStringByKey("groups.message.delete_pending");
        foreach (var m in _messages)
            _list.Items.Add(m.FormatListLine(editedLabel, pendingLabel));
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
        if (_editingMessageId is { } editingId)
        {
            if (text.Length == 0)
            {
                _editingMessageId = null;
                _composer.Clear();
                Text = _groupTitle;
                return;
            }

            try
            {
                _groups.EditLocalMessageAsync(_groupId, editingId, text).GetAwaiter().GetResult();
                _editingMessageId = null;
                _composer.Clear();
                Text = _groupTitle;
                ReloadMessages();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    this,
                    LocalizationUtils.GetStringByKey("groups.message.action_failed") + Environment.NewLine + ex.Message,
                    _groupTitle,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }

            return;
        }

        if (string.IsNullOrWhiteSpace(text))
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

    private async void OnListMouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Right)
            return;
        var index = _list.IndexFromPoint(e.Location);
        if (index < 0 || index >= _messages.Count)
            return;
        _list.SelectedIndex = index;
        await ShowMessageMenuAsync(index, e.Location).ConfigureAwait(true);
    }

    private async Task ShowMessageMenuAsync(int index, Point location)
    {
        var message = _messages[index];
        var actions = await _groups.GetMessageActionsAsync(_groupId, message.MessageId).ConfigureAwait(true);
        if (!actions.CanEdit && !actions.CanDelete)
            return;

        _messageMenu?.Dispose();
        var menu = new ContextMenuStrip();
        if (actions.CanEdit)
        {
            var edit = new ToolStripMenuItem(LocalizationUtils.GetStringByKey("groups.message.edit"));
            edit.Click += (_, _) => BeginEditMessage(message);
            menu.Items.Add(edit);
        }

        if (actions.CanDelete)
        {
            var delete = new ToolStripMenuItem(LocalizationUtils.GetStringByKey("groups.message.delete"));
            delete.Click += async (_, _) =>
                await ConfirmDeleteMessageAsync(message, actions).ConfigureAwait(true);
            menu.Items.Add(delete);
        }

        _messageMenu = menu;
        menu.Closed += (_, _) =>
        {
            if (ReferenceEquals(_messageMenu, menu))
                _messageMenu = null;
            menu.Dispose();
        };
        menu.Show(_list, location);
    }

    private void BeginEditMessage(GroupLocalMessage message)
    {
        _editingMessageId = message.MessageId;
        _composer.Text = message.Text ?? "";
        _composer.Focus();
        _composer.SelectionStart = _composer.TextLength;
        Text = _groupTitle + " — " + LocalizationUtils.GetStringByKey("groups.message.editing");
    }

    private async Task ConfirmDeleteMessageAsync(
        GroupLocalMessage message,
        GroupMessageActionPermissions actions)
    {
        var body = LocalizationUtils.GetStringByKey(
            actions.DeleteRequiresQuorum
                ? "groups.message.delete_confirm_moderation"
                : "groups.message.delete_confirm");
        var answer = MessageBox.Show(
            this,
            body,
            LocalizationUtils.GetStringByKey("groups.message.delete_title"),
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);
        if (answer != DialogResult.Yes)
            return;

        try
        {
            await _groups.RequestDeleteMessageAsync(_groupId, message.MessageId).ConfigureAwait(true);
            ReloadMessages();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                this,
                LocalizationUtils.GetStringByKey("groups.message.delete_failed") + Environment.NewLine + ex.Message,
                _groupTitle,
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }
}
