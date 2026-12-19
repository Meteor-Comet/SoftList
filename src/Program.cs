using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace SoftList
{
    internal static class Program
    {
        [DllImport("shcore.dll")]
        private static extern int SetProcessDpiAwareness(int value);

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        private static int Main(string[] args)
        {
            EnableHighDpi();

            if (args != null && args.Length > 0)
            {
                return RunCli(args);
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
            return 0;
        }

        private static void EnableHighDpi()
        {
            try
            {
                SetProcessDpiAwareness(2);
            }
            catch
            {
                try
                {
                    SetProcessDPIAware();
                }
                catch
                {
                }
            }
        }

        private static int RunCli(string[] args)
        {
            string exportFormat = null;
            string outPath = null;
            string statsPath = null;
            string portableDir = null;
            bool includeSystem = false;
            bool includeStore = true;

            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                if (string.Equals(a, "--export", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    exportFormat = args[++i].ToLowerInvariant();
                }
                else if (string.Equals(a, "--out", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    outPath = args[++i];
                }
                else if (string.Equals(a, "--stats", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    statsPath = args[++i];
                }
                else if (string.Equals(a, "--portable", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    portableDir = args[++i];
                }
                else if (string.Equals(a, "--include-system", StringComparison.OrdinalIgnoreCase))
                {
                    includeSystem = true;
                }
                else if (string.Equals(a, "--no-store", StringComparison.OrdinalIgnoreCase))
                {
                    includeStore = false;
                }
            }

            try
            {
                ScanResult result = SoftwareScanner.ScanInstalled(includeStore);
                if (!string.IsNullOrEmpty(portableDir) && Directory.Exists(portableDir))
                {
                    List<SoftwareItem> portables = SoftwareScanner.ScanPortableFolder(portableDir);
                    result.PortableCount = portables.Count;
                    result.AllItems.AddRange(portables);
                }

                List<SoftwareItem> exportList = new List<SoftwareItem>();
                int userCount = 0;
                for (int i = 0; i < result.AllItems.Count; i++)
                {
                    SoftwareItem item = result.AllItems[i];
                    if (!item.IsNoise)
                    {
                        userCount++;
                    }
                    if (includeSystem || !item.IsNoise)
                    {
                        exportList.Add(item);
                    }
                }

                if (!string.IsNullOrEmpty(statsPath))
                {
                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine(string.Format("ElapsedMs={0}", result.ElapsedMs));
                    sb.AppendLine(string.Format("RawScannedCount={0}", result.RawScannedCount));
                    sb.AppendLine(string.Format("DedupedTotal={0}", result.AllItems.Count));
                    sb.AppendLine(string.Format("UserVisibleCount={0}", userCount));
                    sb.AppendLine(string.Format("DesktopCount={0}", result.DesktopCount));
                    sb.AppendLine(string.Format("StoreCount={0}", result.StoreCount));
                    sb.AppendLine(string.Format("PortableCount={0}", result.PortableCount));
                    sb.AppendLine(string.Format("ExportCount={0}", exportList.Count));
                    sb.AppendLine("--- USER ITEMS SAMPLE (FIRST 60) ---");
                    int shown = 0;
                    for (int i = 0; i < exportList.Count && shown < 60; i++)
                    {
                        SoftwareItem it = exportList[i];
                        sb.AppendLine(string.Format("{0}. {1} | v={2} | pub={3} | src={4} | size={5} | date={6} | url={7}",
                            shown + 1, it.Name, it.Version, it.Publisher, it.Source, it.SizeDisplay, it.InstallDate, it.OfficialUrl));
                        shown++;
                    }

                    // Check duplicates
                    Dictionary<string, int> nameCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < exportList.Count; i++)
                    {
                        string key = exportList[i].Name.Trim();
                        int c;
                        nameCounts.TryGetValue(key, out c);
                        nameCounts[key] = c + 1;
                    }
                    sb.AppendLine("--- DUPLICATE EXACT NAMES ---");
                    int dupCount = 0;
                    foreach (KeyValuePair<string, int> kv in nameCounts)
                    {
                        if (kv.Value > 1)
                        {
                            sb.AppendLine(string.Format("{0} (x{1})", kv.Key, kv.Value));
                            dupCount++;
                        }
                    }
                    if (dupCount == 0)
                    {
                        sb.AppendLine("NONE");
                    }

                    string dir = Path.GetDirectoryName(statsPath);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }
                    File.WriteAllText(statsPath, sb.ToString(), new UTF8Encoding(false));
                }

                if (!string.IsNullOrEmpty(exportFormat) && !string.IsNullOrEmpty(outPath))
                {
                    string outDir = Path.GetDirectoryName(outPath);
                    if (!string.IsNullOrEmpty(outDir) && !Directory.Exists(outDir))
                    {
                        Directory.CreateDirectory(outDir);
                    }
                    DateTime now = DateTime.Now;
                    string machine = Environment.MachineName;
                    switch (exportFormat)
                    {
                        case "html":
                            Exporter.ExportHtml(outPath, exportList, machine, now);
                            break;
                        case "md":
                        case "markdown":
                            Exporter.ExportMarkdown(outPath, exportList, machine, now);
                            break;
                        case "csv":
                            Exporter.ExportCsv(outPath, exportList);
                            break;
                        case "txt":
                            Exporter.ExportTxt(outPath, exportList, machine, now);
                            break;
                        case "bat":
                        case "winget":
                            Exporter.ExportWingetScript(outPath, exportList, machine, now);
                            break;
                        default:
                            return 2;
                    }
                }

                return 0;
            }
            catch (Exception ex)
            {
                if (!string.IsNullOrEmpty(statsPath))
                {
                    try
                    {
                        File.WriteAllText(statsPath, "ERROR: " + ex.ToString(), new UTF8Encoding(false));
                    }
                    catch
                    {
                    }
                }
                return 1;
            }
        }
    }
}
