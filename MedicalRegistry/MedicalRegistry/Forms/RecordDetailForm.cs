using MedicalRegistry.Data;
using MedicalRegistry.Models;
using MedicalRegistry.Services;

namespace MedicalRegistry.Forms;

public class RecordDetailForm : Form
{
    private readonly MedicalRecordDecrypted _record;
    private readonly UserSession _session;
    private readonly AppDbContext _db;
    private readonly MedicalRecordService _recordService;
    private readonly Action _onSaved;

    private TextBox _txtDiagnosis = null!;
    private TextBox _txtTreatment = null!;
    private TextBox _txtMeds = null!;
    private TextBox _txtNotes = null!;
    private bool _editMode = false;
    private Button _btnEdit = null!;

    public RecordDetailForm(MedicalRecordDecrypted record, UserSession session,
        AppDbContext db, MedicalRecordService recordService, Action onSaved)
    {
        _record = record;
        _session = session;
        _db = db;
        _recordService = recordService;
        _onSaved = onSaved;
        Build();
    }

    private void Build()
    {
        Text = $"Медичний запис #{_record.Id} — {_record.RecordDate:dd.MM.yyyy}";
        Size = new Size(780, 620);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.FromArgb(248, 250, 255);

        // ── Header ──────────────────────────────────────────────────
        var pnlHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 52,
            BackColor = Color.FromArgb(30, 90, 168)
        };
        var lblHeader = new Label
        {
            Text = $"📋  Запис #{_record.Id}  |  {_record.RecordType}  |  {_record.RecordDate:dd.MM.yyyy}",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 11, FontStyle.Bold),
            Left = 16, Top = 0, Width = 480, Height = 52,
            TextAlign = ContentAlignment.MiddleLeft
        };
        var lblIntegrity = new Label
        {
            Text = _record.IntegrityValid ? "✓ Цілісність OK" : "⚠ ПОРУШЕНО",
            ForeColor = _record.IntegrityValid ? Color.LightGreen : Color.FromArgb(255, 220, 0),
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            Left = 580, Top = 0, Width = 180, Height = 52,
            TextAlign = ContentAlignment.MiddleRight
        };
        pnlHeader.Controls.AddRange(new Control[] { lblHeader, lblIntegrity });

        // ── Warning ──────────────────────────────────────────────────
        Panel? pnlWarn = null;
        if (!_record.IntegrityValid)
        {
            pnlWarn = new Panel { Dock = DockStyle.Top, Height = 30, BackColor = Color.FromArgb(255, 200, 200) };
            pnlWarn.Controls.Add(new Label
            {
                Text = "⚠  Цілісність порушена! Дані могли бути змінені поза системою.",
                ForeColor = Color.DarkRed,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            });
        }

        // ── Info bar ─────────────────────────────────────────────────
        var pnlInfo = new Panel
        {
            Dock = DockStyle.Top,
            Height = 36,
            BackColor = Color.FromArgb(220, 232, 255)
        };
        pnlInfo.Controls.Add(new Label
        {
            Text = $"  👤  {_record.PatientName}          🩺  {_record.DoctorName}",
            Font = new Font("Segoe UI", 10),
            ForeColor = Color.FromArgb(20, 50, 110),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        });

        // ── Fields — фіксовані позиції ────────────────────────────────
        var pnlFields = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(248, 250, 255)
        };

        int lblW = 100, txtX = 116, txtW = 644, rowH = 110, startY = 12;

        (Label, TextBox) MakeRow(string labelText, string value, int y)
        {
            var lbl = new Label
            {
                Text = labelText,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = Color.FromArgb(40, 70, 130),
                Left = 12, Top = y, Width = lblW, Height = rowH,
                TextAlign = ContentAlignment.TopLeft
            };
            var txt = new TextBox
            {
                Text = value,
                Font = new Font("Segoe UI", 10),
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                ReadOnly = true,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Left = txtX, Top = y, Width = txtW, Height = rowH - 8
            };
            return (lbl, txt);
        }

        var (lbl1, txt1) = MakeRow("Діагноз:",   _record.Diagnosis,    startY);
        var (lbl2, txt2) = MakeRow("Лікування:", _record.Treatment,    startY + rowH);
        var (lbl3, txt3) = MakeRow("Препарати:", _record.Medications,  startY + rowH * 2);
        var (lbl4, txt4) = MakeRow("Нотатки:",   _record.Notes,        startY + rowH * 3);

        _txtDiagnosis = txt1;
        _txtTreatment = txt2;
        _txtMeds      = txt3;
        _txtNotes     = txt4;

        pnlFields.Controls.AddRange(new Control[]
            { lbl1, txt1, lbl2, txt2, lbl3, txt3, lbl4, txt4 });

        // ── Button bar ───────────────────────────────────────────────
        var pnlBtn = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 52,
            BackColor = Color.FromArgb(220, 232, 255)
        };

        var btnClose = new Button
        {
            Text = "✕  Закрити",
            Width = 120, Height = 36,
            Top = 8, Left = 640,
            Font = new Font("Segoe UI", 10),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(160, 160, 160),
            ForeColor = Color.White,
            Cursor = Cursors.Hand
        };
        btnClose.FlatAppearance.BorderSize = 0;
        btnClose.Click += (s, e) => Close();
        pnlBtn.Controls.Add(btnClose);

        if (!_session.IsPatient)
        {
            _btnEdit = new Button
            {
                Text = "✏  Редагувати",
                Width = 140, Height = 36,
                Top = 8, Left = 492,
                Font = new Font("Segoe UI", 10),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(30, 90, 168),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            _btnEdit.FlatAppearance.BorderSize = 0;
            _btnEdit.Click += BtnEdit_Click;
            pnlBtn.Controls.Add(_btnEdit);
        }

        // ── Assemble ─────────────────────────────────────────────────
        Controls.Add(pnlFields);
        Controls.Add(pnlInfo);
        if (pnlWarn != null) Controls.Add(pnlWarn);
        Controls.Add(pnlBtn);
        Controls.Add(pnlHeader);
    }

    private void BtnEdit_Click(object? sender, EventArgs e)
    {
        _editMode = !_editMode;

        foreach (var tb in new[] { _txtDiagnosis, _txtTreatment, _txtMeds, _txtNotes })
        {
            tb.ReadOnly  = !_editMode;
            tb.BackColor = _editMode ? Color.FromArgb(255, 255, 210) : Color.White;
        }

        _btnEdit.Text      = _editMode ? "💾  Зберегти" : "✏  Редагувати";
        _btnEdit.BackColor = _editMode ? Color.FromArgb(34, 139, 34) : Color.FromArgb(30, 90, 168);

        if (!_editMode)
        {
            var (ok, err) = _recordService.UpdateRecord(
                _record.Id,
                _txtDiagnosis.Text, _txtTreatment.Text,
                _txtMeds.Text, _txtNotes.Text,
                _session);

            if (ok) { MessageBox.Show("Збережено!", "Успіх", MessageBoxButtons.OK, MessageBoxIcon.Information); _onSaved(); }
            else      MessageBox.Show(err, "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
