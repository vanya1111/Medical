using MedicalRegistry.Data;
using MedicalRegistry.Models;
using MedicalRegistry.Services;

namespace MedicalRegistry.Forms;

public class UsersControl : UserControl
{
    private readonly UserSession _session;
    private readonly AppDbContext _db;
    private readonly UserService _userService;
    private DataGridView _grid = null!;
    private List<User> _users = new();

    public UsersControl(UserSession session, AppDbContext db, UserService userService)
    {
        _session = session;
        _db = db;
        _userService = userService;
        Build();
        Load();
    }

    private void Build()
    {
        var lbl = new Label
        {
            Text = "Управління користувачами",
            Font = new Font("Segoe UI", 14, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 90, 168),
            Dock = DockStyle.Top, Height = 40
        };

        var pnlBar = new Panel { Dock = DockStyle.Top, Height = 44 };
        var btnAdd = new Button { Text = "➕ Новий", Left = 0, Top = 6, Width = 100, Height = 32, Font = new Font("Segoe UI", 9), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(34, 139, 34), ForeColor = Color.White };
        btnAdd.FlatAppearance.BorderSize = 0;
        btnAdd.Click += BtnAdd_Click;

        var btnEdit = new Button { Text = "✏ Редагувати", Left = 108, Top = 6, Width = 120, Height = 32, Font = new Font("Segoe UI", 9), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(30, 90, 168), ForeColor = Color.White };
        btnEdit.FlatAppearance.BorderSize = 0;
        btnEdit.Click += BtnEdit_Click;

        var btnPwd = new Button { Text = "🔑 Пароль", Left = 236, Top = 6, Width = 110, Height = 32, Font = new Font("Segoe UI", 9), FlatStyle = FlatStyle.Flat, BackColor = Color.Orange, ForeColor = Color.White };
        btnPwd.FlatAppearance.BorderSize = 0;
        btnPwd.Click += BtnPwd_Click;

        pnlBar.Controls.AddRange(new Control[] { btnAdd, btnEdit, btnPwd });

        _grid = new DataGridView
        {
            Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White, BorderStyle = BorderStyle.None,
            RowHeadersVisible = false, Font = new Font("Segoe UI", 10),
            AllowUserToResizeRows = false
        };
        _grid.RowTemplate.Height = 30;
        _grid.Columns.AddRange(new DataGridViewColumn[]
        {
            new DataGridViewTextBoxColumn { Name = "Id",       HeaderText = "ID",       FillWeight = 6 },
            new DataGridViewTextBoxColumn { Name = "Username", HeaderText = "Логін",    FillWeight = 15 },
            new DataGridViewTextBoxColumn { Name = "FullName", HeaderText = "ПІБ",      FillWeight = 28 },
            new DataGridViewTextBoxColumn { Name = "Role",     HeaderText = "Роль",     FillWeight = 12 },
            new DataGridViewTextBoxColumn { Name = "Email",    HeaderText = "Email",    FillWeight = 25 },
            new DataGridViewTextBoxColumn { Name = "Active",   HeaderText = "Статус",   FillWeight = 10 },
            new DataGridViewTextBoxColumn { Name = "Created",  HeaderText = "Створено", FillWeight = 14 },
        });

        Controls.AddRange(new Control[] { _grid, pnlBar, lbl });
    }

    private void Load()
    {
        _users = _userService.GetAll();
        _grid.Rows.Clear();
        foreach (var u in _users)
        {
            var row = _grid.Rows[_grid.Rows.Add(u.Id, u.Username, u.FullName, u.Role.ToString(), u.Email,
                u.IsActive ? "Активний" : "Заблокований",
                u.CreatedAt.ToLocalTime().ToString("dd.MM.yyyy"))];
            row.DefaultCellStyle.ForeColor = u.IsActive ? Color.Black : Color.Gray;
        }
    }

    private User? Selected() => _grid.SelectedRows.Count == 0 ? null
        : _users.FirstOrDefault(u => u.Id == (int)_grid.SelectedRows[0].Cells["Id"].Value);

    private void BtnAdd_Click(object? sender, EventArgs e)
    {
        var f = new AddUserForm(_session, _userService);
        if (f.ShowDialog(this) == DialogResult.OK) Load();
    }

    private void BtnEdit_Click(object? sender, EventArgs e)
    {
        var u = Selected();
        if (u == null) { MessageBox.Show("Оберіть користувача."); return; }

        var f = new EditUserForm(u, _session, _userService);
        if (f.ShowDialog(this) == DialogResult.OK) Load();
    }

    private void BtnPwd_Click(object? sender, EventArgs e)
    {
        var u = Selected();
        if (u == null) { MessageBox.Show("Оберіть користувача."); return; }

        var pwd = Microsoft.VisualBasic.Interaction.InputBox(
            $"Новий пароль для '{u.Username}':", "Зміна пароля", "");
        if (string.IsNullOrWhiteSpace(pwd)) return;

        var (ok, err) = _userService.ChangePassword(u.Id, pwd, _session);
        if (ok) MessageBox.Show("Пароль змінено!", "Успіх");
        else MessageBox.Show(err, "Помилка");
    }
}
