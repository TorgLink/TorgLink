#nullable enable
namespace TorgLink.WinForms;

partial class GroupPendingForm
{
    private System.ComponentModel.IContainer? components;
    private System.Windows.Forms.TableLayoutPanel _layout = null!;
    private System.Windows.Forms.PictureBox _avatar = null!;
    private System.Windows.Forms.Label _body = null!;
    private System.Windows.Forms.Button _close = null!;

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
        this._layout = new System.Windows.Forms.TableLayoutPanel();
        this._avatar = new System.Windows.Forms.PictureBox();
        this._body = new System.Windows.Forms.Label();
        this._close = new System.Windows.Forms.Button();
        this._layout.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)(this._avatar)).BeginInit();
        this.SuspendLayout();
        // 
        // _layout
        // 
        this._layout.ColumnCount = 2;
        this._layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
        this._layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
        this._layout.Controls.Add(this._avatar, 0, 0);
        this._layout.Controls.Add(this._body, 1, 0);
        this._layout.Dock = System.Windows.Forms.DockStyle.Fill;
        this._layout.Location = new System.Drawing.Point(0, 0);
        this._layout.Name = "_layout";
        this._layout.Padding = new System.Windows.Forms.Padding(12);
        this._layout.RowCount = 1;
        this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
        this._layout.Size = new System.Drawing.Size(400, 184);
        this._layout.TabIndex = 0;
        // 
        // _avatar
        // 
        this._avatar.Image = GroupAvatarAssets.CreateDefaultBitmap(64);
        this._avatar.Location = new System.Drawing.Point(12, 12);
        this._avatar.Margin = new System.Windows.Forms.Padding(0, 0, 12, 0);
        this._avatar.Name = "_avatar";
        this._avatar.Size = new System.Drawing.Size(64, 64);
        this._avatar.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
        this._avatar.TabIndex = 0;
        this._avatar.TabStop = false;
        // 
        // _body
        // 
        this._body.Dock = System.Windows.Forms.DockStyle.Fill;
        this._body.Location = new System.Drawing.Point(94, 18);
        this._body.Margin = new System.Windows.Forms.Padding(6, 6, 3, 3);
        this._body.Name = "_body";
        this._body.Size = new System.Drawing.Size(291, 151);
        this._body.TabIndex = 1;
        this._body.Text = "Ожидаем одобрения";
        this._body.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
        // 
        // _close
        // 
        this._close.DialogResult = System.Windows.Forms.DialogResult.OK;
        this._close.Dock = System.Windows.Forms.DockStyle.Bottom;
        this._close.Location = new System.Drawing.Point(0, 184);
        this._close.Name = "_close";
        this._close.Size = new System.Drawing.Size(400, 36);
        this._close.TabIndex = 1;
        this._close.Text = "Закрыть";
        this._close.UseVisualStyleBackColor = true;
        // 
        // GroupPendingForm
        // 
        this.AcceptButton = this._close;
        this.ClientSize = new System.Drawing.Size(400, 220);
        this.Controls.Add(this._layout);
        this.Controls.Add(this._close);
        this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.Name = "GroupPendingForm";
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        this.Text = "Ожидаем одобрения";
        this._layout.ResumeLayout(false);
        this._layout.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)(this._avatar)).EndInit();
        this.ResumeLayout(false);
    }
}
