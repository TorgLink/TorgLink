#nullable enable
namespace TorgLink.WinForms;

partial class GroupAttachmentPolicyForm
{
    private System.ComponentModel.IContainer? components;
    private System.Windows.Forms.TableLayoutPanel _table = null!;
    private System.Windows.Forms.CheckBox _photo = null!;
    private System.Windows.Forms.NumericUpDown _maxPhoto = null!;
    private System.Windows.Forms.Label _kibPhoto = null!;
    private System.Windows.Forms.CheckBox _video = null!;
    private System.Windows.Forms.NumericUpDown _maxVideo = null!;
    private System.Windows.Forms.Label _kibVideo = null!;
    private System.Windows.Forms.CheckBox _voice = null!;
    private System.Windows.Forms.NumericUpDown _maxVoice = null!;
    private System.Windows.Forms.Label _kibVoice = null!;
    private System.Windows.Forms.CheckBox _other = null!;
    private System.Windows.Forms.NumericUpDown _maxOther = null!;
    private System.Windows.Forms.Label _kibOther = null!;
    private System.Windows.Forms.Label _hint = null!;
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
        this._table = new System.Windows.Forms.TableLayoutPanel();
        this._photo = new System.Windows.Forms.CheckBox();
        this._maxPhoto = new System.Windows.Forms.NumericUpDown();
        this._kibPhoto = new System.Windows.Forms.Label();
        this._video = new System.Windows.Forms.CheckBox();
        this._maxVideo = new System.Windows.Forms.NumericUpDown();
        this._kibVideo = new System.Windows.Forms.Label();
        this._voice = new System.Windows.Forms.CheckBox();
        this._maxVoice = new System.Windows.Forms.NumericUpDown();
        this._kibVoice = new System.Windows.Forms.Label();
        this._other = new System.Windows.Forms.CheckBox();
        this._maxOther = new System.Windows.Forms.NumericUpDown();
        this._kibOther = new System.Windows.Forms.Label();
        this._hint = new System.Windows.Forms.Label();
        this._bottom = new System.Windows.Forms.FlowLayoutPanel();
        this._ok = new System.Windows.Forms.Button();
        this._cancel = new System.Windows.Forms.Button();
        this._table.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)(this._maxPhoto)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this._maxVideo)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this._maxVoice)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this._maxOther)).BeginInit();
        this._bottom.SuspendLayout();
        this.SuspendLayout();
        // 
        // _table
        // 
        this._table.ColumnCount = 3;
        this._table.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
        this._table.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
        this._table.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
        this._table.Controls.Add(this._photo, 0, 0);
        this._table.Controls.Add(this._maxPhoto, 1, 0);
        this._table.Controls.Add(this._kibPhoto, 2, 0);
        this._table.Controls.Add(this._video, 0, 1);
        this._table.Controls.Add(this._maxVideo, 1, 1);
        this._table.Controls.Add(this._kibVideo, 2, 1);
        this._table.Controls.Add(this._voice, 0, 2);
        this._table.Controls.Add(this._maxVoice, 1, 2);
        this._table.Controls.Add(this._kibVoice, 2, 2);
        this._table.Controls.Add(this._other, 0, 3);
        this._table.Controls.Add(this._maxOther, 1, 3);
        this._table.Controls.Add(this._kibOther, 2, 3);
        this._table.Dock = System.Windows.Forms.DockStyle.Fill;
        this._table.Location = new System.Drawing.Point(0, 54);
        this._table.Name = "_table";
        this._table.Padding = new System.Windows.Forms.Padding(8);
        this._table.RowCount = 5;
        this._table.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        this._table.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        this._table.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        this._table.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        this._table.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
        this._table.Size = new System.Drawing.Size(420, 198);
        this._table.TabIndex = 2;
        // 
        // _photo
        // 
        this._photo.AutoSize = true;
        this._photo.Location = new System.Drawing.Point(11, 11);
        this._photo.Name = "_photo";
        this._photo.Size = new System.Drawing.Size(51, 19);
        this._photo.TabIndex = 0;
        this._photo.Text = "Фото";
        this._photo.UseVisualStyleBackColor = true;
        // 
        // _maxPhoto
        // 
        this._maxPhoto.Anchor = System.Windows.Forms.AnchorStyles.Left;
        this._maxPhoto.Location = new System.Drawing.Point(263, 11);
        this._maxPhoto.Maximum = new decimal(new int[] { 102400, 0, 0, 0 });
        this._maxPhoto.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
        this._maxPhoto.Name = "_maxPhoto";
        this._maxPhoto.Size = new System.Drawing.Size(80, 23);
        this._maxPhoto.TabIndex = 1;
        this._maxPhoto.Value = new decimal(new int[] { 1, 0, 0, 0 });
        // 
        // _kibPhoto
        // 
        this._kibPhoto.Anchor = System.Windows.Forms.AnchorStyles.Left;
        this._kibPhoto.AutoSize = true;
        this._kibPhoto.Location = new System.Drawing.Point(349, 15);
        this._kibPhoto.Name = "_kibPhoto";
        this._kibPhoto.Size = new System.Drawing.Size(24, 15);
        this._kibPhoto.TabIndex = 2;
        this._kibPhoto.Text = "KiB";
        // 
        // _video
        // 
        this._video.AutoSize = true;
        this._video.Location = new System.Drawing.Point(11, 40);
        this._video.Name = "_video";
        this._video.Size = new System.Drawing.Size(55, 19);
        this._video.TabIndex = 3;
        this._video.Text = "Видео";
        this._video.UseVisualStyleBackColor = true;
        // 
        // _maxVideo
        // 
        this._maxVideo.Anchor = System.Windows.Forms.AnchorStyles.Left;
        this._maxVideo.Location = new System.Drawing.Point(263, 40);
        this._maxVideo.Maximum = new decimal(new int[] { 102400, 0, 0, 0 });
        this._maxVideo.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
        this._maxVideo.Name = "_maxVideo";
        this._maxVideo.Size = new System.Drawing.Size(80, 23);
        this._maxVideo.TabIndex = 4;
        this._maxVideo.Value = new decimal(new int[] { 1, 0, 0, 0 });
        // 
        // _kibVideo
        // 
        this._kibVideo.Anchor = System.Windows.Forms.AnchorStyles.Left;
        this._kibVideo.AutoSize = true;
        this._kibVideo.Location = new System.Drawing.Point(349, 44);
        this._kibVideo.Name = "_kibVideo";
        this._kibVideo.Size = new System.Drawing.Size(24, 15);
        this._kibVideo.TabIndex = 5;
        this._kibVideo.Text = "KiB";
        // 
        // _voice
        // 
        this._voice.AutoSize = true;
        this._voice.Location = new System.Drawing.Point(11, 69);
        this._voice.Name = "_voice";
        this._voice.Size = new System.Drawing.Size(55, 19);
        this._voice.TabIndex = 6;
        this._voice.Text = "Голос";
        this._voice.UseVisualStyleBackColor = true;
        // 
        // _maxVoice
        // 
        this._maxVoice.Anchor = System.Windows.Forms.AnchorStyles.Left;
        this._maxVoice.Location = new System.Drawing.Point(263, 69);
        this._maxVoice.Maximum = new decimal(new int[] { 102400, 0, 0, 0 });
        this._maxVoice.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
        this._maxVoice.Name = "_maxVoice";
        this._maxVoice.Size = new System.Drawing.Size(80, 23);
        this._maxVoice.TabIndex = 7;
        this._maxVoice.Value = new decimal(new int[] { 1, 0, 0, 0 });
        // 
        // _kibVoice
        // 
        this._kibVoice.Anchor = System.Windows.Forms.AnchorStyles.Left;
        this._kibVoice.AutoSize = true;
        this._kibVoice.Location = new System.Drawing.Point(349, 73);
        this._kibVoice.Name = "_kibVoice";
        this._kibVoice.Size = new System.Drawing.Size(24, 15);
        this._kibVoice.TabIndex = 8;
        this._kibVoice.Text = "KiB";
        // 
        // _other
        // 
        this._other.AutoSize = true;
        this._other.Location = new System.Drawing.Point(11, 98);
        this._other.Name = "_other";
        this._other.Size = new System.Drawing.Size(100, 19);
        this._other.TabIndex = 9;
        this._other.Text = "Прочие файлы";
        this._other.UseVisualStyleBackColor = true;
        // 
        // _maxOther
        // 
        this._maxOther.Anchor = System.Windows.Forms.AnchorStyles.Left;
        this._maxOther.Location = new System.Drawing.Point(263, 98);
        this._maxOther.Maximum = new decimal(new int[] { 102400, 0, 0, 0 });
        this._maxOther.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
        this._maxOther.Name = "_maxOther";
        this._maxOther.Size = new System.Drawing.Size(80, 23);
        this._maxOther.TabIndex = 10;
        this._maxOther.Value = new decimal(new int[] { 1, 0, 0, 0 });
        // 
        // _kibOther
        // 
        this._kibOther.Anchor = System.Windows.Forms.AnchorStyles.Left;
        this._kibOther.AutoSize = true;
        this._kibOther.Location = new System.Drawing.Point(349, 102);
        this._kibOther.Name = "_kibOther";
        this._kibOther.Size = new System.Drawing.Size(24, 15);
        this._kibOther.TabIndex = 11;
        this._kibOther.Text = "KiB";
        // 
        // _hint
        // 
        this._hint.AutoSize = true;
        this._hint.Dock = System.Windows.Forms.DockStyle.Top;
        this._hint.Location = new System.Drawing.Point(0, 0);
        this._hint.MaximumSize = new System.Drawing.Size(404, 0);
        this._hint.Name = "_hint";
        this._hint.Padding = new System.Windows.Forms.Padding(8);
        this._hint.Size = new System.Drawing.Size(420, 54);
        this._hint.TabIndex = 0;
        this._hint.Text = "Только хозяин. Один SetAttachmentPolicy на все переключатели и лимиты.";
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
        this._bottom.TabIndex = 3;
        // 
        // _ok
        // 
        this._ok.AutoSize = true;
        this._ok.Name = "_ok";
        this._ok.TabIndex = 1;
        this._ok.Text = "Сохранить политику";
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
        // GroupAttachmentPolicyForm
        // 
        this.AcceptButton = this._ok;
        this.CancelButton = this._cancel;
        this.ClientSize = new System.Drawing.Size(420, 320);
        this.Controls.Add(this._table);
        this.Controls.Add(this._hint);
        this.Controls.Add(this._bottom);
        this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.Name = "GroupAttachmentPolicyForm";
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        this.Text = "Политика вложений";
        this._table.ResumeLayout(false);
        this._table.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)(this._maxPhoto)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this._maxVideo)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this._maxVoice)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this._maxOther)).EndInit();
        this._bottom.ResumeLayout(false);
        this._bottom.PerformLayout();
        this.ResumeLayout(false);
        this.PerformLayout();
    }
}
