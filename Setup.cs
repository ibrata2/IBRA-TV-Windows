using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Windows.Forms;

internal static class Setup
{
    [STAThread]
    private static int Main(string[] args)
    {
        bool verify = args.Length == 2 && args[0] == "--extract-test";
        string directory = verify ? args[1] : Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "IBRA TV Windows");
        try
        {
            Directory.CreateDirectory(directory);
            using (var payload = typeof(Setup).Assembly.GetManifestResourceStream("payload.zip"))
            using (var archive = new ZipArchive(payload, ZipArchiveMode.Read))
            {
                foreach (var file in archive.Entries)
                {
                    if (file.Name != file.FullName || String.IsNullOrEmpty(file.Name))
                        throw new InvalidDataException("Unexpected setup file layout.");
                    file.ExtractToFile(Path.Combine(directory, file.Name), true);
                }
            }
            if (verify) return 0;
            string exe = Path.Combine(directory, "IBRA-TV.exe");
            string programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
            File.WriteAllText(Path.Combine(programs, "IBRA TV Windows.url"), "[InternetShortcut]\r\nURL=" + new Uri(exe).AbsoluteUri + "\r\n");
            Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = directory });
            return 0;
        }
        catch (Exception error)
        {
            if (!verify) MessageBox.Show("تعذّر تثبيت IBRA TV. أغلق البرنامج إذا مفتوح وحاول مرة ثانية.\r\n" + error.Message, "IBRA TV Setup");
            return 1;
        }
    }
}
