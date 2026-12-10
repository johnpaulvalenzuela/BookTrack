namespace BookTrack
{
    partial class ActivityLogForm
    {
        private Panel header;
        private Label title;
        private Label subtitle;
        private Button closeButton;
        private Panel content;
        private DataGridView grid;
        private DataGridViewTextBoxColumn timeColumn;
        private DataGridViewTextBoxColumn userColumn;
        private DataGridViewTextBoxColumn actionColumn;
        private DataGridViewTextBoxColumn detailsColumn;

        private void InitializeComponent()
        {
            header = new Panel();
            title = new Label();
            subtitle = new Label();
            closeButton = new Button();
            content = new Panel();
            grid = new DataGridView();
            timeColumn = new DataGridViewTextBoxColumn();
            userColumn = new DataGridViewTextBoxColumn();
            actionColumn = new DataGridViewTextBoxColumn();
            detailsColumn = new DataGridViewTextBoxColumn();

            SuspendLayout();
            header.SuspendLayout();
            content.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)grid).BeginInit();

            header.Name = "header";
            header.Dock = DockStyle.Top;
            header.Size = new Size(1040, 72);
            header.BackColor = Color.FromArgb(31, 58, 95);

            title.Name = "title";
            title.Text = "Activity Log";
            title.ForeColor = Color.White;
            title.AutoSize = true;
            title.Font = new Font("Segoe UI", 15, FontStyle.Bold);
            title.Location = new Point(20, 10);

            subtitle.Name = "subtitle";
            subtitle.Text = "Librarian actions and transaction history";
            subtitle.ForeColor = Color.FromArgb(205, 216, 232);
            subtitle.AutoSize = true;
            subtitle.Font = new Font("Segoe UI", 9);
            subtitle.Location = new Point(22, 43);

            closeButton.Name = "closeButton";
            closeButton.Text = "Close";
            closeButton.Size = new Size(110, 34);
            closeButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            closeButton.Location = new Point(910, 18);
            closeButton.BackColor = Color.White;
            closeButton.ForeColor = Color.FromArgb(31, 58, 95);
            closeButton.FlatStyle = FlatStyle.Flat;
            closeButton.FlatAppearance.BorderSize = 0;
            closeButton.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            closeButton.Click += CloseButton_Click;
            header.Controls.Add(title);
            header.Controls.Add(subtitle);
            header.Controls.Add(closeButton);

            content.Name = "content";
            content.Dock = DockStyle.Fill;
            content.Padding = new Padding(20);
            grid.Name = "grid";
            grid.Dock = DockStyle.Fill;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.BackgroundColor = Color.White;
            grid.BorderStyle = BorderStyle.FixedSingle;
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersHeight = 38;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(31, 58, 95);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            grid.DefaultCellStyle.Font = new Font("Segoe UI", 9);
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(48, 83, 130);
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(244, 246, 249);
            grid.RowTemplate.Height = 30;
            grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            grid.GridColor = Color.FromArgb(225, 230, 237);

            timeColumn.Name = "time";
            timeColumn.HeaderText = "Date and time";
            userColumn.Name = "user";
            userColumn.HeaderText = "Librarian";
            actionColumn.Name = "action";
            actionColumn.HeaderText = "Activity";
            detailsColumn.Name = "details";
            detailsColumn.HeaderText = "Details";
            detailsColumn.FillWeight = 160;
            grid.Columns.AddRange(timeColumn, userColumn, actionColumn, detailsColumn);
            content.Controls.Add(grid);

            Name = "ActivityLogForm";
            Text = "BookTrack - Activity Log";
            ClientSize = new Size(1040, 650);
            MinimumSize = new Size(800, 500);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(244, 246, 249);
            Controls.Add(content);
            Controls.Add(header);
            Load += ActivityLogForm_Load;

            ((System.ComponentModel.ISupportInitialize)grid).EndInit();
            content.ResumeLayout(false);
            header.ResumeLayout(false);
            header.PerformLayout();
            ResumeLayout(false);
        }
    }
}
