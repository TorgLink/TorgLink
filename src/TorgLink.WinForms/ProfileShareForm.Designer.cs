#nullable enable
namespace TorgLink.WinForms;

partial class ProfileShareForm
{
    private System.ComponentModel.IContainer? components;
    private System.Windows.Forms.TableLayoutPanel _layout = null!;
    private System.Windows.Forms.Label _warn = null!;
    private System.Windows.Forms.Label _fileLabel = null!;
    private System.Windows.Forms.FlowLayoutPanel _buttons = null!;
    private System.Windows.Forms.Button _email = null!;
    private System.Windows.Forms.Button _copy = null!;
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
        this._warn = new System.Windows.Forms.Label();
        this._fileLabel = new System.Windows.Forms.Label();
        this._buttons = new System.Windows.Forms.FlowLayoutPanel();
        this._email = new System.Windows.Forms.Button();
        this._copy = new System.Windows.Forms.Button();
        this._close = new System.Windows.Forms.Button();
        this._layout.SuspendLayout();
        this._buttons.SuspendLayout();
        this.SuspendLayout();
        // 
        // _layout
        // 
        this._layout.AutoSize = true;
        this._layout.ColumnCount = 1;
        this._layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
        this._layout.Controls.Add(this._warn, 0, 0);
        this._layout.Controls.Add(this._fileLabel, 0, 1);
        this._layout.Controls.Add(this._buttons, 0, 2);
        this._layout.Dock = System.Windows.Forms.DockStyle.Fill;
        this._layout.Name = "_layout";
        this._layout.RowCount = 3;
        this._layout.TabIndex = 0;
        // 
        // _warn
        // 
        this._warn.AutoSize = true;
        this._warn.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
        this._warn.ForeColor = System.Drawing.Color.Firebrick;
        this._warn.Location = new System.Drawing.Point(0, 0);
        this._warn.Margin = new System.Windows.Forms.Padding(0, 0, 0, 10);
        this._warn.MaximumSize = new System.Drawing.Size(420, 0);
        this._warn.Name = "_warn";
        this._warn.TabIndex = 0;
        // 
        // _fileLabel
        // 
        this._fileLabel.AutoSize = true;
        this._fileLabel.Location = new System.Drawing.Point(0, 25);
        this._fileLabel.Margin = new System.Windows.Forms.Padding(0, 0, 0, 12);
        this._fileLabel.MaximumSize = new System.Drawing.Size(420, 0);
        this._fileLabel.Name = "_fileLabel";
        this._fileLabel.TabIndex = 1;
        // 
        // _buttons
        // 
        this._buttons.AutoSize = true;
        this._buttons.Controls.Add(this._email);
        this._buttons.Controls.Add(this._copy);
        this._buttons.Controls.Add(this._close);
        this._buttons.Location = new System.Drawing.Point(0, 52);
        this._buttons.Margin = new System.Windows.Forms.Padding(0, 4, 0, 0);
        this._buttons.Name = "_buttons";
        this._buttons.TabIndex = 2;
        this._buttons.WrapContents = true;
        // 
        // _email
        // 
        this._email.AutoSize = true;
        this._email.Name = "_email";
        this._email.TabIndex = 0;
        this._email.Text = "Отправить по почте";
        this._email.UseVisualStyleBackColor = true;
        // 
        // _copy
        // 
        this._copy.AutoSize = true;
        this._copy.Name = "_copy";
        this._copy.TabIndex = 1;
        this._copy.Text = "Копировать путь";
        this._copy.UseVisualStyleBackColor = true;
        // 
        // _close
        // 
        this._close.AutoSize = true;
        this._close.DialogResult = System.Windows.Forms.DialogResult.OK;
        this._close.Name = "_close";
        this._close.TabIndex = 2;
        this._close.Text = "Закрыть";
        this._close.UseVisualStyleBackColor = true;
        // 
        // ProfileShareForm
        // 
        this.AcceptButton = this._close;
        this.AutoSize = true;
        this.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
        this.CancelButton = this._close;
        this.ClientSize = new System.Drawing.Size(460, 120);
        this.Controls.Add(this._layout);
        this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.Name = "ProfileShareForm";
        this.Padding = new System.Windows.Forms.Padding(16);
        this.ShowInTaskbar = false;
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        this._layout.ResumeLayout(false);
        this._layout.PerformLayout();
        this._buttons.ResumeLayout(false);
        this._buttons.PerformLayout();
        this.ResumeLayout(false);
        this.PerformLayout();
    }
}
