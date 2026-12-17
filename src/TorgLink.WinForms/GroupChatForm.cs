using System.Collections.Generic;
using System.Windows.Forms;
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
    private readonly ShortP2P.Auth.AuthService _auth;
    private readonly Guid _groupId;
    private readonly ListBox _list = new() { Dock = DockStyle.Fill, IntegralHeight = false };
    private readonly TextBox _composer = new() { Dock = DockStyle.Fill };
    private readonly Button _send = new() { AutoSize = true };
    private readonly Button _info = new() { AutoSize = true };
    private readonly Button _voice = new() { AutoSize = true };
    private readonly Button _image = new() { AutoSize = true };
    private readonly Button _video = new() { AutoSize = true };
    private readonly Label _stubNote = new() { AutoSize = true };
    private readonly List<GroupLocalMessage> _messages = new();

    public GroupChatForm(
        IGroupService groups,
        IGroupAttachmentCompressOffer compressOffer,
        ShortP2P.Auth.AuthService auth,
        Guid groupId)
    {
        _groups = groups;
        _compressOffer = compressOffer;
        _auth = auth;
        _groupId = groupId;
        Width = 560;
        Height = 520;
        StartPosition = FormStartPosition.CenterParent;

        var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8) };
        top.Controls.Add(_info);
        top.Controls.Add(_stubNote);

        var media = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(8, 0, 8, 0)
        };
        media.Controls.Add(_voice);
        media.Controls.Add(_image);
        media.Controls.Add(_video);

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
            using var info = new GroupInfoForm(_groups, _auth, _groupId);
            info.ShowDialog(this);
        };
        Load += (_, _) => OnLoadForm();
    }

    private void OnLoadForm()
    {
        Text = LocalizationUtils.GetStringByKey("groups.chat.title");
        _send.Text = LocalizationUtils.GetStringByKey("chat.send");
        _info.Text = LocalizationUtils.GetStringByKey("groups.info.title");
        _stubNote.Text = LocalizationUtils.GetStringByKey("groups.chat.stub_note");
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
        ReloadMessages();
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
            Text = text
        }).GetAwaiter().GetResult();
        _composer.Clear();
        ReloadMessages();
    }
}
