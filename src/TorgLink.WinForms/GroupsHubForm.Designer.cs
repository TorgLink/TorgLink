#nullable enable
namespace TorgLink.WinForms;

partial class GroupsHubForm
{
    private System.ComponentModel.IContainer? components;
    private System.Windows.Forms.ListBox _list = null!;
    private System.Windows.Forms.FlowLayoutPanel _top = null!;
    private System.Windows.Forms.Button _create = null!;
    private System.Windows.Forms.Button _join = null!;
    private System.Windows.Forms.Button _open = null!;
    private System.Windows.Forms.Panel _bottom = null!;
    private System.Windows.Forms.Label _deliveryNote = null!;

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
        this._list = new System.Windows.Forms.ListBox();
        this._top = new System.Windows.Forms.FlowLayoutPanel();
        this._create = new System.Windows.Forms.Button();
        this._join = new System.Windows.Forms.Button();
        this._open = new System.Windows.Forms.Button();
        this._bottom = new System.Windows.Forms.Panel();
        this._deliveryNote = new System.Windows.Forms.Label();
        this._top.SuspendLayout();
        this._bottom.SuspendLayout();
        this.SuspendLayout();
        // 
        // _list
        // 
        this._list.Dock = System.Windows.Forms.DockStyle.Fill;
        this._list.DrawMode = System.Windows.Forms.DrawMode.OwnerDrawFixed;
        this._list.IntegralHeight = false;
        this._list.ItemHeight = 52;
        this._list.Location = new System.Drawing.Point(0, 44);
        this._list.Name = "_list";
        this._list.Size = new System.Drawing.Size(480, 340);
        this._list.TabIndex = 2;
        // 
        // _top
        // 
        this._top.AutoSize = true;
        this._top.Controls.Add(this._create);
        this._top.Controls.Add(this._join);
        this._top.Controls.Add(this._open);
        this._top.Dock = System.Windows.Forms.DockStyle.Top;
        this._top.Name = "_top";
        this._top.Padding = new System.Windows.Forms.Padding(8);
        this._top.TabIndex = 0;
        // 
        // _create
        // 
        this._create.AutoSize = true;
        this._create.Name = "_create";
        this._create.TabIndex = 0;
        this._create.Text = "Создать";
        this._create.UseVisualStyleBackColor = true;
        // 
        // _join
        // 
        this._join.AutoSize = true;
        this._join.Name = "_join";
        this._join.TabIndex = 1;
        this._join.Text = "Подать заявку";
        this._join.UseVisualStyleBackColor = true;
        // 
        // _open
        // 
        this._open.AutoSize = true;
        this._open.Name = "_open";
        this._open.TabIndex = 2;
        this._open.Text = "Группа";
        this._open.UseVisualStyleBackColor = true;
        // 
        // _bottom
        // 
        this._bottom.Controls.Add(this._deliveryNote);
        this._bottom.Dock = System.Windows.Forms.DockStyle.Bottom;
        this._bottom.Location = new System.Drawing.Point(0, 384);
        this._bottom.Name = "_bottom";
        this._bottom.Padding = new System.Windows.Forms.Padding(8);
        this._bottom.Size = new System.Drawing.Size(480, 36);
        this._bottom.TabIndex = 1;
        // 
        // _deliveryNote
        // 
        this._deliveryNote.AutoSize = true;
        this._deliveryNote.Dock = System.Windows.Forms.DockStyle.Fill;
        this._deliveryNote.Location = new System.Drawing.Point(8, 8);
        this._deliveryNote.Name = "_deliveryNote";
        this._deliveryNote.Size = new System.Drawing.Size(299, 15);
        this._deliveryNote.TabIndex = 0;
        this._deliveryNote.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
        // 
        // GroupsHubForm
        // 
        this.ClientSize = new System.Drawing.Size(480, 420);
        this.Controls.Add(this._list);
        this.Controls.Add(this._bottom);
        this.Controls.Add(this._top);
        this.Name = "GroupsHubForm";
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        this.Text = "Группы";
        this._top.ResumeLayout(false);
        this._top.PerformLayout();
        this._bottom.ResumeLayout(false);
        this._bottom.PerformLayout();
        this.ResumeLayout(false);
    }
}
