using MedicalRegistry.Data;
using MedicalRegistry.Models;
using MedicalRegistry.Services;

namespace MedicalRegistry.Forms;

public class MainForm : Form
{
    private readonly UserSession _session;
    private readonly AppDbContext _db;
    private readonly AuditService _audit;
    private readonly MedicalRecordService _recordService;
    private readonly UserService _userService;
    private readonly AuthService _auth;
    private Panel _pnlContent = null!;

    public MainForm(UserSession session, AppDbContext db)
    {
        _session = session;
        _db = db;
        _audit = new AuditService(db);
        _recordService = new MedicalRecordService(db, _audit);
        _userService = new UserService(db, _audit);
        _auth = new AuthService(db, _audit);
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        Text = $"Медичний реєстр — {_session.FullName} [{_session.Role}]";
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(800, 500);
        BackColor = Color.FromArgb(245, 248, 255);

        // ── Top bar ──────────────────────────────────────────────────
        var pnlTop = new Panel
        {
            Dock = DockStyle.Top,
            Height = 52,
            BackColor = Color.FromArgb(30, 90, 168)
        };
        var lblUser = new Label
        {
            Text = $"🏥  Медичний реєстр   |   {_session.FullName}   |   Роль: {RoleUa(_session.Role)}",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 11),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(16, 0, 0, 0)
        };
        var btnLogout = new Button
        {
            Text = "Вихід",
            Width = 80,
            Dock = DockStyle.Right,
            Font = new Font("Segoe UI", 9),
            BackColor = Color.FromArgb(200, 40, 40),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand
        };
        btnLogout.FlatAppearance.BorderSize = 0;
        btnLogout.Click += (s, e) => { _auth.Logout(_session); Application.Restart(); };
        pnlTop.Controls.AddRange(new Control[] { lblUser, btnLogout });

        // ── Side menu ────────────────────────────────────────────────
        var pnlSide = new Panel
        {
            Dock = DockStyle.Left,
            Width = 190,
            BackColor = Color.FromArgb(220, 232, 255),
            Padding = new Padding(8, 12, 8, 8)
        };

        // ── Content ──────────────────────────────────────────────────
        _pnlContent = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12),
            BackColor = Color.FromArgb(245, 248, 255)
        };

        // Welcome
        var pnlWelcome = new Panel { Dock = DockStyle.Fill };
        pnlWelcome.Controls.Add(new Label
        {
            Text = $"Вітаємо, {_session.FullName}!\n\nОберіть розділ у меню ліворуч.",
            Font = new Font("Segoe UI", 14),
            ForeColor = Color.FromArgb(50, 80, 130),
            TextAlign = ContentAlignment.MiddleCenter,
            Dock = DockStyle.Fill
        });
        _pnlContent.Controls.Add(pnlWelcome);

        BuildMenu(pnlSide);

        Controls.AddRange(new Control[] { _pnlContent, pnlSide, pnlTop });
    }

    private void BuildMenu(Panel side)
    {
        int y = 12;

        Button MakeBtn(string icon, string text)
        {
            var b = new Button
            {
                Text = $"{icon}  {text}",
                Left = 0, Top = y,
                Width = 174, Height = 42,
                Font = new Font("Segoe UI", 10),
                TextAlign = ContentAlignment.MiddleLeft,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(200, 218, 248),
                ForeColor = Color.FromArgb(20, 50, 120),
                Padding = new Padding(8, 0, 0, 0),
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            b.FlatAppearance.BorderSize = 0;
            b.MouseEnter += (s, e) => b.BackColor = Color.FromArgb(170, 200, 240);
            b.MouseLeave += (s, e) => b.BackColor = Color.FromArgb(200, 218, 248);
            y += 48;
            side.Controls.Add(b);
            return b;
        }

        void ShowControl(Control ctrl)
        {
            _pnlContent.Controls.Clear();
            ctrl.Dock = DockStyle.Fill;
            _pnlContent.Controls.Add(ctrl);
        }

        if (_session.IsAdmin || _session.IsDoctor)
        {
            var btn = MakeBtn("👥", "Пацієнти");
            btn.Click += (s, e) => ShowControl(
                new PatientsControl(_session, _db, _audit, _recordService, _userService));
        }

        if (_session.IsPatient)
        {
            var btn = MakeBtn("📋", "Мої записи");
            btn.Click += (s, e) => ShowControl(
                new RecordsControl(_session, _db, _recordService, _session.UserId, _session.FullName));
        }

        if (_session.IsAdmin)
        {
            var btnU = MakeBtn("👤", "Користувачі");
            btnU.Click += (s, e) => ShowControl(new UsersControl(_session, _db, _userService));

            var btnA = MakeBtn("📜", "Журнал аудиту");
            btnA.Click += (s, e) => ShowControl(new AuditLogControl(_session, _db, _audit));
        }
    }

    private static string RoleUa(UserRole r) => r switch
    {
        UserRole.Admin   => "Адміністратор",
        UserRole.Doctor  => "Лікар",
        UserRole.Patient => "Пацієнт",
        _ => r.ToString()
    };
}
