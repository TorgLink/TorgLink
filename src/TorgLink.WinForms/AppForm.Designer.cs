#nullable enable
namespace TorgLink.WinForms;

partial class AppForm
{
    private System.ComponentModel.IContainer? components;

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
        this.SuspendLayout();
        // 
        // AppForm
        // 
        this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        // Compact base metrics for 800×600 screens; controls with an explicit designer
        // font keep their own size.
        this.Font = UiMetrics.CreateBaseFont();
        this.Name = "AppForm";
        this.ResumeLayout(false);
    }
}
