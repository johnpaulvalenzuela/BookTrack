using MySqlConnector;

namespace BookTrack
{
    public partial class MainForm : Form
    {
        private readonly DashboardRepository _dashboard = new DashboardRepository();

        public MainForm()
        {
            InitializeComponent();
            btnActivity.Visible = false;

        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            User user = Session.CurrentUser;
            if (user != null)
            {
                lblLoggedUser.Text = "Logged in as: " + user.Username + " (" + user.Role + ")";
                btnStaff.Visible = user.CanManageStaff();   // only Admin sees Staff Accounts
                btnActivity.Visible = user.CanManageStaff();
            }
            LoadCounts();
        }

        private void LoadCounts()
        {
            try
            {
                var counts = _dashboard.GetCounts();
                lblBooksValue.Text = counts.Books.ToString();
                lblMembersValue.Text = counts.Members.ToString();
                lblBorrowedValue.Text = counts.Borrowed.ToString();
                lblOverdueValue.Text = counts.Overdue.ToString();
                var rows = LibraryData.Read(LibraryData.Loans + " ORDER BY BorrowDate DESC,RecordId DESC LIMIT 10");
                dgvRecent.Rows.Clear();
                foreach (var row in rows)
                    dgvRecent.Rows.Add(row[0], row[1], row[2], LibraryData.Date(row[3]), LibraryData.Date(row[4]), row[7]);
            }
            catch (MySqlException)
            {
                lblBooksValue.Text = lblMembersValue.Text = lblBorrowedValue.Text = lblOverdueValue.Text = "-";
                dgvRecent.Rows.Clear();
            }
        }

        private void OpenBooks()
        {
            OpenScreen(new BooksForm());
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {
            DialogResult answer = MessageBox.Show("Do you want to log out?", "Logout",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (answer == DialogResult.Yes)
            {
                Session.Logout();
                Close();
            }
        }

        private void btnDashboard_Click(object sender, EventArgs e)
        {
            LoadCounts();
        }

        private void btnMembers_Click(object sender, EventArgs e)
        {
            OpenScreen(new MembersForm());
        }

        private void btnQuickBorrow_Click(object sender, EventArgs e)
        {
            OpenScreen(new BorrowReturnForm());
        }

        private void btnQuickReturn_Click(object sender, EventArgs e)
        {
            OpenScreen(new BorrowReturnForm(true));
        }

        private void btnHistory_Click(object sender, EventArgs e)
        {
            OpenScreen(new HistoryForm());
        }

        private void btnStaff_Click(object sender, EventArgs e)
        {
            if (Session.CurrentUser?.CanManageStaff() == true)
                OpenScreen(new StaffForm());
        }

        private void btnActivity_Click(object sender, EventArgs e)
        {
            if (Session.CurrentUser?.CanManageStaff() == true)
                OpenScreen(new ActivityLogForm());
        }

        private void OpenScreen(Form form)
        {
            using (form)
            {
                form.StartPosition = FormStartPosition.Manual;
                Rectangle area = Screen.FromControl(this).WorkingArea;
                int left = Math.Clamp(Left + (Width - form.Width) / 2, area.Left,
                    Math.Max(area.Left, area.Right - form.Width));
                int top = Math.Clamp(Top + (Height - form.Height) / 2, area.Top,
                    Math.Max(area.Top, area.Bottom - form.Height));
                form.Location = new Point(left, top);

                Hide();
                try
                {
                    form.ShowDialog();
                }
                finally
                {
                    Show();
                    Activate();
                }
            }
            LoadCounts();
        }

        private void btnBooks_Click(object sender, EventArgs e)
        {
            OpenBooks();
        }

        private void btnQuickAddBook_Click(object sender, EventArgs e)
        {
            OpenBooks();
        }
    }
}
