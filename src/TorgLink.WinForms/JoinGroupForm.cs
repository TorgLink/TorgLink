using System;
using System.Windows.Forms;
using TorgLink.Groups;
using TorgLink.Localization;

namespace TorgLink.WinForms;

public sealed partial class JoinGroupForm : AppForm
{
    private readonly IGroupService _groups;
    private readonly ShortP2P.Auth.AuthService _auth;

    public GroupSummary? Joined { get; private set; }

    /// <summary>Parameterless constructor for the WinForms designer.</summary>
    public JoinGroupForm()
        : this(null!, null!)
    {
    }

    public JoinGroupForm(IGroupService groups, ShortP2P.Auth.AuthService auth)
    {
        _groups = groups;
        _auth = auth;
        InitializeComponent();

        Text = LocalizationUtils.GetStringByKey("groups.join.title");
        _label.Text = LocalizationUtils.GetStringByKey("groups.join.id");
        _ok.Text = LocalizationUtils.GetStringByKey("groups.join.action");
        _cancel.Text = LocalizationUtils.GetStringByKey("cancel");
        _ok.Click += OnOk;
    }

    private void OnOk(object? sender, EventArgs e)
    {
        try
        {
            if (_auth.CurrentUser != null)
                _groups.SetLocalIdentity(_auth.CurrentUser.NetworkIdShort, _auth.CurrentUser.Nickname);

            var raw = _id.Text.Trim();
            GroupSummary summary;
            if (_groups is SqliteGroupService demoSqlite &&
                string.Equals(raw, "reject", StringComparison.OrdinalIgnoreCase))
            {
                summary = demoSqlite.RequestRejectedJoinDemoAsync().GetAwaiter().GetResult();
                MessageBox.Show(
                    this,
                    LocalizationUtils.GetStringByKey("groups.chat.blocked_rejected"),
                    LocalizationUtils.GetStringByKey("groups.join.title"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            else if (_groups is SqliteGroupService memberSqlite &&
                     (string.Equals(raw, "member", StringComparison.OrdinalIgnoreCase) ||
                      string.Equals(raw, "active", StringComparison.OrdinalIgnoreCase)))
            {
                summary = memberSqlite.RequestApprovedMemberDemoAsync().GetAwaiter().GetResult();
            }
            else
            {
                if (!Guid.TryParse(raw, out var groupId) || groupId == Guid.Empty)
                    groupId = Guid.NewGuid();
                summary = _groups.RequestJoinAsync(new JoinGroupRequest { GroupId = groupId }).GetAwaiter().GetResult();
                if (!summary.CanOpenGroupChat)
                {
                    using var pending = new GroupPendingForm(_groups, summary.GroupId);
                    pending.ShowDialog(this);
                }
            }

            Joined = summary;
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, LocalizationUtils.GetStringByKey("error"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
