using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace SoftList
{
    public static class Exporter
    {
        public static void ExportHtml(string filePath, IList<SoftwareItem> items, string machineName, DateTime exportedAt)
        {
            string storageId = BuildStorageId(machineName, exportedAt);
            string safeMachine = HtmlEncode(machineName ?? "旧电脑");
            string safeTime = HtmlEncode(exportedAt.ToString("yyyy-MM-dd HH:mm:ss"));

            StringBuilder sb = new StringBuilder(Math.Max(16384, items.Count * 512));
            sb.AppendLine("<!DOCTYPE html>");
            sb.AppendLine("<html lang=\"zh-CN\">");
            sb.AppendLine("<head>");
            sb.AppendLine("<meta charset=\"UTF-8\">");
            sb.AppendLine("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1.0\">");
            sb.AppendLine(string.Format("<title>换机软件清单 - {0}</title>", safeMachine));
            sb.AppendLine("<style>");
            sb.AppendLine(":root{--bg:#f1f5f9;--card:#ffffff;--text:#0f172a;--muted:#64748b;--border:#e2e8f0;--accent:#2563eb;--accent-hover:#1d4ed8;--green:#16a34a;--green-bg:#dcfce7;--purple:#7c3aed;--purple-bg:#ede9fe;--amber:#b45309;--amber-bg:#fef3c7;}");
            sb.AppendLine("*{box-sizing:border-box;margin:0;padding:0;}");
            sb.AppendLine("body{font-family:\"Microsoft YaHei UI\",\"PingFang SC\",\"Segoe UI\",sans-serif;background:var(--bg);color:var(--text);line-height:1.5;padding:24px 16px 48px;}");
            sb.AppendLine(".wrap{max-width:1180px;margin:0 auto;}");
            sb.AppendLine(".header{background:linear-gradient(135deg,#1e3a8a 0%,#2563eb 100%);color:#fff;border-radius:16px;padding:24px 28px;box-shadow:0 8px 24px rgba(37,99,235,.18);margin-bottom:18px;}");
            sb.AppendLine(".header-top{display:flex;justify-content:space-between;align-items:flex-start;gap:16px;flex-wrap:wrap;}");
            sb.AppendLine(".header h1{font-size:22px;font-weight:700;letter-spacing:.3px;margin-bottom:6px;}");
            sb.AppendLine(".meta{font-size:13px;color:rgba(255,255,255,.86);display:flex;gap:16px;flex-wrap:wrap;}");
            sb.AppendLine(".progress-box{min-width:260px;background:rgba(255,255,255,.14);border-radius:12px;padding:12px 16px;}");
            sb.AppendLine(".progress-label{display:flex;justify-content:space-between;font-size:13px;margin-bottom:8px;font-weight:600;}");
            sb.AppendLine(".progress-track{height:10px;background:rgba(255,255,255,.25);border-radius:999px;overflow:hidden;}");
            sb.AppendLine(".progress-fill{height:100%;width:0%;background:#4ade80;border-radius:999px;transition:width .25s ease;}");
            sb.AppendLine(".toolbar{background:var(--card);border:1px solid var(--border);border-radius:14px;padding:14px 16px;display:flex;gap:12px;align-items:center;flex-wrap:wrap;margin-bottom:16px;box-shadow:0 1px 3px rgba(15,23,42,.04);}");
            sb.AppendLine(".search{flex:1;min-width:220px;padding:9px 14px;border:1px solid var(--border);border-radius:9px;font-size:14px;outline:none;transition:border-color .15s;}");
            sb.AppendLine(".search:focus{border-color:var(--accent);box-shadow:0 0 0 3px rgba(37,99,235,.12);}");
            sb.AppendLine(".tabs{display:flex;gap:6px;flex-wrap:wrap;}");
            sb.AppendLine(".tab{border:1px solid var(--border);background:#fff;color:#334155;padding:7px 12px;border-radius:8px;font-size:13px;cursor:pointer;transition:all .15s;}");
            sb.AppendLine(".tab:hover{background:#f8fafc;}");
            sb.AppendLine(".tab.active{background:var(--accent);color:#fff;border-color:var(--accent);}");
            sb.AppendLine(".btn-reset{border:1px solid #fecaca;background:#fef2f2;color:#b91c1c;padding:7px 12px;border-radius:8px;font-size:13px;cursor:pointer;}");
            sb.AppendLine(".btn-reset:hover{background:#fee2e2;}");
            sb.AppendLine(".card{background:var(--card);border:1px solid var(--border);border-radius:14px;overflow:hidden;box-shadow:0 1px 3px rgba(15,23,42,.04);}");
            sb.AppendLine(".table-wrap{overflow-x:auto;}");
            sb.AppendLine("table{width:100%;border-collapse:collapse;font-size:14px;}");
            sb.AppendLine("thead th{background:#f8fafc;color:#475569;font-weight:600;text-align:left;padding:12px 14px;border-bottom:1px solid var(--border);white-space:nowrap;font-size:13px;}");
            sb.AppendLine("tbody tr{border-bottom:1px solid var(--border);transition:background .12s;}");
            sb.AppendLine("tbody tr:last-child{border-bottom:none;}");
            sb.AppendLine("tbody tr:hover{background:#f8fafc;}");
            sb.AppendLine("tbody tr.done{background:#f8fafc;}");
            sb.AppendLine("tbody tr.done .app-name{text-decoration:line-through;color:#94a3b8;}");
            sb.AppendLine("tbody tr.done .app-sub{color:#cbd5e1;}");
            sb.AppendLine("td{padding:11px 14px;vertical-align:middle;}");
            sb.AppendLine(".chk-cell{width:46px;text-align:center;}");
            sb.AppendLine(".chk{width:18px;height:18px;cursor:pointer;accent-color:var(--green);}");
            sb.AppendLine(".app-name{font-weight:600;color:var(--text);display:flex;align-items:center;gap:8px;flex-wrap:wrap;}");
            sb.AppendLine(".ver{font-size:12px;font-weight:500;background:#e2e8f0;color:#334155;padding:1px 7px;border-radius:6px;}");
            sb.AppendLine(".app-sub{font-size:12px;color:var(--muted);margin-top:2px;}");
            sb.AppendLine(".badge{display:inline-block;font-size:12px;font-weight:600;padding:2px 9px;border-radius:999px;white-space:nowrap;}");
            sb.AppendLine(".badge-desktop{background:#dbeafe;color:#1d4ed8;}");
            sb.AppendLine(".badge-store{background:var(--purple-bg);color:var(--purple);}");
            sb.AppendLine(".badge-portable{background:var(--amber-bg);color:var(--amber);}");
            sb.AppendLine(".meta-cell{color:#475569;font-size:13px;white-space:nowrap;}");
            sb.AppendLine(".actions{display:flex;gap:6px;flex-wrap:wrap;justify-content:flex-end;}");
            sb.AppendLine(".act{display:inline-flex;align-items:center;gap:4px;padding:5px 10px;border-radius:7px;font-size:12px;font-weight:500;text-decoration:none;border:1px solid var(--border);background:#fff;color:#334155;cursor:pointer;white-space:nowrap;transition:all .12s;}");
            sb.AppendLine(".act:hover{background:#f1f5f9;border-color:#cbd5e1;}");
            sb.AppendLine(".act-primary{background:var(--accent);border-color:var(--accent);color:#fff;}");
            sb.AppendLine(".act-primary:hover{background:var(--accent-hover);border-color:var(--accent-hover);}");
            sb.AppendLine(".act-store{background:#f5f3ff;border-color:#ddd6fe;color:#6d28d9;}");
            sb.AppendLine(".act-store:hover{background:#ede9fe;}");
            sb.AppendLine(".empty{padding:48px 16px;text-align:center;color:var(--muted);font-size:14px;display:none;}");
            sb.AppendLine(".toast{position:fixed;bottom:24px;left:50%;transform:translateX(-50%);background:#0f172a;color:#fff;padding:9px 18px;border-radius:999px;font-size:13px;opacity:0;pointer-events:none;transition:opacity .2s;box-shadow:0 6px 20px rgba(15,23,42,.25);z-index:99;}");
            sb.AppendLine(".toast.show{opacity:1;}");
            sb.AppendLine("@media(max-width:720px){.hide-sm{display:none;}.actions{justify-content:flex-start;}}");
            sb.AppendLine("</style>");
            sb.AppendLine("</head>");
            sb.AppendLine("<body>");
            sb.AppendLine("<div class=\"wrap\">");

            // Header
            sb.AppendLine("<div class=\"header\"><div class=\"header-top\"><div>");
            sb.AppendLine("<h1>换机软件清单 · 新电脑下载助手</h1>");
            sb.AppendLine("<div class=\"meta\">");
            sb.AppendLine(string.Format("<span>旧电脑：<strong>{0}</strong></span>", safeMachine));
            sb.AppendLine(string.Format("<span>导出时间：{0}</span>", safeTime));
            sb.AppendLine(string.Format("<span>软件总数：<strong id=\"totalCount\">{0}</strong> 款</span>", items.Count));
            sb.AppendLine("</div></div>");
            sb.AppendLine("<div class=\"progress-box\">");
            sb.AppendLine(string.Format("<div class=\"progress-label\"><span>新电脑安装进度</span><span id=\"progressText\">0 / {0} (0%)</span></div>", items.Count));
            sb.AppendLine("<div class=\"progress-track\"><div class=\"progress-fill\" id=\"progressFill\"></div></div>");
            sb.AppendLine("</div></div></div>");

            // Toolbar
            sb.AppendLine("<div class=\"toolbar\">");
            sb.AppendLine("<input id=\"searchInput\" class=\"search\" type=\"text\" placeholder=\"搜索软件名称、发布商或版本...\">");
            sb.AppendLine("<div class=\"tabs\" id=\"tabs\">");
            sb.AppendLine("<button class=\"tab active\" data-filter=\"all\">全部</button>");
            sb.AppendLine("<button class=\"tab\" data-filter=\"todo\">未安装</button>");
            sb.AppendLine("<button class=\"tab\" data-filter=\"done\">已安装</button>");
            sb.AppendLine("<button class=\"tab\" data-filter=\"桌面软件\">桌面软件</button>");
            sb.AppendLine("<button class=\"tab\" data-filter=\"商店应用\">商店应用</button>");
            sb.AppendLine("<button class=\"tab\" data-filter=\"绿色软件\">绿色软件</button>");
            sb.AppendLine("</div>");
            sb.AppendLine("<button class=\"btn-reset\" id=\"resetBtn\" type=\"button\">重置勾选进度</button>");
            sb.AppendLine("</div>");

            // Table
            sb.AppendLine("<div class=\"card\"><div class=\"table-wrap\"><table id=\"appTable\">");
            sb.AppendLine("<thead><tr>");
            sb.AppendLine("<th class=\"chk-cell\">已装</th>");
            sb.AppendLine("<th>软件信息</th>");
            sb.AppendLine("<th>来源</th>");
            sb.AppendLine("<th class=\"hide-sm\">大小</th>");
            sb.AppendLine("<th class=\"hide-sm\">安装日期</th>");
            sb.AppendLine("<th style=\"text-align:right;\">下载 / 操作</th>");
            sb.AppendLine("</tr></thead><tbody>");

            for (int i = 0; i < items.Count; i++)
            {
                SoftwareItem item = items[i];
                string rowId = i.ToString();
                string safeName = HtmlEncode(item.Name);
                string safeVer = HtmlEncode(item.Version);
                string safePub = HtmlEncode(item.Publisher);
                string safeSource = HtmlEncode(item.Source);
                string safeSize = HtmlEncode(string.IsNullOrEmpty(item.SizeDisplay) ? "-" : item.SizeDisplay);
                string safeDate = HtmlEncode(string.IsNullOrEmpty(item.InstallDate) ? "-" : item.InstallDate);
                string badgeClass = "badge-desktop";
                string badgeLabel = "桌面";
                if (item.Source == SoftwareSource.Store)
                {
                    badgeClass = "badge-store";
                    badgeLabel = "商店";
                }
                else if (item.Source == SoftwareSource.Portable)
                {
                    badgeClass = "badge-portable";
                    badgeLabel = "绿色";
                }

                string searchText = HtmlEncode((item.Name + " " + item.Publisher + " " + item.Version + " " + item.Source).ToLowerInvariant());
                string copyNameAttr = HtmlEncode(item.Name);

                sb.AppendLine(string.Format("<tr data-id=\"{0}\" data-source=\"{1}\" data-search=\"{2}\">", rowId, safeSource, searchText));
                sb.AppendLine(string.Format("<td class=\"chk-cell\"><input class=\"chk\" type=\"checkbox\" data-id=\"{0}\" aria-label=\"标记已安装\"></td>", rowId));
                sb.Append("<td><div class=\"app-name\"><span>");
                sb.Append(safeName);
                sb.Append("</span>");
                if (!string.IsNullOrEmpty(item.Version))
                {
                    sb.Append(string.Format("<span class=\"ver\">v{0}</span>", safeVer));
                }
                sb.Append("</div>");
                if (!string.IsNullOrEmpty(item.Publisher))
                {
                    sb.Append(string.Format("<div class=\"app-sub\">{0}</div>", safePub));
                }
                sb.AppendLine("</td>");
                sb.AppendLine(string.Format("<td><span class=\"badge {0}\">{1}</span></td>", badgeClass, badgeLabel));
                sb.AppendLine(string.Format("<td class=\"meta-cell hide-sm\">{0}</td>", safeSize));
                sb.AppendLine(string.Format("<td class=\"meta-cell hide-sm\">{0}</td>", safeDate));
                sb.Append("<td><div class=\"actions\">");
                if (!string.IsNullOrEmpty(item.OfficialUrl))
                {
                    sb.Append(string.Format("<a class=\"act act-primary\" href=\"{0}\" target=\"_blank\" rel=\"noopener noreferrer\">访问官网</a>", HtmlEncode(item.OfficialUrl)));
                }
                if (item.Source == SoftwareSource.Store)
                {
                    sb.Append(string.Format("<a class=\"act act-store\" href=\"{0}\" target=\"_blank\" rel=\"noopener noreferrer\">微软商店</a>", HtmlEncode(item.GetStoreSearchUrl())));
                }
                sb.Append(string.Format("<a class=\"act\" href=\"{0}\" target=\"_blank\" rel=\"noopener noreferrer\">搜官网下载</a>", HtmlEncode(item.GetSearchDownloadUrl())));
                sb.Append(string.Format("<button type=\"button\" class=\"act copy-btn\" data-name=\"{0}\">复制名称</button>", copyNameAttr));
                sb.AppendLine("</div></td></tr>");
            }

            sb.AppendLine("</tbody></table></div>");
            sb.AppendLine("<div class=\"empty\" id=\"emptyMsg\">没有匹配筛选条件的软件</div>");
            sb.AppendLine("</div></div>");
            sb.AppendLine("<div class=\"toast\" id=\"toast\">已复制到剪贴板</div>");

            // Embedded vanilla JS
            sb.AppendLine("<script>");
            sb.AppendLine("(function(){");
            sb.AppendLine(string.Format("var STORAGE_KEY=\"softlist_progress_{0}\";", JsEscape(storageId)));
            sb.AppendLine("var rows=Array.prototype.slice.call(document.querySelectorAll('#appTable tbody tr'));");
            sb.AppendLine("var total=rows.length;");
            sb.AppendLine("var searchInput=document.getElementById('searchInput');");
            sb.AppendLine("var tabs=Array.prototype.slice.call(document.querySelectorAll('#tabs .tab'));");
            sb.AppendLine("var resetBtn=document.getElementById('resetBtn');");
            sb.AppendLine("var progressText=document.getElementById('progressText');");
            sb.AppendLine("var progressFill=document.getElementById('progressFill');");
            sb.AppendLine("var emptyMsg=document.getElementById('emptyMsg');");
            sb.AppendLine("var toast=document.getElementById('toast');");
            sb.AppendLine("var currentFilter='all';");
            sb.AppendLine("var toastTimer=null;");
            sb.AppendLine("function loadState(){try{var raw=localStorage.getItem(STORAGE_KEY);return raw?JSON.parse(raw):{};}catch(e){return {};}}");
            sb.AppendLine("function saveState(st){try{localStorage.setItem(STORAGE_KEY,JSON.stringify(st));}catch(e){}}");
            sb.AppendLine("var state=loadState();");
            sb.AppendLine("function showToast(msg){toast.textContent=msg;toast.classList.add('show');if(toastTimer){clearTimeout(toastTimer);}toastTimer=setTimeout(function(){toast.classList.remove('show');},1500);}");
            sb.AppendLine("function updateProgress(){var done=0;for(var i=0;i<rows.length;i++){var id=rows[i].getAttribute('data-id');if(state[id]){done++;}}var pct=total>0?Math.round(done*100/total):0;progressText.textContent=done+' / '+total+' ('+pct+'%)';progressFill.style.width=pct+'%';}");
            sb.AppendLine("function applyFilter(){var q=(searchInput.value||'').trim().toLowerCase();var visible=0;for(var i=0;i<rows.length;i++){var tr=rows[i];var id=tr.getAttribute('data-id');var src=tr.getAttribute('data-source');var hay=tr.getAttribute('data-search')||'';var isDone=!!state[id];var ok=true;if(currentFilter==='todo'&&isDone){ok=false;}else if(currentFilter==='done'&&!isDone){ok=false;}else if(currentFilter!=='all'&&currentFilter!=='todo'&&currentFilter!=='done'&&src!==currentFilter){ok=false;}if(ok&&q&&hay.indexOf(q)<0){ok=false;}tr.style.display=ok?'':'none';if(ok){visible++;}}emptyMsg.style.display=visible===0?'block':'none';}");
            sb.AppendLine("for(var i=0;i<rows.length;i++){var tr=rows[i];var id=tr.getAttribute('data-id');var chk=tr.querySelector('.chk');if(state[id]){chk.checked=true;tr.classList.add('done');}chk.addEventListener('change',function(ev){var box=ev.target;var rid=box.getAttribute('data-id');var row=box.closest('tr');if(box.checked){state[rid]=1;row.classList.add('done');}else{delete state[rid];row.classList.remove('done');}saveState(state);updateProgress();applyFilter();});}");
            sb.AppendLine("var copyBtns=Array.prototype.slice.call(document.querySelectorAll('.copy-btn'));");
            sb.AppendLine("for(var j=0;j<copyBtns.length;j++){copyBtns[j].addEventListener('click',function(ev){var name=ev.currentTarget.getAttribute('data-name')||'';if(navigator.clipboard&&navigator.clipboard.writeText){navigator.clipboard.writeText(name).then(function(){showToast('已复制：'+name);},function(){fallbackCopy(name);});}else{fallbackCopy(name);}});}");
            sb.AppendLine("function fallbackCopy(text){var ta=document.createElement('textarea');ta.value=text;ta.style.position='fixed';ta.style.opacity='0';document.body.appendChild(ta);ta.select();try{document.execCommand('copy');showToast('已复制：'+text);}catch(e){showToast('复制失败，请手动复制');}document.body.removeChild(ta);}");
            sb.AppendLine("for(var k=0;k<tabs.length;k++){tabs[k].addEventListener('click',function(ev){var btn=ev.currentTarget;for(var m=0;m<tabs.length;m++){tabs[m].classList.remove('active');}btn.classList.add('active');currentFilter=btn.getAttribute('data-filter');applyFilter();});}");
            sb.AppendLine("searchInput.addEventListener('input',applyFilter);");
            sb.AppendLine("resetBtn.addEventListener('click',function(){if(!confirm('确定要清空所有“已安装”勾选进度吗？')){return;}state={};saveState(state);for(var i=0;i<rows.length;i++){rows[i].querySelector('.chk').checked=false;rows[i].classList.remove('done');}updateProgress();applyFilter();showToast('已重置勾选进度');});");
            sb.AppendLine("updateProgress();applyFilter();");
            sb.AppendLine("})();");
            sb.AppendLine("</script>");
            sb.AppendLine("</body></html>");

            File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(false));
        }

        public static void ExportMarkdown(string filePath, IList<SoftwareItem> items, string machineName, DateTime exportedAt)
        {
            StringBuilder sb = new StringBuilder(Math.Max(4096, items.Count * 160));
            sb.AppendLine(string.Format("# 换机软件清单 - {0}", machineName ?? "旧电脑"));
            sb.AppendLine();
            sb.AppendLine(string.Format("- **导出时间**：{0}", exportedAt.ToString("yyyy-MM-dd HH:mm:ss")));
            sb.AppendLine(string.Format("- **软件总数**：{0} 款", items.Count));
            sb.AppendLine();
            sb.AppendLine("## 安装清单");
            sb.AppendLine();

            for (int i = 0; i < items.Count; i++)
            {
                SoftwareItem item = items[i];
                sb.Append("- [ ] **");
                sb.Append(EscapeMarkdown(item.Name));
                sb.Append("**");
                if (!string.IsNullOrEmpty(item.Version))
                {
                    sb.Append(" `v");
                    sb.Append(item.Version.Replace("`", ""));
                    sb.Append("`");
                }
                sb.Append(" · ");
                sb.Append(item.Source);
                if (!string.IsNullOrEmpty(item.Publisher))
                {
                    sb.Append(" — ");
                    sb.Append(EscapeMarkdown(item.Publisher));
                }
                if (!string.IsNullOrEmpty(item.OfficialUrl))
                {
                    sb.Append(" | [官网](");
                    sb.Append(item.OfficialUrl);
                    sb.Append(")");
                }
                if (item.Source == SoftwareSource.Store)
                {
                    sb.Append(" | [微软商店](");
                    sb.Append(item.GetStoreSearchUrl());
                    sb.Append(")");
                }
                sb.Append(" | [搜索下载](");
                sb.Append(item.GetSearchDownloadUrl());
                sb.AppendLine(")");
            }

            File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(false));
        }

        public static void ExportCsv(string filePath, IList<SoftwareItem> items)
        {
            StringBuilder sb = new StringBuilder(Math.Max(4096, items.Count * 160));
            sb.AppendLine("软件名称,版本,发布商,来源,大小,安装日期,官网链接,搜索下载链接,安装路径");
            for (int i = 0; i < items.Count; i++)
            {
                SoftwareItem item = items[i];
                sb.Append(CsvEscape(item.Name));
                sb.Append(',');
                sb.Append(CsvEscape(item.Version));
                sb.Append(',');
                sb.Append(CsvEscape(item.Publisher));
                sb.Append(',');
                sb.Append(CsvEscape(item.Source));
                sb.Append(',');
                sb.Append(CsvEscape(item.SizeDisplay));
                sb.Append(',');
                sb.Append(CsvEscape(item.InstallDate));
                sb.Append(',');
                sb.Append(CsvEscape(item.OfficialUrl));
                sb.Append(',');
                sb.Append(CsvEscape(item.GetSearchDownloadUrl()));
                sb.Append(',');
                sb.AppendLine(CsvEscape(item.InstallLocation));
            }

            // UTF-8 with BOM so Excel renders Chinese cleanly.
            File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(true));
        }

        public static void ExportTxt(string filePath, IList<SoftwareItem> items, string machineName, DateTime exportedAt)
        {
            StringBuilder sb = new StringBuilder(Math.Max(2048, items.Count * 120));
            sb.AppendLine("========================================");
            sb.AppendLine(string.Format("换机软件清单 - {0}", machineName ?? "旧电脑"));
            sb.AppendLine(string.Format("导出时间：{0}", exportedAt.ToString("yyyy-MM-dd HH:mm:ss")));
            sb.AppendLine(string.Format("软件总数：{0} 款", items.Count));
            sb.AppendLine("========================================");
            sb.AppendLine();

            for (int i = 0; i < items.Count; i++)
            {
                SoftwareItem item = items[i];
                sb.Append(string.Format("{0}. {1}", i + 1, item.Name));
                if (!string.IsNullOrEmpty(item.Version))
                {
                    sb.Append(string.Format(" (v{0})", item.Version));
                }
                sb.Append(string.Format("  [{0}]", item.Source));
                if (!string.IsNullOrEmpty(item.Publisher))
                {
                    sb.Append(string.Format("  - {0}", item.Publisher));
                }
                sb.AppendLine();
                if (!string.IsNullOrEmpty(item.OfficialUrl))
                {
                    sb.AppendLine(string.Format("    官网：{0}", item.OfficialUrl));
                }
            }

            File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(false));
        }

        public static void ExportWingetScript(string filePath, IList<SoftwareItem> items, string machineName, DateTime exportedAt)
        {
            List<SoftwareItem> installable = new List<SoftwareItem>();
            List<SoftwareItem> portableList = new List<SoftwareItem>();
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].Source == SoftwareSource.Portable)
                {
                    portableList.Add(items[i]);
                }
                else
                {
                    installable.Add(items[i]);
                }
            }

            StringBuilder sb = new StringBuilder(Math.Max(4096, items.Count * 180));
            sb.AppendLine("@echo off");
            sb.AppendLine("chcp 65001 >nul");
            sb.AppendLine("title 换机软件自动安装脚本 (Winget)");
            sb.AppendLine("echo =====================================================");
            sb.AppendLine(string.Format("echo   换机软件清单批量安装脚本 - 来源电脑: {0}", BatchEchoEscape(machineName ?? "旧电脑")));
            sb.AppendLine(string.Format("echo   导出时间: {0}", exportedAt.ToString("yyyy-MM-dd HH:mm:ss")));
            sb.AppendLine(string.Format("echo   待尝试安装: {0} 款软件", installable.Count));
            sb.AppendLine("echo =====================================================");
            sb.AppendLine("echo.");
            sb.AppendLine("where winget >nul 2>&1");
            sb.AppendLine("if errorlevel 1 (");
            sb.AppendLine("    echo [错误] 未检测到 winget（应用安装程序）。");
            sb.AppendLine("    echo 请在微软商店搜索并安装“应用安装程序 / App Installer”后重试。");
            sb.AppendLine("    pause");
            sb.AppendLine("    exit /b 1");
            sb.AppendLine(")");
            sb.AppendLine("echo.");
            sb.AppendLine("set /a OK_COUNT=0");
            sb.AppendLine("set /a FAIL_COUNT=0");
            sb.AppendLine();

            for (int i = 0; i < installable.Count; i++)
            {
                SoftwareItem item = installable[i];
                string safeEcho = BatchEchoEscape(item.Name);
                string safeArg = BatchQuotedArgEscape(item.Name);
                sb.AppendLine(string.Format("echo [{0}/{1}] 正在安装: {2}", i + 1, installable.Count, safeEcho));
                sb.AppendLine(string.Format("winget install --name \"{0}\" --accept-package-agreements --accept-source-agreements", safeArg));
                sb.AppendLine("if errorlevel 1 (");
                sb.AppendLine("    set /a FAIL_COUNT+=1");
                sb.AppendLine(string.Format("    echo     [跳过/未匹配] {0} - 请对照网页清单手动下载安装", safeEcho));
                sb.AppendLine(") else (");
                sb.AppendLine("    set /a OK_COUNT+=1");
                sb.AppendLine(")");
                sb.AppendLine("echo.");
            }

            sb.AppendLine("echo =====================================================");
            sb.AppendLine("echo   批量安装流程已结束！");
            sb.AppendLine("echo   成功/已存在: %OK_COUNT% 款，未匹配或失败: %FAIL_COUNT% 款");
            sb.AppendLine("echo =====================================================");

            if (portableList.Count > 0)
            {
                sb.AppendLine("echo.");
                sb.AppendLine("echo 以下为绿色软件（需直接拷贝文件夹，未通过 winget 安装）：");
                for (int i = 0; i < portableList.Count; i++)
                {
                    sb.AppendLine(string.Format("echo   - {0}", BatchEchoEscape(portableList[i].Name)));
                }
            }

            sb.AppendLine("pause");

            File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(false));
        }

        private static string BuildStorageId(string machineName, DateTime exportedAt)
        {
            string raw = (machineName ?? "pc") + "_" + exportedAt.ToString("yyyyMMddHHmmss");
            StringBuilder sb = new StringBuilder(raw.Length);
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-')
                {
                    sb.Append(c);
                }
                else
                {
                    sb.Append('_');
                }
            }
            return sb.ToString();
        }

        private static string HtmlEncode(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }
            StringBuilder sb = new StringBuilder(text.Length + 8);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                switch (c)
                {
                    case '&': sb.Append("&amp;"); break;
                    case '<': sb.Append("&lt;"); break;
                    case '>': sb.Append("&gt;"); break;
                    case '"': sb.Append("&quot;"); break;
                    case '\'': sb.Append("&#39;"); break;
                    default: sb.Append(c); break;
                }
            }
            return sb.ToString();
        }

        private static string JsEscape(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }
            return text.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "").Replace("\n", "");
        }

        private static string CsvEscape(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }
            if (text.IndexOf(',') >= 0 || text.IndexOf('"') >= 0 || text.IndexOf('\n') >= 0 || text.IndexOf('\r') >= 0)
            {
                return "\"" + text.Replace("\"", "\"\"") + "\"";
            }
            return text;
        }

        private static string EscapeMarkdown(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }
            return text.Replace("|", "\\|").Replace("[", "\\[").Replace("]", "\\]").Replace("\r", " ").Replace("\n", " ");
        }

        private static string BatchEchoEscape(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }
            return text
                .Replace("^", "^^")
                .Replace("%", "%%")
                .Replace("&", "^&")
                .Replace("|", "^|")
                .Replace("<", "^<")
                .Replace(">", "^>")
                .Replace("\"", "'");
        }

        private static string BatchQuotedArgEscape(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }
            return text
                .Replace("\"", "")
                .Replace("%", "%%")
                .Replace("\r", "")
                .Replace("\n", "");
        }
    }
}
