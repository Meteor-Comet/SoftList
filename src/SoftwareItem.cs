using System;
using System.Collections.Generic;
using System.Globalization;

namespace SoftList
{
    public static class SoftwareSource
    {
        public const string Desktop = "桌面软件";
        public const string Store = "商店应用";
        public const string Portable = "绿色软件";
    }

    public class SoftwareItem
    {
        private string _name;
        private string _version;
        private string _publisher;
        private string _installDate;
        private string _sizeDisplay;
        private string _source;
        private string _officialUrl;
        private string _installLocation;
        private string _uninstallString;
        private string _packageFamilyName;
        private string _noiseReason;

        public SoftwareItem()
        {
            _name = string.Empty;
            _version = string.Empty;
            _publisher = string.Empty;
            _installDate = string.Empty;
            _sizeDisplay = string.Empty;
            _source = SoftwareSource.Desktop;
            _officialUrl = string.Empty;
            _installLocation = string.Empty;
            _uninstallString = string.Empty;
            _packageFamilyName = string.Empty;
            _noiseReason = string.Empty;
        }

        public string Name
        {
            get { return _name; }
            set { _name = value ?? string.Empty; }
        }

        public string Version
        {
            get { return _version; }
            set { _version = value ?? string.Empty; }
        }

        public string Publisher
        {
            get { return _publisher; }
            set { _publisher = value ?? string.Empty; }
        }

        public string InstallDate
        {
            get { return _installDate; }
            set { _installDate = value ?? string.Empty; }
        }

        public long SizeKB { get; set; }

        public string SizeDisplay
        {
            get { return _sizeDisplay; }
            set { _sizeDisplay = value ?? string.Empty; }
        }

        public string Source
        {
            get { return _source; }
            set { _source = value ?? SoftwareSource.Desktop; }
        }

        public string OfficialUrl
        {
            get { return _officialUrl; }
            set { _officialUrl = value ?? string.Empty; }
        }

        public string InstallLocation
        {
            get { return _installLocation; }
            set { _installLocation = value ?? string.Empty; }
        }

        public string UninstallString
        {
            get { return _uninstallString; }
            set { _uninstallString = value ?? string.Empty; }
        }

        public string PackageFamilyName
        {
            get { return _packageFamilyName; }
            set { _packageFamilyName = value ?? string.Empty; }
        }

        public bool IsNoise { get; set; }

        public string NoiseReason
        {
            get { return _noiseReason; }
            set { _noiseReason = value ?? string.Empty; }
        }

        public bool Selected { get; set; }

        public string GetSearchDownloadUrl()
        {
            string query = Name + " 官网 下载";
            return "https://www.bing.com/search?q=" + Uri.EscapeDataString(query);
        }

        public string GetStoreSearchUrl()
        {
            return "https://apps.microsoft.com/search?query=" + Uri.EscapeDataString(Name);
        }

        public static string NormalizeUrl(string raw)
        {
            if (string.IsNullOrEmpty(raw))
            {
                return string.Empty;
            }
            string s = raw.Trim();
            if (s.Length == 0)
            {
                return string.Empty;
            }
            if (s.StartsWith("www.", StringComparison.OrdinalIgnoreCase))
            {
                s = "https://" + s;
            }
            Uri uri;
            if (Uri.TryCreate(s, UriKind.Absolute, out uri))
            {
                if (string.Equals(uri.Scheme, "http", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(uri.Scheme, "https", StringComparison.OrdinalIgnoreCase))
                {
                    if (!string.IsNullOrEmpty(uri.Host) && uri.Host.IndexOf('.') >= 0)
                    {
                        return uri.AbsoluteUri;
                    }
                }
            }
            return string.Empty;
        }

        public static string NormalizeInstallDate(string raw)
        {
            if (string.IsNullOrEmpty(raw))
            {
                return string.Empty;
            }
            string s = raw.Trim();
            if (s.Length == 8)
            {
                DateTime dtExact;
                if (DateTime.TryParseExact(s, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dtExact))
                {
                    if (dtExact.Year >= 1995 && dtExact.Year <= 2050)
                    {
                        return dtExact.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                    }
                }
            }

            string[] formats = new string[]
            {
                "yyyy-MM-dd",
                "yyyy/MM/dd",
                "yyyy/M/d",
                "yyyy.MM.dd",
                "MM/dd/yyyy",
                "M/d/yyyy"
            };
            DateTime dt;
            if (DateTime.TryParseExact(s, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
            {
                if (dt.Year >= 1995 && dt.Year <= 2050)
                {
                    return dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                }
            }

            if (DateTime.TryParse(s, CultureInfo.CurrentCulture, DateTimeStyles.None, out dt))
            {
                if (dt.Year >= 1995 && dt.Year <= 2050)
                {
                    return dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                }
            }

            return string.Empty;
        }

        public static string FormatSize(long kb)
        {
            if (kb <= 0)
            {
                return string.Empty;
            }
            if (kb >= 1048576L)
            {
                return string.Format(CultureInfo.InvariantCulture, "{0:0.00} GB", kb / 1048576.0);
            }
            if (kb >= 1024L)
            {
                return string.Format(CultureInfo.InvariantCulture, "{0:0.0} MB", kb / 1024.0);
            }
            return string.Format(CultureInfo.InvariantCulture, "{0} KB", kb);
        }
    }

    public class ScanResult
    {
        public ScanResult()
        {
            AllItems = new List<SoftwareItem>();
            ScannedAt = DateTime.Now;
        }

        public List<SoftwareItem> AllItems { get; set; }
        public long ElapsedMs { get; set; }
        public int RawScannedCount { get; set; }
        public int DesktopCount { get; set; }
        public int StoreCount { get; set; }
        public int PortableCount { get; set; }
        public DateTime ScannedAt { get; set; }
    }
}
