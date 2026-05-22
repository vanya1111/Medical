using MedicalRegistry.Data;
using MedicalRegistry.Models;
using MedicalRegistry.Services;

namespace MedicalRegistry.Forms;

public class PatientsControl : UserControl
{
    private readonly UserSession _session;
    private readonly AppDbContext _db;
    private readonly AuditService _audit;
    private readonly MedicalRecordService _recordService;
    private readonly UserService _userService;

    private DataGridView _grid = null!;
    private List<User> _patients = new();

    public PatientsControl(UserSession session, AppDbContext db, AuditService audit,
        MedicalRecordService recordService, UserService userService)
    {
        _session = session;
        _db = db;
        _audit = audit;
        _recordService = recordService;
        _userService = userService;
        Build();
        LoadPatients();
    }

    private void Build()
    {
        var lblTitle = new Label
        {
            Text = "Список пацієнтів",
            Font = new Font("Segoe UI", 14, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 90, 168),
            Dock = DockStyle.Top,
            Height = 40
        };

        var pnlToolbar = new Panel { Dock = DockStyle.Top, Height = 44 };
        var btnView = new Button
        {
            Text = "📋 Переглянути записи",
            Left = 0, Top = 6, Width = 180, Height = 32,
            Font = new Font("Segoe UI", 9),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(30, 90, 168),
            ForeColor = Color.White
        };
        btnView.FlatAppearance.BorderSize = 0;
        btnView.Click += BtnView_Click;

        Button? btnAdd = null;
        if (_session.IsDoctor || _session.IsAdmin)
        {
            btnAdd = new Button
            {
                Text = "➕ Додати запис",
                Left = 188, Top = 6, Width = 150, Height = 32,
                Font = new Font("Segoe UI", 9),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(34, 139, 34),
                ForeColor = Color.White
            };
            btnAdd.FlatAppearance.BorderSize = 0;
            btnAdd.Click += BtnAdd_Click;
        }

        pnlToolbar.Controls.Add(btnView);
        if (btnAdd != null) pnlToolbar.Controls.Add(btnAdd);

        _grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            RowHeadersVisible = false,
            Font = new Font("Segoe UI", 10)
        };
        _grid.Columns.AddRange(new DataGridViewColumn[]
        {
            new DataGridViewTextBoxColumn { Name = "Id", HeaderText = "ID", Width = 50, FillWeight = 5 },
            new DataGridViewTextBoxColumn { Name = "FullName", HeaderText = "ПІБ пацієнта", FillWeight = 40 },
            new DataGridViewTextBoxColumn { Name = "Email", HeaderText = "Email", FillWeight = 30 },
            new DataGridViewTextBoxColumn { Name = "Active", HeaderText = "Статус", FillWeight = 15 },
            new DataGridViewTextBoxColumn { Name = "LastLogin", HeaderText = "Останній вхід", FillWeight = 20 },
        });
        _grid.DoubleClick += BtnView_Click;

        Controls.AddRange(new Control[] { _grid, pnlToolbar, lblTitle });
        _audit.Log(AuditAction.ViewPatientList, true, "Opened patients list", "PatientList", _session);
    }

    private void LoadPatients()
    {
        _patients = _userService.GetByRole(UserRole.Patient);
        _grid.Rows.Clear();
        foreach (var p in _patients)
        {
            _grid.Rows.Add(
                p.Id, p.FullName, p.Email,
                p.IsActive ? "Активний" : "Заблокований",
                p.LastLoginAt.HasValue ? p.LastLoginAt.Value.ToLocalTime().ToString("dd.MM.yyyy HH:mm") : "—");
        }
    }

    private User? SelectedPatient()
    {
        if (_grid.SelectedRows.Count == 0) return null;
        var id = (int)_grid.SelectedRows[0].Cells["Id"].Value;
        return _patients.FirstOrDefault(p => p.Id == id);
    }

    private void BtnView_Click(object? sender, EventArgs e)
    {
        var patient = SelectedPatient();
        if (patient == null) { MessageBox.Show("Оберіть пацієнта.", "Увага"); return; }

        var form = new Form
        {
            Text = $"Медичні записи — {patient.FullName}",
            Size = new Size(1200, 750),
            MinimumSize = new Size(800, 500),
            StartPosition = FormStartPosition.CenterParent
        };
        form.Load += (s, e) => form.WindowState = FormWindowState.Maximized;
        var ctrl = new RecordsControl(_session, _db, _recordService, patient.Id, patient.FullName);
        ctrl.Dock = DockStyle.Fill;
        form.Controls.Add(ctrl);
        form.ShowDialog(this);
    }

    private void BtnAdd_Click(object? sender, EventArgs e)
    {
        var patient = SelectedPatient();
        if (patient == null) { MessageBox.Show("Оберіть пацієнта.", "Увага"); return; }

        var form = new AddRecordForm(_session, _db, _recordService, patient);
        if (form.ShowDialog(this) == DialogResult.OK)
            MessageBox.Show("Запис успішно збережено!", "Успіх", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
