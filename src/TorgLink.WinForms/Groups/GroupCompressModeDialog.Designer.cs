#nullable enable
namespace TorgLink.WinForms;

partial class GroupCompressModeDialog
{
    private System.ComponentModel.IContainer? components;
    private System.Windows.Forms.Label _header = null!;
    private System.Windows.Forms.Panel _listPanel = null!;
    private System.Windows.Forms.FlowLayoutPanel _buttons = null!;
    private System.Windows.Forms.Button _cancel = null!;
    private System.Windows.Forms.Button _send = null!;
    private System.Windows.Forms.Button _confirm = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            components?.Dispose();
        base.Dispose(disposing);
    }

    /// <summary>
    /// Required method for Designer support - do not modify
    /// the contents of this method with the code editor.
    /// </summary>
    private void InitializeComponent()
    {
        this._header = new System.Windows.Forms.Label();
        this._listPanel = new System.Windows.Forms.Panel();
        this._buttons = new System.Windows.Forms.FlowLayoutPanel();
        this._cancel = new System.Windows.Forms.Button();
        this._send = new System.Windows.Forms.Button();
        this._confirm = new System.Windows.Forms.Button();
        this._buttons.SuspendLayout();
        this.SuspendLayout();
        // 
        // _header
        // 
        this._header.Dock = System.Windows.Forms.DockStyle.Top;
        this._header.Location = new System.Drawing.Point(0, 0);
        this._header.Name = "_header";
        this._header.Padding = new System.Windows.Forms.Padding(12, 8, 12, 4);
        this._header.Size = new System.Drawing.Size(480, 48);
        this._header.TabIndex = 0;
        // 
        // _listPanel
        // 
        this._listPanel.AutoScroll = true;
        this._listPanel.Dock = System.Windows.Forms.DockStyle.Fill;
        this._listPanel.Location = new System.Drawing.Point(0, 48);
        this._listPanel.Name = "_listPanel";
        this._listPanel.Padding = new System.Windows.Forms.Padding(12, 4, 12, 4);
        this._listPanel.Size = new System.Drawing.Size(480, 264);
        this._listPanel.TabIndex = 1;
        // 
        // _buttons
        // 
        this._buttons.Controls.Add(this._cancel);
        this._buttons.Controls.Add(this._send);
        this._buttons.Controls.Add(this._confirm);
        this._buttons.Dock = System.Windows.Forms.DockStyle.Bottom;
        this._buttons.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
        this._buttons.Location = new System.Drawing.Point(0, 312);
        this._buttons.Name = "_buttons";
        this._buttons.Padding = new System.Windows.Forms.Padding(8);
        this._buttons.Size = new System.Drawing.Size(480, 48);
        this._buttons.TabIndex = 2;
        this._buttons.WrapContents = false;
        // 
        // _cancel
        // 
        this._cancel.AutoSize = true;
        this._cancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
        this._cancel.Name = "_cancel";
        this._cancel.TabIndex = 0;
        this._cancel.Text = "Отмена";
        this._cancel.UseVisualStyleBackColor = true;
        // 
        // _send
        // 
        this._send.AutoSize = true;
        this._send.Name = "_send";
        this._send.TabIndex = 1;
        this._send.Text = "Отправить";
        this._send.UseVisualStyleBackColor = true;
        // 
        // _confirm
        // 
        this._confirm.AutoSize = true;
        this._confirm.Name = "_confirm";
        this._confirm.TabIndex = 2;
        this._confirm.Text = "Подтвердить";
        this._confirm.UseVisualStyleBackColor = true;
        // 
        // GroupCompressModeDialog
        // 
        this.AcceptButton = this._send;
        this.CancelButton = this._cancel;
        this.ClientSize = new System.Drawing.Size(480, 360);
        this.Controls.Add(this._listPanel);
        this.Controls.Add(this._buttons);
        this.Controls.Add(this._header);
        this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.Name = "GroupCompressModeDialog";
        this.ShowInTaskbar = false;
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        this.Text = "Сжатие";
        this._buttons.ResumeLayout(false);
        this._buttons.PerformLayout();
        this.ResumeLayout(false);
    }
}
