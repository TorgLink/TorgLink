#nullable enable
namespace TorgLink.WinForms;

partial class GroupInfoForm
{
    private System.ComponentModel.IContainer? components;
    private System.Windows.Forms.ListView _list = null!;
    private System.Windows.Forms.ColumnHeader _colName = null!;
    private System.Windows.Forms.ColumnHeader _colRole = null!;
    private System.Windows.Forms.ColumnHeader _colStatus = null!;
    private System.Windows.Forms.ColumnHeader _colNetworkId = null!;
    private System.Windows.Forms.FlowLayoutPanel _top = null!;
    private System.Windows.Forms.Button _dm = null!;
    private System.Windows.Forms.Button _ban = null!;
    private System.Windows.Forms.Button _policy = null!;
    private System.Windows.Forms.Button _invite = null!;
    private System.Windows.Forms.TableLayoutPanel _header = null!;
    private System.Windows.Forms.PictureBox _groupAvatar = null!;
    private System.Windows.Forms.Label _groupName = null!;
    private System.Windows.Forms.Panel _policyPanel = null!;
    private System.Windows.Forms.Label _attachmentPolicy = null!;
    private System.Windows.Forms.Panel _bottom = null!;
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
        this._list = new System.Windows.Forms.ListView();
        this._colName = new System.Windows.Forms.ColumnHeader();
        this._colRole = new System.Windows.Forms.ColumnHeader();
        this._colStatus = new System.Windows.Forms.ColumnHeader();
        this._colNetworkId = new System.Windows.Forms.ColumnHeader();
        this._top = new System.Windows.Forms.FlowLayoutPanel();
        this._dm = new System.Windows.Forms.Button();
        this._ban = new System.Windows.Forms.Button();
        this._policy = new System.Windows.Forms.Button();
        this._invite = new System.Windows.Forms.Button();
        this._header = new System.Windows.Forms.TableLayoutPanel();
        this._groupAvatar = new System.Windows.Forms.PictureBox();
        this._groupName = new System.Windows.Forms.Label();
        this._policyPanel = new System.Windows.Forms.Panel();
        this._attachmentPolicy = new System.Windows.Forms.Label();
        this._bottom = new System.Windows.Forms.Panel();
        this._hint = new System.Windows.Forms.Label();
        this._top.SuspendLayout();
        this._header.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)(this._groupAvatar)).BeginInit();
        this._policyPanel.SuspendLayout();
        this._bottom.SuspendLayout();
        this.SuspendLayout();
        // 
        // _list
        // 
        this._list.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this._colName,
            this._colRole,
            this._colStatus,
            this._colNetworkId});
        this._list.Dock = System.Windows.Forms.DockStyle.Fill;
        this._list.FullRowSelect = true;
        this._list.Location = new System.Drawing.Point(0, 159);
        this._list.MultiSelect = false;
        this._list.Name = "_list";
        this._list.Size = new System.Drawing.Size(640, 233);
        this._list.TabIndex = 4;
        this._list.UseCompatibleStateImageBehavior = false;
        this._list.View = System.Windows.Forms.View.Details;
        // 
        // _colName
        // 
        this._colName.Text = "Name";
        this._colName.Width = 180;
        // 
        // _colRole
        // 
        this._colRole.Text = "Role";
        this._colRole.Width = 80;
        // 
        // _colStatus
        // 
        this._colStatus.Text = "Status";
        this._colStatus.Width = 80;
        // 
        // _colNetworkId
        // 
        this._colNetworkId.Text = "NetworkId";
        this._colNetworkId.Width = 200;
        // 
        // _top
        // 
        this._top.AutoSize = true;
        this._top.Controls.Add(this._dm);
        this._top.Controls.Add(this._ban);
        this._top.Controls.Add(this._policy);
        this._top.Controls.Add(this._invite);
        this._top.Dock = System.Windows.Forms.DockStyle.Top;
        this._top.Name = "_top";
        this._top.Padding = new System.Windows.Forms.Padding(8);
        this._top.TabIndex = 3;
        // 
        // _dm
        // 
        this._dm.AutoSize = true;
        this._dm.Name = "_dm";
        this._dm.TabIndex = 0;
        this._dm.Text = "Личный чат";
        this._dm.UseVisualStyleBackColor = true;
        // 
        // _ban
        // 
        this._ban.AutoSize = true;
        this._ban.Name = "_ban";
        this._ban.TabIndex = 1;
        this._ban.Text = "Бан";
        this._ban.UseVisualStyleBackColor = true;
        // 
        // _policy
        // 
        this._policy.AutoSize = true;
        this._policy.Name = "_policy";
        this._policy.TabIndex = 2;
        this._policy.Text = "Вложения…";
        this._policy.UseVisualStyleBackColor = true;
        // 
        // _invite
        // 
        this._invite.AutoSize = true;
        this._invite.Name = "_invite";
        this._invite.TabIndex = 3;
        this._invite.Text = "Пригласить участника";
        this._invite.UseVisualStyleBackColor = true;
        // 
        // _header
        // 
        this._header.AutoSize = true;
        this._header.ColumnCount = 2;
        this._header.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 72F));
        this._header.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
        this._header.Controls.Add(this._groupAvatar, 0, 0);
        this._header.Controls.Add(this._groupName, 1, 0);
        this._header.Dock = System.Windows.Forms.DockStyle.Top;
        this._header.Location = new System.Drawing.Point(0, 0);
        this._header.Name = "_header";
        this._header.Padding = new System.Windows.Forms.Padding(8, 4, 8, 0);
        this._header.RowCount = 1;
        this._header.Size = new System.Drawing.Size(640, 68);
        this._header.TabIndex = 0;
        // 
        // _groupAvatar
        // 
        this._groupAvatar.Image = GroupAvatarAssets.CreateDefaultBitmap(64);
        this._groupAvatar.Location = new System.Drawing.Point(8, 4);
        this._groupAvatar.Margin = new System.Windows.Forms.Padding(0);
        this._groupAvatar.Name = "_groupAvatar";
        this._groupAvatar.Size = new System.Drawing.Size(64, 64);
        this._groupAvatar.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
        this._groupAvatar.TabIndex = 0;
        this._groupAvatar.TabStop = false;
        // 
        // _groupName
        // 
        this._groupName.Anchor = System.Windows.Forms.AnchorStyles.Left;
        this._groupName.AutoSize = true;
        this._groupName.Font = new System.Drawing.Font("Segoe UI", 14F, System.Drawing.FontStyle.Bold);
        this._groupName.Location = new System.Drawing.Point(75, 19);
        this._groupName.Name = "_groupName";
        this._groupName.Size = new System.Drawing.Size(82, 25);
        this._groupName.TabIndex = 1;
        this._groupName.Text = "Группа";
        // 
        // _policyPanel
        // 
        this._policyPanel.Controls.Add(this._attachmentPolicy);
        this._policyPanel.Dock = System.Windows.Forms.DockStyle.Top;
        this._policyPanel.Location = new System.Drawing.Point(0, 68);
        this._policyPanel.Name = "_policyPanel";
        this._policyPanel.Size = new System.Drawing.Size(640, 96);
        this._policyPanel.TabIndex = 2;
        // 
        // _attachmentPolicy
        // 
        this._attachmentPolicy.Dock = System.Windows.Forms.DockStyle.Fill;
        this._attachmentPolicy.Location = new System.Drawing.Point(0, 0);
        this._attachmentPolicy.Name = "_attachmentPolicy";
        this._attachmentPolicy.Padding = new System.Windows.Forms.Padding(8, 4, 8, 4);
        this._attachmentPolicy.Size = new System.Drawing.Size(640, 96);
        this._attachmentPolicy.TabIndex = 0;
        // 
        // _bottom
        // 
        this._bottom.Controls.Add(this._hint);
        this._bottom.Dock = System.Windows.Forms.DockStyle.Bottom;
        this._bottom.Location = new System.Drawing.Point(0, 392);
        this._bottom.Name = "_bottom";
        this._bottom.Padding = new System.Windows.Forms.Padding(8, 4, 8, 4);
        this._bottom.Size = new System.Drawing.Size(640, 28);
        this._bottom.TabIndex = 1;
        // 
        // _hint
        // 
        this._hint.AutoSize = true;
        this._hint.Location = new System.Drawing.Point(8, 4);
        this._hint.Name = "_hint";
        this._hint.TabIndex = 0;
        // 
        // GroupInfoForm
        // 
        this.ClientSize = new System.Drawing.Size(640, 420);
        this.Controls.Add(this._list);
        this.Controls.Add(this._bottom);
        this.Controls.Add(this._policyPanel);
        this.Controls.Add(this._top);
        this.Controls.Add(this._header);
        this.Name = "GroupInfoForm";
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        this.Text = "Группа";
        this._top.ResumeLayout(false);
        this._top.PerformLayout();
        this._header.ResumeLayout(false);
        this._header.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)(this._groupAvatar)).EndInit();
        this._policyPanel.ResumeLayout(false);
        this._bottom.ResumeLayout(false);
        this._bottom.PerformLayout();
        this.ResumeLayout(false);
    }
}
