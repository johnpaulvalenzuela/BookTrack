namespace BookTrack
{
    public partial class HistoryForm : Form
    {
        public HistoryForm()
        {
            InitializeComponent();
        }

        private void HistoryForm_Load(object sender, EventArgs e)
        {
            LibraryData.Run(delegate { OpenHistory(); });
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void btnRecordSearch_Click(object sender, EventArgs e)
        {
            LibraryData.Run(delegate { LoadRecords(); });
        }

        private void btnRecordReset_Click(object sender, EventArgs e)
        {
            LibraryData.Run(delegate { cmbStatusFilter.SelectedIndex = 0; txtRecordSearch.Clear(); LoadRecords(); });
        }

        private void btnShowHistory_Click(object sender, EventArgs e)
        {
            LibraryData.Run(delegate { LoadMemberHistory(); });
        }

        private void btnRefreshOverdue_Click(object sender, EventArgs e)
        {
            LibraryData.Run(delegate { LoadOverdue(); });
        }

        private void OpenHistory()
        {
            cmbStatusFilter.SelectedIndex = 0;
            foreach (var row in LibraryData.Read(LibraryData.Members + " ORDER BY m.FullName,m.MemberId"))
                cmbHistMember.Items.Add(new RecordChoice(row, row[1] + " (#" + row[0] + ")"));
            LoadRecords();
            LoadOverdue();
        }

        private void LoadRecords()
        {
            string search = "%" + txtRecordSearch.Text.Trim() + "%";
            var rows = LibraryData.Read(LibraryData.Loans + @" WHERE (@p1='All' OR Status=@p1)
                AND (MemberName LIKE @p0 OR BookTitle LIKE @p0) ORDER BY BorrowDate DESC,RecordId DESC",
                search, cmbStatusFilter.SelectedIndex < 0 ? "All" : cmbStatusFilter.Text);
            dgvRecords.Rows.Clear();
            foreach (var row in rows)
                dgvRecords.Rows.Add(row[0], row[1], row[2], LibraryData.Date(row[3]), LibraryData.Date(row[4]),
                    LibraryData.Date(row[5]), LibraryData.Money(Convert.ToDecimal(row[6])), row[7]);
        }

        private void LoadMemberHistory()
        {
            if (cmbHistMember.SelectedItem is not RecordChoice member)
                throw new BusinessRuleException("Select a member first.");
            var rows = LibraryData.Read(LibraryData.Loans + " WHERE MemberId=@p0 ORDER BY BorrowDate DESC,RecordId DESC",
                member.Values[0]);
            dgvMemberHistory.Rows.Clear();
            decimal total = 0;
            foreach (var row in rows)
            {
                decimal fine = Convert.ToDecimal(row[6]);
                total += fine;
                dgvMemberHistory.Rows.Add(row[0], row[2], LibraryData.Date(row[3]), LibraryData.Date(row[4]),
                    LibraryData.Date(row[5]), LibraryData.Money(fine), row[7]);
            }
            lblHistSummary.Text = "Books borrowed: " + rows.Count + "  |  Total fines: " + LibraryData.Money(total);
        }

        private void LoadOverdue()
        {
            var rows = LibraryData.Read(@"SELECT RecordId,MemberName,MemberType,BookTitle,DueDate,DaysOverdue
                FROM vw_OverdueItems ORDER BY DueDate,RecordId");
            dgvOverdue.Rows.Clear();
            decimal total = 0;
            foreach (var row in rows)
            {
                decimal fine = Convert.ToInt32(row[5]) * LoanRules.For(Convert.ToString(row[2])).FinePerDay;
                total += fine;
                dgvOverdue.Rows.Add(row[0], row[1], row[2], row[3], LibraryData.Date(row[4]), row[5], LibraryData.Money(fine));
            }
            lblOverdueSummary.Text = "Overdue items: " + rows.Count + "  |  Total fines due: " + LibraryData.Money(total);
        }

        private void lblFormSubtitle_Click(object sender, EventArgs e) { }

    
    }
}
