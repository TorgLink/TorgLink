#nullable enable
using TorgLink.Localization;
using TorgLink.WinForms.Localization;

namespace TorgLink.WinForms;

partial class LanguageSelectForm
{
    private System.ComponentModel.IContainer? components;
    private System.Windows.Forms.TableLayoutPanel _root = null!;
    private System.Windows.Forms.PictureBox? _logo;
    private System.Windows.Forms.Label _brand = null!;
    private System.Windows.Forms.Label _title = null!;
    private LanguageTilesPanel _tiles = null!;
    private System.Windows.Forms.Label _warning = null!;
    private System.Windows.Forms.Button _continue = null!;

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
        this._root = new System.Windows.Forms.TableLayoutPanel();
        this._logo = Branding.CreateLogoPicture(64);
        this._brand = new System.Windows.Forms.Label();
        this._title = new System.Windows.Forms.Label();
        this._tiles = new LanguageTilesPanel();
        this._warning = new System.Windows.Forms.Label();
        this._continue = new System.Windows.Forms.Button();
        this._root.SuspendLayout();
        this.SuspendLayout();
        // 
        // _root
        // 
        this._root.AutoSize = true;
        this._root.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
        this._root.ColumnCount = 1;
        this._root.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
        if (this._logo != null)
        {
            this._logo.Anchor = System.Windows.Forms.AnchorStyles.None;
            this._logo.Margin = new System.Windows.Forms.Padding(0);
            this._logo.Name = "_logo";
            this._root.Controls.Add(this._logo, 0, 0);
        }
        this._root.Controls.Add(this._brand, 0, 1);
        this._root.Controls.Add(this._title, 0, 2);
        this._root.Controls.Add(this._tiles, 0, 3);
        this._root.Controls.Add(this._warning, 0, 4);
        this._root.Controls.Add(this._continue, 0, 5);
        this._root.Dock = System.Windows.Forms.DockStyle.Fill;
        this._root.Name = "_root";
        this._root.RowCount = 6;
        this._root.RowStyles.Add(new System.Windows.Forms.RowStyle());
        this._root.RowStyles.Add(new System.Windows.Forms.RowStyle());
        this._root.RowStyles.Add(new System.Windows.Forms.RowStyle());
        this._root.RowStyles.Add(new System.Windows.Forms.RowStyle());
        this._root.RowStyles.Add(new System.Windows.Forms.RowStyle());
        this._root.RowStyles.Add(new System.Windows.Forms.RowStyle());
        this._root.TabIndex = 0;
        // 
        // _brand
        // 
        this._brand.Anchor = System.Windows.Forms.AnchorStyles.None;
        this._brand.AutoSize = true;
        this._brand.Font = new System.Drawing.Font("Segoe UI", 18F, System.Drawing.FontStyle.Bold);
        this._brand.Margin = new System.Windows.Forms.Padding(0, 8, 0, 4);
        this._brand.Name = "_brand";
        this._brand.TabIndex = 1;
        this._brand.Text = "TorgLink";
        // 
        // _title
        // 
        this._title.Anchor = System.Windows.Forms.AnchorStyles.None;
        this._title.AutoSize = true;
        this._title.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold);
        this._title.Margin = new System.Windows.Forms.Padding(0, 8, 0, 12);
        this._title.Name = "_title";
        this._title.TabIndex = 2;
        this._title.Text = "Выберите язык";
        // 
        // _tiles
        // 
        this._tiles.Anchor = System.Windows.Forms.AnchorStyles.None;
        this._tiles.Location = new System.Drawing.Point(0, 0);
        this._tiles.MaximumSize = new System.Drawing.Size(384, 188);
        this._tiles.MinimumSize = new System.Drawing.Size(384, 188);
        this._tiles.Name = "_tiles";
        this._tiles.Size = new System.Drawing.Size(384, 188);
        this._tiles.TabIndex = 3;
        // 
        // _warning
        // 
        this._warning.Anchor = System.Windows.Forms.AnchorStyles.None;
        this._warning.AutoSize = true;
        this._warning.ForeColor = System.Drawing.Color.DarkOrange;
        this._warning.Margin = new System.Windows.Forms.Padding(0, 8, 0, 8);
        this._warning.MaximumSize = new System.Drawing.Size(360, 0);
        this._warning.Name = "_warning";
        this._warning.TabIndex = 4;
        this._warning.Visible = false;
        // 
        // _continue
        // 
        this._continue.Anchor = System.Windows.Forms.AnchorStyles.None;
        this._continue.AutoSize = true;
        this._continue.Margin = new System.Windows.Forms.Padding(0, 8, 0, 0);
        this._continue.Name = "_continue";
        this._continue.TabIndex = 5;
        this._continue.Text = "Продолжить";
        this._continue.UseVisualStyleBackColor = true;
        // 
        // LanguageSelectForm
        // 
        this.AcceptButton = this._continue;
        this.AutoSize = true;
        this.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
        this.ClientSize = new System.Drawing.Size(432, 390);
        this.Controls.Add(this._root);
        this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.Name = "LanguageSelectForm";
        this.Padding = new System.Windows.Forms.Padding(24);
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
        this.Text = "Выбор языка";
        this._root.ResumeLayout(false);
        this._root.PerformLayout();
        this.ResumeLayout(false);
        this.PerformLayout();
    }
}
