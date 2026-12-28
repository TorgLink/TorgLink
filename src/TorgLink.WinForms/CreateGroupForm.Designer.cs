#nullable enable
namespace TorgLink.WinForms;

partial class CreateGroupForm
{
    private System.ComponentModel.IContainer? components;
    private System.Windows.Forms.FlowLayoutPanel _bottom = null!;
    private System.Windows.Forms.Button _ok = null!;
    private System.Windows.Forms.Button _cancel = null!;
    private System.Windows.Forms.Panel _namePanel = null!;
    private System.Windows.Forms.Label _nameLabel = null!;
    private System.Windows.Forms.TextBox _name = null!;
    private System.Windows.Forms.Panel _descPanel = null!;
    private System.Windows.Forms.Label _descLabel = null!;
    private System.Windows.Forms.TextBox _desc = null!;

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
        this._namePanel = new System.Windows.Forms.Panel();
        this._nameLabel = new System.Windows.Forms.Label();
        this._name = new System.Windows.Forms.TextBox();
        this._descPanel = new System.Windows.Forms.Panel();
        this._descLabel = new System.Windows.Forms.Label();
        this._desc = new System.Windows.Forms.TextBox();
        this._bottom.SuspendLayout();
        this._namePanel.SuspendLayout();
        this._descPanel.SuspendLayout();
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
        this._bottom.TabIndex = 2;
        // 
        // _ok
        // 
        this._ok.AutoSize = true;
        this._ok.DialogResult = System.Windows.Forms.DialogResult.None;
        this._ok.Name = "_ok";
        this._ok.TabIndex = 1;
        this._ok.Text = "Создать";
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
        // _namePanel
        // 
        this._namePanel.Controls.Add(this._name);
        this._namePanel.Controls.Add(this._nameLabel);
        this._namePanel.Dock = System.Windows.Forms.DockStyle.Top;
        this._namePanel.Location = new System.Drawing.Point(0, 0);
        this._namePanel.Name = "_namePanel";
        this._namePanel.Padding = new System.Windows.Forms.Padding(8);
        this._namePanel.Size = new System.Drawing.Size(420, 56);
        this._namePanel.TabIndex = 0;
        // 
        // _nameLabel
        // 
        this._nameLabel.AutoSize = true;
        this._nameLabel.Dock = System.Windows.Forms.DockStyle.Top;
        this._nameLabel.Location = new System.Drawing.Point(8, 8);
        this._nameLabel.Name = "_nameLabel";
        this._nameLabel.Size = new System.Drawing.Size(65, 15);
        this._nameLabel.TabIndex = 0;
        this._nameLabel.Text = "Название";
        // 
        // _name
        // 
        this._name.Dock = System.Windows.Forms.DockStyle.Top;
        this._name.Location = new System.Drawing.Point(8, 23);
        this._name.Name = "_name";
        this._name.Size = new System.Drawing.Size(404, 23);
        this._name.TabIndex = 1;
        // 
        // _descPanel
        // 
        this._descPanel.Controls.Add(this._desc);
        this._descPanel.Controls.Add(this._descLabel);
        this._descPanel.Dock = System.Windows.Forms.DockStyle.Fill;
        this._descPanel.Location = new System.Drawing.Point(0, 56);
        this._descPanel.Name = "_descPanel";
        this._descPanel.Padding = new System.Windows.Forms.Padding(8);
        this._descPanel.Size = new System.Drawing.Size(420, 185);
        this._descPanel.TabIndex = 1;
        // 
        // _descLabel
        // 
        this._descLabel.AutoSize = true;
        this._descLabel.Dock = System.Windows.Forms.DockStyle.Top;
        this._descLabel.Location = new System.Drawing.Point(8, 8);
        this._descLabel.Name = "_descLabel";
        this._descLabel.Size = new System.Drawing.Size(62, 15);
        this._descLabel.TabIndex = 0;
        this._descLabel.Text = "Описание";
        // 
        // _desc
        // 
        this._desc.Dock = System.Windows.Forms.DockStyle.Fill;
        this._desc.Location = new System.Drawing.Point(8, 23);
        this._desc.Multiline = true;
        this._desc.Name = "_desc";
        this._desc.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
        this._desc.Size = new System.Drawing.Size(404, 154);
        this._desc.TabIndex = 1;
        // 
        // CreateGroupForm
        // 
        this.AcceptButton = this._ok;
        this.AutoSize = false;
        this.CancelButton = this._cancel;
        this.ClientSize = new System.Drawing.Size(420, 280);
        this.Controls.Add(this._descPanel);
        this.Controls.Add(this._namePanel);
        this.Controls.Add(this._bottom);
        this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.Name = "CreateGroupForm";
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        this.Text = "Создать группу";
        this._bottom.ResumeLayout(false);
        this._bottom.PerformLayout();
        this._namePanel.ResumeLayout(false);
        this._namePanel.PerformLayout();
        this._descPanel.ResumeLayout(false);
        this._descPanel.PerformLayout();
        this.ResumeLayout(false);
        this.PerformLayout();
    }
}
