namespace BookTrack
{
    public partial class ActivityLogForm : Form
    {
        public ActivityLogForm()
        {
            InitializeComponent();
        }

        private void CloseButton_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void ActivityLogForm_Load(object sender, EventArgs e)
        {
            if (Session.CurrentUser?.CanManageStaff() != true)
            {
                Close();
                return;
            }
            LibraryData.Run(delegate
            {
                foreach (var row in LibraryData.Read(
                    "SELECT CreatedAt,Username,Action,Details FROM ActivityLog ORDER BY ActivityId DESC"))
                    grid.Rows.Add(row[0], row[1], row[2], row[3]);
            });
        }
    }
}
