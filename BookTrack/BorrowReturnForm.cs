namespace BookTrack
{
    public partial class BorrowReturnForm : Form
    {
        private int selectedLoan;
        private DateTime selectedDue;
        private string selectedType;
        private readonly bool startOnReturn;
        public BorrowReturnForm() : this(false) { }

        public BorrowReturnForm(bool startOnReturn)
        {
            InitializeComponent();
            this.startOnReturn = startOnReturn;
        }

        private void BorrowReturnForm_Load(object sender, EventArgs e)
        {
            LibraryData.Run(delegate { OpenLoans(); });
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void btnBorrow_Click(object sender, EventArgs e)
        {
            LibraryData.Run(delegate { BorrowBook(); });
        }

        private void btnClearBorrow_Click(object sender, EventArgs e)
        {
            ClearBorrow();
        }

        private void btnReturn_Click(object sender, EventArgs e)
        {
            LibraryData.Run(delegate { ReturnBook(); });
        }

        private void btnReturnSearch_Click(object sender, EventArgs e)
        {
            LibraryData.Run(delegate { LoadReturns(); });
        }

        private void btnReturnShowAll_Click(object sender, EventArgs e)
        {
            LibraryData.Run(delegate { txtReturnSearch.Clear(); LoadReturns(); });
        }

        private void cmbMember_SelectedIndexChanged(object sender, EventArgs e)
        {
            ShowMember();
        }

        private void cmbBook_SelectedIndexChanged(object sender, EventArgs e)
        {
            ShowBook();
        }

        private void dtpBorrowDate_ValueChanged(object sender, EventArgs e)
        {
            ShowMember();
        }

        private void dtpReturnDate_ValueChanged(object sender, EventArgs e)
        {
            ShowFine();
        }

        private void dgvActiveLoans_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            SelectLoan(e.RowIndex);
        }

        private void OpenLoans()
        {
            dtpBorrowDate.Value = DateTime.Today;
            dtpReturnDate.Value = DateTime.Today;
            ReloadChoices();
            LoadReturns();
            tabBorrowReturn.SelectedTab = startOnReturn ? tabReturn : tabBorrow;
        }

        private void ReloadChoices()
        {
            cmbMember.Items.Clear();
            cmbBook.Items.Clear();
            foreach (var row in LibraryData.Read(LibraryData.Members + " ORDER BY m.FullName,m.MemberId"))
                cmbMember.Items.Add(new RecordChoice(row, row[1] + " (#" + row[0] + ")"));
            foreach (var row in LibraryData.Read("SELECT BookId,Title,Author,COALESCE(Category,''),CopiesAvailable FROM Books ORDER BY Title,BookId"))
                cmbBook.Items.Add(new RecordChoice(row, row[1] + " — " + row[2]));
            ClearBorrow();
        }

        private void ClearBorrow()
        {
            cmbMember.SelectedIndex = -1;
            cmbBook.SelectedIndex = -1;
            ShowMember();
            ShowBook();
        }

        private void ShowMember()
        {
            var member = cmbMember.SelectedItem as RecordChoice;
            string type = member == null ? null : Convert.ToString(member.Values[3]);
            LoanRules rules = type == null ? null : LoanRules.For(type);
            lblMemberTypeValue.Text = type ?? "-";
            lblLoanLimitValue.Text = rules == null ? "-" : rules.Limit.ToString();
            lblLoanPeriodValue.Text = rules == null ? "-" : rules.Period + " days";
            lblFinePerDayValue.Text = rules == null ? "-" : LibraryData.Money(rules.FinePerDay);
            lblActiveLoansValue.Text = member == null ? "-" : member.Values[4] + " / " + rules.Limit;
            dtpDueDate.Value = dtpBorrowDate.Value.Date.AddDays(rules == null ? 0 : rules.Period);
        }

        private void ShowBook()
        {
            var book = cmbBook.SelectedItem as RecordChoice;
            lblBookAuthorValue.Text = book == null ? "-" : Convert.ToString(book.Values[2]);
            lblBookCategoryValue.Text = book == null ? "-" : Convert.ToString(book.Values[3]);
            lblCopiesAvailableValue.Text = book == null ? "-" : Convert.ToString(book.Values[4]);
        }

        private void BorrowBook()
        {
            if (cmbMember.SelectedItem is not RecordChoice member || cmbBook.SelectedItem is not RecordChoice book)
                throw new BusinessRuleException("Select a member and a book first.");
            LoanService.Borrow(Convert.ToInt32(member.Values[0]), Convert.ToInt32(book.Values[0]), dtpBorrowDate.Value);
            MessageBox.Show("Book borrowed.");
            ReloadChoices();
            LoadReturns();
        }

        private void LoadReturns()
        {
            var rows = LibraryData.Read(LibraryData.Loans + @" WHERE ReturnDate IS NULL
                AND (MemberName LIKE @p0 OR BookTitle LIKE @p0) ORDER BY DueDate,RecordId", "%" + txtReturnSearch.Text.Trim() + "%");
            dgvActiveLoans.Rows.Clear();
            selectedLoan = 0;
            foreach (var row in rows)
            {
                int late = Math.Max(0, (dtpReturnDate.Value.Date - ((DateTime)row[4]).Date).Days);
                int index = dgvActiveLoans.Rows.Add(row[0], row[1], row[2], LibraryData.Date(row[3]), LibraryData.Date(row[4]), late);
                dgvActiveLoans.Rows[index].Tag = row;
            }
            dgvActiveLoans.ClearSelection();
            ShowFine();
        }

        private void SelectLoan(int index)
        {
            if (index < 0) return;
            var row = (object[])dgvActiveLoans.Rows[index].Tag;
            selectedLoan = Convert.ToInt32(row[0]);
            selectedDue = (DateTime)row[4];
            selectedType = Convert.ToString(row[8]);
            ShowFine();
        }

        private void ShowFine()
        {
            lblDaysLateValue.Text = (selectedLoan == 0 ? 0 :
                Math.Max(0, (dtpReturnDate.Value.Date - selectedDue.Date).Days)).ToString();
            lblFineValue.Text = LibraryData.Money(selectedLoan == 0 ? 0 :
                LoanRules.For(selectedType).ComputeFine(selectedDue, dtpReturnDate.Value));
        }

        private void ReturnBook()
        {
            if (selectedLoan == 0) throw new BusinessRuleException("Select an active loan first.");
            decimal fine = LoanService.Return(selectedLoan, dtpReturnDate.Value);
            MessageBox.Show("Book returned. Fine due: " + LibraryData.Money(fine));
            ReloadChoices();
            LoadReturns();
        }

     
    }
}
