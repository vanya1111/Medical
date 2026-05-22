using MedicalRegistry.Data;
using MedicalRegistry.Forms;
using MedicalRegistry.Services;
using Microsoft.EntityFrameworkCore;

namespace MedicalRegistry;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        // Initialize and migrate database
        using var db = new AppDbContext();
        try
        {
            db.Database.Migrate();
        }
        catch
        {
            db.Database.EnsureCreated();
        }
        DatabaseInitializer.Initialize(db);

        // Login loop
        while (true)
        {
            using var loginDb = new AppDbContext();
            var audit = new AuditService(loginDb);
            var auth = new AuthService(loginDb, audit);

            var loginForm = new LoginForm(auth);
            if (loginForm.ShowDialog() != DialogResult.OK || loginForm.Session == null)
                return; // User closed login window

            var session = loginForm.Session;

            using var mainDb = new AppDbContext();
            var mainForm = new MainForm(session, mainDb);
            Application.Run(mainForm);

            // After main form closes, loop back to login
        }
    }
}
