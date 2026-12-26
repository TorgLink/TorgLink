#nullable enable
using TorgLink.Localization;

namespace TorgLink.WinForms.Localization;

partial class LanguageTilesPanel
{
    private System.ComponentModel.IContainer? components;
    private System.Windows.Forms.Panel _tileRu = null!;
    private System.Windows.Forms.PictureBox _flagRu = null!;
    private System.Windows.Forms.Label _labelRu = null!;
    private System.Windows.Forms.Panel _tileEn = null!;
    private System.Windows.Forms.PictureBox _flagEn = null!;
    private System.Windows.Forms.Label _labelEn = null!;
    private System.Windows.Forms.Panel _tileEs = null!;
    private System.Windows.Forms.PictureBox _flagEs = null!;
    private System.Windows.Forms.Label _labelEs = null!;
    private System.Windows.Forms.Panel _tileDe = null!;
    private System.Windows.Forms.PictureBox _flagDe = null!;
    private System.Windows.Forms.Label _labelDe = null!;
    private System.Windows.Forms.Panel _tileFr = null!;
    private System.Windows.Forms.PictureBox _flagFr = null!;
    private System.Windows.Forms.Label _labelFr = null!;
    private System.Windows.Forms.Panel _tileZh = null!;
    private System.Windows.Forms.PictureBox _flagZh = null!;
    private System.Windows.Forms.Label _labelZh = null!;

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
        this._tileRu = new System.Windows.Forms.Panel();
        this._flagRu = new System.Windows.Forms.PictureBox();
        this._labelRu = new System.Windows.Forms.Label();
        this._tileEn = new System.Windows.Forms.Panel();
        this._flagEn = new System.Windows.Forms.PictureBox();
        this._labelEn = new System.Windows.Forms.Label();
        this._tileEs = new System.Windows.Forms.Panel();
        this._flagEs = new System.Windows.Forms.PictureBox();
        this._labelEs = new System.Windows.Forms.Label();
        this._tileDe = new System.Windows.Forms.Panel();
        this._flagDe = new System.Windows.Forms.PictureBox();
        this._labelDe = new System.Windows.Forms.Label();
        this._tileFr = new System.Windows.Forms.Panel();
        this._flagFr = new System.Windows.Forms.PictureBox();
        this._labelFr = new System.Windows.Forms.Label();
        this._tileZh = new System.Windows.Forms.Panel();
        this._flagZh = new System.Windows.Forms.PictureBox();
        this._labelZh = new System.Windows.Forms.Label();
        this._tileRu.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)(this._flagRu)).BeginInit();
        this._tileEn.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)(this._flagEn)).BeginInit();
        this._tileEs.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)(this._flagEs)).BeginInit();
        this._tileDe.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)(this._flagDe)).BeginInit();
        this._tileFr.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)(this._flagFr)).BeginInit();
        this._tileZh.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)(this._flagZh)).BeginInit();
        this.SuspendLayout();
        // 
        // _tileRu
        // 
        this._tileRu.BackColor = System.Drawing.Color.FromArgb(220, 235, 255);
        this._tileRu.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
        this._tileRu.Controls.Add(this._flagRu);
        this._tileRu.Controls.Add(this._labelRu);
        this._tileRu.Cursor = System.Windows.Forms.Cursors.Hand;
        this._tileRu.Location = new System.Drawing.Point(0, 0);
        this._tileRu.Name = "_tileRu";
        this._tileRu.Padding = new System.Windows.Forms.Padding(2);
        this._tileRu.Size = new System.Drawing.Size(120, 88);
        this._tileRu.TabIndex = 0;
        this._tileRu.Tag = AppLanguage.Russian;
        this._tileRu.Click += new System.EventHandler(this.OnTileClick);
        // 
        // _flagRu
        // 
        this._flagRu.Image = FlagImages.Load(AppLanguage.Russian);
        this._flagRu.Location = new System.Drawing.Point(33, 10);
        this._flagRu.Name = "_flagRu";
        this._flagRu.Size = new System.Drawing.Size(54, 36);
        this._flagRu.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
        this._flagRu.TabIndex = 0;
        this._flagRu.TabStop = false;
        this._flagRu.Tag = AppLanguage.Russian;
        this._flagRu.Click += new System.EventHandler(this.OnTileClick);
        // 
        // _labelRu
        // 
        this._labelRu.Location = new System.Drawing.Point(5, 52);
        this._labelRu.Name = "_labelRu";
        this._labelRu.Size = new System.Drawing.Size(110, 28);
        this._labelRu.TabIndex = 1;
        this._labelRu.Tag = AppLanguage.Russian;
        this._labelRu.Text = "Русский";
        this._labelRu.TextAlign = System.Drawing.ContentAlignment.TopCenter;
        this._labelRu.Click += new System.EventHandler(this.OnTileClick);
        // 
        // _tileEn
        // 
        this._tileEn.Controls.Add(this._flagEn);
        this._tileEn.Controls.Add(this._labelEn);
        this._tileEn.Cursor = System.Windows.Forms.Cursors.Hand;
        this._tileEn.Location = new System.Drawing.Point(132, 0);
        this._tileEn.Name = "_tileEn";
        this._tileEn.Size = new System.Drawing.Size(120, 88);
        this._tileEn.TabIndex = 1;
        this._tileEn.Tag = AppLanguage.English;
        this._tileEn.Click += new System.EventHandler(this.OnTileClick);
        // 
        // _flagEn
        // 
        this._flagEn.Image = FlagImages.Load(AppLanguage.English);
        this._flagEn.Location = new System.Drawing.Point(33, 10);
        this._flagEn.Name = "_flagEn";
        this._flagEn.Size = new System.Drawing.Size(54, 36);
        this._flagEn.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
        this._flagEn.TabIndex = 0;
        this._flagEn.TabStop = false;
        this._flagEn.Tag = AppLanguage.English;
        this._flagEn.Click += new System.EventHandler(this.OnTileClick);
        // 
        // _labelEn
        // 
        this._labelEn.Location = new System.Drawing.Point(5, 52);
        this._labelEn.Name = "_labelEn";
        this._labelEn.Size = new System.Drawing.Size(110, 28);
        this._labelEn.TabIndex = 1;
        this._labelEn.Tag = AppLanguage.English;
        this._labelEn.Text = "English";
        this._labelEn.TextAlign = System.Drawing.ContentAlignment.TopCenter;
        this._labelEn.Click += new System.EventHandler(this.OnTileClick);
        // 
        // _tileEs
        // 
        this._tileEs.Controls.Add(this._flagEs);
        this._tileEs.Controls.Add(this._labelEs);
        this._tileEs.Cursor = System.Windows.Forms.Cursors.Hand;
        this._tileEs.Location = new System.Drawing.Point(264, 0);
        this._tileEs.Name = "_tileEs";
        this._tileEs.Size = new System.Drawing.Size(120, 88);
        this._tileEs.TabIndex = 2;
        this._tileEs.Tag = AppLanguage.Spanish;
        this._tileEs.Click += new System.EventHandler(this.OnTileClick);
        // 
        // _flagEs
        // 
        this._flagEs.Image = FlagImages.Load(AppLanguage.Spanish);
        this._flagEs.Location = new System.Drawing.Point(33, 10);
        this._flagEs.Name = "_flagEs";
        this._flagEs.Size = new System.Drawing.Size(54, 36);
        this._flagEs.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
        this._flagEs.TabIndex = 0;
        this._flagEs.TabStop = false;
        this._flagEs.Tag = AppLanguage.Spanish;
        this._flagEs.Click += new System.EventHandler(this.OnTileClick);
        // 
        // _labelEs
        // 
        this._labelEs.Location = new System.Drawing.Point(5, 52);
        this._labelEs.Name = "_labelEs";
        this._labelEs.Size = new System.Drawing.Size(110, 28);
        this._labelEs.TabIndex = 1;
        this._labelEs.Tag = AppLanguage.Spanish;
        this._labelEs.Text = "Español";
        this._labelEs.TextAlign = System.Drawing.ContentAlignment.TopCenter;
        this._labelEs.Click += new System.EventHandler(this.OnTileClick);
        // 
        // _tileDe
        // 
        this._tileDe.Controls.Add(this._flagDe);
        this._tileDe.Controls.Add(this._labelDe);
        this._tileDe.Cursor = System.Windows.Forms.Cursors.Hand;
        this._tileDe.Location = new System.Drawing.Point(0, 100);
        this._tileDe.Name = "_tileDe";
        this._tileDe.Size = new System.Drawing.Size(120, 88);
        this._tileDe.TabIndex = 3;
        this._tileDe.Tag = AppLanguage.German;
        this._tileDe.Click += new System.EventHandler(this.OnTileClick);
        // 
        // _flagDe
        // 
        this._flagDe.Image = FlagImages.Load(AppLanguage.German);
        this._flagDe.Location = new System.Drawing.Point(33, 10);
        this._flagDe.Name = "_flagDe";
        this._flagDe.Size = new System.Drawing.Size(54, 36);
        this._flagDe.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
        this._flagDe.TabIndex = 0;
        this._flagDe.TabStop = false;
        this._flagDe.Tag = AppLanguage.German;
        this._flagDe.Click += new System.EventHandler(this.OnTileClick);
        // 
        // _labelDe
        // 
        this._labelDe.Location = new System.Drawing.Point(5, 52);
        this._labelDe.Name = "_labelDe";
        this._labelDe.Size = new System.Drawing.Size(110, 28);
        this._labelDe.TabIndex = 1;
        this._labelDe.Tag = AppLanguage.German;
        this._labelDe.Text = "Deutsch";
        this._labelDe.TextAlign = System.Drawing.ContentAlignment.TopCenter;
        this._labelDe.Click += new System.EventHandler(this.OnTileClick);
        // 
        // _tileFr
        // 
        this._tileFr.Controls.Add(this._flagFr);
        this._tileFr.Controls.Add(this._labelFr);
        this._tileFr.Cursor = System.Windows.Forms.Cursors.Hand;
        this._tileFr.Location = new System.Drawing.Point(132, 100);
        this._tileFr.Name = "_tileFr";
        this._tileFr.Size = new System.Drawing.Size(120, 88);
        this._tileFr.TabIndex = 4;
        this._tileFr.Tag = AppLanguage.French;
        this._tileFr.Click += new System.EventHandler(this.OnTileClick);
        // 
        // _flagFr
        // 
        this._flagFr.Image = FlagImages.Load(AppLanguage.French);
        this._flagFr.Location = new System.Drawing.Point(33, 10);
        this._flagFr.Name = "_flagFr";
        this._flagFr.Size = new System.Drawing.Size(54, 36);
        this._flagFr.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
        this._flagFr.TabIndex = 0;
        this._flagFr.TabStop = false;
        this._flagFr.Tag = AppLanguage.French;
        this._flagFr.Click += new System.EventHandler(this.OnTileClick);
        // 
        // _labelFr
        // 
        this._labelFr.Location = new System.Drawing.Point(5, 52);
        this._labelFr.Name = "_labelFr";
        this._labelFr.Size = new System.Drawing.Size(110, 28);
        this._labelFr.TabIndex = 1;
        this._labelFr.Tag = AppLanguage.French;
        this._labelFr.Text = "Français";
        this._labelFr.TextAlign = System.Drawing.ContentAlignment.TopCenter;
        this._labelFr.Click += new System.EventHandler(this.OnTileClick);
        // 
        // _tileZh
        // 
        this._tileZh.Controls.Add(this._flagZh);
        this._tileZh.Controls.Add(this._labelZh);
        this._tileZh.Cursor = System.Windows.Forms.Cursors.Hand;
        this._tileZh.Location = new System.Drawing.Point(264, 100);
        this._tileZh.Name = "_tileZh";
        this._tileZh.Size = new System.Drawing.Size(120, 88);
        this._tileZh.TabIndex = 5;
        this._tileZh.Tag = AppLanguage.ChineseSimplified;
        this._tileZh.Click += new System.EventHandler(this.OnTileClick);
        // 
        // _flagZh
        // 
        this._flagZh.Image = FlagImages.Load(AppLanguage.ChineseSimplified);
        this._flagZh.Location = new System.Drawing.Point(33, 10);
        this._flagZh.Name = "_flagZh";
        this._flagZh.Size = new System.Drawing.Size(54, 36);
        this._flagZh.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
        this._flagZh.TabIndex = 0;
        this._flagZh.TabStop = false;
        this._flagZh.Tag = AppLanguage.ChineseSimplified;
        this._flagZh.Click += new System.EventHandler(this.OnTileClick);
        // 
        // _labelZh
        // 
        this._labelZh.Location = new System.Drawing.Point(5, 52);
        this._labelZh.Name = "_labelZh";
        this._labelZh.Size = new System.Drawing.Size(110, 28);
        this._labelZh.TabIndex = 1;
        this._labelZh.Tag = AppLanguage.ChineseSimplified;
        this._labelZh.Text = "中文";
        this._labelZh.TextAlign = System.Drawing.ContentAlignment.TopCenter;
        this._labelZh.Click += new System.EventHandler(this.OnTileClick);
        // 
        // LanguageTilesPanel
        // 
        this.Anchor = System.Windows.Forms.AnchorStyles.None;
        this.Controls.Add(this._tileRu);
        this.Controls.Add(this._tileEn);
        this.Controls.Add(this._tileEs);
        this.Controls.Add(this._tileDe);
        this.Controls.Add(this._tileFr);
        this.Controls.Add(this._tileZh);
        this.MaximumSize = new System.Drawing.Size(384, 188);
        this.MinimumSize = new System.Drawing.Size(384, 188);
        this.Name = "LanguageTilesPanel";
        this.Size = new System.Drawing.Size(384, 188);
        this._tileRu.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)(this._flagRu)).EndInit();
        this._tileEn.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)(this._flagEn)).EndInit();
        this._tileEs.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)(this._flagEs)).EndInit();
        this._tileDe.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)(this._flagDe)).EndInit();
        this._tileFr.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)(this._flagFr)).EndInit();
        this._tileZh.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)(this._flagZh)).EndInit();
        this.ResumeLayout(false);
    }
}
