using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace SoftList
{
    public static class SoftwareScanner
    {
        private const string UninstallPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";
        private const string AppModelPackagesPath = @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages";

        [DllImport("shlwapi.dll", BestFitMapping = false, CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = false)]
        private static extern int SHLoadIndirectString(string pszSource, StringBuilder pszOutBuf, int cchOutBuf, IntPtr ppvReserved);

        private static readonly string[] StoreSkipPrefixes = new string[]
        {
            "Microsoft.VCLibs",
            "Microsoft.UI.Xaml",
            "Microsoft.NET.Native",
            "Microsoft.WindowsAppRuntime",
            "MicrosoftCorporationII.WinAppRuntime",
            "Microsoft.DirectX",
            "Microsoft.Services.Store",
            "Microsoft.Advertising",
            "Microsoft.AAD.",
            "Microsoft.AccountsControl",
            "Microsoft.AsyncTextService",
            "Microsoft.BioEnrollment",
            "Microsoft.CredDialogHost",
            "Microsoft.ECApp",
            "Microsoft.LockApp",
            "Microsoft.Win32WebViewHost",
            "Microsoft.Windows.Apprep",
            "Microsoft.Windows.AssignedAccess",
            "Microsoft.Windows.CallingShellApp",
            "Microsoft.Windows.CapturePicker",
            "Microsoft.Windows.CloudExperienceHost",
            "Microsoft.Windows.ContentDeliveryManager",
            "Microsoft.Windows.NarratorQuickStart",
            "Microsoft.Windows.OOBENetwork",
            "Microsoft.Windows.ParentalControls",
            "Microsoft.Windows.PeopleExperienceHost",
            "Microsoft.Windows.PinningConfirmationDialog",
            "Microsoft.Windows.SecHealthUI",
            "Microsoft.Windows.SecureAssessmentBrowser",
            "Microsoft.Windows.ShellExperienceHost",
            "Microsoft.Windows.StartMenuExperienceHost",
            "Microsoft.Windows.XGpuEjectDialog",
            "Microsoft.XboxGameCallableUI",
            "Microsoft.XboxIdentityProvider",
            "Microsoft.XboxSpeechToTextOverlay",
            "Microsoft.HEIFImageExtension",
            "Microsoft.HEVCVideoExtension",
            "Microsoft.VP9VideoExtensions",
            "Microsoft.WebMediaExtensions",
            "Microsoft.WebpImageExtension",
            "Microsoft.RawImageExtension",
            "Microsoft.LanguageExperiencePack",
            "MicrosoftWindows.Client.",
            "MicrosoftWindows.UndockedDevKit",
            "Windows.",
            "1527c705-",
            "c5e2524a-",
            "E2A4F912-",
            "F46D4000-",
            "NcsiUwpApp",
            "aimgr_",
            "ksystemsharehost"
        };

        private static readonly string[] PortableSkipPrefixes = new string[]
        {
            "unins",
            "uninstall",
            "setup",
            "install",
            "update",
            "updater",
            "crash",
            "helper",
            "redist",
            "vcredist",
            "elevate",
            "daemon",
            "service",
            "report"
        };

        public static ScanResult ScanInstalled(bool includeStoreApps)
        {
            Stopwatch sw = Stopwatch.StartNew();
            List<SoftwareItem> rawList = new List<SoftwareItem>();
            int rawCount = 0;

            RegistryHive[] hives = new RegistryHive[]
            {
                RegistryHive.LocalMachine,
                RegistryHive.LocalMachine,
                RegistryHive.CurrentUser,
                RegistryHive.CurrentUser
            };
            RegistryView[] views = new RegistryView[]
            {
                RegistryView.Registry64,
                RegistryView.Registry32,
                RegistryView.Registry64,
                RegistryView.Registry32
            };

            for (int i = 0; i < hives.Length; i++)
            {
                int found = ScanUninstallHive(hives[i], views[i], rawList);
                rawCount += found;
            }

            if (includeStoreApps)
            {
                int storeFound = ScanStoreApps(rawList);
                rawCount += storeFound;
            }

            List<SoftwareItem> deduped = Deduplicate(rawList);
            deduped.Sort(CompareByName);

            int desktopCount = 0;
            int storeCount = 0;
            for (int i = 0; i < deduped.Count; i++)
            {
                SoftwareItem item = deduped[i];
                item.Selected = !item.IsNoise;
                if (item.Source == SoftwareSource.Store)
                {
                    storeCount++;
                }
                else
                {
                    desktopCount++;
                }
            }

            sw.Stop();

            ScanResult result = new ScanResult();
            result.AllItems = deduped;
            result.ElapsedMs = sw.ElapsedMilliseconds;
            result.RawScannedCount = rawCount;
            result.DesktopCount = desktopCount;
            result.StoreCount = storeCount;
            result.PortableCount = 0;
            result.ScannedAt = DateTime.Now;
            return result;
        }

        private static int ScanUninstallHive(RegistryHive hive, RegistryView view, List<SoftwareItem> target)
        {
            int count = 0;
            RegistryKey baseKey = null;
            RegistryKey uninstallKey = null;
            try
            {
                baseKey = RegistryKey.OpenBaseKey(hive, view);
                uninstallKey = baseKey.OpenSubKey(UninstallPath, false);
                if (uninstallKey == null)
                {
                    return 0;
                }

                string[] subKeyNames = uninstallKey.GetSubKeyNames();
                for (int i = 0; i < subKeyNames.Length; i++)
                {
                    string subName = subKeyNames[i];
                    RegistryKey sub = null;
                    try
                    {
                        sub = uninstallKey.OpenSubKey(subName, false);
                        if (sub == null)
                        {
                            continue;
                        }

                        string displayName = GetRegString(sub, "DisplayName");
                        if (string.IsNullOrEmpty(displayName))
                        {
                            continue;
                        }
                        displayName = displayName.Trim();
                        if (displayName.Length == 0)
                        {
                            continue;
                        }

                        count++;

                        string version = GetRegString(sub, "DisplayVersion").Trim();
                        string publisher = GetRegString(sub, "Publisher").Trim();
                        string installDateRaw = GetRegString(sub, "InstallDate");
                        long sizeKB = GetRegLong(sub, "EstimatedSize");
                        string urlInfo = GetRegString(sub, "URLInfoAbout");
                        string helpLink = GetRegString(sub, "HelpLink");
                        string urlUpdate = GetRegString(sub, "URLUpdateInfo");
                        string installLocation = GetRegString(sub, "InstallLocation").Trim();
                        string displayIcon = GetRegString(sub, "DisplayIcon");
                        string uninstallStr = GetRegString(sub, "UninstallString").Trim();
                        string quietUninstallStr = GetRegString(sub, "QuietUninstallString").Trim();
                        int systemComponent = GetRegInt(sub, "SystemComponent");
                        string parentKeyName = GetRegString(sub, "ParentKeyName").Trim();
                        string releaseType = GetRegString(sub, "ReleaseType").Trim();

                        string bestUrl = PickBestUrl(urlInfo, helpLink, urlUpdate);
                        if (string.IsNullOrEmpty(installLocation))
                        {
                            installLocation = DeriveDirectoryFromIcon(displayIcon);
                        }

                        string noiseReason = ClassifyNoise(
                            displayName,
                            subName,
                            systemComponent,
                            parentKeyName,
                            releaseType,
                            uninstallStr,
                            quietUninstallStr);

                        SoftwareItem item = new SoftwareItem();
                        item.Name = displayName;
                        item.Version = version;
                        item.Publisher = publisher;
                        item.InstallDate = SoftwareItem.NormalizeInstallDate(installDateRaw);
                        item.SizeKB = sizeKB > 0 ? sizeKB : 0;
                        item.SizeDisplay = SoftwareItem.FormatSize(item.SizeKB);
                        item.Source = SoftwareSource.Desktop;
                        item.OfficialUrl = bestUrl;
                        item.InstallLocation = installLocation;
                        item.UninstallString = !string.IsNullOrEmpty(uninstallStr) ? uninstallStr : quietUninstallStr;
                        item.IsNoise = !string.IsNullOrEmpty(noiseReason);
                        item.NoiseReason = noiseReason;

                        target.Add(item);
                    }
                    catch
                    {
                        // Ignore inaccessible subkeys.
                    }
                    finally
                    {
                        if (sub != null)
                        {
                            sub.Close();
                        }
                    }
                }
            }
            catch
            {
                // Ignore inaccessible registry view.
            }
            finally
            {
                if (uninstallKey != null)
                {
                    uninstallKey.Close();
                }
                if (baseKey != null)
                {
                    baseKey.Close();
                }
            }
            return count;
        }

        private static int ScanStoreApps(List<SoftwareItem> target)
        {
            int count = 0;
            RegistryKey packagesKey = null;
            try
            {
                packagesKey = Registry.CurrentUser.OpenSubKey(AppModelPackagesPath, false);
                if (packagesKey == null)
                {
                    return 0;
                }

                string[] subKeyNames = packagesKey.GetSubKeyNames();
                for (int i = 0; i < subKeyNames.Length; i++)
                {
                    string fullName = subKeyNames[i];
                    if (ShouldSkipStorePackage(fullName))
                    {
                        continue;
                    }

                    RegistryKey sub = null;
                    try
                    {
                        sub = packagesKey.OpenSubKey(fullName, false);
                        if (sub == null)
                        {
                            continue;
                        }

                        string rootFolder = GetRegString(sub, "PackageRootFolder");
                        if (!string.IsNullOrEmpty(rootFolder))
                        {
                            string lowerRoot = rootFolder.ToLowerInvariant();
                            if (lowerRoot.IndexOf(@"\windows\systemapps\") >= 0 ||
                                lowerRoot.IndexOf(@"\windows\immersivecontrolpanel") >= 0 ||
                                lowerRoot.IndexOf(@"\windows\printdialog") >= 0)
                            {
                                continue;
                            }
                        }

                        string rawDisplayName = GetRegString(sub, "DisplayName").Trim();
                        if (string.IsNullOrEmpty(rawDisplayName))
                        {
                            continue;
                        }

                        string pkgShortName;
                        string pkgVersion;
                        string pkgFamilyName;
                        ParsePackageFullName(fullName, out pkgShortName, out pkgVersion, out pkgFamilyName);

                        string resolvedName = rawDisplayName;
                        if (rawDisplayName.StartsWith("@{", StringComparison.Ordinal))
                        {
                            resolvedName = ResolveIndirectString(rawDisplayName);
                            if (string.IsNullOrEmpty(resolvedName) || resolvedName.StartsWith("@{", StringComparison.Ordinal))
                            {
                                resolvedName = CleanPackageShortName(pkgShortName);
                            }
                        }

                        if (string.IsNullOrEmpty(resolvedName))
                        {
                            continue;
                        }
                        resolvedName = resolvedName.Trim();
                        if (resolvedName.Length == 0)
                        {
                            continue;
                        }

                        count++;

                        string noiseReason = ClassifyStoreNoise(resolvedName, fullName);

                        SoftwareItem item = new SoftwareItem();
                        item.Name = resolvedName;
                        item.Version = pkgVersion;
                        item.Publisher = InferStorePublisher(pkgShortName);
                        item.InstallDate = string.Empty;
                        item.SizeKB = 0;
                        item.SizeDisplay = string.Empty;
                        item.Source = SoftwareSource.Store;
                        item.OfficialUrl = string.Empty;
                        item.InstallLocation = rootFolder;
                        item.PackageFamilyName = pkgFamilyName;
                        item.IsNoise = !string.IsNullOrEmpty(noiseReason);
                        item.NoiseReason = noiseReason;

                        target.Add(item);
                    }
                    catch
                    {
                        // Ignore inaccessible package keys.
                    }
                    finally
                    {
                        if (sub != null)
                        {
                            sub.Close();
                        }
                    }
                }
            }
            catch
            {
                // Ignore if AppModel key is unavailable.
            }
            finally
            {
                if (packagesKey != null)
                {
                    packagesKey.Close();
                }
            }
            return count;
        }

        public static List<SoftwareItem> ScanPortableFolder(string folderPath)
        {
            List<SoftwareItem> results = new List<SoftwareItem>();
            if (string.IsNullOrEmpty(folderPath) || !Directory.Exists(folderPath))
            {
                return results;
            }

            List<string> candidateExes = new List<string>();
            CollectExes(folderPath, 0, 2, candidateExes);

            Dictionary<string, SoftwareItem> seen = new Dictionary<string, SoftwareItem>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < candidateExes.Count; i++)
            {
                string exePath = candidateExes[i];
                try
                {
                    string fileNameNoExt = Path.GetFileNameWithoutExtension(exePath);
                    if (ShouldSkipPortableExe(fileNameNoExt))
                    {
                        continue;
                    }

                    FileInfo fi = new FileInfo(exePath);
                    string dir = fi.DirectoryName ?? folderPath;
                    FileVersionInfo vi = FileVersionInfo.GetVersionInfo(exePath);

                    string name = string.Empty;
                    if (!string.IsNullOrEmpty(vi.ProductName) && vi.ProductName.Trim().Length >= 2)
                    {
                        name = vi.ProductName.Trim();
                    }
                    else if (!string.IsNullOrEmpty(vi.FileDescription) && vi.FileDescription.Trim().Length >= 2)
                    {
                        name = vi.FileDescription.Trim();
                    }
                    else
                    {
                        name = fileNameNoExt;
                    }

                    string version = !string.IsNullOrEmpty(vi.FileVersion) ? vi.FileVersion.Trim() : string.Empty;
                    string publisher = !string.IsNullOrEmpty(vi.CompanyName) ? vi.CompanyName.Trim() : string.Empty;

                    long sizeBytes;
                    if (string.Equals(Path.GetFullPath(dir).TrimEnd('\\'), Path.GetFullPath(folderPath).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                    {
                        sizeBytes = fi.Length;
                    }
                    else
                    {
                        sizeBytes = EstimateImmediateFolderBytes(dir);
                    }
                    long sizeKB = sizeBytes > 0 ? Math.Max(1L, sizeBytes / 1024L) : 0;

                    string dedupeKey = name.ToLowerInvariant() + "|" + dir.ToLowerInvariant();
                    if (seen.ContainsKey(dedupeKey))
                    {
                        continue;
                    }

                    SoftwareItem item = new SoftwareItem();
                    item.Name = name;
                    item.Version = version;
                    item.Publisher = publisher;
                    item.InstallDate = fi.LastWriteTime.ToString("yyyy-MM-dd");
                    item.SizeKB = sizeKB;
                    item.SizeDisplay = SoftwareItem.FormatSize(sizeKB);
                    item.Source = SoftwareSource.Portable;
                    item.OfficialUrl = string.Empty;
                    item.InstallLocation = dir;
                    item.IsNoise = false;
                    item.Selected = true;

                    seen[dedupeKey] = item;
                    results.Add(item);
                }
                catch
                {
                    // Skip unreadable executables.
                }
            }

            results.Sort(CompareByName);
            return results;
        }

        private static void CollectExes(string dir, int depth, int maxDepth, List<string> target)
        {
            if (depth > maxDepth)
            {
                return;
            }
            try
            {
                string[] files = Directory.GetFiles(dir, "*.exe", SearchOption.TopDirectoryOnly);
                for (int i = 0; i < files.Length; i++)
                {
                    target.Add(files[i]);
                }
            }
            catch
            {
                return;
            }

            if (depth == maxDepth)
            {
                return;
            }

            try
            {
                string[] subDirs = Directory.GetDirectories(dir);
                for (int i = 0; i < subDirs.Length; i++)
                {
                    string sub = subDirs[i];
                    string dirName = Path.GetFileName(sub);
                    if (string.IsNullOrEmpty(dirName))
                    {
                        continue;
                    }
                    string lower = dirName.ToLowerInvariant();
                    if (lower == "windows" || lower == "system32" || lower == "node_modules" || lower == ".git" || lower == "temp" || lower == "cache" || lower == "logs")
                    {
                        continue;
                    }
                    CollectExes(sub, depth + 1, maxDepth, target);
                }
            }
            catch
            {
                // Ignore inaccessible directories.
            }
        }

        private static long EstimateImmediateFolderBytes(string dir)
        {
            long total = 0;
            try
            {
                string[] files = Directory.GetFiles(dir, "*", SearchOption.TopDirectoryOnly);
                for (int i = 0; i < files.Length; i++)
                {
                    try
                    {
                        FileInfo fi = new FileInfo(files[i]);
                        total += fi.Length;
                    }
                    catch
                    {
                    }
                }
            }
            catch
            {
            }
            return total;
        }

        private static bool ShouldSkipPortableExe(string fileNameNoExt)
        {
            string lower = fileNameNoExt.ToLowerInvariant();
            for (int i = 0; i < PortableSkipPrefixes.Length; i++)
            {
                if (lower.StartsWith(PortableSkipPrefixes[i], StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool ShouldSkipStorePackage(string fullName)
        {
            for (int i = 0; i < StoreSkipPrefixes.Length; i++)
            {
                if (fullName.StartsWith(StoreSkipPrefixes[i], StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private static string ClassifyStoreNoise(string resolvedName, string fullName)
        {
            string lowerName = resolvedName.ToLowerInvariant();
            if (lowerName.IndexOf("runtime", StringComparison.Ordinal) >= 0 &&
                (lowerName.IndexOf("winapp", StringComparison.Ordinal) >= 0 ||
                 lowerName.IndexOf("microsoft", StringComparison.Ordinal) >= 0))
            {
                return "系统运行库";
            }
            if (lowerName.StartsWith("microsoft.windows.", StringComparison.Ordinal) ||
                fullName.StartsWith("Microsoft.WindowsAppRuntime", StringComparison.OrdinalIgnoreCase))
            {
                return "系统组件";
            }
            return string.Empty;
        }

        private static string ClassifyNoise(
            string displayName,
            string subKeyName,
            int systemComponent,
            string parentKeyName,
            string releaseType,
            string uninstallStr,
            string quietUninstallStr)
        {
            if (systemComponent == 1)
            {
                return "系统组件";
            }
            if (!string.IsNullOrEmpty(parentKeyName))
            {
                return "子组件/补丁";
            }
            if (!string.IsNullOrEmpty(releaseType))
            {
                string rt = releaseType.ToLowerInvariant();
                if (rt.IndexOf("update", StringComparison.Ordinal) >= 0 ||
                    rt.IndexOf("hotfix", StringComparison.Ordinal) >= 0)
                {
                    return "更新补丁";
                }
            }
            if (string.IsNullOrEmpty(uninstallStr) && string.IsNullOrEmpty(quietUninstallStr))
            {
                return "无卸载项组件";
            }

            string name = displayName.Trim();
            string lower = name.ToLowerInvariant();

            if (name.StartsWith("Windows 驱动程序包", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("Windows Driver Package", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("Update for ", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("Security Update", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("Hotfix for ", StringComparison.OrdinalIgnoreCase))
            {
                return "驱动/系统补丁";
            }

            if (IsKbUpdateName(name))
            {
                return "系统补丁";
            }

            if (lower.IndexOf("visual c++", StringComparison.Ordinal) >= 0 &&
                (lower.IndexOf("redistributable", StringComparison.Ordinal) >= 0 ||
                 lower.IndexOf("runtime", StringComparison.Ordinal) >= 0))
            {
                return "VC++运行库";
            }

            if (lower.IndexOf(".net", StringComparison.Ordinal) >= 0 &&
                lower.IndexOf("sdk", StringComparison.Ordinal) < 0 &&
                (lower.IndexOf("runtime", StringComparison.Ordinal) >= 0 ||
                 lower.IndexOf("targeting pack", StringComparison.Ordinal) >= 0 ||
                 lower.IndexOf("apphost", StringComparison.Ordinal) >= 0 ||
                 lower.IndexOf(" host", StringComparison.Ordinal) >= 0))
            {
                return ".NET运行库";
            }

            if (lower.IndexOf("update helper", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("maintenance service", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("update health tools", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("edge webview2", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("click-to-run", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("windows sdk", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("universal crt", StringComparison.Ordinal) >= 0 ||
                lower.StartsWith("vs_", StringComparison.Ordinal) ||
                subKeyName.StartsWith("vs_", StringComparison.OrdinalIgnoreCase))
            {
                return "底层组件/服务";
            }

            return string.Empty;
        }

        private static bool IsKbUpdateName(string name)
        {
            if (name.Length < 5)
            {
                return false;
            }
            if (!name.StartsWith("KB", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            int digitCount = 0;
            for (int i = 2; i < name.Length; i++)
            {
                char c = name[i];
                if (c >= '0' && c <= '9')
                {
                    digitCount++;
                }
                else
                {
                    break;
                }
            }
            return digitCount >= 5;
        }

        private static List<SoftwareItem> Deduplicate(List<SoftwareItem> items)
        {
            Dictionary<string, SoftwareItem> map = new Dictionary<string, SoftwareItem>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < items.Count; i++)
            {
                SoftwareItem candidate = items[i];
                string key = BuildDedupeKey(candidate.Name, candidate.Version);

                SoftwareItem existing;
                if (!map.TryGetValue(key, out existing))
                {
                    map[key] = candidate;
                    continue;
                }

                int existingScore = GetRichnessScore(existing);
                int candidateScore = GetRichnessScore(candidate);

                SoftwareItem keep;
                SoftwareItem drop;
                if (candidateScore > existingScore)
                {
                    keep = candidate;
                    drop = existing;
                }
                else
                {
                    keep = existing;
                    drop = candidate;
                }

                if (string.IsNullOrEmpty(keep.OfficialUrl) && !string.IsNullOrEmpty(drop.OfficialUrl))
                {
                    keep.OfficialUrl = drop.OfficialUrl;
                }
                if (string.IsNullOrEmpty(keep.InstallLocation) && !string.IsNullOrEmpty(drop.InstallLocation))
                {
                    keep.InstallLocation = drop.InstallLocation;
                }
                if (string.IsNullOrEmpty(keep.Publisher) && !string.IsNullOrEmpty(drop.Publisher))
                {
                    keep.Publisher = drop.Publisher;
                }
                if (string.IsNullOrEmpty(keep.Version) && !string.IsNullOrEmpty(drop.Version))
                {
                    keep.Version = drop.Version;
                }
                if (string.IsNullOrEmpty(keep.InstallDate) && !string.IsNullOrEmpty(drop.InstallDate))
                {
                    keep.InstallDate = drop.InstallDate;
                }
                if (keep.SizeKB <= 0 && drop.SizeKB > 0)
                {
                    keep.SizeKB = drop.SizeKB;
                    keep.SizeDisplay = drop.SizeDisplay;
                }
                if (keep.IsNoise && !drop.IsNoise)
                {
                    keep.IsNoise = false;
                    keep.NoiseReason = string.Empty;
                }

                map[key] = keep;
            }

            List<SoftwareItem> result = new List<SoftwareItem>(map.Values);
            return result;
        }

        private static string BuildDedupeKey(string name, string version)
        {
            string s = name.Trim();
            if (!string.IsNullOrEmpty(version))
            {
                string ver = version.Trim();
                if (ver.Length > 0 && s.Length > ver.Length + 1 && s.EndsWith(" " + ver, StringComparison.OrdinalIgnoreCase))
                {
                    s = s.Substring(0, s.Length - ver.Length - 1).Trim();
                }
            }
            return s.ToLowerInvariant();
        }

        private static int GetRichnessScore(SoftwareItem item)
        {
            int score = 0;
            if (!item.IsNoise)
            {
                score += 100;
            }
            if (item.Source == SoftwareSource.Desktop)
            {
                score += 20;
            }
            if (!string.IsNullOrEmpty(item.OfficialUrl))
            {
                score += 15;
            }
            if (!string.IsNullOrEmpty(item.Version))
            {
                score += 10;
            }
            if (!string.IsNullOrEmpty(item.InstallLocation))
            {
                score += 10;
            }
            if (!string.IsNullOrEmpty(item.Publisher))
            {
                score += 5;
            }
            if (!string.IsNullOrEmpty(item.InstallDate))
            {
                score += 5;
            }
            if (item.SizeKB > 0)
            {
                score += 8;
            }
            return score;
        }

        private static string ResolveIndirectString(string indirect)
        {
            try
            {
                StringBuilder sb = new StringBuilder(512);
                int hr = SHLoadIndirectString(indirect, sb, sb.Capacity, IntPtr.Zero);
                if (hr == 0)
                {
                    return sb.ToString().Trim();
                }
            }
            catch
            {
            }
            return string.Empty;
        }

        private static void ParsePackageFullName(string fullName, out string shortName, out string version, out string familyName)
        {
            shortName = fullName;
            version = string.Empty;
            familyName = fullName;

            string[] parts = fullName.Split('_');
            if (parts.Length >= 5)
            {
                shortName = parts[0];
                version = parts[1];
                familyName = parts[0] + "_" + parts[parts.Length - 1];
            }
            else if (parts.Length >= 2)
            {
                shortName = parts[0];
                version = parts[1];
            }
        }

        private static string CleanPackageShortName(string shortName)
        {
            if (string.IsNullOrEmpty(shortName))
            {
                return string.Empty;
            }
            int lastDot = shortName.LastIndexOf('.');
            if (lastDot >= 0 && lastDot < shortName.Length - 1)
            {
                string tail = shortName.Substring(lastDot + 1);
                if (tail.Length >= 3)
                {
                    return tail;
                }
            }
            return shortName;
        }

        private static string InferStorePublisher(string shortName)
        {
            if (string.IsNullOrEmpty(shortName))
            {
                return string.Empty;
            }
            int dot = shortName.IndexOf('.');
            if (dot > 0)
            {
                return shortName.Substring(0, dot);
            }
            return string.Empty;
        }

        private static string PickBestUrl(string urlInfo, string helpLink, string urlUpdate)
        {
            string u = SoftwareItem.NormalizeUrl(urlInfo);
            if (!string.IsNullOrEmpty(u))
            {
                return u;
            }
            u = SoftwareItem.NormalizeUrl(helpLink);
            if (!string.IsNullOrEmpty(u))
            {
                return u;
            }
            return SoftwareItem.NormalizeUrl(urlUpdate);
        }

        private static string DeriveDirectoryFromIcon(string displayIcon)
        {
            if (string.IsNullOrEmpty(displayIcon))
            {
                return string.Empty;
            }
            string s = displayIcon.Trim();
            if (s.StartsWith("\"", StringComparison.Ordinal))
            {
                int endQuote = s.IndexOf('"', 1);
                if (endQuote > 1)
                {
                    s = s.Substring(1, endQuote - 1);
                }
                else
                {
                    s = s.Trim('"');
                }
            }
            int comma = s.LastIndexOf(',');
            if (comma > 2 && comma >= s.Length - 5)
            {
                s = s.Substring(0, comma).Trim();
            }
            try
            {
                if (s.Length > 3 && s.IndexOfAny(Path.GetInvalidPathChars()) < 0)
                {
                    string dir = Path.GetDirectoryName(s);
                    if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                    {
                        return dir;
                    }
                }
            }
            catch
            {
            }
            return string.Empty;
        }

        private static string GetRegString(RegistryKey key, string valueName)
        {
            object val = key.GetValue(valueName);
            if (val == null)
            {
                return string.Empty;
            }
            string s = val as string;
            if (s != null)
            {
                return s;
            }
            return val.ToString();
        }

        private static int GetRegInt(RegistryKey key, string valueName)
        {
            object val = key.GetValue(valueName);
            if (val == null)
            {
                return 0;
            }
            if (val is int)
            {
                return (int)val;
            }
            int parsed;
            if (int.TryParse(val.ToString(), out parsed))
            {
                return parsed;
            }
            return 0;
        }

        private static long GetRegLong(RegistryKey key, string valueName)
        {
            object val = key.GetValue(valueName);
            if (val == null)
            {
                return 0;
            }
            if (val is int)
            {
                return (long)(int)val;
            }
            if (val is long)
            {
                return (long)val;
            }
            long parsed;
            if (long.TryParse(val.ToString(), out parsed))
            {
                return parsed;
            }
            return 0;
        }

        private static int CompareByName(SoftwareItem a, SoftwareItem b)
        {
            return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
        }
    }
}
