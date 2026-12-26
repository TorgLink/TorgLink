#nullable enable
namespace TorgLink.WinForms;

partial class PasswordPromptForm
{
    private System.ComponentModel.IContainer? components;
    private System.Windows.Forms.TableLayoutPanel _layout = null!;
    private System.Windows.Forms.Label _messageLabel = null!;
    private System.Windows.Forms.Label _captionLabel = null!;
    private System.Windows.Forms.TextBox _password = null!;
    private System.Windows.Forms.Label _confirmLabel = null!;
    private System.Windows.Forms.TextBox _confirm = null!;
    private System.Windows.Forms.Label _error = null!;
    private System.Windows.Forms.FlowLayoutPanel _buttons = null!;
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
        this._layout = new System.Windows.Forms.TableLayoutPanel();
        this._messageLabel = new System.Windows.Forms.Label();
        this._captionLabel = new System.Windows.Forms.Label();
        this._password = new System.Windows.Forms.TextBox();
        this._confirmLabel = new System.Windows.Forms.Label();
        this._confirm = new System.Windows.Forms.TextBox();
        this._error = new System.Windows.Forms.Label();
        this._buttons = new System.Windows.Forms.FlowLayoutPanel();
        this._ok = new System.Windows.Forms.Button();
        this._cancel = new System.Windows.Forms.Button();
        this._layout.SuspendLayout();
        this._buttons.SuspendLayout();
        this.SuspendLayout();
        // 
        // _layout
        // 
        this._layout.AutoSize = true;
        this._layout.ColumnCount = 1;
        this._layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
        this._layout.Controls.Add(this._messageLabel, 0, 0);
        this._layout.Controls.Add(this._captionLabel, 0, 1);
        this._layout.Controls.Add(this._password, 0, 2);
        this._layout.Controls.Add(this._confirmLabel, 0, 3);
        this._layout.Controls.Add(this._confirm, 0, 4);
        this._layout.Controls.Add(this._error, 0, 5);
        this._layout.Controls.Add(this._buttons, 0, 6);
        this._layout.Dock = System.Windows.Forms.DockStyle.Fill;
        this._layout.Name = "_layout";
        this._layout.RowCount = 7;
        this._layout.TabIndex = 0;
        // 
        // _messageLabel
        // 
        this._messageLabel.AutoSize = true;
        this._messageLabel.Location = new System.Drawing.Point(0, 0);
        this._messageLabel.Margin = new System.Windows.Forms.Padding(0, 0, 0, 8);
        this._messageLabel.MaximumSize = new System.Drawing.Size(420, 0);
        this._messageLabel.Name = "_messageLabel";
        this._messageLabel.TabIndex = 0;
        // 
        // _captionLabel
        // 
        this._captionLabel.AutoSize = true;
        this._captionLabel.Location = new System.Drawing.Point(0, 23);
        this._captionLabel.Name = "_captionLabel";
        this._captionLabel.TabIndex = 1;
        // 
        // _password
        // 
        this._password.Location = new System.Drawing.Point(0, 43);
        this._password.Margin = new System.Windows.Forms.Padding(0, 3, 0, 3);
        this._password.Name = "_password";
        this._password.Size = new System.Drawing.Size(320, 23);
        this._password.TabIndex = 2;
        this._password.UseSystemPasswordChar = true;
        // 
        // _confirmLabel
        // 
        this._confirmLabel.AutoSize = true;
        this._confirmLabel.Location = new System.Drawing.Point(0, 69);
        this._confirmLabel.Name = "_confirmLabel";
        this._confirmLabel.TabIndex = 3;
        this._confirmLabel.Visible = false;
        // 
        // _confirm
        // 
        this._confirm.Location = new System.Drawing.Point(0, 89);
        this._confirm.Margin = new System.Windows.Forms.Padding(0, 3, 0, 3);
        this._confirm.Name = "_confirm";
        this._confirm.Size = new System.Drawing.Size(320, 23);
        this._confirm.TabIndex = 4;
        this._confirm.UseSystemPasswordChar = true;
        this._confirm.Visible = false;
        // 
        // _error
        // 
        this._error.AutoSize = true;
        this._error.ForeColor = System.Drawing.Color.Firebrick;
        this._error.Location = new System.Drawing.Point(0, 118);
        this._error.MaximumSize = new System.Drawing.Size(420, 0);
        this._error.Name = "_error";
        this._error.TabIndex = 5;
        this._error.Visible = false;
        // 
        // _buttons
        // 
        this._buttons.AutoSize = true;
        this._buttons.Controls.Add(this._ok);
        this._buttons.Controls.Add(this._cancel);
        this._buttons.Location = new System.Drawing.Point(0, 138);
        this._buttons.Margin = new System.Windows.Forms.Padding(0, 8, 0, 0);
        this._buttons.Name = "_buttons";
        this._buttons.TabIndex = 6;
        this._buttons.WrapContents = false;
        // 
        // _ok
        // 
        this._ok.AutoSize = true;
        this._ok.Name = "_ok";
        this._ok.TabIndex = 0;
        this._ok.Text = "OK";
        this._ok.UseVisualStyleBackColor = true;
        // 
        // _cancel
        // 
        this._cancel.AutoSize = true;
        this._cancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
        this._cancel.Name = "_cancel";
        this._cancel.TabIndex = 1;
        this._cancel.Text = "Отмена";
        this._cancel.UseVisualStyleBackColor = true;
        // 
        // PasswordPromptForm
        // 
        this.AcceptButton = this._ok;
        this.AutoSize = true;
        this.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
        this.CancelButton = this._cancel;
        this.ClientSize = new System.Drawing.Size(360, 220);
        this.Controls.Add(this._layout);
        this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.Name = "PasswordPromptForm";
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
