namespace BookTrack
{
    public partial class StaffForm : Form
    {
        public StaffForm()
        {
            InitializeComponent();
        }

        private void StaffForm_Load(object sender, EventArgs e)
        {
            LibraryData.Run(delegate { LoadStaff(); });
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void btnAddStaff_Click(object sender, EventArgs e)
        {
            LibraryData.Run(delegate { SaveStaff(false); });
        }

        private void btnUpdateStaff_Click(object sender, EventArgs e)
        {
            LibraryData.Run(delegate { SaveStaff(true); });
        }

        private void btnDeleteStaff_Click(object sender, EventArgs e)
        {
            LibraryData.Run(delegate { DeleteStaff(); });
        }

        private void btnClearStaff_Click(object sender, EventArgs e)
        {
            ClearDetails();
        }

        private void dgvStaff_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            SelectStaff(e.RowIndex);
        }

        private void LoadStaff()
        {
            if (Session.CurrentUser?.CanManageStaff() != true)
            {
                MessageBox.Show("Only an admin can manage staff.");
                Close();
                return;
            }
            var rows = LibraryData.Read("SELECT UserId,Username,Role FROM Users ORDER BY Username");
            dgvStaff.Rows.Clear();
            foreach (var row in rows) dgvStaff.Rows.Add(row);
            ClearDetails();
        }

        private void SelectStaff(int index)
        {
            if (index < 0) return;
            var cells = dgvStaff.Rows[index].Cells;
            txtUserId.Text = Convert.ToString(cells[0].Value);
            txtStaffUsername.Text = Convert.ToString(cells[1].Value);
            cmbRole.Items.Clear();
            cmbRole.Items.Add(Convert.ToString(cells[2].Value));
            cmbRole.SelectedItem = cells[2].Value;
            txtStaffPassword.Clear();
            txtConfirmPassword.Clear();
        }

        private void SaveStaff(bool update)
        {
            if (Session.CurrentUser?.CanManageStaff() != true)
                throw new BusinessRuleException("Only an admin can manage staff.");
            int id = 0;
            if (update && !int.TryParse(txtUserId.Text, out id))
                throw new BusinessRuleException("Select a staff account first.");
            string username = txtStaffUsername.Text.Trim();
            string password = txtStaffPassword.Text;
            string role = cmbRole.Text;
            if (username.Length == 0 || username.Length > 50 || cmbRole.SelectedIndex < 0)
                throw new BusinessRuleException("Enter a username (up to 50 characters) and select a role.");
            if ((!update && password.Length == 0) || password != txtConfirmPassword.Text)
                throw new BusinessRuleException("Enter matching passwords.");
            if (!update && role != "Librarian")
                throw new BusinessRuleException("Only librarian accounts can be added. The system has one admin.");
            if (update)
            {
                var existing = LibraryData.Read("SELECT Role FROM Users WHERE UserId=@p0", id);
                if (existing.Count == 0)
                    throw new BusinessRuleException("This staff account no longer exists.");
                if (Convert.ToString(existing[0][0]) != role)
                    throw new BusinessRuleException("Account roles cannot be changed. The system has one admin.");
            }
            if (update && id == Session.CurrentUser.UserId &&
                (role != Session.CurrentUser.Role || username != Session.CurrentUser.Username))
                throw new BusinessRuleException("Keep your active account's username and role until you log out.");

            string hash = password.Length == 0 ? null : AuthService.HashPassword(password);
            if (update)
            {
                int changed = LibraryData.Write(@"UPDATE Users SET Username=@p0,Role=@p1,
                    PasswordHash=COALESCE(@p2,PasswordHash) WHERE UserId=@p3", username, role, hash, id);
                if (changed == 0) throw new BusinessRuleException("This staff account no longer exists.");
            }
            else
                LibraryData.Write("INSERT INTO Users (Username,Role,PasswordHash) VALUES (@p0,@p1,@p2)", username, role, hash);
            LoadStaff();
        }

        private void DeleteStaff()
        {
            if (Session.CurrentUser?.CanManageStaff() != true)
                throw new BusinessRuleException("Only an admin can manage staff.");
            if (!int.TryParse(txtUserId.Text, out int id))
                throw new BusinessRuleException("Select a staff account first.");
            if (id == Session.CurrentUser.UserId)
                throw new BusinessRuleException("You cannot delete the account you are signed in with.");
            if (!LibraryData.Confirm("Delete this staff account?")) return;
            LibraryData.Write("DELETE FROM Users WHERE UserId=@p0", id);
            LoadStaff();
        }

        private void ClearDetails()
        {
            txtUserId.Clear();
            txtStaffUsername.Clear();
            cmbRole.Items.Clear();
            cmbRole.Items.Add("Librarian");
            cmbRole.SelectedIndex = 0;
            txtStaffPassword.Clear();
            txtConfirmPassword.Clear();
            dgvStaff.ClearSelection();
            txtStaffUsername.Focus();
        }
    }
}
