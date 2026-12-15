using TorgLink.Groups;
using TorgLink.Localization;

namespace TorgLink.WinForms;

/// <summary>TRL-92: Pending — waiting for approval; no roster.</summary>
public sealed class GroupPendingForm : Form
{
    public GroupPendingForm(IGroupService groups, Guid groupId)
    {
        Width = 400;
        Height = 220;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Text = LocalizationUtils.GetStringByKey("groups.pending.title");

        var name = groups.GetGroupAsync(groupId).GetAwaiter().GetResult()?.Name
                   ?? LocalizationUtils.GetStringByKey("groups.pending.unknown_name");
        var body = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Text = name + Environment.NewLine + Environment.NewLine +
                   LocalizationUtils.GetStringByKey("groups.pending.waiting") + Environment.NewLine +
                   LocalizationUtils.GetStringByKey("groups.pending.body")
        };
        var close = new Button
        {
            Text = LocalizationUtils.GetStringByKey("close"),
            DialogResult = DialogResult.OK,
            Dock = DockStyle.Bottom,
            Height = 36
        };
        Controls.Add(body);
        Controls.Add(close);
        AcceptButton = close;
    }
}
