using MedicalRegistry.Data;
using MedicalRegistry.Models;
using MedicalRegistry.Services;

namespace MedicalRegistry.Forms;

public class AuditLogControl : UserControl
{
    private readonly UserSession _session;
    private readonly AuditService _audit;
    private DataGridView _grid = null!;
    private TextBox _txtSearch = null!;

    public AuditLogControl(UserSession session, AppDbContext db, AuditService audit)
    {
        _session = session;
        _audit = audit;
        Build();
        Load();
        _audit.Log(AuditAction.ViewAuditLog, true, "Opened audit log viewer", "AuditLog", session);
    }

    private void Build()
    {
        var lbl = new Label
        {
            Text = "Журнал аудиту",
            Font = new Font("Segoe UI", 14, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 90, 168),
            Dock = DockStyle.Top, Height = 40
        };

        var pnlBar = new Panel { Dock = DockStyle.Top, Height = 44 };
        var lblS = new Label { Text = "Пошук:", Left = 0, Top = 12, Width = 60, Font = new Font("Segoe UI", 9) };
        _txtSearch = new TextBox { Left = 64, Top = 8, Width = 200, Height = 28, Font = new Font("Segoe UI", 10) };
        var btnSearch = new Button
        {
            Text = "🔍", Left = 272, Top = 6, Width = 36, Height = 32,
            Font = new Font("Segoe UI", 10), FlatStyle = FlatStyle.Flat
        };
        btnSearch.Click += (s, e) => Load(_txtSearch.Text.Trim());

        var btnRefresh = new Button
        {
            Text = "↻ Оновити", Left = 316, Top = 6, Width = 100, Height = 32,
            Font = new Font("Segoe UI", 9), FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(30, 90, 168), ForeColor = Color.White
        };
        btnRefresh.FlatAppearance.BorderSize = 0;
        btnRefresh.Click += (s, e) => Load(_txtSearch.Text.Trim());
        pnlBar.Controls.AddRange(new Control[] { lblS, _txtSearch, btnSearch, btnRefresh });

        _grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true, AllowUserToAddRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White, BorderStyle = BorderStyle.None,
            RowHeadersVisible = false, Font = new Font("Consolas", 9)
        };
        _grid.Columns.AddRange(new DataGridViewColumn[]
        {
            new DataGridViewTextBoxColumn { Name = "Timestamp", HeaderText = "Час",        FillWeight = 14 },
            new DataGridViewTextBoxColumn { Name = "Username",  HeaderText = "Користувач", FillWeight = 12 },
            new DataGridViewTextBoxColumn { Name = "Role",      HeaderText = "Роль",       FillWeight = 10 },
            new DataGridViewTextBoxColumn { Name = "Action",    HeaderText = "Дія",        FillWeight = 16 },
            new DataGridViewTextBoxColumn { Name = "Target",    HeaderText = "Об'єкт",     FillWeight = 12 },
            new DataGridViewTextBoxColumn { Name = "Success",   HeaderText = "Результат",  FillWeight = 8  },
            new DataGridViewTextBoxColumn { Name = "Details",   HeaderText = "Деталі",     FillWeight = 28 },
        });

        Controls.AddRange(new Control[] { _grid, pnlBar, lbl });
    }

    private void Load(string? searchUser = null)
    {
        var logs = string.IsNullOrEmpty(searchUser)
            ? _audit.GetAll(1, 300)
            : _audit.Search(searchUser, null, null, null);

        _grid.Rows.Clear();
        foreach (var l in logs)
        {
            var row = _grid.Rows[_grid.Rows.Add(
                l.Timestamp.ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss"),
                l.Username, l.UserRole,
                l.Action.ToString(),
                l.TargetEntity,
                l.Success ? "✓" : "✗",
                l.Details)];

            row.DefaultCellStyle.BackColor = l.Success
                ? (l.Action == AuditAction.LoginFailed || l.Action == AuditAction.AccessDenied
                    ? Color.FromArgb(255, 240, 200) : Color.White)
                : Color.FromArgb(255, 220, 220);
        }
    }
}
