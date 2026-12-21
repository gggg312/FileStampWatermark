using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PDFQFZ.Library;

namespace PDFQFZ.WPF.Services
{
    /// <summary>
    /// 程序配置：读写程序目录下 config.ini（[config] 节）+ 按文字盖章历史。
    /// 字段口径与原 WinForms 版 Form1.cs 保持一致。
    /// </summary>
    internal static class AppConfig
    {
        private const string Section = "config";
        // 读取命名文字时的"键不存在"探针（不可能出现在用户命名文字中）
        private const string MarkAbsentProbe = "__QM_ABSENT_PROBE_9F3K__";
        private const string AutoStampHistoryIniKey = "autoStampHistory";
        private const string AutoStampOffsetIniKey = "autoStampCenterOffsets";
        private const string AutoStampHistorySeparator = "||";
        private const int MaxAutoStampHistory = 10;

        private const int CustomPlacementStampType = 1;
        private const int SpecifiedPageStampType = 2;

        // ---------- 配置字段 ----------
        public static int WjType = 1;         // 0目录/1文件
        public static int QfzType = 1;        // 骑缝章 0加盖/1不加/2单页/3双页/4随意
        public static int YzType = 1;         // 盖章方式 0无/1手动/2指定范围（默认手动点击盖章）
        public static int WzType = 3;         // 骑缝章位置（comboSeamPosition 索引：0上/1下/2左/3右）
        public static int QbFlag = 0;         // 旋转切边 0切/1不切
        public static int Size = 20;          // 印章尺寸mm
        public static int Rotation = 0;       // 旋转角度
        public static int Opacity = 100;      // 不透明度
        public static int WzPercent = 50;     // 骑缝章位置%
        public static int MaxFgs = 500;       // 最大分割数（默认500，满足水印/大面积骑缝章场景）
        public static bool BadgeDebug = false;   // V2.4.0.397：等级徽章调试开关（V2.4.0.407 起由档位 VIP_PAID 控制：收费版开启）
        public static bool EnableTheme = false;  // V2.4.0.400：主题色切换开关（V2.4.0.407 起由档位 VIP_PAID 控制：收费版开启）
        public static string ThemeColor = "blue"; // V2.4.0.400：主题色板名（blue/purple/deepGreen/teal；收费版默认 purple，切换后写 config.ini）
        // V2.4.0.398：窗口标题定制后缀（V2.4.0.407 起：收费版用户可在软件内自定义写 config.ini；免费版（GG 优化版））
        // 字数限制：建议 ≤50 字；超出可能被系统标题栏截断显示不全。
        // 默认"（GG 优化版）"（恢复 WPF 旧版样式）；标准版不想显示可改为空字符串 ""
        public static string TitleSuffix = ""; // V2.4.0.410：免费版窗口标题无后缀（原"（GG 优化版）"）
        // V1.0.0.38：水印逐行诊断日志开关（config.ini diagWatermark=1 时开启，默认关；壳层启动时注入 ImageWatermarkEngine/StampEngine）
        public static bool DiagWatermark = false;
        // V2.4.0.407：档位内嵌（编译常量 #if VIP_PAID，运行时不生成不读取 vip.ini）。0=免费版 / 3=收费版（9.9 档全功能：主题色+徽章+自定义标题）
#if VIP_PAID
        public static int VipTier = 3;
#else
        public static int VipTier = 0;
#endif
        public static bool TierActive = true;      // 激活有效（收费版启动时硬件指纹校验；满 2 台降级免费效果）
        public static bool EnableCustomTitle = false; // 12.9 档自定义标题开关

        // ---------- 盖章渲染方案（4 组，每组 7 参数 + 是否已保存） ----------
        public static bool TexPreset1Exists = false, TexPreset2Exists = false, TexPreset3Exists = false, TexPreset4Exists = false;
        public static int TexPreset1Brightness = 0, TexPreset1Blob = 0, TexPreset1Gradient = 0, TexPreset1White = 0,
            TexPreset1Spot = 0, TexPreset1Radial = 0, TexPreset1Cast = 0;
        public static int TexPreset2Brightness = 0, TexPreset2Blob = 0, TexPreset2Gradient = 0, TexPreset2White = 0,
            TexPreset2Spot = 0, TexPreset2Radial = 0, TexPreset2Cast = 0;
        public static int TexPreset3Brightness = 0, TexPreset3Blob = 0, TexPreset3Gradient = 0, TexPreset3White = 0,
            TexPreset3Spot = 0, TexPreset3Radial = 0, TexPreset3Cast = 0;
        public static int TexPreset4Brightness = 0, TexPreset4Blob = 0, TexPreset4Gradient = 0, TexPreset4White = 0,
            TexPreset4Spot = 0, TexPreset4Radial = 0, TexPreset4Cast = 0;
        public static int OutputQualityDpi = 150; // 合并模式输出清晰度（300/200/150/96/72，默认标准150）
        public static string OutputFormat = "pdf"; // V1.0.0.46：输出格式 pdf/jpg/png
        public static int YzIndex = -1;       // 印章索引（历史兼容，WPF 以路径为准）

        // ---------- 自定义输出文件名后缀（V132 新增；旧 fixStr/fixType 键在 LoadFromIni 一次性迁移） ----------
        public static string OutputNameMark = "已处理V";   // 命名文字（含用户自定义前缀，如"已处理V"，编号直接接数字/字母）
        public static int OutputNamePos = 0;               // 标记位置：0=文件名后，1=文件名前
        public static int OutputNameSeqType = 0;           // 递增类型：0=数字 1、2、3，1=大写字母 A、B、C，2=小写字母 a、b、c
        public static int OutputNamePad = 1;               // 编号位数：1/2/3（数字补零；字母不补）
        public static bool OutputNameTs = false;           // 是否插入时间戳（v1.0.0.4：位于最外侧——位置=后时在编号之后、位置=前时在标记之前）
        public static string OutputNameTsFormat = "yyyyMMdd"; // 时间戳格式
        public static string LastStampImagePath = ""; // 上次选择的印章路径（WPF 新增，便于记忆）
        /// <summary>印章勾选集合（显示名，按勾选顺序；多选随机盖章使用）。</summary>
        public static List<string> LastSelectedStampNames = new List<string>();
        /// <summary>并发访问 LastSelectedStampNames 的锁（UI 线程与后台批处理线程可能同时 SelectStamp，防止读到半清空状态）。</summary>
        public static readonly object StampNamesLock = new object();
        /// <summary>批处理运行期的印章参数覆盖（内存态，不落盘）。GUI 路径恒为 null。</summary>
        public static StampParams RuntimeStampParamsOverride = null;
        /// <summary>批处理运行期的印章条目（内存态，不落盘）。
        /// 智能体任务指定的印章图不应被写进用户印章库（手册铁律：config.ini 只读）。</summary>
        public static readonly List<StampEntry> RuntimeStampEntries = new List<StampEntry>();
        public static int WindowWidth = 1280;
        public static int WindowHeight = 840;
        public static int WindowLeft = -1;
        public static int WindowTop = -1;
        public static int LeftPanelWidth = -1;  // 分隔条拖动后的左栏宽度（px，-1=未拖动过，用默认比例）

        // 按文字盖章——上下文过滤（WPF 新增）
        public static bool ContextFilterEnabled = false; // 是否启用附近关键词过滤（默认关闭）
        public static string ContextKeywords = "盖章,公章"; // 附近关键词，逗号分隔
        public static int ContextRange = 10;            // 上下文范围（字，默认10）
        public static int ContextMatch = 0;             // 0=任一关键词（或），1=全部关键词（且）
        public static bool ContextExcludeSpaces = false; // 上下文范围是否忽略空白（默认关闭=空格/换行等空白计入范围额度）

        // 左侧区域折叠状态（1=展开，0=收起；按文字盖章默认收起，印章参数/其他设置默认折叠，关闭时保存）
        public static int FoldAutoText = 0;
        public static int FoldSealParams = 0;
        public static int FoldOther = 0;
        // V2.4.0.24：Web 版 10 个独立二级标题折叠状态（对齐 WPF Fold* 语义——Web 版把印章参数/输出设置拆成独立二级标题，逐区记忆；1=展开 0=收起）
        public static int FoldDisp = 1;     // 显示参数
        public static int FoldRand = 1;     // 随机角度位移
        public static int FoldRender = 1;   // 盖章渲染
        public static int FoldRidge = 1;    // 骑缝章
        public static int FoldWhite = 1;    // 图章去白
        public static int FoldRange = 1;    // 指定范围页批量盖章
        public static int FoldText = 1;     // 按文字批量盖章
        public static int FoldMode = 1;     // 盖章输出模式
        public static int FoldDpi = 1;      // 输出文件DPI
        public static int FoldName = 1;     // 输出文件名后缀
        public static string OutputDir = "";   // V145：锁定的输出目录（长期指定，跨启动记忆）
        public static int OutputDirLocked = 0; // V145：输出目录锁定 0否/1是

        /// <summary>V2.4.0.5：运行组件目录（EXE 同目录\运行组件），收纳 pdfium.dll/WebUI/config.ini/印章库/WebView2缓存，整文件夹拷贝可换电脑。仅 WebView2Loader.dll 必须留 EXE 同目录（WebView2 加载约定）。</summary>
        public static string RuntimeDir
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "运行组件"); }
        }

        /// <summary>V2.4.0.5：旧布局迁移（V2.4.0.4 及更早：config.ini/印章库在 EXE 根目录）。新位置不存在时复制旧配置与印章库，并重写 config.ini 内印章绝对路径前缀。迁移失败不阻断启动。</summary>
        public static void MigrateLegacyLayout()
        {
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string oldIni = Path.Combine(baseDir, "config.ini");
                string newIni = IniPath;
                string oldLib = Path.Combine(baseDir, "印章库");
                string newLib = StampLibraryDir;
                if (!File.Exists(newIni) && File.Exists(oldIni))
                {
                    try { Directory.CreateDirectory(Path.GetDirectoryName(newIni)); File.Copy(oldIni, newIni, false); } catch { }
                }
                if (!Directory.Exists(newLib) && Directory.Exists(oldLib))
                {
                    try { Directory.CreateDirectory(Path.GetDirectoryName(newLib)); CopyDirectoryRecursive(oldLib, newLib); } catch { }
                }
                if (File.Exists(newIni))
                {
                    try
                    {
                        string oldPrefix = Path.GetFullPath(oldLib);
                        string newPrefix = Path.GetFullPath(newLib);
                        if (!oldPrefix.Equals(newPrefix, StringComparison.OrdinalIgnoreCase))
                        {
                            IniFileHelper ini = new IniFileHelper(newIni);
                            string raw = Content(ini, StampPathsIniKey, "");
                            if (!string.IsNullOrWhiteSpace(raw) && raw.IndexOf(oldPrefix) >= 0)
                            {
                                string updated = raw.Replace(oldPrefix, newPrefix);
                                if (updated != raw) ini.WriteIniString(Section, StampPathsIniKey, updated);
                            }
                        }
                    }
                    catch { }
                }
            }
            catch { }
        }

        private static void CopyDirectoryRecursive(string src, string dst)
        {
            Directory.CreateDirectory(dst);
            foreach (string f in Directory.GetFiles(src))
                File.Copy(f, Path.Combine(dst, Path.GetFileName(f)), false);
            foreach (string d in Directory.GetDirectories(src))
                CopyDirectoryRecursive(d, Path.Combine(dst, Path.GetFileName(d)));
        }

        public static string IniPath
        {
            get { return Path.Combine(RuntimeDir, "config.ini"); }
        }

        /// <summary>印章列表在 config.ini 中的键名（V2.0.1 起从 yz.log 合并到此）。</summary>
        private const string StampPathsIniKey = "stampPaths";
        /// <summary>印章路径分隔符（分号，路径中不会出现）。</summary>
        private static readonly char[] StampPathsSeparator = new[] { ';' };

        /// <summary>启动时从 config.ini 加载全部配置；档位内嵌 + 激活校验（V2.4.0.407，无 vip.ini）。</summary>
        public static void LoadFromIni()
        {
            try
            {
                if (!File.Exists(IniPath))
                {
                    InitTierConfig();
                    return;
                }

                IniFileHelper ini = new IniFileHelper(IniPath);
                WjType = ini.GetIniInt(Section, "wjType", WjType);
                QfzType = ini.GetIniInt(Section, "qfzType", QfzType);
                string yzTypeRaw = Content(ini, "yzType", "");
                string yzTypeVersion = Content(ini, "yzTypeVersion", "");
                YzType = NormalizeStampTypeFromConfig(yzTypeRaw, yzTypeVersion);
                WzType = ini.GetIniInt(Section, "wzType", WzType);
                QbFlag = ini.GetIniInt(Section, "qbflag", QbFlag);
                Size = ini.GetIniInt(Section, "size", Size);
                Rotation = ini.GetIniInt(Section, "rotation", Rotation);
                Opacity = ini.GetIniInt(Section, "opacity", Opacity);
                WzPercent = ini.GetIniInt(Section, "wz", WzPercent);
                MaxFgs = ini.GetIniInt(Section, "maxfgs", MaxFgs);
                TexPreset1Exists = ini.GetIniInt(Section, "texPreset1Exists", 0) == 1;
                TexPreset1Brightness = ini.GetIniInt(Section, "texPreset1Brightness", 0);
                TexPreset1Blob = ini.GetIniInt(Section, "texPreset1Blob", 0);
                TexPreset1Gradient = ini.GetIniInt(Section, "texPreset1Gradient", 0);
                TexPreset1White = ini.GetIniInt(Section, "texPreset1White", 0);
                TexPreset1Spot = ini.GetIniInt(Section, "texPreset1Spot", 0);
                TexPreset1Radial = ini.GetIniInt(Section, "texPreset1Radial", 0);
                TexPreset1Cast = ini.GetIniInt(Section, "texPreset1Cast", 0);
                TexPreset2Exists = ini.GetIniInt(Section, "texPreset2Exists", 0) == 1;
                TexPreset2Brightness = ini.GetIniInt(Section, "texPreset2Brightness", 0);
                TexPreset2Blob = ini.GetIniInt(Section, "texPreset2Blob", 0);
                TexPreset2Gradient = ini.GetIniInt(Section, "texPreset2Gradient", 0);
                TexPreset2White = ini.GetIniInt(Section, "texPreset2White", 0);
                TexPreset2Spot = ini.GetIniInt(Section, "texPreset2Spot", 0);
                TexPreset2Radial = ini.GetIniInt(Section, "texPreset2Radial", 0);
                TexPreset2Cast = ini.GetIniInt(Section, "texPreset2Cast", 0);
                TexPreset3Exists = ini.GetIniInt(Section, "texPreset3Exists", 0) == 1;
                TexPreset3Brightness = ini.GetIniInt(Section, "texPreset3Brightness", 0);
                TexPreset3Blob = ini.GetIniInt(Section, "texPreset3Blob", 0);
                TexPreset3Gradient = ini.GetIniInt(Section, "texPreset3Gradient", 0);
                TexPreset3White = ini.GetIniInt(Section, "texPreset3White", 0);
                TexPreset3Spot = ini.GetIniInt(Section, "texPreset3Spot", 0);
                TexPreset3Radial = ini.GetIniInt(Section, "texPreset3Radial", 0);
                TexPreset3Cast = ini.GetIniInt(Section, "texPreset3Cast", 0);
                TexPreset4Exists = ini.GetIniInt(Section, "texPreset4Exists", 0) == 1;
                TexPreset4Brightness = ini.GetIniInt(Section, "texPreset4Brightness", 0);
                TexPreset4Blob = ini.GetIniInt(Section, "texPreset4Blob", 0);
                TexPreset4Gradient = ini.GetIniInt(Section, "texPreset4Gradient", 0);
                TexPreset4White = ini.GetIniInt(Section, "texPreset4White", 0);
                TexPreset4Spot = ini.GetIniInt(Section, "texPreset4Spot", 0);
                TexPreset4Radial = ini.GetIniInt(Section, "texPreset4Radial", 0);
                TexPreset4Cast = ini.GetIniInt(Section, "texPreset4Cast", 0);
                OutputQualityDpi = ini.GetIniInt(Section, "outputQualityDpi", OutputQualityDpi);
                OutputFormat = Content(ini, "outputFormat", OutputFormat); // V1.0.0.46
                YzIndex = ini.GetIniInt(Section, "yzIndex", YzIndex);
                // 输出文件名后缀（V2.3.2.14：不再迁移 V132 旧规则 fixType/fixStr，新版本不迁移旧配置；
                // 键不存在时用默认"已处理V"，用户保存过（含清空）按保存值）
                // 探针式直读：键不存在→默认"已处理V"；键存在但为空串→保留空（用户主动清空命名文字时不兜底）
                string markRaw = ini.ReadString(Section, "outputNameMark", MarkAbsentProbe);
                OutputNameMark = string.Equals(markRaw, MarkAbsentProbe) ? "已处理V" : (markRaw ?? "");
                OutputNamePos = ini.GetIniInt(Section, "outputNamePos", 0);
                OutputNameSeqType = ini.GetIniInt(Section, "outputNameSeqType", 0);
                OutputNamePad = ini.GetIniInt(Section, "outputNamePad", 1);
                if (OutputNamePad < 1) OutputNamePad = 1;
                if (OutputNamePad > 3) OutputNamePad = 3;
                OutputNameTs = ini.GetIniInt(Section, "outputNameTs", 0) == 1;
                OutputNameTsFormat = Content(ini, "outputNameTsFormat", "yyyyMMdd");
                LastStampImagePath = Content(ini, "lastStampImagePath", LastStampImagePath);
                {
                    string selRaw = Content(ini, "lastSelectedStampNames", "");
                    LastSelectedStampNames = new List<string>();
                    if (!string.IsNullOrWhiteSpace(selRaw))
                    {
                        foreach (string n in selRaw.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                        {
                            string nm = n.Trim();
                            if (nm.Length > 0) LastSelectedStampNames.Add(nm);
                        }
                    }
                }
                WindowWidth = ini.GetIniInt(Section, "windowWidth", WindowWidth);
                WindowHeight = ini.GetIniInt(Section, "windowHeight", WindowHeight);
                WindowLeft = ini.GetIniInt(Section, "windowLeft", WindowLeft);
                WindowTop = ini.GetIniInt(Section, "windowTop", WindowTop);
                LeftPanelWidth = ini.GetIniInt(Section, "leftPanelWidth", LeftPanelWidth);
                ContextKeywords = Content(ini, "contextKeywords", ContextKeywords);
                ContextRange = ini.GetIniInt(Section, "contextRange", ContextRange);
                ContextMatch = ini.GetIniInt(Section, "contextMatch", ContextMatch);
            ContextExcludeSpaces = ini.GetIniInt(Section, "contextExcludeSpaces", 0) == 1;
                ContextFilterEnabled = ini.GetIniInt(Section, "contextFilterEnabled", 0) == 1;
                FoldAutoText = ini.GetIniInt(Section, "foldAutoText", FoldAutoText);
                // V145：输出目录锁定（长期指定目录不随输入文件自动调整）
                OutputDir = Content(ini, "outputDir", OutputDir);
                OutputDirLocked = ini.GetIniInt(Section, "outputDirLocked", 0);
                FoldSealParams = ini.GetIniInt(Section, "foldSealParams", FoldSealParams);
                FoldOther = ini.GetIniInt(Section, "foldOther", FoldOther);
                FoldDisp = ini.GetIniInt(Section, "foldDisp", FoldDisp);
                FoldRand = ini.GetIniInt(Section, "foldRand", FoldRand);
                FoldRender = ini.GetIniInt(Section, "foldRender", FoldRender);
                FoldRidge = ini.GetIniInt(Section, "foldRidge", FoldRidge);
                FoldWhite = ini.GetIniInt(Section, "foldWhite", FoldWhite);
                FoldRange = ini.GetIniInt(Section, "foldRange", FoldRange);
                FoldText = ini.GetIniInt(Section, "foldText", FoldText);
                FoldMode = ini.GetIniInt(Section, "foldMode", FoldMode);
                FoldDpi = ini.GetIniInt(Section, "foldDpi", FoldDpi);
                FoldName = ini.GetIniInt(Section, "foldName", FoldName);
                // V1.0.0.38：水印逐行诊断日志开关（默认关；用户手改 config.ini 置 1 开启，供排查输出水印换行/位置问题）
                DiagWatermark = ini.GetIniInt(Section, "diagWatermark", 0) == 1;
            }
            catch
            {
                // 读取失败时保持默认值
            }
            InitTierConfig(); // V2.4.0.407：档位内嵌 + 激活校验（无 vip.ini）
        }

        /// <summary>V2.4.0.407：收费版激活记录文件路径（运行组件\activation.dat，XOR+Base64 混淆，限 2 台硬件指纹）。</summary>
        public static string ActivationPath
        {
            get { return Path.Combine(RuntimeDir, "activation.dat"); }
        }

        /// <summary>V2.4.0.407：档位生效 + 激活校验（内嵌档位，无 vip.ini）。
        /// 免费版（VipTier=0）收费功能全关；收费版首次运行落盘激活记录（本机硬件指纹），每次启动比对，满 2 台降级免费效果。
        /// themeColor/titleSuffix 从 config.ini 读取（收费版主题色可改；12.9 档标题可自定义）。</summary>
        public static void InitTierConfig()
        {
            try
            {
                if (VipTier <= 0) { EnableTheme = false; BadgeDebug = false; EnableCustomTitle = false; TierActive = true; TitleSuffix = ""; return; } // V2.4.0.410：免费版强制无后缀
                TierActive = CheckActivation();
                EnableTheme = TierActive;
                BadgeDebug = TierActive && VipTier >= 2;
                EnableCustomTitle = TierActive && VipTier >= 3;
                if (File.Exists(IniPath))
                {
                    var ini = new IniFileHelper(IniPath);
                    if (EnableTheme)
                    {
                        string tc = Content(ini, "themeColor", "");
                        ThemeColor = string.IsNullOrWhiteSpace(tc) ? "purple" : tc;
                    }
                    if (VipTier >= 3)
                    {
                        string ts = Content(ini, "titleSuffix", "");
                        if (!string.IsNullOrWhiteSpace(ts)) TitleSuffix = ts;
                    }
                }
                if (TitleSuffix == "" && VipTier >= 1) TitleSuffix = "（赞助版）"; // V2.4.0.410：收费版默认标题后缀=赞助版（原"至尊 VIP 版"）
            }
            catch { }
        }

        /// <summary>V2.4.0.407：收费版激活校验（激活记录 运行组件\activation.dat，限 2 台硬件指纹）。
        /// 首次运行创建记录并写入本机指纹；新指纹未满 2 台追加；满 2 台返回 false（降级免费效果）。异常放行防误伤。</summary>
        public static bool CheckActivation()
        {
            if (VipTier <= 0) return true;
            try
            {
                string cur = GetMachineFingerprint();
                if (!File.Exists(ActivationPath))
                {
                    Directory.CreateDirectory(RuntimeDir);
                    File.WriteAllText(ActivationPath, EncAct(new List<string> { cur }), new System.Text.UTF8Encoding(false));
                    return true;
                }
                var fps = DecAct(File.ReadAllText(ActivationPath, System.Text.Encoding.UTF8));
                if (fps.Contains(cur)) return true;
                if (fps.Count < 2) { fps.Add(cur); File.WriteAllText(ActivationPath, EncAct(fps), new System.Text.UTF8Encoding(false)); return true; }
                return false;
            }
            catch { return true; }
        }

        /// <summary>V2.4.0.407：本机硬件指纹（CPU ProcessorId + 主板序列号 + 网卡 MAC → SHA256 hex）。</summary>
        public static string GetMachineFingerprint()
        {
            try
            {
                var sb = new System.Text.StringBuilder();
                try
                {
                    using (var mo = new System.Management.ManagementObjectSearcher("SELECT ProcessorId FROM Win32_Processor"))
                        foreach (var o in mo.Get()) { var v = o["ProcessorId"]; if (v != null && !string.IsNullOrWhiteSpace(v.ToString())) { sb.Append(v.ToString()); break; } }
                }
                catch { }
                try
                {
                    using (var mo = new System.Management.ManagementObjectSearcher("SELECT SerialNumber FROM Win32_BaseBoard"))
                        foreach (var o in mo.Get()) { var v = o["SerialNumber"]; if (v != null && !string.IsNullOrWhiteSpace(v.ToString())) { sb.Append("|" + v.ToString()); break; } }
                }
                catch { }
                try
                {
                    foreach (var ni in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
                    {
                        if (ni.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up && ni.NetworkInterfaceType != System.Net.NetworkInformation.NetworkInterfaceType.Loopback)
                        { sb.Append("|" + ni.GetPhysicalAddress().ToString()); break; }
                    }
                }
                catch { }
                if (sb.Length == 0) sb.Append(System.Environment.MachineName + "|" + System.Environment.UserName);
                using (var sha = System.Security.Cryptography.SHA256.Create())
                {
                    var h = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(sb.ToString()));
                    return string.Concat(h.Select(b => b.ToString("x2")));
                }
            }
            catch { return "fp-" + System.Environment.MachineName.GetHashCode(); }
        }

        private static string EncAct(List<string> fps)
        {
            var s = "PQFA1|" + string.Join("|", fps);
            var b = System.Text.Encoding.UTF8.GetBytes(s);
            for (int i = 0; i < b.Length; i++) b[i] ^= 0x5A;
            return Convert.ToBase64String(b);
        }
        private static List<string> DecAct(string v)
        {
            try
            {
                var b = Convert.FromBase64String(v);
                for (int i = 0; i < b.Length; i++) b[i] ^= 0x5A;
                var s = System.Text.Encoding.UTF8.GetString(b);
                if (!s.StartsWith("PQFA1|")) return new List<string>();
                return s.Substring(6).Split('|').ToList();
            }
            catch { return new List<string>(); }
        }

        /// <summary>V2.4.0.407：收费版持久化键写 config.ini（themeColor/titleSuffix，供 SetVipConfig 调用）。</summary>
        public static void SaveTierKey(string key, string value)
        {
            try
            {
                IniFileHelper ini = new IniFileHelper(IniPath);
                ini.WriteIniString(Section, key, value ?? "");
            }
            catch { }
        }

        /// <summary>保存窗口状态（关闭时调用）。</summary>
        /// <summary>立即把分隔条位置写入配置文件（不依赖窗口关闭，拖动完就落盘，防止异常退出丢失）。</summary>
        public static void SaveLeftPanelWidth()
        {
            try
            {
                IniFileHelper ini = new IniFileHelper(IniPath);
                ini.WriteIniInt(Section, "leftPanelWidth", LeftPanelWidth);
            }
            catch
            {
            }
        }

        /// <summary>窗口关闭时保存窗口位置/大小（连同分隔条位置）。</summary>
        public static void SaveWindowState(double left, double top, double width, double height)
        {
            try
            {
                IniFileHelper ini = new IniFileHelper(IniPath);
                ini.WriteIniInt(Section, "windowWidth", (int)width);
                ini.WriteIniInt(Section, "windowHeight", (int)height);
                ini.WriteIniInt(Section, "windowLeft", (int)left);
                ini.WriteIniInt(Section, "windowTop", (int)top);
                ini.WriteIniInt(Section, "leftPanelWidth", LeftPanelWidth);
                ini.WriteIniInt(Section, "foldAutoText", FoldAutoText);
                ini.WriteIniInt(Section, "foldSealParams", FoldSealParams);
                ini.WriteIniInt(Section, "foldOther", FoldOther);
                ini.WriteIniInt(Section, "foldDisp", FoldDisp);
                ini.WriteIniInt(Section, "foldRand", FoldRand);
                ini.WriteIniInt(Section, "foldRender", FoldRender);
                ini.WriteIniInt(Section, "foldRidge", FoldRidge);
                ini.WriteIniInt(Section, "foldWhite", FoldWhite);
                ini.WriteIniInt(Section, "foldRange", FoldRange);
                ini.WriteIniInt(Section, "foldText", FoldText);
                ini.WriteIniInt(Section, "foldMode", FoldMode);
                ini.WriteIniInt(Section, "foldDpi", FoldDpi);
                ini.WriteIniInt(Section, "foldName", FoldName);
            }
            catch
            {
            }
        }

        /// <summary>保存界面关键配置（更改时调用）。</summary>
        public static void SaveUiConfig()
        {
            try
            {
                IniFileHelper ini = new IniFileHelper(IniPath);
                ini.WriteIniInt(Section, "wjType", WjType);
                ini.WriteIniInt(Section, "qfzType", QfzType);
                ini.WriteIniInt(Section, "yzType", YzType);
                ini.WriteIniInt(Section, "yzTypeVersion", 3);
                ini.WriteIniInt(Section, "wzType", WzType);
                ini.WriteIniInt(Section, "qbflag", QbFlag);
                ini.WriteIniInt(Section, "size", Size);
                ini.WriteIniInt(Section, "rotation", Rotation);
                ini.WriteIniInt(Section, "opacity", Opacity);
                ini.WriteIniInt(Section, "wz", WzPercent);
                ini.WriteIniInt(Section, "maxfgs", MaxFgs);
                ini.WriteIniInt(Section, "outputQualityDpi", OutputQualityDpi);
                ini.WriteIniString(Section, "outputFormat", OutputFormat ?? "pdf"); // V1.0.0.46
                ini.WriteIniInt(Section, "yzIndex", YzIndex);
                // 输出文件名后缀
                ini.WriteIniString(Section, "outputNameMark", OutputNameMark ?? "");
                ini.WriteIniInt(Section, "outputNamePos", OutputNamePos);
                ini.WriteIniInt(Section, "outputNameSeqType", OutputNameSeqType);
                ini.WriteIniInt(Section, "outputNamePad", OutputNamePad);
                ini.WriteIniInt(Section, "outputNameTs", OutputNameTs ? 1 : 0);
                ini.WriteIniString(Section, "outputNameTsFormat", OutputNameTsFormat ?? "yyyyMMdd");
                ini.WriteIniString(Section, "lastStampImagePath", LastStampImagePath);
                if (LastSelectedStampNames != null && LastSelectedStampNames.Count > 0)
                    ini.WriteIniString(Section, "lastSelectedStampNames", string.Join(";", LastSelectedStampNames));
                else
                    ini.WriteIniString(Section, "lastSelectedStampNames", "");
                ini.WriteIniString(Section, "contextKeywords", ContextKeywords ?? "");
                ini.WriteIniInt(Section, "contextRange", ContextRange);
                ini.WriteIniInt(Section, "contextMatch", ContextMatch);
                ini.WriteIniInt(Section, "contextExcludeSpaces", ContextExcludeSpaces ? 1 : 0);
                ini.WriteIniInt(Section, "contextFilterEnabled", ContextFilterEnabled ? 1 : 0);
                // V145：输出目录锁定
                ini.WriteIniString(Section, "outputDir", OutputDir ?? "");
                ini.WriteIniInt(Section, "outputDirLocked", OutputDirLocked);
                ini.WriteIniInt(Section, "foldDisp", FoldDisp);
                ini.WriteIniInt(Section, "foldRand", FoldRand);
                ini.WriteIniInt(Section, "foldRender", FoldRender);
                ini.WriteIniInt(Section, "foldRidge", FoldRidge);
                ini.WriteIniInt(Section, "foldWhite", FoldWhite);
                ini.WriteIniInt(Section, "foldRange", FoldRange);
                ini.WriteIniInt(Section, "foldText", FoldText);
                ini.WriteIniInt(Section, "foldMode", FoldMode);
                ini.WriteIniInt(Section, "foldDpi", FoldDpi);
                ini.WriteIniInt(Section, "foldName", FoldName);
                // V2.4.0.407：收费版持久化（主题色/自定义标题；免费版不写）
                if (VipTier >= 1) ini.WriteIniString(Section, "themeColor", ThemeColor ?? "");
                if (VipTier >= 3) ini.WriteIniString(Section, "titleSuffix", TitleSuffix ?? "");
            }
            catch
            {
            }
        }

        /// <summary>盖章渲染方案是否存在（idx 1~4）。</summary>
        public static bool TexPresetExists(int idx)
        {
            if (idx == 1) return TexPreset1Exists;
            if (idx == 2) return TexPreset2Exists;
            if (idx == 3) return TexPreset3Exists;
            if (idx == 4) return TexPreset4Exists;
            return false;
        }

        /// <summary>盖章渲染方案参数（idx 1~4，7 参数顺序：明暗/斑点大小/渐变/露白/内部斑点/径向/色调）；未保存返回 null。</summary>
        public static int[] GetTexPreset(int idx)
        {
            if (!TexPresetExists(idx)) return null;
            switch (idx)
            {
                case 1: return new[] { TexPreset1Brightness, TexPreset1Blob, TexPreset1Gradient, TexPreset1White, TexPreset1Spot, TexPreset1Radial, TexPreset1Cast };
                case 2: return new[] { TexPreset2Brightness, TexPreset2Blob, TexPreset2Gradient, TexPreset2White, TexPreset2Spot, TexPreset2Radial, TexPreset2Cast };
                case 3: return new[] { TexPreset3Brightness, TexPreset3Blob, TexPreset3Gradient, TexPreset3White, TexPreset3Spot, TexPreset3Radial, TexPreset3Cast };
                case 4: return new[] { TexPreset4Brightness, TexPreset4Blob, TexPreset4Gradient, TexPreset4White, TexPreset4Spot, TexPreset4Radial, TexPreset4Cast };
            }
            return null;
        }

        /// <summary>保存盖章渲染方案（idx 1~4），立即写入 ini。</summary>
        public static void SetTexPreset(int idx, int[] v)
        {
            if (idx < 1 || idx > 4 || v == null || v.Length != 7) return;
            switch (idx)
            {
                case 1:
                    TexPreset1Exists = true;
                    TexPreset1Brightness = v[0]; TexPreset1Blob = v[1]; TexPreset1Gradient = v[2];
                    TexPreset1White = v[3]; TexPreset1Spot = v[4]; TexPreset1Radial = v[5]; TexPreset1Cast = v[6];
                    break;
                case 2:
                    TexPreset2Exists = true;
                    TexPreset2Brightness = v[0]; TexPreset2Blob = v[1]; TexPreset2Gradient = v[2];
                    TexPreset2White = v[3]; TexPreset2Spot = v[4]; TexPreset2Radial = v[5]; TexPreset2Cast = v[6];
                    break;
                case 3:
                    TexPreset3Exists = true;
                    TexPreset3Brightness = v[0]; TexPreset3Blob = v[1]; TexPreset3Gradient = v[2];
                    TexPreset3White = v[3]; TexPreset3Spot = v[4]; TexPreset3Radial = v[5]; TexPreset3Cast = v[6];
                    break;
                case 4:
                    TexPreset4Exists = true;
                    TexPreset4Brightness = v[0]; TexPreset4Blob = v[1]; TexPreset4Gradient = v[2];
                    TexPreset4White = v[3]; TexPreset4Spot = v[4]; TexPreset4Radial = v[5]; TexPreset4Cast = v[6];
                    break;
            }
            SaveTexturePresets();
        }

        /// <summary>将 4 组渲染方案写入 ini。</summary>
        public static void SaveTexturePresets()
        {
            try
            {
                IniFileHelper ini = new IniFileHelper(IniPath);
                string[] names = { "Brightness", "Blob", "Gradient", "White", "Spot", "Radial", "Cast" };
                for (int i = 1; i <= 4; i++)
                {
                    ini.WriteIniInt(Section, "texPreset" + i + "Exists", TexPresetExists(i) ? 1 : 0);
                    int[] v = GetTexPreset(i);
                    for (int k = 0; k < 7; k++)
                    {
                        ini.WriteIniInt(Section, "texPreset" + i + names[k], v != null ? v[k] : 0);
                    }
                }
            }
            catch
            {
            }
        }

        // ---------- 印章列表（V2.0.1 起合并到 config.ini 的 stampPaths 键） ----------

        /// <summary>读取印章图片路径列表（兼容旧调用，内部基于条目列表）。</summary>
        public static List<string> LoadStampPaths()
        {
            List<string> result = new List<string>();
            foreach (StampEntry e in LoadStampEntries())
            {
                result.Add(e.Path);
            }
            return result;
        }

        /// <summary>内部方法：将印章路径列表写入 config.ini（用分号分隔）。</summary>
        private static void SaveStampPathsInternal(List<string> paths)
        {
            try
            {
                IniFileHelper ini = new IniFileHelper(IniPath);
                ini.WriteIniString(Section, StampPathsIniKey, string.Join(";", paths));
            }
            catch
            {
                // 保存失败不影响主流程
            }
        }

        /// <summary>追加印章图片路径到 config.ini（显示名默认=文件名不含后缀；兼容旧调用）。</summary>
        public static void AppendStampPaths(IEnumerable<string> paths)
        {
            foreach (string p in paths)
            {
                string path = p.Trim();
                if (path.Length > 0)
                {
                    AppendStampEntry(Path.GetFileNameWithoutExtension(path), path);
                }
            }
        }

        /// <summary>从 config.ini 删除指定印章路径（大小写不敏感；同路径的多个条目一并删除）。</summary>
        public static void RemoveStampPath(string path)
        {
            try
            {
                List<StampEntry> entries = LoadStampEntries();
                entries.RemoveAll(e => string.Equals(e.Path, path, StringComparison.OrdinalIgnoreCase));
                SaveStampEntriesInternal(entries);
            }
            catch
            {
                // 保存失败不影响主流程
            }
        }

        /// <summary>按显示名删除指定印章条目（大小写不敏感）。
        /// 级联：删除参数节、库内图片（非库内文件不删）。</summary>
        public static void RemoveStampEntry(string displayName)
        {
            if (string.IsNullOrWhiteSpace(displayName)) return;
            try
            {
                string key = displayName.Trim();
                // 先取该章路径（显示名唯一；用于判断是否库内文件）
                string mainPath = LoadStampEntries()
                    .FirstOrDefault(e => string.Equals(e.DisplayName, key, StringComparison.OrdinalIgnoreCase))?.Path;

                List<StampEntry> entries = LoadStampEntries();
                entries.RemoveAll(e => string.Equals(e.DisplayName, key, StringComparison.OrdinalIgnoreCase));
                SaveStampEntriesInternal(entries);
                LastSelectedStampNames.RemoveAll(n => string.Equals(n, key, StringComparison.OrdinalIgnoreCase));
                RemoveStampParamsSection(key);

                // 删除该章库内图片（若为库内文件）
                if (!string.IsNullOrWhiteSpace(mainPath) && IsInLibrary(mainPath))
                {
                    DeleteLibraryFile(mainPath);
                }
            }
            catch
            {
                // 保存失败不影响主流程
            }
        }

        /// <summary>印章重命名：更新显示名（参数记忆迁移到新名，勾选集合同步）。</summary>
        public static void RenameStampEntry(string oldName, string newName)
        {
            if (string.IsNullOrWhiteSpace(oldName) || string.IsNullOrWhiteSpace(newName)) return;
            oldName = oldName.Trim();
            newName = newName.Trim();
            if (string.Equals(oldName, newName, StringComparison.OrdinalIgnoreCase)) return;
            try
            {
                List<StampEntry> entries = LoadStampEntries();
                for (int i = 0; i < entries.Count; i++)
                {
                    if (string.Equals(entries[i].DisplayName, oldName, StringComparison.OrdinalIgnoreCase))
                    {
                        entries[i] = new StampEntry(newName, entries[i].Path);
                    }
                }
                SaveStampEntriesInternal(entries);
                // 参数记忆迁移：旧节复制到新节后删除旧节
                StampParams legacy = LoadStampParamsCore(oldName);
                if (HasStampParams(oldName))
                {
                    SaveStampParams(newName, legacy);
                    RemoveStampParamsSection(oldName);
                }
                // 勾选集合同步
                for (int i = 0; i < LastSelectedStampNames.Count; i++)
                {
                    if (string.Equals(LastSelectedStampNames[i], oldName, StringComparison.OrdinalIgnoreCase))
                    {
                        LastSelectedStampNames[i] = newName;
                    }
                }
            }
            catch
            {
                // 保存失败不影响主流程
            }
        }

        /// <summary>印章条目（显示名 + 文件路径）。显示名默认=文件名不含后缀，可重命名，全列表唯一。</summary>
        public sealed class StampEntry
        {
            public StampEntry(string displayName, string path)
            {
                DisplayName = displayName ?? string.Empty;
                Path = path ?? string.Empty;
            }

            public string DisplayName { get; }
            public string Path { get; }
        }

        /// <summary>读取印章条目列表（含显示名）；旧格式（纯路径）自动识别，显示名取文件名不含后缀。</summary>
        public static List<StampEntry> LoadStampEntries()
        {
            List<StampEntry> result = new List<StampEntry>();
            try
            {
                IniFileHelper ini = new IniFileHelper(IniPath);
                string raw = Content(ini, StampPathsIniKey, "");


                if (!string.IsNullOrWhiteSpace(raw))
                {
                    foreach (string item in raw.Split(StampPathsSeparator, StringSplitOptions.RemoveEmptyEntries))
                    {
                        string seg = item.Trim();
                        if (seg.Length == 0) continue;
                        string displayName;
                        string path;
                        int bar = seg.IndexOf('|');
                        if (bar > 0 && bar < seg.Length - 1)
                        {
                            displayName = seg.Substring(0, bar).Trim();
                            path = seg.Substring(bar + 1).Trim();
                            if (displayName.Length == 0) displayName = Path.GetFileNameWithoutExtension(path);
                        }
                        else
                        {
                            path = seg;
                            displayName = Path.GetFileNameWithoutExtension(path);
                        }
                        if (path.Length > 0)
                        {
                            result.Add(new StampEntry(displayName, path));
                        }
                    }
                }
                // 批处理运行期的内存条目（智能体任务的印章图，不落盘）
                lock (RuntimeStampEntries)
                {
                    foreach (StampEntry e in RuntimeStampEntries)
                    {
                        if (e != null && !string.IsNullOrWhiteSpace(e.Path)) result.Add(e);
                    }
                }
            }
            catch
            {
                // 读取失败时返回空列表
            }
            return result;
        }

        /// <summary>内部方法：将印章条目列表写入 config.ini（显示名|路径，分号分隔）。</summary>
        private static void SaveStampEntriesInternal(List<StampEntry> entries)
        {
            try
            {
                IniFileHelper ini = new IniFileHelper(IniPath);
                List<string> segs = new List<string>();
                foreach (StampEntry e in entries)
                {
                    if (string.IsNullOrWhiteSpace(e.Path)) continue;
                    string name = string.IsNullOrWhiteSpace(e.DisplayName)
                        ? Path.GetFileNameWithoutExtension(e.Path)
                        : e.DisplayName.Trim();
                    // B-31 缺陷修复：写入前清洗显示名——name|path 用 ';' 分隔，名字里带 ';' 会把整条列表写坏
                    name = SanitizeStampDisplayName(name);
                    if (name.Length == 0) name = SanitizeStampDisplayName(Path.GetFileNameWithoutExtension(e.Path));
                    if (name.Length == 0) continue;
                    segs.Add(name + "|" + e.Path.Trim());
                }
                ini.WriteIniString(Section, StampPathsIniKey, string.Join(";", segs));
            }
            catch
            {
                // 保存失败不影响主流程
            }
        }

        /// <summary>追加一个印章条目（显示名唯一由调用方保证；同路径允许多次导入、显示名不同即可）。</summary>
        public static void AppendStampEntry(string displayName, string path)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(path)) return;
                string name = string.IsNullOrWhiteSpace(displayName)
                    ? Path.GetFileNameWithoutExtension(path)
                    : displayName.Trim();
                List<StampEntry> entries = LoadStampEntries();
                if (!entries.Exists(e => string.Equals(e.DisplayName, name, StringComparison.OrdinalIgnoreCase)))
                {
                    entries.Add(new StampEntry(name, path.Trim()));
                    SaveStampEntriesInternal(entries);
                }
            }
            catch
            {
                // 保存失败不影响主流程
            }
        }

        /// <summary>判断某显示名在印章列表中是否已存在（大小写不敏感）。</summary>
        public static bool StampDisplayNameExists(string displayName)
        {
            if (string.IsNullOrWhiteSpace(displayName)) return false;
            return LoadStampEntries().Exists(e =>
                string.Equals(e.DisplayName, displayName.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>印章显示名清洗：去掉会破坏 config.ini 印章列表存储格式的字符（';'、'|'、'='、'['、']'、控制字符），限长 30。</summary>
        public static string SanitizeStampDisplayName(string name)
        {
            string n = (name ?? "").Trim();
            if (n.Length == 0) return n;
            char[] bad = { ';', '|', '=', '[', ']', '\r', '\n', '\0' };
            foreach (char c in bad) n = n.Replace(c.ToString(), "");
            n = n.Trim();
            if (n.Length > 30) n = n.Substring(0, 30);
            return n;
        }

        // ---------- 印章库（V82：印章图片统一复制进 EXE 同目录"印章库"，避免依赖外部路径） ----------

        /// <summary>印章库目录 = EXE 同目录"印章库"。</summary>
        public static string StampLibraryDir
        {
            get { return Path.Combine(RuntimeDir, "印章库"); }
        }

        /// <summary>判断路径是否位于印章库内（库内文件删除时不再询问外部文件）。V1.0.0.37：规范化后按分隔符判断，
        /// 避免 "印章库2" 等同级前缀目录被误判为库内。</summary>
        public static bool IsInLibrary(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return false;
            try
            {
                string lib = Path.GetFullPath(StampLibraryDir);
                string full = Path.GetFullPath(path);
                if (string.Equals(full, lib, StringComparison.OrdinalIgnoreCase)) return true; // 目录本身视为库内
                return full.StartsWith(lib + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>把印章图片复制进印章库（重名自动加序号），返回库内路径；源已在库内则原样返回。</summary>
        public static string ImportStampToLibrary(string srcPath)
        {
            if (string.IsNullOrWhiteSpace(srcPath) || !File.Exists(srcPath)) return srcPath;
            try
            {
                if (IsInLibrary(srcPath)) return srcPath;
                Directory.CreateDirectory(StampLibraryDir);
                string ext = Path.GetExtension(srcPath);
                if (string.IsNullOrEmpty(ext)) ext = ".png";
                string baseName = Path.GetFileNameWithoutExtension(srcPath);
                string dest = Path.Combine(StampLibraryDir, baseName + ext);
                int n = 2;
                while (File.Exists(dest))
                {
                    dest = Path.Combine(StampLibraryDir, baseName + "_" + n.ToString() + ext);
                    n++;
                }
                File.Copy(srcPath, dest);
                return dest;
            }
            catch
            {
                // 复制失败（如只读目录）时回退原路径，不阻断导入
                return srcPath;
            }
        }

        /// <summary>删除库内图片文件（仅当文件确实在印章库内才删除，外部文件不动）。</summary>
        public static void DeleteLibraryFile(string path)
        {
            try
            {
                if (IsInLibrary(path) && File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
                // 删除失败（占用中）不阻断主流程
            }
        }


        // ---------- 按文字盖章历史 ----------

        /// <summary>读取已保存的盖章文字历史（最新在前）。</summary>
        public static List<string> LoadAutoStampHistory()
        {
            List<string> result = new List<string>();
            try
            {
                IniFileHelper ini = new IniFileHelper(IniPath);
                string raw = ini.ContentValue(Section, AutoStampHistoryIniKey);
                if (string.IsNullOrWhiteSpace(raw))
                {
                    return result;
                }

                foreach (string item in raw.Split(new[] { AutoStampHistorySeparator }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string text = item.Trim();
                    if (text.Length > 0)
                    {
                        result.Add(text);
                    }
                }
            }
            catch
            {
            }
            return result;
        }

        /// <summary>记录一条盖章文字（最新在前、去重、最多 10 条）。</summary>
        public static void RecordAutoStampKeyword(string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword))
            {
                return;
            }

            try
            {
                List<string> history = LoadAutoStampHistory();
                List<string> offsets = LoadAutoStampOffsets();
                int oldIdx = history.FindIndex(x => string.Equals(x, keyword, StringComparison.Ordinal));
                string keepOffset = "0|0|0";
                if (oldIdx >= 0 && oldIdx < offsets.Count)
                {
                    keepOffset = offsets[oldIdx];
                }
                if (oldIdx >= 0)
                {
                    history.RemoveAt(oldIdx);
                    if (oldIdx < offsets.Count)
                    {
                        offsets.RemoveAt(oldIdx);
                    }
                }
                history.Insert(0, keyword.Trim());
                offsets.Insert(0, keepOffset);
                if (history.Count > MaxAutoStampHistory)
                {
                    history.RemoveRange(MaxAutoStampHistory, history.Count - MaxAutoStampHistory);
                    offsets.RemoveRange(MaxAutoStampHistory, offsets.Count - MaxAutoStampHistory);
                }

                IniFileHelper ini = new IniFileHelper(IniPath);
                ini.WriteIniString(Section, AutoStampHistoryIniKey, string.Join(AutoStampHistorySeparator, history));
                ini.WriteIniString(Section, AutoStampOffsetIniKey, string.Join(AutoStampHistorySeparator, offsets));
            }
            catch
            {
            }
        }

        /// <summary>从历史中删除指定文字（下拉项右侧删除叉）。</summary>
        public static void RemoveAutoStampKeyword(string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword))
            {
                return;
            }

            try
            {
                List<string> history = LoadAutoStampHistory();
                List<string> offsets = LoadAutoStampOffsets();
                int idx = history.FindIndex(x => string.Equals(x, keyword, StringComparison.Ordinal));
                history.RemoveAll(x => string.Equals(x, keyword, StringComparison.Ordinal));
                if (idx >= 0 && idx < offsets.Count)
                {
                    offsets.RemoveAt(idx);
                }
                IniFileHelper ini = new IniFileHelper(IniPath);
                ini.WriteIniString(Section, AutoStampHistoryIniKey, string.Join(AutoStampHistorySeparator, history));
                ini.WriteIniString(Section, AutoStampOffsetIniKey, string.Join(AutoStampHistorySeparator, offsets));
            }
            catch
            {
            }
        }

        // ---------- 按文字盖章中心偏移记忆（随搜索文字保存，与历史列表同索引对应） ----------

        /// <summary>读取中心偏移记忆串（与历史同序，每项 "1|x|y"，分隔符同历史）。</summary>
        private static List<string> LoadAutoStampOffsets()
        {
            List<string> result = new List<string>();
            try
            {
                IniFileHelper ini = new IniFileHelper(IniPath);
                string raw = ini.ContentValue(Section, AutoStampOffsetIniKey);
                if (string.IsNullOrWhiteSpace(raw))
                {
                    return result;
                }

                foreach (string item in raw.Split(new[] { AutoStampHistorySeparator }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string t = item.Trim();
                    if (t.Length > 0)
                    {
                        result.Add(t);
                    }
                }
            }
            catch
            {
            }
            return result;
        }

        private static void SaveAutoStampOffsets(List<string> offsets)
        {
            try
            {
                IniFileHelper ini = new IniFileHelper(IniPath);
                ini.WriteIniString(Section, AutoStampOffsetIniKey, string.Join(AutoStampHistorySeparator, offsets));
            }
            catch
            {
            }
        }

        /// <summary>取某盖章文字记忆的中心偏移（enabled=是否勾选；无记忆返回 false/0/0）。</summary>
        public static void GetCenterOffsetForKeyword(string keyword, out bool enabled, out float offsetXmm, out float offsetYmm)
        {
            enabled = false;
            offsetXmm = 0f;
            offsetYmm = 0f;
            if (string.IsNullOrWhiteSpace(keyword))
            {
                return;
            }

            List<string> history = LoadAutoStampHistory();
            List<string> offsets = LoadAutoStampOffsets();
            int idx = history.FindIndex(x => string.Equals(x, keyword.Trim(), StringComparison.Ordinal));
            if (idx < 0 || idx >= offsets.Count)
            {
                return;
            }

            string[] parts = offsets[idx].Split('|');
            if (parts.Length < 3)
            {
                return;
            }

            enabled = parts[0] == "1";
            float.TryParse(parts[1], out offsetXmm);
            float.TryParse(parts[2], out offsetYmm);
        }

        /// <summary>把某盖章文字的中心偏移写入记忆（该词必须已在历史中；越界值限制到 ±500mm）。</summary>
        public static void SetCenterOffsetForKeyword(string keyword, bool enabled, float offsetXmm, float offsetYmm)
        {
            if (string.IsNullOrWhiteSpace(keyword))
            {
                return;
            }

            List<string> history = LoadAutoStampHistory();
            int idx = history.FindIndex(x => string.Equals(x, keyword.Trim(), StringComparison.Ordinal));
            if (idx < 0)
            {
                return;
            }

            float cx = Math.Max(-500f, Math.Min(500f, offsetXmm));
            float cy = Math.Max(-500f, Math.Min(500f, offsetYmm));
            List<string> offsets = LoadAutoStampOffsets();
            while (offsets.Count < history.Count)
            {
                offsets.Add("0|0|0");
            }
            offsets[idx] = (enabled ? "1" : "0") + "|" + cx.ToString("0.##") + "|" + cy.ToString("0.##");
            SaveAutoStampOffsets(offsets);
        }

        // ---------- 按印章保存参数（每个印章记住自己上次用的尺寸/旋转/不透明度等 7 项） ----------

        /// <summary>单个印章的参数快照（随印章文件名分别保存，切换印章时恢复）。</summary>
        public sealed class StampParams
        {
            public int Size = 40;            // 印章尺寸 mm
            public int Rotation = 0;         // 旋转角度
            public int RotationHandle = 0;   // 旋转处理 0=旋转切边 1=不切边
            public int Opacity = 60;         // 不透明度 %
            public bool RandomParams = false;// 盖章随机旋转
            public int RandomRange = 30;       // 盖章随机旋转角度范围（0~360°，0=不随机旋转）V1.0.0.83：默认 30（用户确认智能体/UI 统一默认值）
            public int RandomOffsetXMm = 10;   // 盖章随机横向位移范围（0~200 mm，0=横向不随机；横向 -X~+X 随机）V1.0.0.83：默认 10
            public int RandomOffsetYMm = 10;   // 盖章随机纵向位移范围（0~200 mm，0=纵向不随机；纵向 -Y~+Y 随机）V1.0.0.83：默认 10
            public bool RemoveWhite = false; // 去除白色背景
            public int Tolerance = 20;       // 容差
            public int MaxSplit = 500;       // 骑缝章最大分割数（随印章记忆，默认500）
            public bool SeamFirstEnabled = true; // V1.1.0.3：骑缝章首页章宽开关（默认开）
            public int SeamFirstRatio = 20;      // V1.1.0.3：骑缝章首页章宽占比 %  V1.1.0.4：默认20、范围5~45
            public bool SeamLastEnabled = true;  // V1.1.0.3：骑缝章尾页章宽开关（默认开）
            public int SeamLastRatio = 20;       // V1.1.0.3：骑缝章尾页章宽占比 %  V1.1.0.4：默认20、范围5~45
            public bool TextureQuality = false; // 盖章渲染（勾选后按四维上限随机生成印泥质感）
            public int TextureBrightness = 20;  // 明暗强度上限 0-100  V1.0.0.83：默认 20（用户确认值）
            public int TextureBlob = 10;        // 斑块大小上限 0-100  V1.0.0.83：默认 10
            public int TextureGradient = 10;    // 渐变上限 0-100  V1.0.0.83：默认 10
            public int TextureWhite = 20;       // 局部露白上限 0-100  V1.0.0.83：默认 20
            public int TextureSpot = 20;        // 内部斑点上限 0-100  V1.0.0.83：默认 20
            public int TextureRadial = 20;       // 径向压印上限 0-100（中心深边缘浅）V1.0.0.83：默认 20
            public int TextureCast = 0;         // 整体色偏上限 0-100（印泥批次色差）V1.0.0.83：默认 0（不变）
            public int TexturePresetIndex = 0;  // 当前渲染方案（0=自定义，1-4=方案N，随章记忆，见规范 §7.3）
        }

        private static string StampParamSection(string stampFileName)
        {
            return "stamp_" + (string.IsNullOrWhiteSpace(stampFileName) ? "default" : stampFileName.Trim());
        }

        /// <summary>某显示名（或文件名）是否已有保存的参数记录。</summary>
        public static bool HasStampParams(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return false;
            try
            {
                IniFileHelper ini = new IniFileHelper(IniPath);
                string sec = StampParamSection(key);
                return !string.IsNullOrEmpty(ini.ContentValue(sec, "size"));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>读取参数核心实现（按指定 key 读节）。</summary>
        private static StampParams LoadStampParamsCore(string key)
        {
            StampParams p = new StampParams();
            if (string.IsNullOrWhiteSpace(key))
            {
                return p;
            }
            try
            {
                IniFileHelper ini = new IniFileHelper(IniPath);
                string sec = StampParamSection(key);
                p.Size = ini.GetIniInt(sec, "size", p.Size);
                p.Rotation = ini.GetIniInt(sec, "rotation", p.Rotation);
                p.RotationHandle = ini.GetIniInt(sec, "rotationHandle", p.RotationHandle);
                p.Opacity = ini.GetIniInt(sec, "opacity", p.Opacity);
                p.RandomParams = ini.GetIniInt(sec, "randomParams", 0) == 1;
                p.RandomRange = ini.GetIniInt(sec, "randomRange", p.RandomRange);
                // 随机角度与位移（V2.3.2.13 起不再迁移旧键 randomOffsetMm：用户打开新版本均为默认值，自行重新配置；
                // 旧键残留不再读取，避免"用户设 0 被旧键覆盖"）
                p.RandomOffsetXMm = ini.GetIniInt(sec, "randomOffsetXMm", p.RandomOffsetXMm);
                p.RandomOffsetYMm = ini.GetIniInt(sec, "randomOffsetYMm", p.RandomOffsetYMm);
                p.RemoveWhite = ini.GetIniInt(sec, "removeWhite", 0) == 1;
                p.Tolerance = ini.GetIniInt(sec, "tolerance", p.Tolerance);
                p.MaxSplit = ini.GetIniInt(sec, "maxSplit", p.MaxSplit);
                p.SeamFirstEnabled = ini.GetIniInt(sec, "seamFirstEnabled", p.SeamFirstEnabled ? 1 : 0) == 1;
                p.SeamFirstRatio = ini.GetIniInt(sec, "seamFirstRatio", p.SeamFirstRatio);
                p.SeamLastEnabled = ini.GetIniInt(sec, "seamLastEnabled", p.SeamLastEnabled ? 1 : 0) == 1;
                p.SeamLastRatio = ini.GetIniInt(sec, "seamLastRatio", p.SeamLastRatio);
                p.TextureQuality = ini.GetIniInt(sec, "textureQuality", 0) == 1;
                p.TextureBrightness = ini.GetIniInt(sec, "textureBrightness", p.TextureBrightness);
                p.TextureBlob = ini.GetIniInt(sec, "textureBlob", p.TextureBlob);
                p.TextureGradient = ini.GetIniInt(sec, "textureGradient", p.TextureGradient);
                p.TextureWhite = ini.GetIniInt(sec, "textureWhite", p.TextureWhite);
                p.TextureSpot = ini.GetIniInt(sec, "textureSpot", p.TextureSpot);
                p.TextureRadial = ini.GetIniInt(sec, "textureRadial", p.TextureRadial);
                p.TextureCast = ini.GetIniInt(sec, "textureCast", p.TextureCast);
                p.TexturePresetIndex = ini.GetIniInt(sec, "texturePresetIndex", 0);
            }
            catch
            {
                // 读取失败保持默认
            }
            return p;
        }

        /// <summary>读取某印章参数（key=显示名）；无记录返回默认参数（V2.3.2.14：移除旧文件名节迁移）。</summary>
        public static StampParams LoadStampParams(string stampFileName)
        {
            // 批处理（智能体调用）运行期覆盖：任务 JSON 给出的印章参数只在本次进程内生效，
            // 不写回用户的 config.ini——手册铁律「config.ini 只能读、不能改」。
            // B-8 缺陷修复：此前 CLI 走 SaveStampParams + SaveUiConfig，把任务参数永久写进用户配置
            // （还会改写全局 size/rotation/opacity），用户界面里为该章配好的参数被覆盖。
            StampParams ov = RuntimeStampParamsOverride;
            if (ov != null) return ov;

            if (string.IsNullOrWhiteSpace(stampFileName))
            {
                return new StampParams();
            }
            return LoadStampParamsCore(stampFileName.Trim());
        }

        /// <summary>删除某 key 的参数节（WritePrivateProfileString 传 null 键删除整节）。</summary>
        public static void RemoveStampParamsSection(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return;
            try
            {
                IniFileHelper ini = new IniFileHelper(IniPath);
                ini.WriteIniString(StampParamSection(key.Trim()), null, null);
            }
            catch
            {
                // 保存失败不影响主流程
            }
        }

        /// <summary>保存某印章当前参数（切换印章或关闭程序时调用）。</summary>
        public static void SaveStampParams(string stampFileName, StampParams p)
        {
            if (string.IsNullOrWhiteSpace(stampFileName) || p == null)
            {
                return;
            }
            try
            {
                IniFileHelper ini = new IniFileHelper(IniPath);
                string sec = StampParamSection(stampFileName);
                ini.WriteIniInt(sec, "size", p.Size);
                ini.WriteIniInt(sec, "rotation", p.Rotation);
                ini.WriteIniInt(sec, "rotationHandle", p.RotationHandle);
                ini.WriteIniInt(sec, "opacity", p.Opacity);
                ini.WriteIniInt(sec, "randomParams", p.RandomParams ? 1 : 0);
                ini.WriteIniInt(sec, "randomRange", p.RandomRange);
                ini.WriteIniInt(sec, "randomOffsetXMm", p.RandomOffsetXMm);
                ini.WriteIniInt(sec, "randomOffsetYMm", p.RandomOffsetYMm);
                ini.WriteIniInt(sec, "removeWhite", p.RemoveWhite ? 1 : 0);
                ini.WriteIniInt(sec, "tolerance", p.Tolerance);
                if (p.MaxSplit > 0) ini.WriteIniInt(sec, "maxSplit", p.MaxSplit);
                ini.WriteIniInt(sec, "seamFirstEnabled", p.SeamFirstEnabled ? 1 : 0);
                ini.WriteIniInt(sec, "seamFirstRatio", p.SeamFirstRatio);
                ini.WriteIniInt(sec, "seamLastEnabled", p.SeamLastEnabled ? 1 : 0);
                ini.WriteIniInt(sec, "seamLastRatio", p.SeamLastRatio);
                ini.WriteIniInt(sec, "textureQuality", p.TextureQuality ? 1 : 0);
                ini.WriteIniInt(sec, "textureBrightness", p.TextureBrightness);
                ini.WriteIniInt(sec, "textureBlob", p.TextureBlob);
                ini.WriteIniInt(sec, "textureGradient", p.TextureGradient);
                ini.WriteIniInt(sec, "textureWhite", p.TextureWhite);
                ini.WriteIniInt(sec, "textureSpot", p.TextureSpot);
                ini.WriteIniInt(sec, "textureRadial", p.TextureRadial);
                ini.WriteIniInt(sec, "textureCast", p.TextureCast);
                ini.WriteIniInt(sec, "texturePresetIndex", p.TexturePresetIndex);
            }
            catch
            {
                // 保存失败不影响主流程
            }
        }

        // ---------- 兼容转换 ----------

        private static string Content(IniFileHelper ini, string key, string defaultValue)
        {
            string value = ini.ContentValue(Section, key);
            return string.IsNullOrEmpty(value) ? defaultValue : value;
        }

        private static int NormalizeStampTypeFromConfig(string value, string version)
        {
            int configuredType = ToIntOrDefault(value, 0);
            if (version == "3")
            {
                return configuredType >= 0 && configuredType <= SpecifiedPageStampType ? configuredType : 0;
            }

            if (version == "2")
            {
                if (configuredType == 3)
                {
                    return SpecifiedPageStampType;
                }
                return configuredType == 2 ? CustomPlacementStampType : 0;
            }

            if (configuredType == 4 || configuredType == 3)
            {
                return CustomPlacementStampType;
            }

            if (configuredType >= 5)
            {
                return SpecifiedPageStampType;
            }

            return configuredType == 0 ? 0 : CustomPlacementStampType;
        }

        private static int ToIntOrDefault(string text, int defaultValue)
        {
            return int.TryParse(text, out int value) ? value : defaultValue;
        }
    }
}
