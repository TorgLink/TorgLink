using System.Collections.Generic;
using System.Windows.Forms;
using TorgLink.Groups;
using TorgLink.Localization;

namespace TorgLink.WinForms;

/// <summary>Active-member group chat stub (owner/approved). Pending/Rejected must not open.</summary>
public sealed class GroupChatForm : Form
{
    private readonly IGroupService _groups;
    private readonly ShortP2P.Auth.AuthService _auth;
    private readonly Guid _groupId;
    private readonly ListBox _list = new() { Dock = DockStyle.Fill, IntegralHeight = false };
    private readonly TextBox _composer = new() { Dock = DockStyle.Fill };
    private readonly Button _send = new() { AutoSize = true };
    private readonly Button _info = new() { AutoSize = true };
    private readonly Label _stubNote = new() { AutoSize = true };
    private readonly List<string> _messages = new();

    public GroupChatForm(IGroupService groups, ShortP2P.Auth.AuthService auth, Guid groupId)
    {
        _groups = groups;
        _auth = auth;
        _groupId = groupId;
        Width = 520;
        Height = 480;
        StartPosition = FormStartPosition.CenterParent;

        var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8) };
        top.Controls.Add(_info);
        top.Controls.Add(_stubNote);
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
        Controls.Add(top);

        _send.Click += (_, _) => OnSend();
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

        if (_groups is StubGroupService stub && _auth.CurrentUser != null)
            stub.SetLocalIdentity(_auth.CurrentUser.NetworkIdShort, _auth.CurrentUser.Nickname);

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
        if (_messages.Count == 0)
            _list.Items.Add(LocalizationUtils.GetStringByKey("groups.chat.empty"));
    }

    private void OnSend()
    {
        var text = (_composer.Text ?? "").Trim();
        if (text.Length == 0)
            return;
        var nick = _auth.CurrentUser?.Nickname ?? "Me";
        if (_messages.Count == 0)
            _list.Items.Clear();
        var line = nick + ": " + text;
        _messages.Add(line);
        _list.Items.Add(line);
        _composer.Clear();
    }
}
