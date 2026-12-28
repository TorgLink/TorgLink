#nullable enable
namespace TorgLink.WinForms;

partial class InviteMembersForm
{
    private System.ComponentModel.IContainer? components;
    private System.Windows.Forms.CheckedListBox _list = null!;
    private System.Windows.Forms.FlowLayoutPanel _bottom = null!;
    private System.Windows.Forms.Button _send = null!;
    private System.Windows.Forms.Label _hint = null!;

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
        this._list = new System.Windows.Forms.CheckedListBox();
        this._bottom = new System.Windows.Forms.FlowLayoutPanel();
        this._send = new System.Windows.Forms.Button();
        this._hint = new System.Windows.Forms.Label();
        this._bottom.SuspendLayout();
        this.SuspendLayout();
        // 
        // _list
        // 
        this._list.CheckOnClick = true;
        this._list.Dock = System.Windows.Forms.DockStyle.Fill;
        this._list.IntegralHeight = false;
        this._list.Location = new System.Drawing.Point(0, 39);
        this._list.Name = "_list";
        this._list.Size = new System.Drawing.Size(420, 391);
        this._list.TabIndex = 2;
        // 
        // _bottom
        // 
        this._bottom.AutoSize = true;
        this._bottom.Controls.Add(this._send);
        this._bottom.Dock = System.Windows.Forms.DockStyle.Bottom;
        this._bottom.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
        this._bottom.Name = "_bottom";
        this._bottom.Padding = new System.Windows.Forms.Padding(8);
        this._bottom.TabIndex = 1;
        // 
        // _send
        // 
        this._send.AutoSize = true;
        this._send.DialogResult = System.Windows.Forms.DialogResult.None;
        this._send.Name = "_send";
        this._send.TabIndex = 0;
        this._send.Text = "Отправить приглашения";
        this._send.UseVisualStyleBackColor = true;
        // 
        // _hint
        // 
        this._hint.AutoSize = true;
        this._hint.Dock = System.Windows.Forms.DockStyle.Top;
        this._hint.Location = new System.Drawing.Point(0, 0);
        this._hint.Name = "_hint";
        this._hint.Padding = new System.Windows.Forms.Padding(8);
        this._hint.Size = new System.Drawing.Size(420, 39);
        this._hint.TabIndex = 0;
        this._hint.Text = "Выберите известных контактов.";
        // 
        // InviteMembersForm
        // 
        this.ClientSize = new System.Drawing.Size(420, 480);
        this.Controls.Add(this._list);
        this.Controls.Add(this._bottom);
        this.Controls.Add(this._hint);
        this.Name = "InviteMembersForm";
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        this.Text = "Приглашение в группу";
        this._bottom.ResumeLayout(false);
        this._bottom.PerformLayout();
        this.ResumeLayout(false);
        this.PerformLayout();
    }
}
