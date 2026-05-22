using MedicalRegistry.Data;
using MedicalRegistry.Models;
using MedicalRegistry.Services;

namespace MedicalRegistry.Forms;

public class AddRecordForm : Form
{
    private readonly UserSession _session;
    private readonly AppDbContext _db;
    private readonly MedicalRecordService _recordService;
    private readonly User _patient;

    private ComboBox _cmbType = null!;
    private DateTimePicker _dtpDate = null!;
    private TextBox _txtDiagnosis = null!;
    private TextBox _txtTreatment = null!;
    private TextBox _txtMeds = null!;
    private TextBox _txtNotes = null!;

    public AddRecordForm(UserSession session, AppDbContext db,
        MedicalRecordService recordService, User patient)
    {
        _session = session;
        _db = db;
        _recordService = recordService;
        _patient = patient;
        Build();
    }

    private void Build()
    {
        Text = $"Новий медичний запис — {_patient.FullName}";
        Size = new Size(600, 560);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        BackColor = Color.FromArgb(248, 250, 255);
        Padding = new Padding(20);

        var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(12) };
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 7; i++)
            tbl.RowStyles.Add(new RowStyle(SizeType.Absolute, i >= 2 ? 80 : 40));
        tbl.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));

        Label Lbl(string t) => new() { Text = t, Font = new Font("Segoe UI", 10, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft };
        TextBox Txt(bool multi = false)
        {
            var tb = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10), BorderStyle = BorderStyle.FixedSingle };
            if (multi) { tb.Multiline = true; tb.ScrollBars = ScrollBars.Vertical; }
            return tb;
        }

        tbl.Controls.Add(Lbl("Тип запису:"), 0, 0);
        _cmbType = new ComboBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10), DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbType.Items.AddRange(new[] { "Consultation", "Lab", "Prescription", "Surgery", "Follow-up" });
        _cmbType.SelectedIndex = 0;
        tbl.Controls.Add(_cmbType, 1, 0);

        tbl.Controls.Add(Lbl("Дата:"), 0, 1);
        _dtpDate = new DateTimePicker { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10), Format = DateTimePickerFormat.Short, Value = DateTime.Now };
        tbl.Controls.Add(_dtpDate, 1, 1);

        tbl.Controls.Add(Lbl("Діагноз:"), 0, 2);
        _txtDiagnosis = Txt(true);
        tbl.Controls.Add(_txtDiagnosis, 1, 2);

        tbl.Controls.Add(Lbl("Лікування:"), 0, 3);
        _txtTreatment = Txt(true);
        tbl.Controls.Add(_txtTreatment, 1, 3);

        tbl.Controls.Add(Lbl("Препарати:"), 0, 4);
        _txtMeds = Txt(true);
        tbl.Controls.Add(_txtMeds, 1, 4);

        tbl.Controls.Add(Lbl("Нотатки:"), 0, 5);
        _txtNotes = Txt(true);
        tbl.Controls.Add(_txtNotes, 1, 5);

        var pnlBtn = new FlowLayoutPanel { Height = 52, Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(8) };
        var btnSave = new Button { Text = "💾 Зберегти", Width = 120, Height = 36, Font = new Font("Segoe UI", 10), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(30, 90, 168), ForeColor = Color.White };
        btnSave.FlatAppearance.BorderSize = 0;
        btnSave.Click += BtnSave_Click;
        var btnCancel = new Button { Text = "Скасувати", Width = 100, Height = 36, Font = new Font("Segoe UI", 10), FlatStyle = FlatStyle.Flat, BackColor = Color.LightGray };
        btnCancel.FlatAppearance.BorderSize = 0;
        btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

        pnlBtn.Controls.AddRange(new Control[] { btnSave, btnCancel });
        Controls.AddRange(new Control[] { pnlBtn, tbl });
    }

    private void BtnSave_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_txtDiagnosis.Text))
        {
            MessageBox.Show("Введіть діагноз.", "Помилка"); return;
        }

        var (ok, err, _) = _recordService.CreateRecord(
            _patient.Id, _session.UserId,
            _cmbType.SelectedItem?.ToString() ?? "Consultation",
            _txtDiagnosis.Text, _txtTreatment.Text,
            _txtMeds.Text, _txtNotes.Text,
            _dtpDate.Value, _session);

        if (ok)
        {
            DialogResult = DialogResult.OK;
            Close();
        }
        else
            MessageBox.Show(err, "Помилка");
    }
}
