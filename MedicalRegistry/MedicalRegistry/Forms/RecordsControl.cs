using MedicalRegistry.Data;
using MedicalRegistry.Models;
using MedicalRegistry.Services;

namespace MedicalRegistry.Forms;

public class RecordsControl : UserControl
{
    private readonly UserSession _session;
    private readonly AppDbContext _db;
    private readonly MedicalRecordService _recordService;
    private readonly int _patientId;
    private readonly string _patientName;

    private DataGridView _grid = null!;
    private List<MedicalRecordDecrypted> _records = new();

    public RecordsControl(UserSession session, AppDbContext db,
        MedicalRecordService recordService, int patientId, string patientName)
    {
        _session = session;
        _db = db;
        _recordService = recordService;
        _patientId = patientId;
        _patientName = patientName;
        Build();
        LoadRecords();
    }

    private void Build()
    {
        var lbl = new Label
        {
            Text = $"Медичні записи: {_patientName}",
            Font = new Font("Segoe UI", 13, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 90, 168),
            Dock = DockStyle.Top,
            Height = 38
        };

        var pnlBar = new Panel { Dock = DockStyle.Top, Height = 44 };
        int btnX = 0;

        Button MakeBtn(string text, Color color, EventHandler click)
        {
            var b = new Button
            {
                Text = text, Left = btnX, Top = 6, Width = 145, Height = 32,
                Font = new Font("Segoe UI", 9), FlatStyle = FlatStyle.Flat,
                BackColor = color, ForeColor = Color.White
            };
            b.FlatAppearance.BorderSize = 0;
            b.Click += click;
            btnX += 152;
            pnlBar.Controls.Add(b);
            return b;
        }

        if (!_session.IsPatient)
            MakeBtn("➕ Новий запис", Color.FromArgb(34, 139, 34), (s, e) =>
            {
                var patient = _db.Users.Find(_patientId);
                if (patient == null) return;
                var f = new AddRecordForm(_session, _db, _recordService, patient);
                if (f.ShowDialog(this) == DialogResult.OK) LoadRecords();
            });

        MakeBtn("🔍 Деталі", Color.FromArgb(30, 90, 168), BtnDetail_Click);

        if (!_session.IsPatient)
        {
            MakeBtn("✅ Завершити", Color.FromArgb(70, 130, 180), (s, e) =>
                ChangeStatus(RecordStatus.Completed));
            MakeBtn("📦 Архівувати", Color.FromArgb(128, 0, 128), (s, e) =>
                ChangeStatus(RecordStatus.Archived));
        }

        if (_session.IsAdmin)
            MakeBtn("🗑 Видалити", Color.FromArgb(200, 40, 40), BtnDelete_Click);

        _grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToResizeRows = false,       // забороняємо розтягування рядків
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            RowHeadersVisible = false,
            Font = new Font("Segoe UI", 10),
            ColumnHeadersHeight = 36,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
        };

        // Фіксована висота рядків
        _grid.RowTemplate.Height = 30;
        _grid.RowTemplate.DefaultCellStyle.WrapMode = DataGridViewTriState.False;
        _grid.RowTemplate.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;

        // Стиль заголовків
        _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(30, 90, 168);
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        _grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10, FontStyle.Bold);
        _grid.EnableHeadersVisualStyles = false;

        _grid.Columns.AddRange(new DataGridViewColumn[]
        {
            new DataGridViewTextBoxColumn { Name = "Id",        HeaderText = "ID",         FillWeight = 4,  MinimumWidth = 40  },
            new DataGridViewTextBoxColumn { Name = "Date",      HeaderText = "Дата",       FillWeight = 10, MinimumWidth = 90  },
            new DataGridViewTextBoxColumn { Name = "Type",      HeaderText = "Тип",        FillWeight = 10, MinimumWidth = 80  },
            new DataGridViewTextBoxColumn { Name = "Doctor",    HeaderText = "Лікар",      FillWeight = 20, MinimumWidth = 160 },
            new DataGridViewTextBoxColumn { Name = "Diagnosis", HeaderText = "Діагноз",    FillWeight = 38, MinimumWidth = 200 },
            new DataGridViewTextBoxColumn { Name = "Status",    HeaderText = "Статус",     FillWeight = 11, MinimumWidth = 100 },
            new DataGridViewTextBoxColumn { Name = "Integrity", HeaderText = "Цілісність", FillWeight = 10, MinimumWidth = 90  },
        });

        // Текст зверху-зліва в клітинках
        foreach (DataGridViewColumn col in _grid.Columns)
            col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;

        _grid.DoubleClick += BtnDetail_Click;

        Controls.AddRange(new Control[] { _grid, pnlBar, lbl });
    }

    private void LoadRecords()
    {
        _records = _recordService.GetRecordsForPatient(_patientId, _session);
        _grid.Rows.Clear();
        foreach (var r in _records)
        {
            var statusText = r.Status switch
            {
                RecordStatus.Active    => "🟢 Активний",
                RecordStatus.Completed => "✅ Завершений",
                RecordStatus.Archived  => "📦 Архівний",
                _ => r.Status.ToString()
            };

            var diagText = r.Diagnosis.Length > 120
                ? r.Diagnosis[..117] + "..."
                : r.Diagnosis;

            var row = _grid.Rows[_grid.Rows.Add(
                r.Id,
                r.RecordDate.ToLocalTime().ToString("dd.MM.yyyy"),
                r.RecordType,
                r.DoctorName,
                diagText,
                statusText,
                r.IntegrityValid ? "✓ OK" : "⚠ ПОРУШЕНО")];

            row.DefaultCellStyle.BackColor = !r.IntegrityValid
                ? Color.FromArgb(255, 220, 220)
                : r.Status switch
                {
                    RecordStatus.Completed => Color.FromArgb(220, 245, 220),
                    RecordStatus.Archived  => Color.FromArgb(240, 230, 250),
                    _ => Color.White
                };
        }
    }

    private MedicalRecordDecrypted? SelectedRecord()
    {
        if (_grid.SelectedRows.Count == 0) return null;
        var id = (int)_grid.SelectedRows[0].Cells["Id"].Value;
        return _records.FirstOrDefault(r => r.Id == id);
    }

    private void ChangeStatus(RecordStatus status)
    {
        var rec = SelectedRecord();
        if (rec == null) { MessageBox.Show("Оберіть запис.", "Увага"); return; }

        var name = status switch
        {
            RecordStatus.Completed => "завершеним",
            RecordStatus.Archived  => "архівним",
            _ => "активним"
        };

        if (MessageBox.Show($"Позначити запис #{rec.Id} як {name}?",
            "Підтвердження", MessageBoxButtons.YesNo) != DialogResult.Yes) return;

        var (ok, err) = _recordService.ChangeStatus(rec.Id, status, _session);
        if (ok) LoadRecords();
        else MessageBox.Show(err, "Помилка");
    }

    private void BtnDetail_Click(object? sender, EventArgs e)
    {
        var rec = SelectedRecord();
        if (rec == null) { MessageBox.Show("Оберіть запис.", "Увага"); return; }
        new RecordDetailForm(rec, _session, _db, _recordService, () => LoadRecords())
            .ShowDialog(this);
    }

    private void BtnDelete_Click(object? sender, EventArgs e)
    {
        var rec = SelectedRecord();
        if (rec == null) { MessageBox.Show("Оберіть запис.", "Увага"); return; }

        if (MessageBox.Show($"Видалити запис #{rec.Id}?", "Підтвердження",
            MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

        var (ok, err) = _recordService.DeleteRecord(rec.Id, _session);
        if (ok) LoadRecords();
        else MessageBox.Show(err, "Помилка");
    }
}
