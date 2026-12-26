using TorgLink.Groups;
using TorgLink.Localization;

namespace TorgLink.WinForms;

/// <summary>TRL-92: Pending — waiting for approval; no roster.</summary>
public sealed partial class GroupPendingForm : AppForm
{
    private readonly IGroupService _groups;
    private readonly Guid _groupId;

    /// <summary>Parameterless constructor for the WinForms designer.</summary>
    public GroupPendingForm()
        : this(null!, Guid.Empty)
    {
    }

    public GroupPendingForm(IGroupService groups, Guid groupId)
    {
        _groups = groups;
        _groupId = groupId;
        InitializeComponent();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (_groups == null)
            return;
        Text = LocalizationUtils.GetStringByKey("groups.pending.title");

        var name = _groups.GetGroupAsync(_groupId).GetAwaiter().GetResult()?.Name
                   ?? LocalizationUtils.GetStringByKey("groups.pending.unknown_name");
        _body.Text = name + Environment.NewLine + Environment.NewLine +
                     LocalizationUtils.GetStringByKey("groups.pending.waiting") + Environment.NewLine +
                     LocalizationUtils.GetStringByKey("groups.pending.body");
        _close.Text = LocalizationUtils.GetStringByKey("close");
    }
}
