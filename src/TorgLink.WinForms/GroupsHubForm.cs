using ShortP2P.Auth;
using ShortP2P.Client.Services;
using TorgLink.Groups;
using TorgLink.Localization;

namespace TorgLink.WinForms;

/// <summary>TRL-92…96: WinForms groups hub (stub facade).</summary>
public sealed partial class GroupsHubForm : AppForm
{
    private readonly IGroupService _groups;
    private readonly IGroupAttachmentCompressOffer _compressOffer;
    private readonly AuthService _auth;
    private readonly ChatRepository _chats;
    private List<GroupSummary> _items = new();

    /// <summary>Parameterless constructor for the WinForms designer.</summary>
    public GroupsHubForm()
        : this(null!, null!, null!, null!)
    {
    }

    public GroupsHubForm(
        IGroupService groups,
        IGroupAttachmentCompressOffer compressOffer,
        AuthService auth,
        ChatRepository chats)
    {
        _groups = groups;
        _compressOffer = compressOffer;
        _auth = auth;
        _chats = chats;
        InitializeComponent();

        _create.Click += (_, _) =>
        {
            using var f = new CreateGroupForm(_groups, _auth);
            if (f.ShowDialog(this) != DialogResult.OK || f.Created == null)
                return;
            Reload();
            if (f.Created.CanOpenGroupChat)
            {
                using var chat = new GroupChatForm(_groups, _compressOffer, _auth, _chats, f.Created.GroupId);
                chat.ShowDialog(this);
            }
        };
        _join.Click += (_, _) =>
        {
            using var f = new JoinGroupForm(_groups, _auth);
            if (f.ShowDialog(this) != DialogResult.OK)
                return;
            Reload();
            if (f.Joined is { CanOpenGroupChat: true } joined)
            {
                using var chat = new GroupChatForm(_groups, _compressOffer, _auth, _chats, joined.GroupId);
                chat.ShowDialog(this);
            }
        };
        _open.Click += (_, _) => OpenSelected();
        _list.DrawItem += OnDrawGroupItem;
        _list.DoubleClick += (_, _) => OpenSelected();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        ApplyLoc();
        if (_auth.CurrentUser != null)
            _groups.SetLocalIdentity(_auth.CurrentUser.NetworkIdShort, _auth.CurrentUser.Nickname);
        Reload();
    }

    private void ApplyLoc()
    {
        Text = LocalizationUtils.GetStringByKey("groups.hub.title");
        _create.Text = LocalizationUtils.GetStringByKey("groups.create.action");
        _join.Text = LocalizationUtils.GetStringByKey("groups.join.action");
        _open.Text = LocalizationUtils.GetStringByKey("groups.info.title");
        _deliveryNote.Text = LocalizationUtils.GetStringByKey("groups.delivery.aggregate_only") +
                             " " + GroupDeliveryStatusUi.Glyph(GroupAggregateDeliveryStatus.Delivered);
    }

    private void Reload()
    {
        _items = _groups.ListMyGroupsAsync().GetAwaiter().GetResult().ToList();
        _list.Items.Clear();
        foreach (var g in _items)
            _list.Items.Add(g.ListDisplayName);
    }

    private void OnDrawGroupItem(object? sender, DrawItemEventArgs e)
    {
        e.DrawBackground();
        if (e.Index < 0 || e.Index >= _items.Count)
            return;

        var group = _items[e.Index];
        var iconSize = Math.Min(40, Math.Max(16, e.Bounds.Height - 8));
        var iconBounds = new Rectangle(
            e.Bounds.Left + 8,
            e.Bounds.Top + (e.Bounds.Height - iconSize) / 2,
            iconSize,
            iconSize);
        GroupAvatarAssets.DrawDefault(e.Graphics, iconBounds);

        var textBounds = new Rectangle(
            iconBounds.Right + 10,
            e.Bounds.Top,
            Math.Max(0, e.Bounds.Right - iconBounds.Right - 10),
            e.Bounds.Height);
        TextRenderer.DrawText(
            e.Graphics,
            group.ListDisplayName,
            e.Font ?? _list.Font,
            textBounds,
            e.ForeColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        e.DrawFocusRectangle();
    }

    private void OpenSelected()
    {
        var i = _list.SelectedIndex;
        if (i < 0 || i >= _items.Count)
            return;
        var g = _items[i];
        if (!g.CanOpenGroupChat)
        {
            if (g.IsPending)
            {
                using var pending = new GroupPendingForm(_groups, g.GroupId);
                pending.ShowDialog(this);
            }
            else
            {
                MessageBox.Show(
                    this,
                    LocalizationUtils.GetStringByKey(
                        g.IsRejected ? "groups.chat.blocked_rejected" : "groups.chat.blocked_pending"),
                    LocalizationUtils.GetStringByKey("groups.chat.title"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
        }
        else
        {
            using var chat = new GroupChatForm(_groups, _compressOffer, _auth, _chats, g.GroupId);
            chat.ShowDialog(this);
        }
        Reload();
    }
}
