#nullable enable
namespace TorgLink.WinForms;

partial class GroupChatForm
{
    private System.ComponentModel.IContainer? components;
    private System.Windows.Forms.FlowLayoutPanel _top = null!;
    private System.Windows.Forms.PictureBox _groupAvatar = null!;
    private System.Windows.Forms.Label _groupName = null!;
    private System.Windows.Forms.Label _syncStatus = null!;
    private System.Windows.Forms.FlowLayoutPanel _media = null!;
    private System.Windows.Forms.Button _voice = null!;
    private System.Windows.Forms.Button _image = null!;
    private System.Windows.Forms.Button _video = null!;
    private System.Windows.Forms.Button _info = null!;
    private System.Windows.Forms.Button _invite = null!;
    private System.Windows.Forms.ListBox _list = null!;
    private System.Windows.Forms.TableLayoutPanel _bottom = null!;
    private System.Windows.Forms.TextBox _composer = null!;
    private System.Windows.Forms.Button _send = null!;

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
        this._top = new System.Windows.Forms.FlowLayoutPanel();
        this._groupAvatar = new System.Windows.Forms.PictureBox();
        this._groupName = new System.Windows.Forms.Label();
        this._syncStatus = new System.Windows.Forms.Label();
        this._media = new System.Windows.Forms.FlowLayoutPanel();
        this._voice = new System.Windows.Forms.Button();
        this._image = new System.Windows.Forms.Button();
        this._video = new System.Windows.Forms.Button();
        this._info = new System.Windows.Forms.Button();
        this._invite = new System.Windows.Forms.Button();
        this._list = new System.Windows.Forms.ListBox();
        this._bottom = new System.Windows.Forms.TableLayoutPanel();
        this._composer = new System.Windows.Forms.TextBox();
        this._send = new System.Windows.Forms.Button();
        this._top.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)(this._groupAvatar)).BeginInit();
        this._media.SuspendLayout();
        this._bottom.SuspendLayout();
        this.SuspendLayout();
        // 
        // _top
        // 
        this._top.AutoSize = true;
        this._top.Controls.Add(this._groupAvatar);
        this._top.Controls.Add(this._groupName);
        this._top.Controls.Add(this._syncStatus);
        this._top.Dock = System.Windows.Forms.DockStyle.Top;
        this._top.Name = "_top";
        this._top.Padding = new System.Windows.Forms.Padding(8);
        this._top.TabIndex = 0;
        // 
        // _groupAvatar
        // 
        this._groupAvatar.Image = GroupAvatarAssets.CreateDefaultBitmap(40);
        this._groupAvatar.Location = new System.Drawing.Point(8, 8);
        this._groupAvatar.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
        this._groupAvatar.Name = "_groupAvatar";
        this._groupAvatar.Size = new System.Drawing.Size(40, 40);
        this._groupAvatar.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
        this._groupAvatar.TabIndex = 0;
        this._groupAvatar.TabStop = false;
        // 
        // _groupName
        // 
        this._groupName.AutoSize = true;
        this._groupName.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold);
        this._groupName.Location = new System.Drawing.Point(54, 18);
        this._groupName.Margin = new System.Windows.Forms.Padding(4, 10, 8, 0);
        this._groupName.Name = "_groupName";
        this._groupName.TabIndex = 1;
        // 
        // _syncStatus
        // 
        this._syncStatus.AutoSize = true;
        this._syncStatus.Location = new System.Drawing.Point(140, 17);
        this._syncStatus.Margin = new System.Windows.Forms.Padding(4, 9, 0, 0);
        this._syncStatus.Name = "_syncStatus";
        this._syncStatus.TabIndex = 2;
        // 
        // _media
        // 
        this._media.AutoSize = true;
        this._media.Controls.Add(this._voice);
        this._media.Controls.Add(this._image);
        this._media.Controls.Add(this._video);
        this._media.Controls.Add(this._info);
        this._media.Controls.Add(this._invite);
        this._media.Dock = System.Windows.Forms.DockStyle.Top;
        this._media.Name = "_media";
        this._media.Padding = new System.Windows.Forms.Padding(8, 0, 8, 0);
        this._media.TabIndex = 1;
        // 
        // _voice
        // 
        this._voice.Image = ToolbarIcons.Get(ToolbarGlyph.Voice);
        this._voice.Location = new System.Drawing.Point(8, 0);
        this._voice.Margin = new System.Windows.Forms.Padding(0, 0, 4, 0);
        this._voice.Name = "_voice";
        this._voice.Size = new System.Drawing.Size(38, 32);
        this._voice.TabIndex = 0;
        this._voice.UseMnemonic = false;
        // 
        // _image
        // 
        this._image.Image = ToolbarIcons.Get(ToolbarGlyph.Photo);
        this._image.Location = new System.Drawing.Point(50, 0);
        this._image.Margin = new System.Windows.Forms.Padding(0, 0, 4, 0);
        this._image.Name = "_image";
        this._image.Size = new System.Drawing.Size(38, 32);
        this._image.TabIndex = 1;
        this._image.UseMnemonic = false;
        // 
        // _video
        // 
        this._video.Image = ToolbarIcons.Get(ToolbarGlyph.Video);
        this._video.Location = new System.Drawing.Point(92, 0);
        this._video.Margin = new System.Windows.Forms.Padding(0, 0, 4, 0);
        this._video.Name = "_video";
        this._video.Size = new System.Drawing.Size(38, 32);
        this._video.TabIndex = 2;
        this._video.UseMnemonic = false;
        // 
        // _info
        // 
        this._info.Image = ToolbarIcons.Get(ToolbarGlyph.Info);
        this._info.Location = new System.Drawing.Point(134, 0);
        this._info.Margin = new System.Windows.Forms.Padding(0, 0, 4, 0);
        this._info.Name = "_info";
        this._info.Size = new System.Drawing.Size(38, 32);
        this._info.TabIndex = 3;
        this._info.UseMnemonic = false;
        // 
        // _invite
        // 
        this._invite.Image = ToolbarIcons.Get(ToolbarGlyph.Invite);
        this._invite.Location = new System.Drawing.Point(176, 0);
        this._invite.Margin = new System.Windows.Forms.Padding(0);
        this._invite.Name = "_invite";
        this._invite.Size = new System.Drawing.Size(38, 32);
        this._invite.TabIndex = 4;
        this._invite.UseMnemonic = false;
        this._invite.Visible = false;
        // 
        // _list
        // 
        this._list.Dock = System.Windows.Forms.DockStyle.Fill;
        this._list.IntegralHeight = false;
        this._list.Location = new System.Drawing.Point(0, 81);
        this._list.Name = "_list";
        this._list.Size = new System.Drawing.Size(560, 375);
        this._list.TabIndex = 2;
        // 
        // _bottom
        // 
        this._bottom.ColumnCount = 2;
        this._bottom.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
        this._bottom.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
        this._bottom.Controls.Add(this._composer, 0, 0);
        this._bottom.Controls.Add(this._send, 1, 0);
        this._bottom.Dock = System.Windows.Forms.DockStyle.Bottom;
        this._bottom.Name = "_bottom";
        this._bottom.Padding = new System.Windows.Forms.Padding(8);
        this._bottom.RowCount = 1;
        this._bottom.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
        this._bottom.Size = new System.Drawing.Size(560, 56);
        this._bottom.TabIndex = 3;
        // 
        // _composer
        // 
        this._composer.Dock = System.Windows.Forms.DockStyle.Fill;
        this._composer.Location = new System.Drawing.Point(8, 12);
        this._composer.Margin = new System.Windows.Forms.Padding(0, 4, 6, 4);
        this._composer.Name = "_composer";
        this._composer.Size = new System.Drawing.Size(494, 29);
        this._composer.TabIndex = 0;
        // 
        // _send
        // 
        this._send.Anchor = System.Windows.Forms.AnchorStyles.None;
        this._send.Image = ToolbarIcons.Get(ToolbarGlyph.Send);
        this._send.Location = new System.Drawing.Point(513, 12);
        this._send.Margin = new System.Windows.Forms.Padding(3);
        this._send.Name = "_send";
        this._send.Size = new System.Drawing.Size(38, 32);
        this._send.TabIndex = 1;
        this._send.UseMnemonic = false;
        // 
        // GroupChatForm
        // 
        this.ClientSize = new System.Drawing.Size(560, 520);
        this.Controls.Add(this._list);
        this.Controls.Add(this._bottom);
        this.Controls.Add(this._media);
        this.Controls.Add(this._top);
        this.MinimumSize = new System.Drawing.Size(420, 320);
        this.Name = "GroupChatForm";
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        this.Text = "Group chat";
        this._top.ResumeLayout(false);
        this._top.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)(this._groupAvatar)).EndInit();
        this._media.ResumeLayout(false);
        this._bottom.ResumeLayout(false);
        this._bottom.PerformLayout();
        this.ResumeLayout(false);
    }
}
