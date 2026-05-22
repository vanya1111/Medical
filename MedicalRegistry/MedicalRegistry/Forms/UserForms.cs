using MedicalRegistry.Models;
using MedicalRegistry.Services;

namespace MedicalRegistry.Forms;

public class AddUserForm : Form
{
    private readonly UserSession _session;
    private readonly UserService _userService;
    private TextBox _txtUsername = null!, _txtFullName = null!, _txtEmail = null!, _txtPassword = null!;
    private ComboBox _cmbRole = null!;

    public AddUserForm(UserSession session, UserService userService)
    {
        _session = session;
        _userService = userService;
        Build();
    }

    private void Build()
    {
        Text = "Новий користувач";
        Size = new Size(420, 380);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Padding = new Padding(20);
        BackColor = Color.FromArgb(248, 250, 255);

        int y = 20;
        Control Pair(string label, Control ctrl)
        {
            var lbl = new Label { Text = label, Left = 20, Top = y, Width = 100, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            ctrl.Left = 124; ctrl.Top = y; ctrl.Width = 250; ctrl.Font = new Font("Segoe UI", 10);
            y += 42;
            Controls.AddRange(new Control[] { lbl, ctrl });
            return ctrl;
        }

        _txtUsername = (TextBox)Pair("Логін:", new TextBox());
        _txtFullName = (TextBox)Pair("ПІБ:", new TextBox());
        _txtEmail    = (TextBox)Pair("Email:", new TextBox());
        _txtPassword = (TextBox)Pair("Пароль:", new TextBox { UseSystemPasswordChar = true });
        _cmbRole     = (ComboBox)Pair("Роль:", new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList });
        _cmbRole.Items.AddRange(new[] { "Doctor", "Patient" });
        _cmbRole.SelectedIndex = 0;

        var btnSave = new Button { Text = "Зберегти", Left = 124, Top = y, Width = 120, Height = 36, Font = new Font("Segoe UI", 10), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(30, 90, 168), ForeColor = Color.White };
        btnSave.FlatAppearance.BorderSize = 0;
        btnSave.Click += (s, e) =>
        {
            if (!Enum.TryParse<UserRole>(_cmbRole.SelectedItem?.ToString(), out var role)) return;
            var (ok, err) = _userService.CreateUser(_txtUsername.Text, _txtPassword.Text, _txtFullName.Text, _txtEmail.Text, role, _session);
            if (ok) { DialogResult = DialogResult.OK; Close(); }
            else MessageBox.Show(err, "Помилка");
        };
        Controls.Add(btnSave);
    }
}

public class EditUserForm : Form
{
    private readonly User _user;
    private readonly UserSession _session;
    private readonly UserService _userService;
    private TextBox _txtFullName = null!, _txtEmail = null!;
    private CheckBox _chkActive = null!;

    public EditUserForm(User user, UserSession session, UserService userService)
    {
        _user = user;
        _session = session;
        _userService = userService;
        Build();
    }

    private void Build()
    {
        Text = $"Редагування: {_user.Username}";
        Size = new Size(420, 280);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.FromArgb(248, 250, 255);

        int y = 20;
        void Row(string label, Control ctrl)
        {
            Controls.Add(new Label { Text = label, Left = 20, Top = y, Width = 100, Font = new Font("Segoe UI", 9, FontStyle.Bold) });
            ctrl.Left = 124; ctrl.Top = y; ctrl.Width = 260; ctrl.Font = new Font("Segoe UI", 10);
            Controls.Add(ctrl);
            y += 42;
        }

        _txtFullName = new TextBox { Text = _user.FullName };
        _txtEmail = new TextBox { Text = _user.Email };
        Row("ПІБ:", _txtFullName);
        Row("Email:", _txtEmail);
        _chkActive = new CheckBox { Text = "Активний", Left = 124, Top = y, Checked = _user.IsActive, Font = new Font("Segoe UI", 10) };
        Controls.Add(_chkActive);
        y += 42;

        var btnSave = new Button { Text = "Зберегти", Left = 124, Top = y, Width = 120, Height = 36, Font = new Font("Segoe UI", 10), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(30, 90, 168), ForeColor = Color.White };
        btnSave.FlatAppearance.BorderSize = 0;
        btnSave.Click += (s, e) =>
        {
            var (ok, err) = _userService.UpdateUser(_user.Id, _txtFullName.Text, _txtEmail.Text, _chkActive.Checked, _session);
            if (ok) { DialogResult = DialogResult.OK; Close(); }
            else MessageBox.Show(err, "Помилка");
        };
        Controls.Add(btnSave);
        ClientSize = new Size(420, y + 60);
    }
}
