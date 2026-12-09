namespace Finance.Desktop
{
    partial class AccantonamentoDialog
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                components?.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            editorPanel = new Panel();
            snapshotInput = new DateTimePicker();
            initialInput = new NumericUpDown();
            expectedInput = new NumericUpDown();
            dayInput = new NumericUpDown();
            endOfMonth = new CheckBox();
            quotaDateInput = new DateTimePicker();
            quotaInput = new NumericUpDown();
            quotaGrid = new DataGridView();
            setQuotaButton = new Button();
            removeQuotaButton = new Button();
            saveButton = new Button();
            cancelButton = new Button();
            snapshotLabel = new Label();
            initialLabel = new Label();
            expectedLabel = new Label();
            dayLabel = new Label();
            quotaDateLabel = new Label();
            quotaLabel = new Label();
            noteLabel = new Label();
            quotaDateColumn = new DataGridViewTextBoxColumn();
            quotaAmountColumn = new DataGridViewTextBoxColumn();
            ((System.ComponentModel.ISupportInitialize)initialInput).BeginInit();
            ((System.ComponentModel.ISupportInitialize)expectedInput).BeginInit();
            ((System.ComponentModel.ISupportInitialize)dayInput).BeginInit();
            ((System.ComponentModel.ISupportInitialize)quotaInput).BeginInit();
            ((System.ComponentModel.ISupportInitialize)quotaGrid).BeginInit();
            editorPanel.SuspendLayout();
            SuspendLayout();
            //
            // editorPanel
            //
            editorPanel.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            editorPanel.Location = new Point(12, 12);
            editorPanel.Size = new Size(700, 500);
            editorPanel.Controls.AddRange(new Control[] { snapshotLabel, snapshotInput, initialLabel, initialInput, expectedLabel, expectedInput,
                dayLabel, dayInput, endOfMonth, quotaDateLabel, quotaDateInput, quotaLabel, quotaInput, setQuotaButton, removeQuotaButton, quotaGrid, noteLabel });
            editorPanel.TabIndex = 0;
            //
            // snapshotInput
            //
            snapshotLabel.Text = "Fotografia al (incluso)";
            snapshotLabel.Location = new Point(0, 0);
            snapshotLabel.Size = new Size(200, 23);
            snapshotInput.Format = DateTimePickerFormat.Short;
            snapshotInput.Location = new Point(0, 26);
            snapshotInput.Size = new Size(180, 23);
            snapshotInput.TabIndex = 0;
            //
            // initialInput
            //
            initialLabel.Text = "Saldo reale iniziale (€)";
            initialLabel.Location = new Point(230, 0);
            initialLabel.Size = new Size(210, 23);
            initialInput.Location = new Point(230, 26);
            initialInput.Size = new Size(200, 23);
            initialInput.DecimalPlaces = 2;
            initialInput.ThousandsSeparator = true;
            initialInput.Minimum = -92233720368547758.08m;
            initialInput.Maximum = 92233720368547758.07m;
            initialInput.TabIndex = 1;
            //
            // expectedInput
            //
            expectedLabel.Text = "Previsto già maturato (€)";
            expectedLabel.Location = new Point(460, 0);
            expectedLabel.Size = new Size(230, 23);
            expectedInput.Location = new Point(460, 26);
            expectedInput.Size = new Size(220, 23);
            expectedInput.DecimalPlaces = 2;
            expectedInput.ThousandsSeparator = true;
            expectedInput.Maximum = 92233720368547758.07m;
            expectedInput.TabIndex = 2;
            //
            // dayInput
            //
            dayLabel.Text = "Maturazione mensile: giorno";
            dayLabel.Location = new Point(0, 66);
            dayLabel.Size = new Size(210, 23);
            dayInput.Location = new Point(215, 65);
            dayInput.Size = new Size(65, 23);
            dayInput.Minimum = 1;
            dayInput.Maximum = 31;
            dayInput.Value = 31;
            dayInput.TabIndex = 3;
            endOfMonth.Text = "Fine mese";
            endOfMonth.Location = new Point(300, 65);
            endOfMonth.Size = new Size(150, 25);
            endOfMonth.TabIndex = 4;
            endOfMonth.CheckedChanged += EndOfMonthChanged;
            //
            // quote
            //
            quotaDateLabel.Text = "Decorrenza quota";
            quotaDateLabel.Location = new Point(0, 110);
            quotaDateLabel.Size = new Size(200, 23);
            quotaDateInput.Format = DateTimePickerFormat.Short;
            quotaDateInput.Location = new Point(0, 136);
            quotaDateInput.Size = new Size(180, 23);
            quotaDateInput.TabIndex = 5;
            quotaLabel.Text = "Quota mensile (€)";
            quotaLabel.Location = new Point(205, 110);
            quotaLabel.Size = new Size(180, 23);
            quotaInput.Location = new Point(205, 136);
            quotaInput.Size = new Size(180, 23);
            quotaInput.DecimalPlaces = 2;
            quotaInput.ThousandsSeparator = true;
            quotaInput.Maximum = 92233720368547758.07m;
            quotaInput.TabIndex = 6;
            setQuotaButton.Text = "Aggiungi / aggiorna quota";
            setQuotaButton.Location = new Point(405, 132);
            setQuotaButton.Size = new Size(205, 31);
            setQuotaButton.TabIndex = 7;
            setQuotaButton.Click += SetQuotaClick;
            quotaGrid.Location = new Point(0, 180);
            quotaGrid.Size = new Size(680, 210);
            quotaGrid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            quotaGrid.AutoGenerateColumns = false;
            quotaGrid.AllowUserToAddRows = false;
            quotaGrid.AllowUserToDeleteRows = false;
            quotaGrid.ReadOnly = true;
            quotaGrid.MultiSelect = false;
            quotaGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            quotaGrid.RowHeadersVisible = false;
            quotaGrid.Columns.AddRange(new DataGridViewColumn[] { quotaDateColumn, quotaAmountColumn });
            quotaGrid.TabIndex = 8;
            quotaGrid.SelectionChanged += QuotaSelectionChanged;
            quotaDateColumn.DataPropertyName = "ValidFrom";
            quotaDateColumn.HeaderText = "Valida dal";
            quotaDateColumn.DefaultCellStyle.Format = "dd/MM/yyyy";
            quotaDateColumn.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            quotaAmountColumn.DataPropertyName = "Amount";
            quotaAmountColumn.HeaderText = "Quota mensile (€)";
            quotaAmountColumn.DefaultCellStyle.Format = "N2";
            quotaAmountColumn.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            removeQuotaButton.Text = "Rimuovi quota selezionata";
            removeQuotaButton.Location = new Point(0, 400);
            removeQuotaButton.Size = new Size(230, 30);
            removeQuotaButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            removeQuotaButton.TabIndex = 9;
            removeQuotaButton.Click += RemoveQuotaClick;
            noteLabel.Text = "Ogni quota vale fino alla decorrenza successiva. Quota 0 = maturazione sospesa.\r\nLa fotografia include lo storico fino alla data indicata. Non vengono creati trasferimenti.";
            noteLabel.Location = new Point(0, 440);
            noteLabel.Size = new Size(680, 55);
            noteLabel.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            //
            // commands
            //
            saveButton.Text = "&Salva";
            saveButton.Location = new Point(500, 530);
            saveButton.Size = new Size(100, 30);
            saveButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            saveButton.TabIndex = 1;
            saveButton.Click += SaveClick;
            cancelButton.Text = "&Annulla";
            cancelButton.Location = new Point(612, 530);
            cancelButton.Size = new Size(100, 30);
            cancelButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            cancelButton.DialogResult = DialogResult.Cancel;
            cancelButton.TabIndex = 2;
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(724, 575);
            MinimumSize = new Size(740, 614);
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            CancelButton = cancelButton;
            Controls.Add(editorPanel);
            Controls.Add(saveButton);
            Controls.Add(cancelButton);
            ((System.ComponentModel.ISupportInitialize)initialInput).EndInit();
            ((System.ComponentModel.ISupportInitialize)expectedInput).EndInit();
            ((System.ComponentModel.ISupportInitialize)dayInput).EndInit();
            ((System.ComponentModel.ISupportInitialize)quotaInput).EndInit();
            ((System.ComponentModel.ISupportInitialize)quotaGrid).EndInit();
            editorPanel.ResumeLayout(false);
            ResumeLayout(false);
        }

        private Panel editorPanel;
        private DateTimePicker snapshotInput;
        private NumericUpDown initialInput;
        private NumericUpDown expectedInput;
        private NumericUpDown dayInput;
        private CheckBox endOfMonth;
        private DateTimePicker quotaDateInput;
        private NumericUpDown quotaInput;
        private DataGridView quotaGrid;
        private Button setQuotaButton;
        private Button removeQuotaButton;
        private Button saveButton;
        private Button cancelButton;
        private Label snapshotLabel;
        private Label initialLabel;
        private Label expectedLabel;
        private Label dayLabel;
        private Label quotaDateLabel;
        private Label quotaLabel;
        private Label noteLabel;
        private DataGridViewTextBoxColumn quotaDateColumn;
        private DataGridViewTextBoxColumn quotaAmountColumn;
    }
}
