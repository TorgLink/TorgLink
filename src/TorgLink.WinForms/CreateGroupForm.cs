using TorgLink.Groups;
using TorgLink.Localization;

namespace TorgLink.WinForms;

public sealed partial class CreateGroupForm : AppForm
{
    private readonly IGroupService _groups;
    private readonly ShortP2P.Auth.AuthService _auth;
    private bool _busy;

    public GroupSummary? Created { get; private set; }

    /// <summary>Parameterless constructor for the WinForms designer.</summary>
    public CreateGroupForm()
        : this(null!, null!)
    {
    }

    public CreateGroupForm(IGroupService groups, ShortP2P.Auth.AuthService auth)
    {
        _groups = groups;
        _auth = auth;
        InitializeComponent();

        Text = LocalizationUtils.GetStringByKey("groups.create.title");
        _nameLabel.Text = LocalizationUtils.GetStringByKey("groups.create.name");
        _descLabel.Text = LocalizationUtils.GetStringByKey("groups.create.description");
        _ok.Text = LocalizationUtils.GetStringByKey("groups.create.action");
        _cancel.Text = LocalizationUtils.GetStringByKey("cancel");
        _ok.Click += async (_, _) => await OnOkAsync().ConfigureAwait(true);
    }

    private async Task OnOkAsync()
    {
        if (_busy)
            return;
        _busy = true;
        _ok.Enabled = false;
        try
        {
            if (_auth.CurrentUser != null)
                _groups.SetLocalIdentity(_auth.CurrentUser.NetworkIdShort, _auth.CurrentUser.Nickname);
            Created = await _groups.CreateGroupAsync(new CreateGroupRequest
            {
                Name = _name.Text,
                Description = _desc.Text
            }).ConfigureAwait(true);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, LocalizationUtils.GetStringByKey("error"), MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            _busy = false;
            _ok.Enabled = true;
        }
    }
}
