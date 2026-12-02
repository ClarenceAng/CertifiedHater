// Single-file launcher for Certified Hater.
// The Unity player folder is embedded as "payload.zip". On first run it is unpacked to
// %LOCALAPPDATA%\CertifiedHater\<PayloadId>\ and then CertifiedHater.exe is started from there.
// Later runs reuse the unpacked copy. Built by Tools/SingleExe/build-single-exe.ps1 using the
// csc.exe that ships with Windows (.NET Framework 4.x), so the result needs no extra installs.
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Certified Hater")]
[assembly: AssemblyProduct("Certified Hater")]

static partial class Launcher
{
    const string GameExe = "CertifiedHater.exe";
    const string Marker = ".unpacked";

    [STAThread]
    static int Main(string[] args)
    {
        try
        {
            string root = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CertifiedHater");
            string target = Path.Combine(root, PayloadId);

            if (!File.Exists(Path.Combine(target, Marker)) || !File.Exists(Path.Combine(target, GameExe)))
            {
                Exception error = UnpackWithSplash(root, target);
                if (error != null) throw error;
            }

            var psi = new ProcessStartInfo(Path.Combine(target, GameExe))
            {
                WorkingDirectory = target,
                UseShellExecute = false,
                Arguments = QuoteArgs(args),
            };
            using (var p = Process.Start(psi))
            {
                p.WaitForExit();
                return p.ExitCode;
            }
        }
        catch (Exception e)
        {
            MessageBox.Show("Certified Hater could not start:\n\n" + e.Message, "Certified Hater",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }

    static Exception UnpackWithSplash(string root, string target)
    {
        Exception error = null;
        var form = new Form
        {
            Text = "Certified Hater",
            FormBorderStyle = FormBorderStyle.FixedToolWindow,
            StartPosition = FormStartPosition.CenterScreen,
            ClientSize = new Size(360, 70),
            ControlBox = false,
            TopMost = true,
        };
        form.Controls.Add(new Label
        {
            Text = "Unpacking the game (first launch only)...",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
        });
        form.Shown += delegate
        {
            var t = new Thread(delegate ()
            {
                try { Unpack(root, target); }
                catch (Exception e) { error = e; }
                form.BeginInvoke((MethodInvoker)form.Close);
            });
            t.IsBackground = true;
            t.Start();
        };
        Application.EnableVisualStyles();
        Application.Run(form);
        return error;
    }

    static void Unpack(string root, string target)
    {
        Directory.CreateDirectory(root);

        // Remove copies left by older versions of this exe.
        foreach (string dir in Directory.GetDirectories(root))
        {
            if (!string.Equals(Path.GetFileName(dir), PayloadId, StringComparison.OrdinalIgnoreCase))
                TryDelete(dir);
        }
        TryDelete(target);

        string staging = target + ".tmp-" + Process.GetCurrentProcess().Id;
        TryDelete(staging);

        using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip"))
        {
            if (s == null) throw new InvalidOperationException("Embedded game data is missing.");
            using (var zip = new ZipArchive(s, ZipArchiveMode.Read))
                zip.ExtractToDirectory(staging);
        }
        File.WriteAllText(Path.Combine(staging, Marker), PayloadId);
        Directory.Move(staging, target);
    }

    static void TryDelete(string dir)
    {
        try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch { }
    }

    static string QuoteArgs(string[] args)
    {
        var parts = new string[args.Length];
        for (int i = 0; i < args.Length; i++)
            parts[i] = "\"" + args[i].Replace("\"", "\\\"") + "\"";
        return string.Join(" ", parts);
    }
}
