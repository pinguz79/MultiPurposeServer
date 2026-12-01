namespace Skating.Desktop.Registry
{
    partial class AthleteDeletionDialog
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            detailsTextBox = new TextBox();
            buttonsPanel = new FlowLayoutPanel();
            cancelButton = new Button();
            deleteButton = new Button();
            buttonsPanel.SuspendLayout();
            SuspendLayout();
            detailsTextBox.Name = "detailsTextBox";
            detailsTextBox.Dock = DockStyle.Fill;
            detailsTextBox.Multiline = true;
            detailsTextBox.ReadOnly = true;
            detailsTextBox.ScrollBars = ScrollBars.Vertical;
            detailsTextBox.BackColor = SystemColors.Window;
            detailsTextBox.TabIndex = 0;
            buttonsPanel.Dock = DockStyle.Bottom;
            buttonsPanel.AutoSize = true;
            buttonsPanel.FlowDirection = FlowDirection.RightToLeft;
            buttonsPanel.Padding = new Padding(8);
            buttonsPanel.Controls.Add(cancelButton);
            buttonsPanel.Controls.Add(deleteButton);
            buttonsPanel.TabIndex = 1;
            cancelButton.Text = "Annulla";
            cancelButton.AutoSize = true;
            cancelButton.DialogResult = DialogResult.Cancel;
            cancelButton.TabIndex = 0;
            deleteButton.Text = "Crea backup ed elimina";
            deleteButton.AutoSize = true;
            deleteButton.DialogResult = DialogResult.OK;
            deleteButton.TabIndex = 1;
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(740, 520);
            MinimumSize = new Size(540, 380);
            Padding = new Padding(12);
            Controls.Add(detailsTextBox);
            Controls.Add(buttonsPanel);
            CancelButton = cancelButton;
            AcceptButton = cancelButton;
            StartPosition = FormStartPosition.CenterParent;
            Text = "Eliminazione atleta — verifica effetti";
            buttonsPanel.ResumeLayout(false);
            buttonsPanel.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private TextBox detailsTextBox;
        private FlowLayoutPanel buttonsPanel;
        private Button cancelButton;
        private Button deleteButton;
    }
}
