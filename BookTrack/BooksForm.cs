using MySqlConnector;

namespace BookTrack
{
    public partial class BooksForm : Form
    {
        private readonly BookService _service = new BookService();
        private int _selectedBookId = 0;   // 0 means no book is selected
        private string lastCopiesText = "0";

        public BooksForm()
        {
            InitializeComponent();
            btnAddBook.CausesValidation = false;
            btnUpdateBook.CausesValidation = false;

        }

        private void Copies_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && (e.KeyChar < '0' || e.KeyChar > '9'))
                e.Handled = true;
        }

        private void Copies_TextChanged(object sender, EventArgs e)
        {
            string text = nudCopies.Text;
            if (text.All(character => character >= '0' && character <= '9'))
            {
                lastCopiesText = text;
                return;
            }

            nudCopies.Text = lastCopiesText;
            nudCopies.Select(nudCopies.Text.Length, 0);
        }

        private int ReadCopies()
        {
            if (!int.TryParse(nudCopies.Text, out int copies) || copies < 0 || copies > 1000)
                throw new BusinessRuleException("Enter a whole number from 0 to 1000 for available copies.");
            return copies;
        }

        // ---------- form events ----------

        private void BooksForm_Load(object sender, EventArgs e)
        {
            // Only an Admin may delete; hide the button for a Librarian.
            btnDeleteBook.Visible = Session.CurrentUser != null && Session.CurrentUser.CanDeleteRecords();

            ClearForm();
            Execute(() => LoadBooks(""));
        }

        private void btnAddBook_Click(object sender, EventArgs e)
        {
            Execute(() =>
            {
                _service.Add(txtBookTitle.Text, txtAuthor.Text, SelectedCategory(), ReadCopies());
                MessageBox.Show("Book added successfully.", "BookTrack", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadBooks("");
                ClearForm();
            });
        }

        private void btnUpdateBook_Click(object sender, EventArgs e)
        {
            Execute(() =>
            {
                _service.Update(_selectedBookId, txtBookTitle.Text, txtAuthor.Text, SelectedCategory(), ReadCopies());
                MessageBox.Show("Book updated successfully.", "BookTrack", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadBooks(txtSearchBook.Text);
                ClearForm();
            });
        }

        private void btnDeleteBook_Click(object sender, EventArgs e)
        {
            if (_selectedBookId <= 0)
            {
                Warn("Select a book from the list first.");
                return;
            }

            DialogResult answer = MessageBox.Show(
                "Delete \"" + txtBookTitle.Text + "\"? This cannot be undone.",
                "Confirm delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (answer != DialogResult.Yes)
                return;

            Execute(() =>
            {
                _service.Delete(_selectedBookId);
                MessageBox.Show("Book deleted.", "BookTrack", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadBooks(txtSearchBook.Text);
                ClearForm();
            });
        }

        private void btnShowAllBooks_Click(object sender, EventArgs e)
        {
            txtSearchBook.Clear();
            Execute(() => LoadBooks(""));
        }

        private void txtSearchBook_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                Execute(() => LoadBooks(txtSearchBook.Text));
            }
        }

        private void dgvBooks_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
                return;   // header clicked

            DataGridViewRow row = dgvBooks.Rows[e.RowIndex];

            _selectedBookId = Convert.ToInt32(row.Cells["colBooksBookID"].Value);
            txtBookId.Text = _selectedBookId.ToString();
            txtBookTitle.Text = Convert.ToString(row.Cells["colBooksTitle"].Value);
            txtAuthor.Text = Convert.ToString(row.Cells["colBooksAuthor"].Value);
            SetCategory(Convert.ToString(row.Cells["colBooksCategory"].Value));
            decimal savedCopies = Convert.ToDecimal(row.Cells["colBooksCopies"].Value);
            nudCopies.Maximum = Math.Max(1000, savedCopies);
            nudCopies.Value = savedCopies;

            SetEditMode(true);
        }

        // ---------- helpers ----------

        private void LoadBooks(string keyword)
        {
            List<Book> books = _service.Search(keyword);

            dgvBooks.Rows.Clear();
            foreach (Book b in books)
            {
                dgvBooks.Rows.Add(b.BookId, b.Title, b.Author, b.Category, b.CopiesAvailable);
            }
            dgvBooks.ClearSelection();

            lblBookCount.Text = string.IsNullOrWhiteSpace(keyword)
                ? "Total books: " + books.Count
                : "Found " + books.Count + " book(s)";
        }

        private void ClearForm()
        {
            _selectedBookId = 0;
            txtBookId.Clear();
            txtBookTitle.Clear();
            txtAuthor.Clear();
            cmbCategory.SelectedIndex = -1;
            nudCopies.Value = 0;
            nudCopies.Maximum = 1000;
            dgvBooks.ClearSelection();
            SetEditMode(false);
            txtBookTitle.Focus();
        }

        /// <summary>
        /// When a book is selected: Update and Delete are on, Add is off.
        /// When nothing is selected: only Add is on.
        /// </summary>
        private void SetEditMode(bool bookSelected)
        {
            btnAddBook.Enabled = !bookSelected;
            btnUpdateBook.Enabled = bookSelected;
            btnDeleteBook.Enabled = bookSelected;
        }

        private string SelectedCategory()
        {
            return cmbCategory.SelectedItem == null ? "" : cmbCategory.SelectedItem.ToString();
        }

        private void SetCategory(string category)
        {
            if (string.IsNullOrEmpty(category))
            {
                cmbCategory.SelectedIndex = -1;
                return;
            }

            int index = cmbCategory.FindStringExact(category);
            if (index < 0)
            {
                cmbCategory.Items.Add(category);   // category not in the default list
                index = cmbCategory.Items.Count - 1;
            }
            cmbCategory.SelectedIndex = index;
        }

        private void Warn(string message)
        {
            MessageBox.Show(message, "BookTrack", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        /// <summary>
        /// Runs an action and turns expected problems into friendly messages
        /// so the program never crashes.
        /// </summary>
        private void Execute(Action action)
        {
            try
            {
                action();
            }
            catch (BusinessRuleException ex)
            {
                Warn(ex.Message);
            }
            catch (MySqlException ex)
            {
                MessageBox.Show(
                    "A database error occurred. Make sure MySQL is running.\n\nDetails: " + ex.Message,
                    "Database error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Unexpected error: " + ex.Message, "BookTrack",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnClearBook_Click(object sender, EventArgs e)
        {
            ClearForm();
        }

        private void btnSearchBook_Click(object sender, EventArgs e)
        {
            Execute(() => LoadBooks(txtSearchBook.Text));
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
