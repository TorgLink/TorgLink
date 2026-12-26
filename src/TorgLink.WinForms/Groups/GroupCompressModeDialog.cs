using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using TorgLink.Groups;
using TorgLink.Localization;

namespace TorgLink.WinForms;

/// <summary>
/// Combined compression dialog: size header + YouTube-style quality radios + Confirm/Send/Cancel.
/// </summary>
internal sealed partial class GroupCompressModeDialog : AppForm
{
    private readonly GroupMediaCompressMode[] _modes;
    private RadioButton[] _radios = Array.Empty<RadioButton>();
    private GroupMediaCompressMode? _result;

    /// <summary>Parameterless constructor for the WinForms designer.</summary>
    public GroupCompressModeDialog()
        : this(new GroupMediaCompressPickerRequest
        {
            Kind = GroupAttachmentKind.Photo,
            SourceBytes = 0,
            MaxBytes = 0,
            SizeSummary = string.Empty,
            Modes = Array.Empty<GroupMediaCompressMode>()
        })
    {
    }

    private GroupCompressModeDialog(GroupMediaCompressPickerRequest request)
    {
        _modes = new GroupMediaCompressMode[request.Modes.Count];
        for (var i = 0; i < request.Modes.Count; i++)
            _modes[i] = request.Modes[i];

        InitializeComponent();
        Text = LocalizationUtils.GetStringByKey("chat.compress");
        _header.Text = LocalizationUtils.GetStringByKeyWithFormat(
            "groups.attach.compress_offer",
            request.SizeSummary);

        _radios = new RadioButton[_modes.Length];
        var y = 4;
        for (var i = 0; i < _modes.Length; i++)
        {
            var mode = _modes[i];
            var quality = mode.IsBelow144
                ? LocalizationUtils.GetStringByKey("groups.attach.compress_below144")
                : mode.QualityLabel;

            string left;
            if (mode.Kind == GroupAttachmentKind.Voice && mode.AudioBitrateBps > 0)
            {
                left = LocalizationUtils.GetStringByKeyWithFormat(
                    "groups.attach.compress_mode_voice",
                    GroupMediaCompressModeCatalog.FormatBitrateMbps(mode.AudioBitrateBps));
            }
            else if (mode.Kind == GroupAttachmentKind.Video && mode.VideoBitrateBps > 0)
            {
                left = LocalizationUtils.GetStringByKeyWithFormat(
                    "groups.attach.compress_mode_video",
                    quality,
                    GroupMediaCompressModeCatalog.FormatBitrateMbps(mode.VideoBitrateBps));
            }
            else
            {
                left = LocalizationUtils.GetStringByKeyWithFormat(
                    "groups.attach.compress_mode_photo",
                    quality);
            }

            var right = GroupAttachmentPolicyInfoFormatter.FormatSize(mode.EstimatedBytes);
            var radio = new RadioButton
            {
                AutoSize = false,
                Location = new Point(8, y),
                Size = new Size(_listPanel.ClientSize.Width - 24, 28),
                Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right,
                Text = left + "    " + right,
                Tag = mode
            };
            _radios[i] = radio;
            _listPanel.Controls.Add(radio);
            y += 32;
        }

        if (_radios.Length > 0)
            _radios[0].Checked = true;

        _cancel.Text = LocalizationUtils.GetStringByKey("cancel");
        _send.Text = LocalizationUtils.GetStringByKey("chat.send");
        _confirm.Text = LocalizationUtils.GetStringByKey("groups.attach.compress_confirm");
        _send.Click += (_, _) => AcceptSelected();
        _confirm.Click += (_, _) => AcceptSelected();
    }

    public static Task<GroupMediaCompressMode?> ShowAsync(
        IWin32Window owner,
        GroupMediaCompressPickerRequest request)
    {
        if (owner is Control control && control.InvokeRequired)
        {
            var tcs = new TaskCompletionSource<GroupMediaCompressMode?>();
            control.BeginInvoke(new Action(() =>
            {
                try
                {
                    tcs.SetResult(ShowOnUi(owner, request));
                }
                catch (Exception ex)
                {
                    tcs.SetException(ex);
                }
            }));
            return tcs.Task;
        }

        return Task.FromResult(ShowOnUi(owner, request));
    }

    private static GroupMediaCompressMode? ShowOnUi(
        IWin32Window owner,
        GroupMediaCompressPickerRequest request)
    {
        using var dlg = new GroupCompressModeDialog(request);
        var result = dlg.ShowDialog(owner);
        return result == DialogResult.OK ? dlg._result : null;
    }

    private void AcceptSelected()
    {
        foreach (var radio in _radios)
        {
            if (radio.Checked && radio.Tag is GroupMediaCompressMode mode)
            {
                _result = mode;
                DialogResult = DialogResult.OK;
                Close();
                return;
            }
        }

        if (_modes.Length > 0)
        {
            _result = _modes[0];
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
