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
internal sealed class GroupCompressModeDialog : Form
{
    private readonly GroupMediaCompressMode[] _modes;
    private readonly RadioButton[] _radios;
    private GroupMediaCompressMode? _result;

    private GroupCompressModeDialog(GroupMediaCompressPickerRequest request)
    {
        _modes = new GroupMediaCompressMode[request.Modes.Count];
        for (var i = 0; i < request.Modes.Count; i++)
            _modes[i] = request.Modes[i];

        Text = LocalizationUtils.GetStringByKey("chat.compress");
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(480, 360);

        var header = new Label
        {
            AutoSize = false,
            Dock = DockStyle.Top,
            Height = 48,
            Padding = new Padding(12, 8, 12, 4),
            Text = LocalizationUtils.GetStringByKeyWithFormat(
                "groups.attach.compress_offer",
                request.SizeSummary)
        };

        var listPanel = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(12, 4, 12, 4)
        };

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
                Size = new Size(listPanel.ClientSize.Width - 24, 28),
                Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right,
                Text = left + "    " + right,
                Tag = mode
            };
            _radios[i] = radio;
            listPanel.Controls.Add(radio);
            y += 32;
        }

        if (_radios.Length > 0)
            _radios[0].Checked = true;

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 48,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(8),
            WrapContents = false
        };

        var cancel = new Button
        {
            Text = LocalizationUtils.GetStringByKey("cancel"),
            DialogResult = DialogResult.Cancel,
            AutoSize = true
        };
        var send = new Button
        {
            Text = LocalizationUtils.GetStringByKey("chat.send"),
            AutoSize = true
        };
        send.Click += (_, _) => AcceptSelected();
        var confirm = new Button
        {
            Text = LocalizationUtils.GetStringByKey("groups.attach.compress_confirm"),
            AutoSize = true
        };
        confirm.Click += (_, _) => AcceptSelected();

        buttons.Controls.Add(cancel);
        buttons.Controls.Add(send);
        buttons.Controls.Add(confirm);

        CancelButton = cancel;
        AcceptButton = send;

        Controls.Add(listPanel);
        Controls.Add(buttons);
        Controls.Add(header);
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
