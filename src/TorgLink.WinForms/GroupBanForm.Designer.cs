#nullable enable
namespace TorgLink.WinForms;

partial class GroupBanForm
{
    private System.ComponentModel.IContainer? components;
    private System.Windows.Forms.Panel _panel = null!;
    private System.Windows.Forms.Label _targetLabel = null!;
    private System.Windows.Forms.Label _reasonLabel = null!;
    private System.Windows.Forms.ComboBox _reason = null!;
    private System.Windows.Forms.Label _commentLabel = null!;
    private System.Windows.Forms.TextBox _comment = null!;
    private System.Windows.Forms.Label _counter = null!;
    private System.Windows.Forms.FlowLayoutPanel _bottom = null!;
    private System.Windows.Forms.Button _ok = null!;
    private System.Windows.Forms.Button _cancel = null!;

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
        this._panel = new System.Windows.Forms.Panel();
        this._targetLabel = new System.Windows.Forms.Label();
        this._reasonLabel = new System.Windows.Forms.Label();
        this._reason = new System.Windows.Forms.ComboBox();
        this._commentLabel = new System.Windows.Forms.Label();
        this._comment = new System.Windows.Forms.TextBox();
        this._counter = new System.Windows.Forms.Label();
        this._bottom = new System.Windows.Forms.FlowLayoutPanel();
        this._ok = new System.Windows.Forms.Button();
        this._cancel = new System.Windows.Forms.Button();
        this._panel.SuspendLayout();
        this._bottom.SuspendLayout();
        this.SuspendLayout();
        // 
        // _panel
        // 
        this._panel.Controls.Add(this._counter);
        this._panel.Controls.Add(this._comment);
        this._panel.Controls.Add(this._commentLabel);
        this._panel.Controls.Add(this._reason);
        this._panel.Controls.Add(this._reasonLabel);
        this._panel.Controls.Add(this._targetLabel);
        this._panel.Dock = System.Windows.Forms.DockStyle.Fill;
        this._panel.Location = new System.Drawing.Point(0, 0);
        this._panel.Name = "_panel";
        this._panel.Padding = new System.Windows.Forms.Padding(8);
        this._panel.Size = new System.Drawing.Size(440, 212);
        this._panel.TabIndex = 0;
        // 
        // _targetLabel
        // 
        this._targetLabel.AutoSize = true;
        this._targetLabel.Dock = System.Windows.Forms.DockStyle.Top;
        this._targetLabel.Location = new System.Drawing.Point(8, 8);
        this._targetLabel.Name = "_targetLabel";
        this._targetLabel.Size = new System.Drawing.Size(66, 15);
        this._targetLabel.TabIndex = 0;
        this._targetLabel.Text = "Бан: {0}";
        // 
        // _reasonLabel
        // 
        this._reasonLabel.AutoSize = true;
        this._reasonLabel.Dock = System.Windows.Forms.DockStyle.Top;
        this._reasonLabel.Location = new System.Drawing.Point(8, 23);
        this._reasonLabel.Name = "_reasonLabel";
        this._reasonLabel.Size = new System.Drawing.Size(233, 15);
        this._reasonLabel.TabIndex = 1;
        this._reasonLabel.Text = "Выберите причину бана (обязательно).";
        // 
        // _reason
        // 
        this._reason.Dock = System.Windows.Forms.DockStyle.Top;
        this._reason.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        this._reason.Location = new System.Drawing.Point(8, 38);
        this._reason.Name = "_reason";
        this._reason.Size = new System.Drawing.Size(424, 23);
        this._reason.TabIndex = 2;
        // 
        // _commentLabel
        // 
        this._commentLabel.AutoSize = true;
        this._commentLabel.Dock = System.Windows.Forms.DockStyle.Top;
        this._commentLabel.Location = new System.Drawing.Point(8, 61);
        this._commentLabel.Name = "_commentLabel";
        this._commentLabel.Padding = new System.Windows.Forms.Padding(0, 8, 0, 0);
        this._commentLabel.Size = new System.Drawing.Size(191, 23);
        this._commentLabel.TabIndex = 3;
        this._commentLabel.Text = "Комментарий (необязательно)";
        // 
        // _comment
        // 
        this._comment.Dock = System.Windows.Forms.DockStyle.Top;
        this._comment.Location = new System.Drawing.Point(8, 84);
        this._comment.MaxLength = 30;
        this._comment.Name = "_comment";
        this._comment.Size = new System.Drawing.Size(424, 23);
        this._comment.TabIndex = 4;
        // 
        // _counter
        // 
        this._counter.AutoSize = true;
        this._counter.Dock = System.Windows.Forms.DockStyle.Top;
        this._counter.Location = new System.Drawing.Point(8, 107);
        this._counter.Name = "_counter";
        this._counter.Size = new System.Drawing.Size(40, 15);
        this._counter.TabIndex = 5;
        this._counter.Text = "0/30";
        // 
        // _bottom
        // 
        this._bottom.AutoSize = true;
        this._bottom.Controls.Add(this._cancel);
        this._bottom.Controls.Add(this._ok);
        this._bottom.Dock = System.Windows.Forms.DockStyle.Bottom;
        this._bottom.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
        this._bottom.Name = "_bottom";
        this._bottom.Padding = new System.Windows.Forms.Padding(8);
        this._bottom.TabIndex = 1;
        // 
        // _ok
        // 
        this._ok.AutoSize = true;
        this._ok.Name = "_ok";
        this._ok.TabIndex = 1;
        this._ok.Text = "Подтвердить бан";
        this._ok.UseVisualStyleBackColor = true;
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
        // GroupBanForm
        // 
        this.CancelButton = this._cancel;
        this.ClientSize = new System.Drawing.Size(440, 260);
        this.Controls.Add(this._panel);
        this.Controls.Add(this._bottom);
        this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.Name = "GroupBanForm";
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        this.Text = "Забанить участника";
        this._panel.ResumeLayout(false);
        this._panel.PerformLayout();
        this._bottom.ResumeLayout(false);
        this._bottom.PerformLayout();
        this.ResumeLayout(false);
    }
}
