using MedicalRegistry.Models;
using MedicalRegistry.Services;

namespace MedicalRegistry.Forms;

public class LoginForm : Form
{
    private readonly AuthService _auth;

    private TextBox _txtUsername = null!;
    private TextBox _txtPassword = null!;
    private Button _btnLogin = null!;
    private Label _lblError = null!;
    private CheckBox _chkShow = null!;

    public UserSession? Session { get; private set; }

    public LoginForm(AuthService auth)
    {
        _auth = auth;
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        Text = "Реєстр медичних записів — Вхід";
        Size = new Size(440, 420);
        MinimumSize = new Size(440, 420);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        BackColor = Color.FromArgb(245, 248, 255);

        // ── Header ──────────────────────────────────────────────────
        var pnlTitle = new Panel
        {
            Dock = DockStyle.Top,
            Height = 90,
            BackColor = Color.FromArgb(30, 90, 168)
        };
        var lblIcon = new Label
        {
            Text = "🏥",
            Font = new Font("Segoe UI", 28),
            ForeColor = Color.White,
            AutoSize = false,
            Width = 50, Height = 90,
            Left = 0,
            TextAlign = ContentAlignment.MiddleCenter
        };
        var lblTitle = new Label
        {
            Text = "Медичний реєстр",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 18, FontStyle.Bold),
            AutoSize = false,
            Left = 50, Top = 0,
            Width = 340, Height = 90,
            TextAlign = ContentAlignment.MiddleLeft
        };
        pnlTitle.Controls.AddRange(new Control[] { lblIcon, lblTitle });

        // ── Form body ────────────────────────────────────────────────
        var pnlBody = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(40, 24, 40, 24),
            ColumnCount = 1,
            RowCount = 7,
            BackColor = Color.FromArgb(245, 248, 255)
        };
        pnlBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        pnlBody.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));  // label
        pnlBody.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));  // input
        pnlBody.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));  // gap
        pnlBody.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));  // label
        pnlBody.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));  // input
        pnlBody.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));  // checkbox + error
        pnlBody.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // button

        Label Lbl(string t) => new()
        {
            Text = t,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            ForeColor = Color.FromArgb(50, 80, 130),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.BottomLeft
        };

        _txtUsername = new TextBox
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 12),
            BorderStyle = BorderStyle.FixedSingle,
            TabIndex = 0
        };

        _txtPassword = new TextBox
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 12),
            UseSystemPasswordChar = true,
            BorderStyle = BorderStyle.FixedSingle,
            TabIndex = 1
        };

        var pnlCheck = new Panel { Dock = DockStyle.Fill };
        _chkShow = new CheckBox
        {
            Text = "Показати пароль",
            Font = new Font("Segoe UI", 9),
            ForeColor = Color.FromArgb(80, 80, 80),
            Left = 0, Top = 4,
            AutoSize = true
        };
        _chkShow.CheckedChanged += (s, e) => _txtPassword.UseSystemPasswordChar = !_chkShow.Checked;

        _lblError = new Label
        {
            Font = new Font("Segoe UI", 9),
            ForeColor = Color.Crimson,
            Text = "",
            Top = 4,
            AutoSize = true,
            Left = 0
        };
        _lblError.Left = 200;
        pnlCheck.Controls.AddRange(new Control[] { _chkShow, _lblError });

        var pnlBtn = new Panel { Dock = DockStyle.Fill };
        _btnLogin = new Button
        {
            Text = "Увійти",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 12, FontStyle.Bold),
            BackColor = Color.FromArgb(30, 90, 168),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
            TabIndex = 2
        };
        _btnLogin.FlatAppearance.BorderSize = 0;
        _btnLogin.FlatAppearance.MouseOverBackColor = Color.FromArgb(20, 70, 148);
        _btnLogin.Click += BtnLogin_Click;
        pnlBtn.Controls.Add(_btnLogin);

        pnlBody.Controls.Add(Lbl("Логін:"),     0, 0);
        pnlBody.Controls.Add(_txtUsername,       0, 1);
        pnlBody.Controls.Add(new Panel(),        0, 2); // spacer
        pnlBody.Controls.Add(Lbl("Пароль:"),    0, 3);
        pnlBody.Controls.Add(_txtPassword,       0, 4);
        pnlBody.Controls.Add(pnlCheck,           0, 5);
        pnlBody.Controls.Add(pnlBtn,             0, 6);

        Controls.AddRange(new Control[] { pnlBody, pnlTitle });

        KeyPreview = true;
        KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) BtnLogin_Click(s, e); };
        Load += (s, e) => _txtUsername.Focus();
    }

    private void BtnLogin_Click(object? sender, EventArgs e)
    {
        _lblError.Text = "";
        var username = _txtUsername.Text.Trim();
        var password = _txtPassword.Text;

        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            _lblError.Text = "Введіть логін та пароль.";
            return;
        }

        if (_auth.IsLockedOut(username))
        {
            _lblError.Text = _auth.GetLockoutMessage(username);
            return;
        }

        _btnLogin.Enabled = false;
        _btnLogin.Text = "Перевірка...";

        var session = _auth.Login(username, password);

        _btnLogin.Enabled = true;
        _btnLogin.Text = "Увійти";

        if (session == null)
        {
            _lblError.Text = "Невірний логін або пароль.";
            _txtPassword.Clear();
            _txtPassword.Focus();
            return;
        }

        Session = session;
        DialogResult = DialogResult.OK;
        Close();
    }
}
