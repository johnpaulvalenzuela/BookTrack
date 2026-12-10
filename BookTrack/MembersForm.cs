namespace BookTrack
{
    public partial class MembersForm : Form
    {
        private readonly ErrorProvider contactError;

        public MembersForm()
        {
            InitializeComponent();
            components ??= new System.ComponentModel.Container();
            contactError = new ErrorProvider(components) { ContainerControl = this, BlinkStyle = ErrorBlinkStyle.NeverBlink };
        }

        private void MembersForm_Load(object sender, EventArgs e)
        {
            LibraryData.Run(delegate { LoadMembers(); });
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void btnAddMember_Click(object sender, EventArgs e)
        {
            LibraryData.Run(delegate { SaveMember(false); });
        }

        private void btnUpdateMember_Click(object sender, EventArgs e)
        {
            LibraryData.Run(delegate { SaveMember(true); });
        }

        private void btnDeleteMember_Click(object sender, EventArgs e)
        {
            LibraryData.Run(delegate { DeleteMember(); });
        }

        private void btnClearMember_Click(object sender, EventArgs e)
        {
            ClearDetails();
        }

        private void btnSearchMember_Click(object sender, EventArgs e)
        {
            LibraryData.Run(delegate { LoadMembers(); });
        }

        private void btnShowAllMembers_Click(object sender, EventArgs e)
        {
            LibraryData.Run(delegate { txtSearchMember.Clear(); LoadMembers(); });
        }

        private void dgvMembers_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            SelectMember(e.RowIndex);
        }

        private void dgvMembers_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && txtMemberId.Text != Convert.ToString(dgvMembers.Rows[e.RowIndex].Cells[0].Value))
                SelectMember(e.RowIndex);
        }

        private void txtContactNo_TextChanged(object sender, EventArgs e)
        {
            string contact = txtContactNo.Text.Trim();
            contactError?.SetError(txtContactNo, contact.Length == 0 || IsValidContact(contact)
                ? "" : "Enter an 11-digit mobile number starting with 09.");
        }

        private void cmbMemberType_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cmbMemberType.SelectedItem is not string memberType)
            {
                lblRules.Text = "Select a member type to see the borrowing rules.";
                return;
            }

            LoanRules rules = LoanRules.For(memberType);
            lblRules.Text = $"{memberType} borrowing rules\n" +
                $"{rules.Limit} books, {rules.Period} days, {LibraryData.Money(rules.FinePerDay)}/day fine";
        }

        private static bool IsValidContact(string contact)
        {
            return contact.Length == 11 && contact.StartsWith("09") &&
                contact.All(character => character >= '0' && character <= '9');
        }

        private void LoadMembers()
        {
            string search = "%" + txtSearchMember.Text.Trim() + "%";
            var rows = LibraryData.Read(LibraryData.Members +
                " WHERE m.FullName LIKE @p0 OR CAST(m.MemberId AS CHAR) LIKE @p0 ORDER BY m.FullName,m.MemberId", search);
            dgvMembers.Rows.Clear();
            foreach (var row in rows) dgvMembers.Rows.Add(row);
            lblMemberCount.Text = "Total members: " + rows.Count;
            ClearDetails();
        }

        private void SelectMember(int index)
        {
            if (index < 0) return;
            var cells = dgvMembers.Rows[index].Cells;
            txtMemberId.Text = Convert.ToString(cells[0].Value);
            txtFullName.Text = Convert.ToString(cells[1].Value);
            txtContactNo.Text = Convert.ToString(cells[2].Value);
            cmbMemberType.SelectedItem = cells[3].Value;
        }

        private void SaveMember(bool update)
        {
            int id = 0;
            if (update && !int.TryParse(txtMemberId.Text, out id))
                throw new BusinessRuleException("Select a member first.");
            string name = txtFullName.Text.Trim();
            string contact = txtContactNo.Text.Trim();
            if (name.Length > 100 || !name.Any(char.IsLetter))
                throw new BusinessRuleException("Enter a name with at least one letter and up to 100 characters.");
            if (cmbMemberType.SelectedIndex < 0)
                throw new BusinessRuleException("Select a member type.");
            if (!IsValidContact(contact))
                throw new BusinessRuleException("Enter an 11-digit mobile number starting with 09.");

            if (update)
            {
                int changed = LibraryData.UpdateMember(id, name, contact, cmbMemberType.Text);
                if (changed == 0)
                    throw new BusinessRuleException("This member is missing or has active loans that prevent a type change.");
            }
            else
            {
                LibraryData.WriteActivity("INSERT INTO Members (FullName,ContactNo,MemberType) VALUES (@p0,@p1,@p2)",
                    "Register member", name, name, contact, cmbMemberType.Text);
                txtSearchMember.Clear();
            }
            LoadMembers();
        }

        private void DeleteMember()
        {
            if (Session.CurrentUser?.CanDeleteRecords() != true)
                throw new BusinessRuleException("Only an admin can delete members.");
            if (!int.TryParse(txtMemberId.Text, out int id))
                throw new BusinessRuleException("Select a member first.");
            if (!LibraryData.Confirm("Delete this member?")) return;
            LibraryData.Write("DELETE FROM Members WHERE MemberId=@p0", id);
            LoadMembers();
        }

        private void ClearDetails()
        {
            txtMemberId.Clear();
            txtFullName.Clear();
            txtContactNo.Clear();
            cmbMemberType.SelectedIndex = -1;
            btnDeleteMember.Enabled = Session.CurrentUser?.CanDeleteRecords() == true;
            dgvMembers.ClearSelection();
            txtFullName.Focus();
        }
    }
}
