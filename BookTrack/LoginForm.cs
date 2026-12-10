using MySqlConnector;

namespace BookTrack
{
    public partial class LoginForm : Form
    {
        private readonly AuthService _auth = new AuthService();

        public LoginForm()
        {
            InitializeComponent();

        }

        private void LoginForm_Load(object sender, EventArgs e)
        {
            // Friendly warning instead of a crash if MySQL is not running.
            string error;
            if (!DatabaseHelper.TestConnection(out error))
            {
                ShowError("Cannot connect to the database. Make sure MySQL is running.");
            }
            txtUsername.Focus();
        }

        private void btnLogin_Click(object sender, EventArgs e)
        {
            lblError.Visible = false;

            try
            {
                User user = _auth.Login(txtUsername.Text, txtPassword.Text);

                if (user == null)
                {
                    ShowError("Invalid username or password.");
                    txtPassword.Clear();
                    txtPassword.Focus();
                    return;
                }

                Session.CurrentUser = user;
                OpenMainForm();
            }
            catch (BusinessRuleException ex)
            {
                ShowError(ex.Message);
            }
            catch (MySqlException)
            {
                ShowError("Cannot connect to the database. Make sure MySQL is running.");
            }
            catch (Exception ex)
            {
                ShowError("Unexpected error: " + ex.Message);
            }
        }

        private void OpenMainForm()
        {
            MainForm main = new MainForm();

            // When the main window closes: if the user logged out, show the login again;
            // if they closed the window with X, exit the whole program.
            main.FormClosed += (s, args) =>
            {
                if (Session.IsLoggedIn)
                {
                    Close();
                }
                else
                {
                    txtUsername.Clear();
                    txtPassword.Clear();
                    chkShowPassword.Checked = false;
                    lblError.Visible = false;
                    Show();
                    txtUsername.Focus();
                }
            };

            Hide();
            main.Show();
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void chkShowPassword_CheckedChanged(object sender, EventArgs e)
        {
            txtPassword.UseSystemPasswordChar = !chkShowPassword.Checked;
        }

        private void ShowError(string message)
        {
            lblError.Text = message;
            lblError.Visible = true;
        }

        private void lblBrand_Click(object sender, EventArgs e)
        {

        }

    }
}
