using TorgLink.Groups;
using TorgLink.Localization;

namespace TorgLink.WinForms;

/// <summary>TRL-95: owner SetAttachmentPolicy UI.</summary>
public sealed partial class GroupAttachmentPolicyForm : AppForm
{
    private readonly IGroupService _groups;
    private readonly ShortP2P.Auth.AuthService _auth;
    private readonly Guid _groupId;

    /// <summary>Parameterless constructor for the WinForms designer.</summary>
    public GroupAttachmentPolicyForm()
        : this(null!, null!, Guid.Empty)
    {
    }

    public GroupAttachmentPolicyForm(IGroupService groups, ShortP2P.Auth.AuthService auth, Guid groupId)
    {
        _groups = groups;
        _auth = auth;
        _groupId = groupId;
        InitializeComponent();
        Text = LocalizationUtils.GetStringByKey("groups.policy.title");

        _photo.Text = LocalizationUtils.GetStringByKey("groups.policy.photo");
        _video.Text = LocalizationUtils.GetStringByKey("groups.policy.video");
        _voice.Text = LocalizationUtils.GetStringByKey("groups.policy.voice");
        _other.Text = LocalizationUtils.GetStringByKey("groups.policy.other");
        _hint.Text = LocalizationUtils.GetStringByKey("groups.policy.hint");
        _ok.Text = LocalizationUtils.GetStringByKey("groups.policy.save");
        _cancel.Text = LocalizationUtils.GetStringByKey("cancel");
        _ok.Click += OnSave;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (_auth.CurrentUser != null)
            _groups.SetLocalIdentity(_auth.CurrentUser.NetworkIdShort, _auth.CurrentUser.Nickname);
        var p = _groups.GetAttachmentPolicyAsync(_groupId).GetAwaiter().GetResult();
        _photo.Checked = p.AllowPhoto;
        _video.Checked = p.AllowVideo;
        _voice.Checked = p.AllowVoice;
        _other.Checked = p.AllowOtherBinary;
        _maxPhoto.Value = Math.Max(1, p.MaxPhotoBytes / 1024);
        _maxVideo.Value = Math.Max(1, p.MaxVideoBytes / 1024);
        _maxVoice.Value = Math.Max(1, p.MaxVoiceBytes / 1024);
        _maxOther.Value = Math.Max(1, p.MaxOtherBinaryBytes / 1024);
    }

    private void OnSave(object? sender, EventArgs e)
    {
        try
        {
            _groups.SetAttachmentPolicyAsync(new SetAttachmentPolicyRequest
            {
                GroupId = _groupId,
                Policy = new GroupAttachmentPolicy
                {
                    AllowPhoto = _photo.Checked,
                    AllowVideo = _video.Checked,
                    AllowVoice = _voice.Checked,
                    AllowOtherBinary = _other.Checked,
                    MaxPhotoBytes = (int)_maxPhoto.Value * 1024,
                    MaxVideoBytes = (int)_maxVideo.Value * 1024,
                    MaxVoiceBytes = (int)_maxVoice.Value * 1024,
                    MaxOtherBinaryBytes = (int)_maxOther.Value * 1024
                }
            }).GetAwaiter().GetResult();
            MessageBox.Show(
                this,
                LocalizationUtils.GetStringByKey("groups.pending.waiting"),
                LocalizationUtils.GetStringByKey("groups.pending.title"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, LocalizationUtils.GetStringByKey("error"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
