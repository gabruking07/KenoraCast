using System.IO.Compression;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

namespace KenoraCast.Installer;

/// <summary>Installs the self-contained Kenora Cast receiver and creates user-level shortcuts.</summary>
internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if (args.Any(argument => string.Equals(argument, "/uninstall", StringComparison.OrdinalIgnoreCase)))
        {
            Uninstall();
            return;
        }
        using var setup = new SetupForm();
        if (setup.ShowDialog() != DialogResult.OK) return;
        var installDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Kenora Cast");
        try
        {
            Directory.CreateDirectory(installDirectory);
            ExtractPayload(installDirectory);
            var app = Path.Combine(installDirectory, "KenoraCast.exe");
            var uninstaller = Path.Combine(installDirectory, "KenoraCast.Uninstall.exe");
            File.Copy(Application.ExecutablePath, uninstaller, true);
            CreateShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Kenora Cast.lnk"), app, installDirectory);
            var menuDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "Programs", "Kenora Cast");
            Directory.CreateDirectory(menuDirectory);
            CreateShortcut(Path.Combine(menuDirectory, "Kenora Cast.lnk"), app, installDirectory);
            RegisterInstalledApp(installDirectory, app, uninstaller);
            if (MessageBox.Show("Kenora Cast is installed. Open it now?", "Kenora Cast Setup", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(app) { UseShellExecute = true });
        }
        catch (Exception exception)
        {
            MessageBox.Show($"Installation could not be completed.\n\n{exception.Message}", "Kenora Cast Setup", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static void RegisterInstalledApp(string installDirectory, string app, string uninstaller)
    {
        using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\KenoraCast") ?? throw new InvalidOperationException("Could not register Kenora Cast with Windows.");
        key.SetValue("DisplayName", "Kenora Cast");
        key.SetValue("DisplayVersion", "1.0.0");
        key.SetValue("Publisher", "Kenora Tech");
        key.SetValue("InstallLocation", installDirectory);
        key.SetValue("DisplayIcon", app);
        key.SetValue("UninstallString", $"\"{uninstaller}\" /uninstall");
        key.SetValue("NoModify", 1, RegistryValueKind.DWord);
        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
    }

    private static void Uninstall()
    {
        var installDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Kenora Cast");
        if (MessageBox.Show("Uninstall Kenora Cast and remove its shortcuts?", "Kenora Cast", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try
        {
            File.Delete(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Kenora Cast.lnk"));
            var menuDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "Programs", "Kenora Cast");
            if (Directory.Exists(menuDirectory)) Directory.Delete(menuDirectory, true);
            Registry.CurrentUser.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\KenoraCast", false);
            var cleanup = new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c timeout /t 2 /nobreak > nul & rmdir /s /q \"{installDirectory}\"") { UseShellExecute = false, CreateNoWindow = true };
            System.Diagnostics.Process.Start(cleanup);
            Environment.Exit(0);
        }
        catch (Exception exception)
        {
            MessageBox.Show($"Uninstall could not be completed.\n\n{exception.Message}", "Kenora Cast", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static void ExtractPayload(string destination)
    {
        using var resource = Assembly.GetExecutingAssembly().GetManifestResourceStream("KenoraCast.Installer.Payload.zip") ?? throw new InvalidOperationException("Installer payload is missing.");
        using var archive = new ZipArchive(resource, ZipArchiveMode.Read);
        var destinationRoot = Path.GetFullPath(destination) + Path.DirectorySeparatorChar;
        foreach (var entry in archive.Entries)
        {
            var target = Path.GetFullPath(Path.Combine(destination, entry.FullName));
            if (!target.StartsWith(destinationRoot, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Unsafe installer payload path.");
            if (string.IsNullOrEmpty(entry.Name)) { Directory.CreateDirectory(target); continue; }
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            entry.ExtractToFile(target, true);
        }
    }

    private static void CreateShortcut(string shortcutPath, string targetPath, string workingDirectory)
    {
        var shellType = Type.GetTypeFromProgID("WScript.Shell") ?? throw new PlatformNotSupportedException("Windows Script Host is unavailable.");
        dynamic shell = Activator.CreateInstance(shellType)!;
        dynamic shortcut = shell.CreateShortcut(shortcutPath);
        shortcut.TargetPath = targetPath;
        shortcut.WorkingDirectory = workingDirectory;
        shortcut.IconLocation = targetPath + ",0";
        shortcut.Description = "Kenora Cast AirPlay receiver";
        shortcut.Save();
    }
}

internal sealed class SetupForm : Form
{
    public SetupForm()
    {
        Text = "Kenora Cast Setup";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(580, 410);
        BackColor = Color.FromArgb(24, 24, 27);
        ForeColor = Color.White;
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = BackColor, Padding = new Padding(24), RowCount = 4 };
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        using var resource = Assembly.GetExecutingAssembly().GetManifestResourceStream("KenoraCast.Installer.Banner.png");
        if (resource is not null)
        {
            using var banner = Image.FromStream(resource);
            root.Controls.Add(new PictureBox { Image = new Bitmap(banner), Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, Margin = new Padding(0, 0, 0, 16) }, 0, 0);
        }
        root.Controls.Add(new Label { Text = "Install Kenora Cast for this Windows user. Desktop and Start Menu shortcuts will be created.", AutoSize = true, MaximumSize = new Size(500, 0), ForeColor = Color.Silver, Margin = new Padding(0, 0, 0, 16) }, 0, 1);
        var install = new Button { Text = "Install Kenora Cast", AutoSize = true, DialogResult = DialogResult.OK, Anchor = AnchorStyles.Left };
        root.Controls.Add(install, 0, 2);
        root.Controls.Add(new Label { Text = "made with \U0001F497 by Kenora Tech", AutoSize = true, ForeColor = Color.FromArgb(130, 180, 255), Anchor = AnchorStyles.Right, Margin = new Padding(0, 18, 0, 0) }, 0, 3);
        Controls.Add(root);
        AcceptButton = install;
    }
}
