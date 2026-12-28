#nullable enable
namespace TorgLink.WinForms;

partial class JoinGroupForm
{
    private System.ComponentModel.IContainer? components;
    private System.Windows.Forms.FlowLayoutPanel _bottom = null!;
    private System.Windows.Forms.Button _ok = null!;
    private System.Windows.Forms.Button _cancel = null!;
    private System.Windows.Forms.Panel _panel = null!;
    private System.Windows.Forms.Label _label = null!;
    private System.Windows.Forms.TextBox _id = null!;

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
        this._bottom = new System.Windows.Forms.FlowLayoutPanel();
        this._ok = new System.Windows.Forms.Button();
        this._cancel = new System.Windows.Forms.Button();
        this._panel = new System.Windows.Forms.Panel();
        this._label = new System.Windows.Forms.Label();
        this._id = new System.Windows.Forms.TextBox();
        this._bottom.SuspendLayout();
        this._panel.SuspendLayout();
        this.SuspendLayout();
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
        this._ok.Text = "Подать заявку";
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
        // _panel
        // 
        this._panel.Controls.Add(this._id);
        this._panel.Controls.Add(this._label);
        this._panel.Dock = System.Windows.Forms.DockStyle.Fill;
        this._panel.Location = new System.Drawing.Point(0, 0);
        this._panel.Name = "_panel";
        this._panel.Padding = new System.Windows.Forms.Padding(8);
        this._panel.Size = new System.Drawing.Size(420, 112);
        this._panel.TabIndex = 0;
        // 
        // _label
        // 
        this._label.AutoSize = true;
        this._label.Dock = System.Windows.Forms.DockStyle.Top;
        this._label.Location = new System.Drawing.Point(8, 8);
        this._label.Name = "_label";
        this._label.Size = new System.Drawing.Size(104, 15);
        this._label.TabIndex = 0;
        this._label.Text = "Код приглашения";
        // 
        // _id
        // 
        this._id.Dock = System.Windows.Forms.DockStyle.Top;
        this._id.Location = new System.Drawing.Point(8, 23);
        this._id.Name = "_id";
        this._id.Size = new System.Drawing.Size(404, 23);
        this._id.TabIndex = 1;
        // 
        // JoinGroupForm
        // 
        this.AcceptButton = this._ok;
        this.CancelButton = this._cancel;
        this.ClientSize = new System.Drawing.Size(420, 160);
        this.Controls.Add(this._panel);
        this.Controls.Add(this._bottom);
        this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.Name = "JoinGroupForm";
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        this.Text = "Вступить в группу";
        this._bottom.ResumeLayout(false);
        this._bottom.PerformLayout();
        this._panel.ResumeLayout(false);
        this._panel.PerformLayout();
        this.ResumeLayout(false);
    }
}
