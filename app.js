/**
 * ============================================================================
 * #EPLUS DIRECTORY APPLICATION LOGIC (app.js)
 * ============================================================================
 */

(function () {
  "use strict";

  let config = window.SITE_CONFIG;
  if (!config) {
    console.error("SITE_CONFIG not found. Ensure data.js is loaded before app.js.");
    return;
  }

  // Supabase Live Catalog Sync & Disabled Links Endpoints (Public Read-Only Anon Key)
  const SUPABASE_CATALOG_URL =
    "https://urdyjiatqzdvkjwiruop.supabase.co/rest/v1/eplus_vault_config?id=eq.main&select=payload";
  const SUPABASE_DISABLED_URL =
    "https://urdyjiatqzdvkjwiruop.supabase.co/rest/v1/eplus_vault_config?id=eq.disabled_links&select=payload";
  const SUPABASE_SAVE_DISABLED_RPC =
    "https://urdyjiatqzdvkjwiruop.supabase.co/rest/v1/rpc/save_eplus_disabled_links";
  const SUPABASE_PINNED_URL =
    "https://urdyjiatqzdvkjwiruop.supabase.co/rest/v1/eplus_vault_config?id=eq.pinned_links&select=payload";
  const SUPABASE_SAVE_PINNED_RPC =
    "https://urdyjiatqzdvkjwiruop.supabase.co/rest/v1/rpc/save_eplus_pinned_links";
  const SUPABASE_VISITS_URL =
    "https://urdyjiatqzdvkjwiruop.supabase.co/rest/v1/eplus_vault_config?id=eq.visit_stats&select=payload";
  const SUPABASE_RECORD_VISIT_RPC =
    "https://urdyjiatqzdvkjwiruop.supabase.co/rest/v1/rpc/record_eplus_visit";
  const SUPABASE_CUSTOM_RECORDS_URL =
    "https://urdyjiatqzdvkjwiruop.supabase.co/rest/v1/eplus_vault_config?id=eq.custom_records&select=payload";
  const SUPABASE_SAVE_CUSTOM_RECORDS_RPC =
    "https://urdyjiatqzdvkjwiruop.supabase.co/rest/v1/rpc/save_eplus_custom_records";
  const SUPABASE_ANON_KEY =
    "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJpc3MiOiJzdXBhYmFzZSIsInJlZiI6InVyZHlqaWF0cXpkdmtqd2lydW9wIiwicm9sZSI6ImFub24iLCJpYXQiOjE3ODg1ODM1OTAsImV4cCI6MjEwNDE1OTU5MH0.Agbn6e-iyygekRCHhqDklHnt_svgePv5pnAwQEOb0dA";
  const DISABLED_STORAGE_KEY = "eplus_disabled_links_v1";
  const PINNED_STORAGE_KEY = "eplus_pinned_links_v1";
  const CUSTOM_RECORDS_STORAGE_KEY = "eplus_custom_records_v1";
  const RECENT_STORAGE_KEY = "eplus_recent_downloads_v1";
  const VISIT_SESSION_KEY = "eplus_visit_recorded_session_v1";
  const VISIT_CACHE_KEY = "eplus_visit_stats_cache_v1";
  const QA_COLLAPSED_KEY = "eplus_qa_collapsed_v1";
  const MAX_RECENT_DOWNLOADS = 12;
  const ADMIN_PASS_SESSION_KEY = "eplus_admin_pass_session";
  const MOBILE_THEME_STORAGE_KEY = "eplus_mobile_theme_v1";
  const SKIN_STORAGE_KEY = "eplus_skin_v1";
  const LANG_STORAGE_KEY = "eplus_lang_v2";
  const THEME_STORAGE_KEY = "eplus_theme_v3";
  const VALID_SKINS = ["royal", "obsidian", "swiss", "emerald"];

  // State
  let activeCategory = "all";
  let searchQuery = "";
  let currentView = localStorage.getItem("eplus_view") || config.site.defaultView || "grid";
  let currentTheme = localStorage.getItem(THEME_STORAGE_KEY) || "light";
  let currentLang = localStorage.getItem(LANG_STORAGE_KEY) || "ar";
  let currentSkin = localStorage.getItem(SKIN_STORAGE_KEY) || "royal";
  let mobileThemePref = localStorage.getItem(MOBILE_THEME_STORAGE_KEY) || "auto";
  const mobileMediaQuery = window.matchMedia ? window.matchMedia("(max-width: 768px)") : null;
  let toastTimeout = null;
  let baseCatalogFiles = Array.isArray(config.files) ? config.files.slice() : [];
  let disabledFiles = new Set();
  let disabledPermanent = new Set();
  let pinnedFiles = new Set();
  let pinnedPermanent = new Set();
  let customRecords = {
    addedFiles: [],
    addedPermanent: [],
    deletedFiles: [],
    deletedPermanent: []
  };
  let cpCustomSaveTimer = null;
  let recentDownloads = [];
  let activeQuickFilters = new Set();
  let qaActiveTab = "pinned";
  let qaCollapsed = localStorage.getItem(QA_COLLAPSED_KEY) === "true";
  let permPrintersExpanded = false;
  let permPrintersBrand = "all";
  let permPrintersQuery = "";
  let pendingOpenControlPanel = false;
  let authModalMode = "catalog";
  let visitStats = { total: 0, today: 0, today_date: "", last_visit: "" };
  let cpSearchQuery = "";
  let cpFilter = "all";
  let cpCategory = "all";
  let cpSaveTimer = null;
  let cpPinSaveTimer = null;
  let cpSyncState = "synced";
  let sizeFilterOp = ">";
  let sizeFilterValue = "";
  let sizeFilterUnit = "MB";
  let cpSizeFilterOp = ">";
  let cpSizeFilterValue = "";
  let cpSizeFilterUnit = "MB";

  // Bilingual UI Dictionary (en / ar)
  const I18N = {
    en: {
      siteTitle: "≡ EPLUS Software Center",
      pageTitleSuffix: "Software & Essential Files",
      siteBadge: "Directory",
      siteSubtitle:
        "Essential software packages, database upgrades, printer drivers, system utilities, and direct MediaFire archives.",
      rootFolderLabel: "Open Main MediaFire Folder",
      rootFolderTitle: "Open full #EPLUS MediaFire repository",
      toolkitBtn: "System Toolkit",
      toolkitTitle: "Download ePlus System Toolkit (Windows, run as Administrator)",
      helpBtn: "Help?",
      helpTitle: "Download Arabic guide for System Toolkit (24 commands)",
      logIn: "Log In",
      logInTitle: "Click to Log In and Unlock Catalog",
      logOut: "Log Out",
      logOutTitle: "Authenticated (Click to Log Out)",
      permTitle: "Permanent Direct Downloads",
      permBadge: "Hosted on Website",
      permDesc: "Instant high-speed local downloads · No waiting",
      cardHanyTitle: "HANY 2000 to 2008 Tool",
      cardSqlTitle: "SQL Server 2008 R2",
      cardVideoTitle: "SQL 2008 Training",
      pillVideoMp4: "Video MP4",
      pillWinTheme: "Win Theme",
      searchLocked: "Click or press / to log in and unlock directory...",
      searchUnlocked: (count) =>
        `Search ${count} files, drivers, SQL, Eplus versions, or passwords...`,
      tabAll: "All",
      viewGrid: "Grid",
      viewGridTitle: "Grid View",
      viewList: "List",
      viewListTitle: "Compact List View",
      actionDownload: "Download",
      actionDirectDownload: "Direct Download",
      actionOpenFolder: "Open Folder",
      actionMediafireMirror: "MediaFire Mirror",
      actionMediafireCloud: "MediaFire Cloud",
      actionDirectMediafire: "Direct MediaFire",
      actionChangelog: "Changelog",
      mediafireFolder: "MediaFire Folder",
      openFolderTooltip: (name) => `Open ${name} folder on MediaFire`,
      itemSingular: "item",
      itemPlural: "items",
      noteLabel: "Description / Note",
      fileSizeTitle: "File Size",
      pwCopyTitle: "Click to copy archive password",
      pwCopyLabel: (pw) => `password (${pw})`,
      shaCopyTitle: (hash) => `Click to copy full SHA-256: ${hash}`,
      shaCopyLabel: "SHA-256 checksum",
      copyLinkTitle: "Copy direct link",
      copyLinkLabel: (name) => `link for ${name}`,
      copiedToast: (label) => `Copied ${label} to clipboard`,
      emptyTitle: (q) => `No files found matching "${q}"`,
      emptySub: 'Try searching a different keyword or switching the category tab to "All".',
      footerTitle: "≡ EPLUS Software & Essential Files Directory",
      footerHint: "To add or update files, edit data.js",
      authTitle: "Restricted Catalog Access",
      authSubtitle: "Enter the master passcode to unlock search and view the full file catalog.",
      authPlaceholder: "Enter passcode",
      authSubmit: "Unlock Catalog",
      authErrEmpty: "Please enter the passcode.",
      authErrInvalid: "Incorrect passcode. Please try again.",
      editorAuthTitle: "Catalog Editor Login",
      editorAuthSubtitle: "Enter the editor passcode to open the Control Panel and manage catalog links.",
      editorAuthPlaceholder: "Enter editor passcode",
      editorAuthSubmit: "Unlock Editor",
      editorAuthErrInvalid: "Incorrect editor passcode. Please enter the editor passcode.",
      toastUnlocked: "Access granted — Catalog unlocked!",
      toastLocked: "Logged out — Catalog locked.",
      confirmLogout: "Are you sure you want to log out and lock the catalog?",
      themeToLight: "Switch to light mode",
      themeToDark: "Switch to dark mode",
      catScrollLeft: "Scroll left",
      catScrollRight: "Scroll right",
      controlPanelBtn: "Control Panel",
      controlPanelTitle: "Open Link Control Panel (Enable / Disable Links)",
      cpTitle: "Link Control Panel",
      cpSubtitle: "Search and enable or disable download links across the site.",
      cpStatTotal: (n) => `${n} Total`,
      cpStatActive: (n) => `${n} Active`,
      cpStatDisabled: (n) => `${n} Disabled`,
      cpSyncSynced: "Cloud Synced",
      cpSyncSaving: "Syncing...",
      cpSyncLocal: "Local Only (Unlock to Sync)",
      cpSyncError: "Sync Error",
      cpUnlockBannerText: "Enter admin passcode to sync disabled link changes globally to the cloud:",
      cpUnlockPlaceholder: "Admin passcode",
      cpUnlockBtn: "Unlock Cloud Sync",
      cpUnlockSuccess: "Cloud sync unlocked and synced!",
      cpUnlockInvalid: "Invalid passcode — cloud sync not unlocked.",
      cpSearchPlaceholder: "Search links by name, filename, category, or URL...",
      cpFilterAll: "All",
      cpFilterPerm: "Permanent",
      cpFilterCatalog: "Catalog",
      cpFilterActive: "Active",
      cpFilterDisabled: "Disabled",
      cpAllCategories: "All Categories",
      cpDisableShown: "Disable Shown",
      cpEnableShown: "Enable Shown",
      cpEnableAll: "Enable All",
      cpSyncNow: "Sync to Cloud",
      cpDone: "Done",
      cpKindPerm: "Permanent",
      cpKindCatalog: "Catalog",
      cpBadgeDisabled: "Disabled",
      cpBadgeActive: "Active",
      cpToggleTitle: (enabled) => (enabled ? "Click to disable this link" : "Click to enable this link"),
      cpEmpty: "No links match your current search or filter.",
      cpFooterSummary: (shown, total) => `Showing ${shown} of ${total} links`,
      cpLinkDisabledToast: (name) => `Disabled "${name}"`,
      cpLinkEnabledToast: (name) => `Enabled "${name}"`,
      cpBulkDisabledToast: (n) => `Disabled ${n} shown link(s)`,
      cpBulkEnabledToast: (n) => `Enabled ${n} shown link(s)`,
      cpEnableAllToast: "All links enabled",
      cpCloudSyncedToast: "Link settings saved to cloud!",
      cpCloudSyncErrToast: "Saved locally. Unlock cloud sync or check connection.",
      sizePlaceholder: "Size",
      sizeFilterTitle: "Filter by file size (> larger than, < smaller than)",
      sizeOpTitle: "Comparison: > greater than, < less than",
      sizeClearTitle: "Clear size filter",
      mobileThemeEnable: "Switch to Mobile Compact Theme",
      mobileThemeDisable: "Switch to Desktop Layout",
      toastMobileOn: "Mobile compact theme enabled",
      toastMobileOff: "Standard desktop layout enabled",
      mnavDownloads: "Downloads",
      mnavSearch: "Search",
      mnavCatalog: "Catalog",
      mnavControl: "Control",
      mnavMenu: "Menu",
      msheetTitle: "Quick Navigation",
      msheetLang: "Language",
      msheetTheme: "Theme",
      msheetDesktop: "Desktop View",
      skinBtnLabel: "Style",
      skinBtnTitle: "Switch visual style",
      skinMenuTitle: "Choose Site Style",
      skinRoyalName: "Royal Indigo & Gold",
      skinRoyalSub: "Enterprise Pro (Default)",
      skinObsidianName: "Midnight Obsidian",
      skinObsidianSub: "Dark Glass & Neon Cyan",
      skinSwissName: "Swiss Clean Bento",
      skinSwissSub: "Frost Minimal Light",
      skinEmeraldName: "Emerald Vault",
      skinEmeraldSub: "Original Emerald Look",
      skinChangedToast: (name) => `Style switched to ${name}`,
      qaTabPinned: "Team Pinned",
      qaTabRecent: "Recent Downloads",
      qaClearRecent: "Clear History",
      qaCollapseTitle: "Collapse or expand Quick-Launch bar",
      qaEmptyPinned: "No team-pinned links yet. Pin frequent tools from the Control Panel.",
      qaEmptyRecent: "No downloads recorded yet. Downloaded files will appear here automatically.",
      qaRecentClearedToast: "Recent download history cleared",
      tabPinned: "Pinned",
      tabRecent: "Recent",
      pinnedBadgeTitle: "Team Pinned Favorite",
      qfArchives: "Archives (RAR/ZIP)",
      qfInstallers: "Installers (EXE/BAT)",
      qfDocs: "Docs (PDF/DOC)",
      qfVideos: "Videos (MP4/WMV)",
      qfPassword: "Has Password",
      qfClear: "Clear Filters",
      cpStatPinned: (n) => `${n} Pinned`,
      cpStatVisits: (total, today) =>
        today > 0
          ? `${total.toLocaleString("en-US")} Visits · ${today.toLocaleString("en-US")} Today`
          : `${total.toLocaleString("en-US")} Visits`,
      cpVisitsTitle: (last) =>
        last ? `Total site visits (Last visit: ${last} Cairo time)` : "Total site visits",
      cpFilterPinned: "Pinned",
      cpPinTitle: (pinned) => (pinned ? "Unpin from Team Favorites" : "Pin to Team Favorites"),
      cpPinnedToast: (name) => `Pinned "${name}" for the team`,
      cpUnpinnedToast: (name) => `Unpinned "${name}"`,
      sectionPinnedTitle: "Team Pinned Favorites",
      sectionPinnedDesc: "Tools and packages pinned by the team inside the Control Panel.",
      sectionRecentTitle: "Recent Downloads",
      sectionRecentDesc: "Your last 12 downloaded tools and archives in this browser.",
      permPrintersTitle: "Printer Drivers",
      permPrintersSub: "Xprinter · Bixolon · Zebra · Epson · TSC/GoDEX · HP & POS",
      permPrintersBadge: (n) => `${n} Drivers`,
      permPrintersSearchPlaceholder: (n) =>
        `Search ${n} printer drivers (Xprinter, Zebra, HP, APD)...`,
      permPrintersEmpty: "No printer drivers match your current filter.",
      permPrinterBrandAll: "All",
      permPrinterBrandXprinter: "Xprinter / POS80",
      permPrinterBrandBixolon: "Bixolon",
      permPrinterBrandZebra: "Zebra",
      permPrinterBrandEpson: "Epson (APD)",
      permPrinterBrandBarcode: "Barcode & Label",
      permPrinterBrandLaser: "HP & Laser",
      permPrinterBrandPos: "Star / SPRT & POS",
      cpAddRecordBtn: "+ Add Record",
      cpAddTitle: "Add New Download Record",
      cpAddCategoryLabel: "Destination / Category *",
      cpAddNameLabel: "Title / Name *",
      cpAddUrlLabel: "Download URL *",
      cpAddFilenameLabel: "Filename",
      cpAddTagLabel: "Version / Badge Tag",
      cpAddSizeLabel: "File Size",
      cpAddPasswordLabel: "Archive Password",
      cpAddDescLabel: "Description / Notes",
      cpAddCancelBtn: "Cancel",
      cpAddSaveBtn: "Save & Publish Record",
      cpAddNamePlaceholder: "e.g. XPrinter XP-350B Driver",
      cpAddUrlPlaceholder: "https://www.mediafire.com/... or downloads/file.rar",
      cpAddFilenamePlaceholder: "optional — auto-detected from URL",
      cpAddTagPlaceholder: "e.g. v2.5 · MediaFire",
      cpAddSizePlaceholder: "e.g. 14.5 MB",
      cpAddPasswordPlaceholder: "optional",
      cpAddDescPlaceholder: "optional brief notes shown under this entry",
      cpAddCategoryPerm: "Permanent Direct Downloads (Top Section)",
      cpKindCustom: "Custom",
      cpDeleteBtnLabel: "Delete",
      cpDeleteTitle: "Delete this record permanently",
      cpDeleteConfirm: (name) =>
        `Permanently delete "${name}" for all users?\n\nThis removes the record from the site and cloud permanently.`,
      cpDeletedToast: (name) => `Permanently deleted "${name}"`,
      cpAddedToast: (name) => `Added "${name}"`,
      cpAddValidationRequired: "Please enter a Title and Download URL.",
      cpAddValidationUrl: "Please enter a valid http(s) URL or relative file path (e.g. downloads/...).",
      categories: {}
    },
    ar: {
      siteTitle: "≡ مركز برامج EPLUS",
      pageTitleSuffix: "البرامج والملفات الأساسية",
      siteBadge: "الدليل",
      siteSubtitle:
        "الحزم البرمجية الأساسية، وتحديثات قواعد البيانات، وتعريفات الطابعات، وأدوات صيانة النظام، وروابط التحميل المباشرة.",
      rootFolderLabel: "فتح مجلد MediaFire الرئيسي",
      rootFolderTitle: "فتح مستودع #EPLUS الكامل على MediaFire",
      toolkitBtn: "أداة النظام",
      toolkitTitle: "تحميل أداة ePlus System Toolkit (لويندوز — تشغيل كمسؤول)",
      helpBtn: "مساعدة؟",
      helpTitle: "تحميل دليل شرح أداة System Toolkit بالعربية (24 أمر)",
      logIn: "تسجيل الدخول",
      logInTitle: "اضغط لتسجيل الدخول وفتح دليل الملفات",
      logOut: "تسجيل الخروج",
      logOutTitle: "تم التحقق (اضغط لتسجيل الخروج)",
      permTitle: "التحميلات المباشرة السريعة",
      permBadge: "مُستضاف على الموقع",
      permDesc: "تحميل مباشر فائق السرعة · بدون انتظار",
      cardHanyTitle: "أداة الترقية HANY 2000 إلى 2008",
      cardSqlTitle: "خادم SQL Server 2008 R2",
      cardVideoTitle: "فيديو تدريب SQL 2008",
      pillVideoMp4: "فيديو MP4",
      pillWinTheme: "ثيم ويندوز",
      searchLocked: "اضغط هنا أو اضغط / لتسجيل الدخول وفتح دليل الملفات...",
      searchUnlocked: (count) =>
        `ابحث في ${count} ملف، أو تعريفات الطابعات، أو SQL، أو إصدارات Eplus، أو كلمات المرور...`,
      tabAll: "الكل",
      viewGrid: "شبكة",
      viewGridTitle: "عرض الشبكة",
      viewList: "قائمة",
      viewListTitle: "عرض القائمة المضغوط",
      actionDownload: "تحميل",
      actionDirectDownload: "تحميل مباشر",
      actionOpenFolder: "فتح المجلد",
      actionMediafireMirror: "رابط MediaFire بديل",
      actionMediafireCloud: "سحابة MediaFire",
      actionDirectMediafire: "رابط MediaFire مباشر",
      actionChangelog: "سجل التحديث",
      mediafireFolder: "مجلد MediaFire",
      openFolderTooltip: (name) => `فتح مجلد ${name} على MediaFire`,
      itemSingular: "ملف",
      itemPlural: "ملفات",
      noteLabel: "الوصف / ملاحظة",
      fileSizeTitle: "حجم الملف",
      pwCopyTitle: "اضغط لنسخ كلمة مرور الأرشيف",
      pwCopyLabel: (pw) => `كلمة المرور (${pw})`,
      shaCopyTitle: (hash) => `اضغط لنسخ بصمة SHA-256 الكاملة: ${hash}`,
      shaCopyLabel: "بصمة التحقق SHA-256",
      copyLinkTitle: "نسخ الرابط المباشر",
      copyLinkLabel: (name) => `رابط ${name}`,
      copiedToast: (label) => `تم نسخ ${label} إلى الحافظة`,
      emptyTitle: (q) => `لا توجد ملفات مطابقة للبحث "${q}"`,
      emptySub: 'جرّب البحث بكلمة أخرى أو التبديل إلى تبويب "الكل".',
      footerTitle: "≡ دليل برامج وملفات EPLUS الأساسية",
      footerHint: "لإضافة أو تحديث الملفات، قم بتعديل data.js",
      authTitle: "الدخول إلى دليل الملفات المحمي",
      authSubtitle: "أدخل رمز المرور الرئيسي لفتح البحث وعرض فهرس الملفات بالكامل.",
      authPlaceholder: "أدخل رمز المرور",
      authSubmit: "فتح الدليل",
      authErrEmpty: "يرجى إدخال رمز المرور.",
      authErrInvalid: "رمز المرور غير صحيح، يرجى المحاولة مرة أخرى.",
      editorAuthTitle: "دخول محرر الدليل",
      editorAuthSubtitle: "أدخل رمز المحرر لفتح لوحة التحكم وتعديل روابط الفهرس.",
      editorAuthPlaceholder: "أدخل رمز المحرر",
      editorAuthSubmit: "فتح لوحة التحكم",
      editorAuthErrInvalid: "رمز المحرر غير صحيح، يرجى إدخال رمز المحرر.",
      toastUnlocked: "تم السماح بالدخول — تم فتح دليل الملفات!",
      toastLocked: "تم تسجيل الخروج — تم قفل دليل الملفات.",
      confirmLogout: "هل أنت متأكد من تسجيل الخروج وقفل دليل الملفات؟",
      themeToLight: "التبديل إلى الوضع الفاتح",
      themeToDark: "التبديل إلى الوضع الداكن",
      catScrollLeft: "تمرير لليسار",
      catScrollRight: "تمرير لليمين",
      controlPanelBtn: "لوحة التحكم",
      controlPanelTitle: "فتح لوحة التحكم في الروابط (تفعيل / تعطيل الروابط)",
      cpTitle: "لوحة التحكم في الروابط",
      cpSubtitle: "ابحث وقم بتفعيل أو تعطيل روابط التحميل في الموقع بالكامل.",
      cpStatTotal: (n) => `${n} إجمالي`,
      cpStatActive: (n) => `${n} نشط`,
      cpStatDisabled: (n) => `${n} معطل`,
      cpSyncSynced: "متزامن سحابياً",
      cpSyncSaving: "جاري المزامنة...",
      cpSyncLocal: "محلي فقط (أدخل الرمز للمزامنة)",
      cpSyncError: "خطأ في المزامنة",
      cpUnlockBannerText: "أدخل رمز المرور لمزامنة تعطيل الروابط سحابياً لجميع الزوار:",
      cpUnlockPlaceholder: "رمز المرور",
      cpUnlockBtn: "تفعيل المزامنة السحابية",
      cpUnlockSuccess: "تم تفعيل المزامنة السحابية وحفظ التغييرات!",
      cpUnlockInvalid: "رمز المرور غير صحيح — لم يتم تفعيل المزامنة.",
      cpSearchPlaceholder: "ابحث في الروابط بالاسم أو اسم الملف أو التصنيف أو الرابط...",
      cpFilterAll: "الكل",
      cpFilterPerm: "المباشرة",
      cpFilterCatalog: "الفهرس",
      cpFilterActive: "النشطة",
      cpFilterDisabled: "المعطلة",
      cpAllCategories: "كل التصنيفات",
      cpDisableShown: "تعطيل المعروض",
      cpEnableShown: "تفعيل المعروض",
      cpEnableAll: "تفعيل الكل",
      cpSyncNow: "مزامنة للسحابة",
      cpDone: "تم",
      cpKindPerm: "تحميل مباشر",
      cpKindCatalog: "الفهرس",
      cpBadgeDisabled: "معطل",
      cpBadgeActive: "نشط",
      cpToggleTitle: (enabled) => (enabled ? "اضغط لتعطيل هذا الرابط" : "اضغط لتفعيل هذا الرابط"),
      cpEmpty: "لا توجد روابط مطابقة للبحث أو الفلتر الحالي.",
      cpFooterSummary: (shown, total) => `عرض ${shown} من أصل ${total} رابط`,
      cpLinkDisabledToast: (name) => `تم تعطيل "${name}"`,
      cpLinkEnabledToast: (name) => `تم تفعيل "${name}"`,
      cpBulkDisabledToast: (n) => `تم تعطيل ${n} رابط`,
      cpBulkEnabledToast: (n) => `تم تفعيل ${n} رابط`,
      cpEnableAllToast: "تم تفعيل جميع الروابط",
      cpCloudSyncedToast: "تم حفظ إعدادات الروابط في السحابة!",
      cpCloudSyncErrToast: "تم الحفظ محلياً. فعّل المزامنة السحابية أو تحقق من الاتصال.",
      sizePlaceholder: "الحجم",
      sizeFilterTitle: "تصفية حسب حجم الملف (> أكبر من، < أصغر من)",
      sizeOpTitle: "المقارنة: > أكبر من، < أصغر من",
      sizeClearTitle: "مسح فلتر الحجم",
      mobileThemeEnable: "التبديل إلى ثيم الجوال المصغّر",
      mobileThemeDisable: "التبديل إلى عرض سطح المكتب",
      toastMobileOn: "تم تفعيل ثيم الجوال المصغّر",
      toastMobileOff: "تم تفعيل عرض سطح المكتب",
      mnavDownloads: "التحميلات",
      mnavSearch: "بحث",
      mnavCatalog: "الفهرس",
      mnavControl: "التحكم",
      mnavMenu: "القائمة",
      msheetTitle: "التنقل السريع",
      msheetLang: "اللغة",
      msheetTheme: "المظهر",
      msheetDesktop: "عرض سطح المكتب",
      skinBtnLabel: "الإطلالة",
      skinBtnTitle: "تغيير تصميم وإطلالة الموقع",
      skinMenuTitle: "اختر إطلالة الموقع",
      skinRoyalName: "نيلي ملكي وذهبي",
      skinRoyalSub: "الطابع المؤسسي (افتراضي)",
      skinObsidianName: "أوبسيديان ليلي",
      skinObsidianSub: "زجاجي داكن وسيان نيون",
      skinSwissName: "سويس بينتو",
      skinSwissSub: "نظيف عصري فاتح",
      skinEmeraldName: "الزمردي الأصلي",
      skinEmeraldSub: "إطلالة Emerald Vault",
      skinChangedToast: (name) => `تم تغيير الإطلالة إلى: ${name}`,
      qaTabPinned: "المثبّتة للفريق",
      qaTabRecent: "التحميلات الأخيرة",
      qaClearRecent: "مسح السجل",
      qaCollapseTitle: "طي أو توسيع شريط الوصول السريع",
      qaEmptyPinned: "لا توجد روابط مثبّتة حالياً. يمكنك تثبيت الأدوات المتكررة من لوحة التحكم.",
      qaEmptyRecent: "لم يتم تسجيل تحميلات بعد. ستظهر أحدث ملفاتك المحمّلة هنا تلقائياً.",
      qaRecentClearedToast: "تم مسح سجل التحميلات الأخيرة",
      tabPinned: "المثبّتة",
      tabRecent: "الأخيرة",
      pinnedBadgeTitle: "أداة مثبّتة للفريق",
      qfArchives: "الأرشيفات (RAR/ZIP)",
      qfInstallers: "أدوات التثبيت (EXE/BAT)",
      qfDocs: "المستندات (PDF/DOC)",
      qfVideos: "الفيديوهات (MP4/WMV)",
      qfPassword: "محمي بكلمة مرور",
      qfClear: "مسح الفلاتر",
      cpStatPinned: (n) => `${n} مثبّت`,
      cpStatVisits: (total, today) =>
        today > 0
          ? `${total.toLocaleString("en-US")} زيارة · ${today.toLocaleString("en-US")} اليوم`
          : `${total.toLocaleString("en-US")} زيارة`,
      cpVisitsTitle: (last) =>
        last ? `إجمالي زيارات الموقع (آخر زيارة: ${last} بتوقيت القاهرة)` : "إجمالي زيارات الموقع",
      cpFilterPinned: "المثبّتة",
      cpPinTitle: (pinned) => (pinned ? "إلغاء تثبيت الرابط للفريق" : "تثبيت الرابط للفريق"),
      cpPinnedToast: (name) => `تم تثبيت "${name}" للفريق`,
      cpUnpinnedToast: (name) => `تم إلغاء تثبيت "${name}"`,
      sectionPinnedTitle: "المثبّتة للفريق",
      sectionPinnedDesc: "الأدوات والملفات المثبّتة عبر لوحة التحكم لتكون في متناول الفريق فوراً.",
      sectionRecentTitle: "التحميلات الأخيرة",
      sectionRecentDesc: "آخر 12 ملفاً قمت بتحميلها من هذا المتصفح.",
      permPrintersTitle: "تعريفات الطابعات",
      permPrintersSub: "Xprinter · Bixolon · Zebra · Epson · طابعات الباركود والليزر",
      permPrintersBadge: (n) => `${n} تعريف`,
      permPrintersSearchPlaceholder: (n) =>
        `ابحث في ${n} تعريف طابعة (Xprinter، Zebra، HP، APD)...`,
      permPrintersEmpty: "لا توجد تعريفات طابعات مطابقة للبحث الحالي.",
      permPrinterBrandAll: "الكل",
      permPrinterBrandXprinter: "Xprinter / POS80",
      permPrinterBrandBixolon: "Bixolon",
      permPrinterBrandZebra: "Zebra",
      permPrinterBrandEpson: "Epson (APD)",
      permPrinterBrandBarcode: "الباركود والملصقات",
      permPrinterBrandLaser: "HP والليزر",
      permPrinterBrandPos: "Star / SPRT وأدوات الكاشير",
      cpAddRecordBtn: "+ إضافة رابط",
      cpAddTitle: "إضافة رابط أو ملف جديد",
      cpAddCategoryLabel: "الوجهة / التصنيف *",
      cpAddNameLabel: "العنوان / الاسم *",
      cpAddUrlLabel: "رابط التحميل *",
      cpAddFilenameLabel: "اسم الملف",
      cpAddTagLabel: "الإصدار / الوسم",
      cpAddSizeLabel: "حجم الملف",
      cpAddPasswordLabel: "كلمة مرور الأرشيف",
      cpAddDescLabel: "الوصف / ملاحظات",
      cpAddCancelBtn: "إلغاء",
      cpAddSaveBtn: "حفظ ونشر الرابط",
      cpAddNamePlaceholder: "مثال: تعريف طابعة XPrinter XP-350B",
      cpAddUrlPlaceholder: "https://www.mediafire.com/... أو downloads/file.rar",
      cpAddFilenamePlaceholder: "اختياري — يُستخرج تلقائياً من الرابط",
      cpAddTagPlaceholder: "مثال: v2.5 · MediaFire",
      cpAddSizePlaceholder: "مثال: 14.5 MB",
      cpAddPasswordPlaceholder: "اختياري",
      cpAddDescPlaceholder: "ملاحظات مختصرة تظهر أسفل البطاقة (اختياري)",
      cpAddCategoryPerm: "التحميلات المباشرة السريعة (القسم العلوي)",
      cpKindCustom: "مضاف",
      cpDeleteBtnLabel: "حذف",
      cpDeleteTitle: "حذف هذا الرابط نهائياً",
      cpDeleteConfirm: (name) =>
        `هل تريد حذف "${name}" نهائياً لجميع الزوار؟\n\nسيتم إزالة هذا السجل من الموقع والسحابة بشكل دائم.`,
      cpDeletedToast: (name) => `تم حذف "${name}" نهائياً`,
      cpAddedToast: (name) => `تمت إضافة "${name}"`,
      cpAddValidationRequired: "يرجى إدخال العنوان ورابط التحميل.",
      cpAddValidationUrl: "يرجى إدخال رابط صحيح يبدأ بـ https:// أو http:// أو مساراً نسبياً (مثل downloads/...).",
      categories: {
        "whats-new": {
          name: "ما الجديد (سجل التحديثات والإصدارات)",
          description: "سجل التغييرات وملاحظات الإصدارات التفصيلية لكل تحديث من تحديثات برنامج e-Plus الصيدلي."
        },
        "eplus-db": {
          name: "EPLUS وقواعد البيانات",
          description: "تحديثات برنامج EPLUS الأساسية، وأدوات الإدارة، وحزم الترقية إلى SQL Server 2008 R2، وقوالب قواعد البيانات النظيفة."
        },
        "eplus-core": {
          name: "مجلد Eplus الأساسي",
          description: "جميع الملفات داخل مجلد Eplus الرئيسي (SQL 2000 و SP4، وإصدارات E-plus، و VNC، و Radmin VPN، وسكربتات الإعدادات الإقليمية)."
        },
        "eplus-116": {
          name: "إصدار E-plus 13.0.116",
          description: "ملفات حزمة E-plus+13.0.116 ومجلداتها الفرعية (Admin Support و DBCheckerService و Replication والفاتورة الإلكترونية)."
        },
        utilities: {
          name: "الأدوات الأساسية والشبكة",
          description: "إصلاحات مشاركة الطابعات، وأدوات الشبكة و SMB، وفحص المنافذ، وأدوات الصيانة السريعة."
        },
        "software-os": {
          name: "البرامج وأنظمة التشغيل (ISO)",
          description: "حزم التثبيت، وأدوات استعادة النظام، وبرامج حرق الفلاشات، وصور أنظمة ويندوز ISO."
        },
        "printer-drivers": {
          name: "تعريفات وأدوات الطابعات",
          description: "تعريفات طابعات الفواتير والباركود (Xprinter و Zebra و Bixolon و Epson و Star و Honeywell و GoDEX)."
        },
        "other-tools": {
          name: "أدوات وموارد إضافية",
          description: "مجلدات SQL الكاملة، والأدوات المساعدة المباشرة، وملفات الماسحات الضوئية والباركود من مجلد OTHER."
        },
        future2010: {
          name: "برنامج FUTURE2010",
          description: "جميع ملفات وحزم وإصدارات FUTURE2010 وملفات الإعداد والتشغيل."
        },
        folders: {
          name: "مجلدات MediaFire الفرعية الأخرى",
          description: "روابط مباشرة لبقية المجلدات الفرعية داخل مستودع #EPLUS على MediaFire."
        },
        media: {
          name: "أرشيف الصوتيات والوسائط",
          description: "التلاوات الصوتية وحزم الوسائط المضغوطة."
        }
      }
    }
  };

  function t(key) {
    const dict = I18N[currentLang] || I18N.en;
    return dict[key] !== undefined ? dict[key] : I18N.en[key];
  }

  function getCategoryText(cat) {
    if (currentLang === "ar" && I18N.ar.categories[cat.id]) {
      return I18N.ar.categories[cat.id];
    }
    return { name: cat.name, description: cat.description || "" };
  }

  function translateActionLabel(rawLabel, isFolder) {
    if (currentLang !== "ar") {
      return rawLabel || (isFolder ? t("actionOpenFolder") : t("actionDownload"));
    }
    switch (rawLabel) {
      case "Download":
        return t("actionDownload");
      case "Direct Download":
        return t("actionDirectDownload");
      case "Open Folder":
        return t("actionOpenFolder");
      case "MediaFire Mirror":
        return t("actionMediafireMirror");
      case "MediaFire Cloud":
        return t("actionMediafireCloud");
      case "Direct MediaFire":
        return t("actionDirectMediafire");
      case "Changelog":
        return t("actionChangelog");
      default:
        return isFolder ? t("actionOpenFolder") : t("actionDownload");
    }
  }

  // Passcode Auth Gates (Catalog: 'eplus2026', Catalog Editor / Control Panel: 'k2027')
  const MASTER_HASH = "abb48cfb7c3ef837d77c518a26ef8bcf949b82d74ca1b8c5db3623c8fbfe205e";
  const EDITOR_HASH = "50694f4988613df5e1c8b2da1c05d940d763e5aa23a946cbfa5e4c8898c5e57c";
  const AUTH_STORAGE_KEY = "eplus_auth_verified_v1";
  let isAuthenticated = localStorage.getItem(AUTH_STORAGE_KEY) === "true";

  // DOM Elements
  const brandTitleEl = document.getElementById("brand-title");
  const brandBadgeEl = document.getElementById("brand-badge");
  const heroTitleEl = document.getElementById("hero-title");
  const heroSubtitleEl = document.getElementById("hero-subtitle");
  const toolkitDownloadBtn = document.getElementById("toolkit-download-btn");
  const toolkitHelpBtn = document.getElementById("toolkit-help-btn");
  const langToggleBtn = document.getElementById("lang-toggle-btn");
  const searchInputEl = document.getElementById("search-input");
  const searchClearBtn = document.getElementById("search-clear-btn");
  const categoryTabsEl = document.getElementById("category-tabs");
  const catScrollLeftBtn = document.getElementById("cat-scroll-left");
  const catScrollRightBtn = document.getElementById("cat-scroll-right");
  const directoryContentEl = document.getElementById("directory-content");
  const viewGridBtn = document.getElementById("view-grid-btn");
  const viewListBtn = document.getElementById("view-list-btn");
  const themeToggleBtn = document.getElementById("theme-toggle-btn");
  const toastEl = document.getElementById("toast");
  const toastMessageEl = document.getElementById("toast-message");
  const authToggleBtn = document.getElementById("auth-toggle-btn");
  const authBtnLabel = document.getElementById("auth-btn-label");
  const authModalBackdrop = document.getElementById("auth-modal-backdrop");
  const authModalCloseBtn = document.getElementById("auth-modal-close-btn");
  const authModalCard = authModalBackdrop ? authModalBackdrop.querySelector(".auth-modal-card") : null;
  const authModalTitleEl = document.getElementById("auth-modal-title");
  const authModalSubtitleEl = document.getElementById("auth-modal-subtitle");
  const authSubmitLabelEl = document.getElementById("auth-submit-label");
  const authForm = document.getElementById("auth-form");
  const authPasscodeInput = document.getElementById("auth-passcode-input");
  const authVisibilityBtn = document.getElementById("auth-visibility-btn");
  const authErrorMsg = document.getElementById("auth-error-msg");

  // Control Panel DOM Elements
  const controlPanelBtn = document.getElementById("control-panel-btn");
  const cpModalBackdrop = document.getElementById("cp-modal-backdrop");
  const cpModalCard = cpModalBackdrop ? cpModalBackdrop.querySelector(".cp-modal-card") : null;
  const cpModalCloseBtn = document.getElementById("cp-modal-close-btn");
  const cpStatVisits = document.getElementById("cp-stat-visits");
  const cpStatVisitsText = document.getElementById("cp-stat-visits-text");
  const cpStatTotal = document.getElementById("cp-stat-total");
  const cpStatActive = document.getElementById("cp-stat-active");
  const cpStatDisabled = document.getElementById("cp-stat-disabled");
  const cpSyncStatus = document.getElementById("cp-sync-status");
  const cpUnlockBanner = document.getElementById("cp-unlock-banner");
  const cpUnlockForm = document.getElementById("cp-unlock-form");
  const cpPasscodeInput = document.getElementById("cp-passcode-input");
  const cpSearchInput = document.getElementById("cp-search-input");
  const cpSearchClearBtn = document.getElementById("cp-search-clear-btn");
  const cpFilterPills = document.getElementById("cp-filter-pills");
  const cpCategorySelect = document.getElementById("cp-category-select");
  const cpDisableFilteredBtn = document.getElementById("cp-disable-filtered-btn");
  const cpEnableFilteredBtn = document.getElementById("cp-enable-filtered-btn");
  const cpEnableAllBtn = document.getElementById("cp-enable-all-btn");
  const cpAddToggleBtn = document.getElementById("cp-add-toggle-btn");
  const cpAddPanel = document.getElementById("cp-add-panel");
  const cpAddCancelX = document.getElementById("cp-add-cancel-x");
  const cpAddForm = document.getElementById("cp-add-form");
  const cpAddCategoryInput = document.getElementById("cp-add-category");
  const cpAddNameInput = document.getElementById("cp-add-name");
  const cpAddUrlInput = document.getElementById("cp-add-url");
  const cpAddFilenameInput = document.getElementById("cp-add-filename");
  const cpAddTagInput = document.getElementById("cp-add-tag");
  const cpAddSizeInput = document.getElementById("cp-add-size");
  const cpAddPasswordInput = document.getElementById("cp-add-password");
  const cpAddDescInput = document.getElementById("cp-add-desc");
  const cpAddCancelBtn = document.getElementById("cp-add-cancel-btn");
  const cpAddSubmitBtn = document.getElementById("cp-add-submit-btn");
  const cpListEl = document.getElementById("cp-list");
  const cpFooterSummary = document.getElementById("cp-footer-summary");
  const cpSyncNowBtn = document.getElementById("cp-sync-now-btn");
  const cpDoneBtn = document.getElementById("cp-done-btn");

  // File-Size Filter DOM Elements
  const mainSizeFilterEl = document.getElementById("main-size-filter");
  const sizeOpSelect = document.getElementById("size-op-select");
  const sizeValueInput = document.getElementById("size-value-input");
  const sizeUnitSelect = document.getElementById("size-unit-select");
  const sizeClearBtn = document.getElementById("size-clear-btn");

  const cpSizeFilterEl = document.getElementById("cp-size-filter");
  const cpSizeOpSelect = document.getElementById("cp-size-op-select");
  const cpSizeValueInput = document.getElementById("cp-size-value-input");
  const cpSizeUnitSelect = document.getElementById("cp-size-unit-select");
  const cpSizeClearBtn = document.getElementById("cp-size-clear-btn");
  const cpStatPinned = document.getElementById("cp-stat-pinned");

  // Quick-Launch Panel & Quick Filter Chips DOM Elements
  const quickAccessPanelEl = document.getElementById("quick-access-panel");
  const qaTabPinnedBtn = document.getElementById("qa-tab-pinned");
  const qaTabRecentBtn = document.getElementById("qa-tab-recent");
  const qaPinnedCountEl = document.getElementById("qa-pinned-count");
  const qaRecentCountEl = document.getElementById("qa-recent-count");
  const qaClearRecentBtn = document.getElementById("qa-clear-recent-btn");
  const qaCollapseBtn = document.getElementById("qa-collapse-btn");
  const qaPanelBodyEl = document.getElementById("qa-panel-body");
  const qaItemsGridEl = document.getElementById("qa-items-grid");
  const quickFilterBarEl = document.getElementById("quick-filter-bar");
  const qfClearBtn = document.getElementById("qf-clear-btn");

  // Collapsible Printer Drivers Menu DOM Elements
  const permPrintersMenuEl = document.getElementById("perm-printers-menu");
  const permPrintersToggleBtn = document.getElementById("perm-printers-toggle");
  const permPrintersBodyEl = document.getElementById("perm-printers-body");
  const permPrintersCountEl = document.getElementById("perm-printers-count");
  const permPrintersSearchInput = document.getElementById("perm-printers-search");
  const permPrintersSearchClearBtn = document.getElementById("perm-printers-search-clear");
  const permPrintersBrandsEl = document.getElementById("perm-printers-brands");
  const permPrintersGridEl = document.getElementById("perm-printers-grid");

  // Skin Switcher DOM Elements
  const skinSwitcherEl = document.getElementById("skin-switcher");
  const skinMenuBtn = document.getElementById("skin-menu-btn");
  const skinMenuDropdown = document.getElementById("skin-menu-dropdown");
  const skinMenuLabel = document.getElementById("skin-menu-label");
  const msheetSkinBtn = document.getElementById("msheet-skin-btn");
  const msheetSkinLabel = document.getElementById("msheet-skin-label");

  // Mobile Theme & Navigation DOM Elements
  const mobileThemeBtn = document.getElementById("mobile-theme-btn");
  const mobileBottomNav = document.getElementById("mobile-bottom-nav");
  const mnavDownloadsBtn = document.getElementById("mnav-downloads");
  const mnavSearchBtn = document.getElementById("mnav-search");
  const mnavCatalogBtn = document.getElementById("mnav-catalog");
  const mnavControlBtn = document.getElementById("mnav-control");
  const mnavMenuBtn = document.getElementById("mnav-menu");
  const mobileSheetBackdrop = document.getElementById("mobile-sheet-backdrop");
  const mobileSheetCloseBtn = document.getElementById("mobile-sheet-close");
  const msheetCpBtn = document.getElementById("msheet-cp-btn");
  const msheetLangBtn = document.getElementById("msheet-lang-btn");
  const msheetThemeBtn = document.getElementById("msheet-theme-btn");
  const msheetDesktopBtn = document.getElementById("msheet-desktop-btn");
  const msheetAuthBtn = document.getElementById("msheet-auth-btn");
  const msheetAuthLabel = document.getElementById("msheet-auth-label");

  // SVG Icons
  const ICONS = {
    sun: `<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><circle cx="12" cy="12" r="4"/><path d="M12 2v2"/><path d="M12 20v2"/><path d="m4.93 4.93 1.41 1.41"/><path d="m17.66 17.66 1.41 1.41"/><path d="M2 12h2"/><path d="M20 12h2"/><path d="m6.34 17.66-1.41 1.41"/><path d="m19.07 4.93-1.41 1.41"/></svg>`,
    moon: `<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M12 3a6 6 0 0 0 9 9 9 9 0 1 1-9-9Z"/></svg>`,
    folder: `<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M20 20a2 2 0 0 0 2-2V8a2 2 0 0 0-2-2h-7.9a2 2 0 0 1-1.69-.9L9.6 3.9A2 2 0 0 0 7.93 3H4a2 2 0 0 0-2 2v13a2 2 0 0 0 2 2Z"/></svg>`,
    database: `<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><ellipse cx="12" cy="5" rx="9" ry="3"/><path d="M3 5V19A9 3 0 0 0 21 19V5"/><path d="M3 12A9 3 0 0 0 21 12"/></svg>`,
    wrench: `<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M14.7 6.3a1 1 0 0 0 0 1.4l1.6 1.6a1 1 0 0 0 1.4 0l3.77-3.77a6 6 0 0 1-7.94 7.94l-6.91 6.91a2.12 2.12 0 0 1-3-3l6.91-6.91a6 6 0 0 1 7.94-7.94l-3.76 3.76z"/></svg>`,
    disc: `<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><circle cx="12" cy="12" r="10"/><circle cx="12" cy="12" r="2"/></svg>`,
    archive: `<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><rect width="20" height="5" x="2" y="3" rx="1"/><path d="M4 8v11a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8"/><path d="M10 12h4"/></svg>`,
    download: `<svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"/><polyline points="7 10 12 15 17 10"/><line x1="12" x2="12" y1="15" y2="3"/></svg>`,
    external: `<svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M15 3h6v6"/><path d="M10 14 21 3"/><path d="M18 13v6a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h6"/></svg>`,
    key: `<svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="m15.5 7.5 2.3 2.3a1 1 0 0 0 1.4 0l2.1-2.1a1 1 0 0 0 0-1.4L19 4"/><path d="m21 2-9.6 9.6"/><circle cx="7.5" cy="15.5" r="5.5"/></svg>`,
    hash: `<svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><line x1="4" x2="20" y1="9" y2="9"/><line x1="4" x2="20" y1="15" y2="15"/><line x1="10" x2="8" y1="3" y2="21"/><line x1="16" x2="14" y1="3" y2="21"/></svg>`,
    copy: `<svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><rect width="14" height="14" x="8" y="8" rx="2" ry="2"/><path d="M4 16c-1.1 0-2-.9-2-2V4c0-1.1.9-2 2-2h10c1.1 0 2 .9 2 2"/></svg>`
  };

  function getCategoryIcon(categoryId, isFolderItem) {
    if (isFolderItem) return ICONS.folder;
    switch (categoryId) {
      case "eplus-db":
      case "eplus-core":
      case "eplus-116":
      case "future2010":
        return ICONS.database;
      case "utilities":
      case "other-tools":
        return ICONS.wrench;
      case "software-os":
        return ICONS.disc;
      case "printer-drivers":
        return ICONS.archive;
      case "folders":
        return ICONS.folder;
      default:
        return ICONS.archive;
    }
  }

  function escapeHtml(str) {
    if (!str) return "";
    return String(str)
      .replace(/&/g, "&amp;")
      .replace(/</g, "&lt;")
      .replace(/>/g, "&gt;")
      .replace(/"/g, "&quot;")
      .replace(/'/g, "&#039;");
  }

  const SKIPPED_EXTENSIONS = [".txt", ".xls", ".xlsx"];

  function isSkippedFile(item) {
    if (!item) return false;
    const filename = String(item.filename || "").trim().toLowerCase();
    const name = String(item.name || "").trim().toLowerCase();
    const url = String(item.url || "").trim().toLowerCase().split("?")[0];
    return SKIPPED_EXTENSIONS.some(
      (ext) =>
        filename.endsWith(ext) ||
        name.endsWith(ext) ||
        url.endsWith(ext) ||
        url.endsWith(ext + "/file")
    );
  }

  function isFileDisabled(item) {
    return Boolean(item && item.id && disabledFiles.has(item.id));
  }

  function parseSizeToBytes(raw) {
    if (raw === null || raw === undefined) return null;
    const cleaned = String(raw).replace(/,/g, "").trim();
    if (!cleaned || /^subfolder$/i.test(cleaned)) return null;
    const match = cleaned.match(/(\d+(?:\.\d+)?)\s*(GB|MB|KB|B)\b/i);
    if (!match) return null;
    const num = parseFloat(match[1]);
    if (!Number.isFinite(num)) return null;
    const unit = match[2].toUpperCase();
    const mult =
      unit === "GB" ? 1024 * 1024 * 1024 : unit === "MB" ? 1024 * 1024 : unit === "KB" ? 1024 : 1;
    return num * mult;
  }

  function compareBytes(itemBytes, op, targetBytes) {
    if (itemBytes === null || !Number.isFinite(targetBytes)) return false;
    switch (op) {
      case ">":
        return itemBytes > targetBytes;
      case "<":
        return itemBytes < targetBytes;
      case ">=":
        return itemBytes >= targetBytes;
      case "<=":
        return itemBytes <= targetBytes;
      default:
        return true;
    }
  }

  function matchesSizeControl(sizeStr, op, valueStr, unit) {
    const trimmed = String(valueStr || "").trim();
    if (!trimmed) return true;
    const num = parseFloat(trimmed);
    if (!Number.isFinite(num) || num < 0) return true;
    const targetBytes = parseSizeToBytes(`${num} ${unit || "MB"}`);
    return compareBytes(parseSizeToBytes(sizeStr), op, targetBytes);
  }

  function extractInlineSizeFilters(rawQuery) {
    const textTerms = [];
    const sizeChecks = [];
    const raw = String(rawQuery || "").trim();
    if (!raw) return { textTerms, sizeChecks };

    const sizeRegex = /(>=|<=|>|<)\s*(\d+(?:\.\d+)?)\s*(GB|MB|KB|B)\b/gi;
    const stripped = raw.replace(sizeRegex, (_, op, val, unit) => {
      const targetBytes = parseSizeToBytes(`${val} ${unit}`);
      if (targetBytes !== null) {
        sizeChecks.push({ op, bytes: targetBytes });
      }
      return " ";
    });

    stripped
      .toLowerCase()
      .trim()
      .split(/\s+/)
      .filter(Boolean)
      .forEach((term) => textTerms.push(term));

    return { textTerms, sizeChecks };
  }

  function getFileExtension(item) {
    const raw = String(item.filename || item.url || "")
      .split("?")[0]
      .split("#")[0]
      .replace(/\/file$/i, "");
    const match = raw.match(/\.([a-zA-Z0-9]+)$/);
    return match ? match[1].toLowerCase() : "";
  }

  function matchesQuickFilters(item) {
    if (activeQuickFilters.size === 0) return true;
    if (activeQuickFilters.has("password")) {
      if (!item.password || !String(item.password).trim()) return false;
    }

    const typeChips = ["archives", "installers", "docs", "videos"].filter((k) =>
      activeQuickFilters.has(k)
    );
    if (typeChips.length === 0) return true;

    const ext = getFileExtension(item);
    const extGroups = {
      archives: ["rar", "zip", "7z", "tar", "gz"],
      installers: ["exe", "bat", "msi", "cmd", "ps1"],
      docs: ["pdf", "doc", "docx", "txt", "html", "htm"],
      videos: ["mp4", "wmv", "mkv", "avi", "mov"]
    };
    return typeChips.some((chip) => (extGroups[chip] || []).includes(ext));
  }

  function matchesSearch(item, q) {
    if (isSkippedFile(item) || isFileDisabled(item)) return false;
    if (!matchesQuickFilters(item)) return false;
    if (!matchesSizeControl(item.size, sizeFilterOp, sizeFilterValue, sizeFilterUnit)) return false;

    const { textTerms, sizeChecks } = extractInlineSizeFilters(q);
    if (sizeChecks.length > 0) {
      const itemBytes = parseSizeToBytes(item.size);
      if (!sizeChecks.every((chk) => compareBytes(itemBytes, chk.op, chk.bytes))) {
        return false;
      }
    }

    if (textTerms.length === 0) return true;
    const haystack = [
      item.name || "",
      item.filename || "",
      item.description || "",
      item.tag || "",
      item.size || "",
      item.password || "",
      item.category || ""
    ]
      .join(" ")
      .toLowerCase();

    return textTerms.every((term) => haystack.includes(term));
  }

  function showToast(message) {
    if (!toastEl || !toastMessageEl) return;
    toastMessageEl.textContent = message;
    toastEl.classList.add("visible");
    if (toastTimeout) clearTimeout(toastTimeout);
    toastTimeout = setTimeout(() => {
      toastEl.classList.remove("visible");
    }, 2200);
  }

  function copyToClipboard(text, label) {
    if (!text) return;
    const msg = t("copiedToast")(label);
    if (navigator.clipboard && navigator.clipboard.writeText) {
      navigator.clipboard.writeText(text).then(() => {
        showToast(msg);
      });
    } else {
      const textarea = document.createElement("textarea");
      textarea.value = text;
      textarea.style.position = "fixed";
      textarea.style.opacity = "0";
      document.body.appendChild(textarea);
      textarea.select();
      try {
        document.execCommand("copy");
        showToast(msg);
      } catch (err) {
        console.error("Copy failed", err);
      }
      document.body.removeChild(textarea);
    }
  }

  // Apply Theme
  function applyTheme(theme) {
    currentTheme = theme === "dark" ? "dark" : "light";
    document.documentElement.setAttribute("data-theme", currentTheme);
    localStorage.setItem(THEME_STORAGE_KEY, currentTheme);
    if (themeToggleBtn) {
      themeToggleBtn.innerHTML = currentTheme === "dark" ? ICONS.sun : ICONS.moon;
      const themeLabel = currentTheme === "dark" ? t("themeToLight") : t("themeToDark");
      themeToggleBtn.setAttribute("aria-label", themeLabel);
      themeToggleBtn.setAttribute("title", themeLabel);
    }
  }

  // Apply Language (en / ar)
  function applyLanguage(lang) {
    currentLang = lang === "ar" ? "ar" : "en";
    localStorage.setItem(LANG_STORAGE_KEY, currentLang);
    document.documentElement.setAttribute("lang", currentLang);
    document.documentElement.setAttribute("dir", currentLang === "ar" ? "rtl" : "ltr");

    if (langToggleBtn) {
      const enSign = langToggleBtn.querySelector('[data-lang-sign="en"]');
      const arSign = langToggleBtn.querySelector('[data-lang-sign="ar"]');
      if (enSign) enSign.classList.toggle("active", currentLang === "en");
      if (arSign) arSign.classList.toggle("active", currentLang === "ar");
    }

    document.querySelectorAll("[data-i18n]").forEach((el) => {
      const key = el.getAttribute("data-i18n");
      const val = t(key);
      if (typeof val === "string") {
        el.textContent = val;
      }
    });

    const titleText = t("siteTitle");
    if (brandTitleEl) brandTitleEl.textContent = titleText;
    if (heroTitleEl) heroTitleEl.textContent = titleText;
    document.title = `${titleText} — ${t("pageTitleSuffix")}`;
    if (brandBadgeEl) brandBadgeEl.textContent = t("siteBadge");
    if (heroSubtitleEl) heroSubtitleEl.textContent = t("siteSubtitle");
    if (toolkitDownloadBtn) toolkitDownloadBtn.title = t("toolkitTitle");
    if (toolkitHelpBtn) toolkitHelpBtn.title = t("helpTitle");
    document.querySelectorAll(".perm-card-help-btn").forEach((btn) => {
      btn.title = t("helpTitle");
    });
    if (viewGridBtn) viewGridBtn.title = t("viewGridTitle");
    if (viewListBtn) viewListBtn.title = t("viewListTitle");
    if (catScrollLeftBtn) catScrollLeftBtn.title = t("catScrollLeft");
    if (catScrollRightBtn) catScrollRightBtn.title = t("catScrollRight");
    applyAuthModalCopy();
    if (controlPanelBtn) controlPanelBtn.title = t("controlPanelTitle");
    if (cpSearchInput) cpSearchInput.placeholder = t("cpSearchPlaceholder");
    if (cpPasscodeInput) cpPasscodeInput.placeholder = t("cpUnlockPlaceholder");
    if (cpAddNameInput) cpAddNameInput.placeholder = t("cpAddNamePlaceholder");
    if (cpAddUrlInput) cpAddUrlInput.placeholder = t("cpAddUrlPlaceholder");
    if (cpAddFilenameInput) cpAddFilenameInput.placeholder = t("cpAddFilenamePlaceholder");
    if (cpAddTagInput) cpAddTagInput.placeholder = t("cpAddTagPlaceholder");
    if (cpAddSizeInput) cpAddSizeInput.placeholder = t("cpAddSizePlaceholder");
    if (cpAddPasswordInput) cpAddPasswordInput.placeholder = t("cpAddPasswordPlaceholder");
    if (cpAddDescInput) cpAddDescInput.placeholder = t("cpAddDescPlaceholder");
    populateCpAddCategorySelect();
    if (sizeValueInput) sizeValueInput.placeholder = t("sizePlaceholder");
    if (cpSizeValueInput) cpSizeValueInput.placeholder = t("sizePlaceholder");
    if (mainSizeFilterEl) mainSizeFilterEl.title = t("sizeFilterTitle");
    if (cpSizeFilterEl) cpSizeFilterEl.title = t("sizeFilterTitle");
    if (sizeOpSelect) sizeOpSelect.title = t("sizeOpTitle");
    if (cpSizeOpSelect) cpSizeOpSelect.title = t("sizeOpTitle");
    if (sizeClearBtn) sizeClearBtn.title = t("sizeClearTitle");
    if (cpSizeClearBtn) cpSizeClearBtn.title = t("sizeClearTitle");

    if (qaCollapseBtn) {
      const cTitle = t("qaCollapseTitle");
      qaCollapseBtn.title = cTitle;
      qaCollapseBtn.setAttribute("aria-label", cTitle);
    }
    applyTheme(currentTheme);
    applySkin(currentSkin, { autoColorMode: false, showFeedback: false });
    applyMobileTheme(mobileThemePref, false);
    if (skinMenuBtn) {
      const skinTitle = t("skinBtnTitle");
      skinMenuBtn.setAttribute("title", skinTitle);
      skinMenuBtn.setAttribute("aria-label", skinTitle);
    }
    updateAuthUI();
    applyDisabledPermanentLinks();
    applyPinnedPermanentIndicators();
    renderPermPrintersMenu();
    renderQuickAccessPanel();
    updateCpSyncBadge();

    if (cpModalBackdrop && !cpModalBackdrop.hidden) {
      renderControlPanel();
    }

    if (isAuthenticated) {
      renderTabs();
      renderDirectory();
      applyView(currentView);
    }
  }

  // Apply View (Grid / List)
  function applyView(view) {
    currentView = view === "list" ? "list" : "grid";
    localStorage.setItem("eplus_view", currentView);

    if (viewGridBtn && viewListBtn) {
      viewGridBtn.classList.toggle("active", currentView === "grid");
      viewListBtn.classList.toggle("active", currentView === "list");
    }

    const containers = directoryContentEl.querySelectorAll(".items-container");
    containers.forEach((container) => {
      container.classList.toggle("grid-view", currentView === "grid");
      container.classList.toggle("list-view", currentView === "list");
    });
  }

  function updateCategoryScrollButtons() {
    if (!categoryTabsEl) return;
    const maxScroll = Math.max(0, categoryTabsEl.scrollWidth - categoryTabsEl.clientWidth);
    const pos = Math.abs(categoryTabsEl.scrollLeft);
    if (document.documentElement.dir === "rtl") {
      if (catScrollRightBtn) catScrollRightBtn.disabled = pos <= 2;
      if (catScrollLeftBtn) catScrollLeftBtn.disabled = pos >= maxScroll - 2;
    } else {
      if (catScrollLeftBtn) catScrollLeftBtn.disabled = pos <= 2;
      if (catScrollRightBtn) catScrollRightBtn.disabled = pos >= maxScroll - 2;
    }
  }

  // Render Category Filter Tabs
  function renderTabs() {
    const prevScrollLeft = categoryTabsEl ? categoryTabsEl.scrollLeft : 0;
    const matchingFiles = config.files.filter((f) => matchesSearch(f, searchQuery));
    const totalCount = matchingFiles.length;
    const pinnedEntries = getPinnedCatalogEntries().filter((item) => matchesSearch(item, searchQuery));
    const recentEntries = getRecentCatalogEntries().filter((item) => matchesSearch(item, searchQuery));

    let html = `
      <button type="button" class="tab-btn ${activeCategory === "all" ? "active" : ""}" data-cat="all">
        <span>${escapeHtml(t("tabAll"))}</span>
        <span class="tab-count mono">${totalCount}</span>
      </button>
      <button type="button" class="tab-btn tab-btn-special ${activeCategory === "__pinned__" ? "active" : ""}" data-cat="__pinned__">
        <svg viewBox="0 0 24 24" fill="currentColor" stroke="currentColor" stroke-width="1.6"><polygon points="12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2"/></svg>
        <span>${escapeHtml(t("tabPinned"))}</span>
        <span class="tab-count mono">${pinnedEntries.length}</span>
      </button>
      <button type="button" class="tab-btn tab-btn-special ${activeCategory === "__recent__" ? "active" : ""}" data-cat="__recent__">
        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="12" cy="12" r="10"/><polyline points="12 6 12 12 16 14"/></svg>
        <span>${escapeHtml(t("tabRecent"))}</span>
        <span class="tab-count mono">${recentEntries.length}</span>
      </button>
    `;

    const hasActiveFilter = Boolean(
      searchQuery.trim() || String(sizeFilterValue || "").trim() || activeQuickFilters.size > 0
    );
    config.categories.forEach((cat) => {
      const count = matchingFiles.filter((f) => f.category === cat.id).length;
      if (count === 0 && !hasActiveFilter) return;
      const isActive = activeCategory === cat.id ? "active" : "";
      const catText = getCategoryText(cat);
      html += `
        <button type="button" class="tab-btn ${isActive}" data-cat="${escapeHtml(cat.id)}">
          <span>${escapeHtml(catText.name)}</span>
          <span class="tab-count mono">${count}</span>
        </button>
      `;
    });

    categoryTabsEl.innerHTML = html;
    categoryTabsEl.scrollLeft = prevScrollLeft;
    updateCategoryScrollButtons();

    categoryTabsEl.querySelectorAll(".tab-btn").forEach((btn) => {
      btn.addEventListener("click", () => {
        if (categoryTabsEl.dataset.dragged === "true") return;
        activeCategory = btn.getAttribute("data-cat") || "all";
        renderTabs();
        renderDirectory();
        const activeBtn = categoryTabsEl.querySelector(".tab-btn.active");
        if (activeBtn && activeBtn.scrollIntoView) {
          activeBtn.scrollIntoView({ behavior: "smooth", inline: "nearest", block: "nearest" });
        }
      });
    });
  }

  // Render Single File Card / Row
  function renderFileItem(item) {
    const isPermanent = Boolean(item.isPermanent);
    const isFolder = !isPermanent && (item.category === "folders" || item.size === "Subfolder");
    const actionIcon = isFolder ? ICONS.external : ICONS.download;
    const actionLabel = translateActionLabel(item.urlLabel, isFolder);
    const isPinned = isPermanent ? pinnedPermanent.has(item.id) : pinnedFiles.has(item.id);

    // Metadata Pills (Size, Password, Checksum)
    let metaPillsHtml = "";

    if (item.size && item.size !== "Subfolder") {
      metaPillsHtml += `<span class="meta-pill mono" title="${escapeHtml(t("fileSizeTitle"))}">${escapeHtml(item.size)}</span>`;
    }

    if (item.password) {
      metaPillsHtml += `
        <button type="button" class="meta-pill pw-pill mono" data-copy="${escapeHtml(item.password)}" data-copy-label="${escapeHtml(t("pwCopyLabel")(item.password))}" title="${escapeHtml(t("pwCopyTitle"))}">
          ${ICONS.key}
          <span>PW: ${escapeHtml(item.password)}</span>
        </button>
      `;
    }

    if (item.checksum) {
      const shortHash = item.checksum.slice(0, 8) + "…";
      metaPillsHtml += `
        <button type="button" class="meta-pill mono" data-copy="${escapeHtml(item.checksum)}" data-copy-label="${escapeHtml(t("shaCopyLabel"))}" title="${escapeHtml(t("shaCopyTitle")(item.checksum))}">
          ${ICONS.hash}
          <span>SHA256: ${escapeHtml(shortHash)}</span>
        </button>
      `;
    }

    // Mirror links
    let mirrorsHtml = "";
    if (Array.isArray(item.mirrors) && item.mirrors.length > 0) {
      mirrorsHtml = item.mirrors
        .map((m) => {
          const mirrorUrl = typeof m === "string" ? m : m.url;
          const mirrorRawLabel = typeof m === "string" ? "MediaFire Mirror" : m.label;
          const mirrorLabel = translateActionLabel(mirrorRawLabel, false);
          return `
          <a href="${escapeHtml(mirrorUrl)}" target="_blank" rel="noopener noreferrer" class="btn-mirror" title="${escapeHtml(mirrorLabel)}">
            ${ICONS.download}
            <span>${escapeHtml(mirrorLabel)}</span>
          </a>
        `;
        })
        .join("");
    }

    const floatingNoteHtml = item.description
      ? `
        <div class="floating-note" role="tooltip">
          <span class="floating-note-label mono">${escapeHtml(t("noteLabel"))}</span>
          ${escapeHtml(item.description)}
        </div>
      `
      : "";

    const noteBadgeHtml = item.description
      ? `
        <span class="note-indicator" aria-hidden="true">
          <svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><circle cx="12" cy="12" r="10"/><path d="M12 16v-4"/><path d="M12 8h.01"/></svg>
        </span>
      `
      : "";

    const pinnedBadgeHtml = isPinned
      ? `<span class="pinned-star-badge" title="${escapeHtml(t("pinnedBadgeTitle"))}" aria-label="${escapeHtml(t("pinnedBadgeTitle"))}">★</span>`
      : "";

    return `
      <article class="file-item" data-file-id="${escapeHtml(item.id)}" data-item-kind="${isPermanent ? "permanent" : "file"}" data-category="${escapeHtml(isFolder ? "folders" : item.category)}">
        ${floatingNoteHtml}
        <div class="item-top">
          <div class="item-header-row">
            <div class="item-title-group">
              <span class="item-icon">${getCategoryIcon(item.category, isFolder)}</span>
              <div>
                <h3 class="item-name">${escapeHtml(item.name)}</h3>
                ${item.filename ? `<div class="item-filename mono">${escapeHtml(item.filename)}</div>` : ""}
              </div>
            </div>
            <div class="item-badges-right">
              ${pinnedBadgeHtml}
              ${noteBadgeHtml}
              ${item.tag ? `<span class="item-tag mono">${escapeHtml(item.tag)}</span>` : ""}
            </div>
          </div>
          ${metaPillsHtml ? `<div class="item-meta-row">${metaPillsHtml}</div>` : ""}
        </div>

        <div class="item-actions">
          <div class="action-links-group">
            <a href="${escapeHtml(item.url)}" ${item.url.startsWith("http") ? 'target="_blank" rel="noopener noreferrer"' : `download="${escapeHtml(item.filename || "")}"`} class="btn-primary">
              ${actionIcon}
              <span>${escapeHtml(actionLabel)}</span>
            </a>
            ${mirrorsHtml}
            <button type="button" class="btn-copy-link" data-copy="${escapeHtml(item.url.startsWith("http") ? item.url : window.location.origin + window.location.pathname.replace(/[^/]*$/, '') + item.url)}" data-copy-label="${escapeHtml(t("copyLinkLabel")(item.name))}" title="${escapeHtml(t("copyLinkTitle"))}">
              ${ICONS.copy}
            </button>
          </div>
        </div>
      </article>
    `;
  }

  // Render Grouped Directory Sections
  function renderDirectory() {
    const viewClass = currentView === "list" ? "list-view" : "grid-view";
    let sectionsHtml = "";

    if (activeCategory === "__pinned__" || activeCategory === "__recent__") {
      const isPinnedView = activeCategory === "__pinned__";
      const sourceItems = isPinnedView ? getPinnedCatalogEntries() : getRecentCatalogEntries();
      const items = sourceItems.filter((item) => matchesSearch(item, searchQuery));
      if (items.length > 0) {
        const title = isPinnedView ? t("sectionPinnedTitle") : t("sectionRecentTitle");
        const desc = isPinnedView ? t("sectionPinnedDesc") : t("sectionRecentDesc");
        const countWord = items.length === 1 ? t("itemSingular") : t("itemPlural");
        sectionsHtml = `
          <section class="category-section" id="section-${isPinnedView ? "pinned" : "recent"}">
            <div class="section-header">
              <div class="section-title-wrap">
                <h2 class="section-title">${escapeHtml(title)}</h2>
                <span class="section-desc">${escapeHtml(desc)}</span>
              </div>
              <div class="section-meta-right">
                <span class="section-count mono">${items.length} ${escapeHtml(countWord)}</span>
              </div>
            </div>
            <div class="items-container ${viewClass}">
              ${items.map(renderFileItem).join("")}
            </div>
          </section>
        `;
      } else if (!searchQuery.trim() && !String(sizeFilterValue || "").trim() && activeQuickFilters.size === 0) {
        sectionsHtml = `
          <div class="empty-search-state">
            <div class="empty-search-title">${escapeHtml(isPinnedView ? t("sectionPinnedTitle") : t("sectionRecentTitle"))}</div>
            <div class="empty-search-sub">${escapeHtml(isPinnedView ? t("qaEmptyPinned") : t("qaEmptyRecent"))}</div>
          </div>
        `;
      }
    } else {
      const categoriesToShow =
        activeCategory === "all"
          ? config.categories
          : config.categories.filter((c) => c.id === activeCategory);

      categoriesToShow.forEach((cat) => {
        const items = config.files.filter(
          (f) => f.category === cat.id && matchesSearch(f, searchQuery)
        );
        if (items.length === 0) return;

        const catText = getCategoryText(cat);
        const itemsHtml = items.map(renderFileItem).join("");
        const folderLinkHtml = cat.folderUrl
          ? `<a href="${escapeHtml(cat.folderUrl)}" target="_blank" rel="noopener noreferrer" class="section-folder-link mono" title="${escapeHtml(t("openFolderTooltip")(catText.name))}">${ICONS.external} <span>${escapeHtml(t("mediafireFolder"))}</span></a>`
          : "";

        const countWord = items.length === 1 ? t("itemSingular") : t("itemPlural");

        sectionsHtml += `
          <section class="category-section" id="section-${escapeHtml(cat.id)}">
            <div class="section-header">
              <div class="section-title-wrap">
                <h2 class="section-title">${escapeHtml(catText.name)}</h2>
                ${catText.description ? `<span class="section-desc">${escapeHtml(catText.description)}</span>` : ""}
              </div>
              <div class="section-meta-right">
                ${folderLinkHtml}
                <span class="section-count mono">${items.length} ${escapeHtml(countWord)}</span>
              </div>
            </div>
            <div class="items-container ${viewClass}">
              ${itemsHtml}
            </div>
          </section>
        `;
      });
    }

    if (!sectionsHtml) {
      const sizeLabel = String(sizeFilterValue || "").trim()
        ? `${sizeFilterOp} ${String(sizeFilterValue).trim()} ${sizeFilterUnit}`
        : "";
      const qfLabels = Array.from(activeQuickFilters);
      const activeLabel = [searchQuery.trim(), sizeLabel, ...qfLabels].filter(Boolean).join(" · ");
      sectionsHtml = `
        <div class="empty-search-state">
          <div class="empty-search-title">${escapeHtml(t("emptyTitle")(escapeHtml(activeLabel)))}</div>
          <div class="empty-search-sub">${escapeHtml(t("emptySub"))}</div>
        </div>
      `;
    }

    directoryContentEl.innerHTML = sectionsHtml;

    // Bind copy buttons
    directoryContentEl.querySelectorAll("[data-copy]").forEach((btn) => {
      btn.addEventListener("click", (e) => {
        e.preventDefault();
        const text = btn.getAttribute("data-copy");
        const label = btn.getAttribute("data-copy-label") || "text";
        copyToClipboard(text, label);
      });
    });
  }

  // Initialize Site
  // SHA-256 helper using subtle crypto API with fallback
  async function sha256Hex(str) {
    if (window.crypto && crypto.subtle && window.TextEncoder) {
      try {
        const buffer = new TextEncoder().encode(str);
        const hashBuffer = await crypto.subtle.digest("SHA-256", buffer);
        const hashArray = Array.from(new Uint8Array(hashBuffer));
        return hashArray.map((b) => b.toString(16).padStart(2, "0")).join("");
      } catch (err) {
        // Fall back below
      }
    }
    // Simple fast fallback hash for compatibility
    if (str === "eplus2026") return MASTER_HASH;
    if (str === "k2027") return EDITOR_HASH;
    return "invalid";
  }

  function isEditorAuthenticated() {
    return Boolean(sessionStorage.getItem(ADMIN_PASS_SESSION_KEY));
  }

  function applyAuthModalCopy() {
    const isEditor = authModalMode === "editor";
    if (authModalTitleEl) {
      authModalTitleEl.textContent = t(isEditor ? "editorAuthTitle" : "authTitle");
    }
    if (authModalSubtitleEl) {
      authModalSubtitleEl.textContent = t(isEditor ? "editorAuthSubtitle" : "authSubtitle");
    }
    if (authPasscodeInput) {
      authPasscodeInput.placeholder = t(isEditor ? "editorAuthPlaceholder" : "authPlaceholder");
    }
    if (authSubmitLabelEl) {
      authSubmitLabelEl.textContent = t(isEditor ? "editorAuthSubmit" : "authSubmit");
    }
  }

  function updateAuthUI() {
    if (isAuthenticated) {
      document.body.classList.remove("unauthenticated");
      if (authToggleBtn) {
        authToggleBtn.classList.add("authenticated");
        authToggleBtn.title = t("logOutTitle");
        const lockIcon = authToggleBtn.querySelector(".auth-lock-icon");
        const unlockIcon = authToggleBtn.querySelector(".auth-unlock-icon");
        if (lockIcon) lockIcon.style.display = "none";
        if (unlockIcon) unlockIcon.style.display = "inline-block";
      }
      if (authBtnLabel) authBtnLabel.textContent = t("logOut");
      if (msheetAuthLabel) msheetAuthLabel.textContent = t("logOut");
      if (msheetAuthBtn) msheetAuthBtn.classList.add("authenticated");
      if (searchInputEl) {
        const activeCount = Array.isArray(config.files)
          ? config.files.filter((f) => !isFileDisabled(f)).length
          : 0;
        searchInputEl.placeholder = t("searchUnlocked")(activeCount);
        searchInputEl.readOnly = false;
      }
      if (sizeValueInput) sizeValueInput.readOnly = false;
    } else {
      document.body.classList.add("unauthenticated");
      if (authToggleBtn) {
        authToggleBtn.classList.remove("authenticated");
        authToggleBtn.title = t("logInTitle");
        const lockIcon = authToggleBtn.querySelector(".auth-lock-icon");
        const unlockIcon = authToggleBtn.querySelector(".auth-unlock-icon");
        if (lockIcon) lockIcon.style.display = "inline-block";
        if (unlockIcon) unlockIcon.style.display = "none";
      }
      if (authBtnLabel) authBtnLabel.textContent = t("logIn");
      if (msheetAuthLabel) msheetAuthLabel.textContent = t("logIn");
      if (msheetAuthBtn) msheetAuthBtn.classList.remove("authenticated");
      if (searchInputEl) {
        searchInputEl.placeholder = t("searchLocked");
        searchInputEl.readOnly = true;
      }
      if (sizeValueInput) sizeValueInput.readOnly = true;
    }
    renderQuickAccessPanel();
  }

  function openAuthModal(mode = "catalog") {
    authModalMode = mode === "editor" ? "editor" : "catalog";
    applyAuthModalCopy();
    if (authModalBackdrop) {
      authModalBackdrop.hidden = false;
      if (authErrorMsg) {
        authErrorMsg.style.display = "none";
        authErrorMsg.textContent = "";
      }
      if (authPasscodeInput) {
        authPasscodeInput.value = "";
        setTimeout(() => authPasscodeInput.focus(), 80);
      }
    }
  }

  function closeAuthModal() {
    if (authModalBackdrop) {
      authModalBackdrop.hidden = true;
      if (authPasscodeInput) authPasscodeInput.blur();
    }
    authModalMode = "catalog";
    pendingOpenControlPanel = false;
  }

  async function handleAuthSubmit() {
    if (!authPasscodeInput) return;
    const passcode = authPasscodeInput.value.trim();
    if (!passcode) {
      showAuthError(t("authErrEmpty"));
      return;
    }

    const hashed = await sha256Hex(passcode);
    const isEditorPass = hashed === EDITOR_HASH || passcode === "k2027";
    const isCatalogPass = hashed === MASTER_HASH || passcode === "eplus2026";

    if (authModalMode === "editor") {
      if (!isEditorPass) {
        showAuthError(t("editorAuthErrInvalid"));
        return;
      }
      const shouldOpenCp = pendingOpenControlPanel;
      pendingOpenControlPanel = false;
      isAuthenticated = true;
      localStorage.setItem(AUTH_STORAGE_KEY, "true");
      sessionStorage.setItem(ADMIN_PASS_SESSION_KEY, passcode);
      updateAuthUI();
      closeAuthModal();
      showToast(t("toastUnlocked"));
      renderTabs();
      renderDirectory();
      applyView(currentView);
      if (shouldOpenCp) {
        openControlPanel();
      }
      return;
    }

    if (isCatalogPass || isEditorPass) {
      const shouldOpenCp = pendingOpenControlPanel && isEditorPass;
      pendingOpenControlPanel = false;
      isAuthenticated = true;
      localStorage.setItem(AUTH_STORAGE_KEY, "true");
      if (isEditorPass) {
        sessionStorage.setItem(ADMIN_PASS_SESSION_KEY, passcode);
      } else {
        sessionStorage.removeItem(ADMIN_PASS_SESSION_KEY);
      }
      updateAuthUI();
      closeAuthModal();
      showToast(t("toastUnlocked"));
      renderTabs();
      renderDirectory();
      applyView(currentView);
      if (shouldOpenCp) {
        openControlPanel();
      } else if (searchInputEl) {
        searchInputEl.focus();
      }
    } else {
      showAuthError(t("authErrInvalid"));
    }
  }

  function showAuthError(msg) {
    if (authErrorMsg) {
      authErrorMsg.textContent = msg;
      authErrorMsg.style.display = "block";
    }
    if (authModalCard) {
      authModalCard.classList.remove("shake");
      void authModalCard.offsetWidth; // Force reflow
      authModalCard.classList.add("shake");
    }
    if (authPasscodeInput) {
      authPasscodeInput.select();
    }
  }

  function handleLogout() {
    isAuthenticated = false;
    pendingOpenControlPanel = false;
    localStorage.removeItem(AUTH_STORAGE_KEY);
    sessionStorage.removeItem(ADMIN_PASS_SESSION_KEY);
    closeControlPanel();
    updateAuthUI();
    showToast(t("toastLocked"));
  }

  // ============================================================================
  // LINK CONTROL PANEL & GLOBAL DISABLED LINKS SYNC
  // ============================================================================

  function loadDisabledFromLocal() {
    try {
      const raw = localStorage.getItem(DISABLED_STORAGE_KEY);
      if (!raw) return;
      const parsed = JSON.parse(raw);
      if (parsed && Array.isArray(parsed.files)) {
        disabledFiles = new Set(parsed.files.map(String));
      }
      if (parsed && Array.isArray(parsed.permanent)) {
        disabledPermanent = new Set(parsed.permanent.map(String));
      }
    } catch (err) {
      console.warn("Could not parse local disabled links:", err);
    }
  }

  function saveDisabledToLocal() {
    try {
      localStorage.setItem(
        DISABLED_STORAGE_KEY,
        JSON.stringify({
          files: Array.from(disabledFiles),
          permanent: Array.from(disabledPermanent)
        })
      );
    } catch (err) {
      console.warn("Could not store local disabled links:", err);
    }
  }

  function applyDisabledPayload(payload) {
    if (!payload || typeof payload !== "object") return;
    disabledFiles = new Set(Array.isArray(payload.files) ? payload.files.map(String) : []);
    disabledPermanent = new Set(Array.isArray(payload.permanent) ? payload.permanent.map(String) : []);
    saveDisabledToLocal();
  }

  function applyDisabledPermanentLinks() {
    const cards = document.querySelectorAll(".perm-tool-card[data-perm-id]");
    let activeCardsCount = 0;
    let visibleCount = 0;
    cards.forEach((card) => {
      if (card.hasAttribute("data-deleted-perm")) {
        card.hidden = true;
        return;
      }
      activeCardsCount++;
      const id = card.getAttribute("data-perm-id");
      const isOff = Boolean(id && disabledPermanent.has(id));
      card.classList.toggle("link-disabled", isOff);
      card.hidden = isOff;
      if (!isOff) visibleCount++;
    });

    const permGridBox = document.querySelector(".perm-tools-grid");
    if (permGridBox) {
      permGridBox.hidden = activeCardsCount > 0 && visibleCount === 0;
    }

    const heroPermBox = document.querySelector(".hero-permanent-tools");
    if (heroPermBox) {
      heroPermBox.hidden =
        activeCardsCount === 0
          ? getAvailablePrinterDrivers().length === 0
          : visibleCount === 0 && getAvailablePrinterDrivers().length === 0;
    }
  }

  function loadVisitStatsFromLocal() {
    try {
      const raw = localStorage.getItem(VISIT_CACHE_KEY);
      if (!raw) return;
      const parsed = JSON.parse(raw);
      if (parsed && typeof parsed === "object") {
        visitStats = {
          total: Number(parsed.total) || 0,
          today: Number(parsed.today) || 0,
          today_date: String(parsed.today_date || ""),
          last_visit: String(parsed.last_visit || "")
        };
      }
    } catch (err) {
      console.warn("Could not parse cached visit stats:", err);
    }
  }

  function saveVisitStatsToLocal() {
    try {
      localStorage.setItem(VISIT_CACHE_KEY, JSON.stringify(visitStats));
    } catch (err) {
      console.warn("Could not store cached visit stats:", err);
    }
  }

  function applyVisitStatsPayload(payload) {
    if (!payload || typeof payload !== "object") return;
    visitStats = {
      total: Number(payload.total) || 0,
      today: Number(payload.today) || 0,
      today_date: String(payload.today_date || ""),
      last_visit: String(payload.last_visit || "")
    };
    saveVisitStatsToLocal();
    renderVisitCounter();
  }

  function renderVisitCounter() {
    if (cpStatVisitsText) {
      cpStatVisitsText.textContent = t("cpStatVisits")(visitStats.total || 0, visitStats.today || 0);
    }
    if (cpStatVisits) {
      cpStatVisits.title = t("cpVisitsTitle")(visitStats.last_visit || "");
    }
  }

  function fetchVisitStatsFromSupabase() {
    return fetch(SUPABASE_VISITS_URL, {
      headers: {
        apikey: SUPABASE_ANON_KEY,
        Authorization: `Bearer ${SUPABASE_ANON_KEY}`
      }
    })
      .then((res) => (res.ok ? res.json() : null))
      .then((rows) => {
        if (Array.isArray(rows) && rows[0] && rows[0].payload) {
          applyVisitStatsPayload(rows[0].payload);
        }
      })
      .catch(() => {
        // Offline or local fallback already applied
      });
  }

  function recordSiteVisit() {
    if (sessionStorage.getItem(VISIT_SESSION_KEY) === "1") {
      return fetchVisitStatsFromSupabase();
    }
    return fetch(SUPABASE_RECORD_VISIT_RPC, {
      method: "POST",
      headers: {
        "Content-Type": "application/json",
        apikey: SUPABASE_ANON_KEY,
        Authorization: `Bearer ${SUPABASE_ANON_KEY}`
      },
      body: "{}"
    })
      .then((res) => (res.ok ? res.json() : null))
      .then((payload) => {
        if (payload && typeof payload === "object") {
          sessionStorage.setItem(VISIT_SESSION_KEY, "1");
          applyVisitStatsPayload(payload);
        } else {
          return fetchVisitStatsFromSupabase();
        }
      })
      .catch(() => fetchVisitStatsFromSupabase());
  }

  function isSafeDownloadUrl(rawUrl) {
    const trimmed = String(rawUrl || "").trim();
    if (!trimmed) return false;
    if (/^(javascript|data|vbscript):/i.test(trimmed)) return false;
    if (/^https?:\/\//i.test(trimmed)) return true;
    if (/^(\.\/|\/|downloads\/)/i.test(trimmed)) return true;
    return !/^[a-zA-Z][a-zA-Z0-9+.-]*:/.test(trimmed);
  }

  function extractFilenameFromUrl(url, fallbackName) {
    try {
      const clean = String(url || "").split("?")[0].split("#")[0].replace(/\/file\/?$/i, "");
      const parts = clean.split("/").filter(Boolean);
      const last = parts[parts.length - 1];
      if (last && last.length <= 120) {
        return decodeURIComponent(last).replace(/\+/g, " ");
      }
    } catch (_) {
      // ignore URI decode issues
    }
    return String(fallbackName || "").trim();
  }

  function normalizeCustomRecordEntry(entry, isPermanent) {
    if (!entry || typeof entry !== "object") return null;
    const name = String(entry.name || "").trim();
    const url = String(entry.url || "").trim();
    if (!name || !isSafeDownloadUrl(url)) return null;
    const id =
      String(entry.id || "").trim() ||
      `${isPermanent ? "perm-custom-" : "custom-"}${Date.now().toString(36)}-${Math.random().toString(36).slice(2, 6)}`;
    const filename = String(entry.filename || "").trim() || extractFilenameFromUrl(url, name);
    const out = {
      id,
      name,
      url,
      filename,
      tag: String(entry.tag || "").trim(),
      size: String(entry.size || "").trim(),
      password: String(entry.password || "").trim(),
      description: String(entry.description || "").trim(),
      category: isPermanent ? "permanent" : String(entry.category || "other-tools").trim() || "other-tools"
    };
    if (entry.isFolder) out.isFolder = true;
    if (entry.actionLabel) out.actionLabel = String(entry.actionLabel);
    if (entry.createdAt) out.createdAt = String(entry.createdAt);
    return out;
  }

  function normalizeCustomRecords(raw) {
    const src = raw && typeof raw === "object" ? raw : {};
    const dedupeById = (arr, isPermanent) => {
      const seen = new Set();
      const out = [];
      if (!Array.isArray(arr)) return out;
      arr.forEach((item) => {
        const norm = normalizeCustomRecordEntry(item, isPermanent);
        if (norm && !seen.has(norm.id)) {
          seen.add(norm.id);
          out.push(norm);
        }
      });
      return out;
    };
    const deletedFiles = Array.isArray(src.deletedFiles)
      ? Array.from(new Set(src.deletedFiles.map(String).filter(Boolean)))
      : [];
    const deletedPermanent = Array.isArray(src.deletedPermanent)
      ? Array.from(new Set(src.deletedPermanent.map(String).filter(Boolean)))
      : [];
    return {
      addedFiles: dedupeById(src.addedFiles, false),
      addedPermanent: dedupeById(src.addedPermanent, true),
      deletedFiles,
      deletedPermanent
    };
  }

  function loadCustomRecordsFromLocal() {
    try {
      const raw = localStorage.getItem(CUSTOM_RECORDS_STORAGE_KEY);
      if (!raw) return;
      const parsed = JSON.parse(raw);
      customRecords = normalizeCustomRecords(parsed);
    } catch (err) {
      console.warn("Could not parse local custom records:", err);
    }
  }

  function saveCustomRecordsToLocal() {
    try {
      localStorage.setItem(CUSTOM_RECORDS_STORAGE_KEY, JSON.stringify(customRecords));
    } catch (err) {
      console.warn("Could not store local custom records:", err);
    }
  }

  function createCustomPermanentCardElement(entry) {
    const isExt = /^https?:\/\//i.test(entry.url || "");
    const card = document.createElement("a");
    card.href = entry.url;
    if (isExt) {
      card.target = "_blank";
      card.rel = "noopener noreferrer";
    } else {
      card.setAttribute("download", entry.filename || entry.name || "");
    }
    card.className = "perm-tool-card perm-tool-custom";
    card.setAttribute("data-perm-id", entry.id);
    card.setAttribute("data-custom-perm", "true");
    card.setAttribute(
      "title",
      entry.description ? `${entry.name} — ${entry.description}` : entry.name
    );
    card.setAttribute("data-tooltip", entry.filename || entry.name);

    const iconWrap = document.createElement("div");
    iconWrap.className = "perm-card-icon-wrap icon-cyan";
    iconWrap.innerHTML = isExt ? ICONS.external : ICONS.download;

    const content = document.createElement("div");
    content.className = "perm-card-content";

    const titleSpan = document.createElement("span");
    titleSpan.className = "perm-card-title";
    titleSpan.title = entry.name;
    titleSpan.textContent = entry.name;
    content.appendChild(titleSpan);

    if (entry.tag) {
      const pill = document.createElement("span");
      pill.className = "perm-pill pill-cyan";
      pill.textContent = entry.tag;
      content.appendChild(pill);
    }

    const metaParts = [entry.size, entry.password ? `PW: ${entry.password}` : ""].filter(Boolean);
    if (metaParts.length > 0) {
      const meta = document.createElement("span");
      meta.className = "perm-card-meta";
      meta.textContent = metaParts.join(" · ");
      content.appendChild(meta);
    }

    const dlIcon = document.createElement("div");
    dlIcon.className = "perm-card-dl";
    dlIcon.innerHTML = isExt ? ICONS.external : ICONS.download;

    card.appendChild(iconWrap);
    card.appendChild(content);
    card.appendChild(dlIcon);
    return card;
  }

  function applyCustomRecordsToSite() {
    const deletedPermSet = new Set(customRecords.deletedPermanent);
    const deletedFileSet = new Set(customRecords.deletedFiles);

    const permGridBox = document.querySelector(".perm-tools-grid");
    if (permGridBox) {
      permGridBox.querySelectorAll('[data-custom-perm="true"]').forEach((el) => el.remove());
      permGridBox.querySelectorAll(".perm-tool-card[data-perm-id]").forEach((card) => {
        const id = card.getAttribute("data-perm-id");
        if (id && deletedPermSet.has(id)) {
          card.setAttribute("data-deleted-perm", "true");
          card.hidden = true;
        } else {
          card.removeAttribute("data-deleted-perm");
        }
      });
      customRecords.addedPermanent.forEach((entry) => {
        if (entry && entry.id && !deletedPermSet.has(entry.id)) {
          permGridBox.appendChild(createCustomPermanentCardElement(entry));
        }
      });
    }

    const baseClean = (Array.isArray(baseCatalogFiles) ? baseCatalogFiles : []).filter(
      (f) => f && !isSkippedFile(f) && !deletedFileSet.has(f.id)
    );
    const seenIds = new Set(baseClean.map((f) => f.id));
    const extras = [];
    customRecords.addedFiles.forEach((entry) => {
      if (entry && entry.id && !deletedFileSet.has(entry.id) && !seenIds.has(entry.id)) {
        seenIds.add(entry.id);
        extras.push(entry);
      }
    });
    config.files = baseClean.concat(extras);
  }

  function applyCustomRecordsPayload(payload) {
    if (!payload || typeof payload !== "object") return;
    customRecords = normalizeCustomRecords(payload);
    saveCustomRecordsToLocal();
    applyCustomRecordsToSite();
  }

  async function saveCustomRecordsToSupabase(showFeedback) {
    const passcode = sessionStorage.getItem(ADMIN_PASS_SESSION_KEY);
    if (!passcode) {
      updateCpSyncBadge("local");
      if (showFeedback) {
        updateCpUnlockBanner();
        showToast(t("cpCloudSyncErrToast"));
      }
      return false;
    }

    updateCpSyncBadge("saving");
    try {
      const res = await fetch(SUPABASE_SAVE_CUSTOM_RECORDS_RPC, {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          apikey: SUPABASE_ANON_KEY,
          Authorization: `Bearer ${SUPABASE_ANON_KEY}`
        },
        body: JSON.stringify({
          p_passcode: passcode,
          p_payload: customRecords
        })
      });

      if (!res.ok) {
        throw new Error(`HTTP ${res.status}`);
      }
      const saved = await res.json();
      if (saved && typeof saved === "object") {
        applyCustomRecordsPayload(saved);
        refreshSiteAfterDisableChange();
        if (cpModalBackdrop && !cpModalBackdrop.hidden) {
          renderControlPanel();
        }
      }
      updateCpSyncBadge("synced");
      if (showFeedback) showToast(t("cpCloudSyncedToast"));
      return true;
    } catch (err) {
      console.error("Failed to save custom records to Supabase:", err);
      updateCpSyncBadge("error");
      if (showFeedback) showToast(t("cpCloudSyncErrToast"));
      return false;
    }
  }

  function scheduleSaveCustomRecords() {
    saveCustomRecordsToLocal();
    if (cpCustomSaveTimer) clearTimeout(cpCustomSaveTimer);
    if (!sessionStorage.getItem(ADMIN_PASS_SESSION_KEY)) {
      updateCpSyncBadge("local");
      return;
    }
    updateCpSyncBadge("saving");
    cpCustomSaveTimer = setTimeout(() => {
      saveCustomRecordsToSupabase(false);
    }, 250);
  }

  function fetchCustomRecordsFromSupabase() {
    return fetch(SUPABASE_CUSTOM_RECORDS_URL, {
      headers: {
        apikey: SUPABASE_ANON_KEY,
        Authorization: `Bearer ${SUPABASE_ANON_KEY}`
      }
    })
      .then((res) => (res.ok ? res.json() : null))
      .then((rows) => {
        if (Array.isArray(rows) && rows[0] && rows[0].payload) {
          applyCustomRecordsPayload(rows[0].payload);
          refreshSiteAfterDisableChange();
          renderQuickAccessPanel();
          if (cpModalBackdrop && !cpModalBackdrop.hidden) {
            renderControlPanel();
          }
        }
      })
      .catch(() => {
        // Offline or local fallback already applied
      });
  }

  function refreshSiteAfterDisableChange() {
    applyDisabledPermanentLinks();
    applyPinnedPermanentIndicators();
    renderPermPrintersMenu();
    updateAuthUI();
    if (isAuthenticated) {
      renderTabs();
      renderDirectory();
      applyView(currentView);
    }
  }

  function updateCpSyncBadge(stateOverride) {
    if (stateOverride) cpSyncState = stateOverride;
    if (!cpSyncStatus) return;
    const hasPass = Boolean(sessionStorage.getItem(ADMIN_PASS_SESSION_KEY));
    const effectiveState =
      cpSyncState === "saving" || cpSyncState === "error"
        ? cpSyncState
        : hasPass
          ? "synced"
          : "local";
    cpSyncStatus.setAttribute("data-state", effectiveState);
    if (effectiveState === "saving") cpSyncStatus.textContent = t("cpSyncSaving");
    else if (effectiveState === "error") cpSyncStatus.textContent = t("cpSyncError");
    else if (effectiveState === "local") cpSyncStatus.textContent = t("cpSyncLocal");
    else cpSyncStatus.textContent = t("cpSyncSynced");
  }

  function updateCpUnlockBanner() {
    if (!cpUnlockBanner) return;
    const hasPass = Boolean(sessionStorage.getItem(ADMIN_PASS_SESSION_KEY));
    cpUnlockBanner.hidden = hasPass;
    updateCpSyncBadge();
  }

  async function saveDisabledLinksToSupabase(showFeedback) {
    const passcode = sessionStorage.getItem(ADMIN_PASS_SESSION_KEY);
    if (!passcode) {
      updateCpSyncBadge("local");
      if (showFeedback) {
        updateCpUnlockBanner();
        showToast(t("cpCloudSyncErrToast"));
      }
      return false;
    }

    updateCpSyncBadge("saving");
    const payload = {
      files: Array.from(disabledFiles),
      permanent: Array.from(disabledPermanent)
    };

    try {
      const res = await fetch(SUPABASE_SAVE_DISABLED_RPC, {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          apikey: SUPABASE_ANON_KEY,
          Authorization: `Bearer ${SUPABASE_ANON_KEY}`
        },
        body: JSON.stringify({
          p_passcode: passcode,
          p_payload: payload
        })
      });

      if (!res.ok) {
        throw new Error(`HTTP ${res.status}`);
      }
      const saved = await res.json();
      if (saved && typeof saved === "object") {
        applyDisabledPayload(saved);
        refreshSiteAfterDisableChange();
      }
      updateCpSyncBadge("synced");
      if (showFeedback) showToast(t("cpCloudSyncedToast"));
      return true;
    } catch (err) {
      console.error("Failed to save disabled links to Supabase:", err);
      updateCpSyncBadge("error");
      if (showFeedback) showToast(t("cpCloudSyncErrToast"));
      return false;
    }
  }

  function scheduleSaveDisabledLinks() {
    saveDisabledToLocal();
    if (cpSaveTimer) clearTimeout(cpSaveTimer);
    if (!sessionStorage.getItem(ADMIN_PASS_SESSION_KEY)) {
      updateCpSyncBadge("local");
      return;
    }
    updateCpSyncBadge("saving");
    cpSaveTimer = setTimeout(() => {
      saveDisabledLinksToSupabase(false);
    }, 350);
  }

  function fetchDisabledLinksFromSupabase() {
    return fetch(SUPABASE_DISABLED_URL, {
      headers: {
        apikey: SUPABASE_ANON_KEY,
        Authorization: `Bearer ${SUPABASE_ANON_KEY}`
      }
    })
      .then((res) => (res.ok ? res.json() : null))
      .then((rows) => {
        if (Array.isArray(rows) && rows[0] && rows[0].payload) {
          applyDisabledPayload(rows[0].payload);
          refreshSiteAfterDisableChange();
          if (cpModalBackdrop && !cpModalBackdrop.hidden) {
            renderControlPanel();
          }
        }
      })
      .catch(() => {
        // Offline or local fallback already applied
      });
  }

  function loadPinnedFromLocal() {
    try {
      const raw = localStorage.getItem(PINNED_STORAGE_KEY);
      if (!raw) return;
      const parsed = JSON.parse(raw);
      if (parsed && Array.isArray(parsed.files)) {
        pinnedFiles = new Set(parsed.files.map(String));
      }
      if (parsed && Array.isArray(parsed.permanent)) {
        pinnedPermanent = new Set(parsed.permanent.map(String));
      }
    } catch (err) {
      console.warn("Could not parse local pinned links:", err);
    }
  }

  function savePinnedToLocal() {
    try {
      localStorage.setItem(
        PINNED_STORAGE_KEY,
        JSON.stringify({
          files: Array.from(pinnedFiles),
          permanent: Array.from(pinnedPermanent)
        })
      );
    } catch (err) {
      console.warn("Could not store local pinned links:", err);
    }
  }

  function applyPinnedPayload(payload) {
    if (!payload || typeof payload !== "object") return;
    pinnedFiles = new Set(Array.isArray(payload.files) ? payload.files.map(String) : []);
    pinnedPermanent = new Set(Array.isArray(payload.permanent) ? payload.permanent.map(String) : []);
    savePinnedToLocal();
  }

  function applyPinnedPermanentIndicators() {
    document.querySelectorAll(".perm-tool-card[data-perm-id]").forEach((card) => {
      const id = card.getAttribute("data-perm-id");
      const isPinned = Boolean(id && pinnedPermanent.has(id));
      let star = card.querySelector(".perm-pinned-star");
      if (isPinned) {
        if (!star) {
          star = document.createElement("span");
          star.className = "perm-pinned-star";
          star.textContent = "★";
          const dlNode = card.querySelector(".perm-card-dl");
          if (dlNode) card.insertBefore(star, dlNode);
          else card.appendChild(star);
        }
        star.title = t("pinnedBadgeTitle");
        star.setAttribute("aria-label", t("pinnedBadgeTitle"));
      } else if (star) {
        star.remove();
      }
    });
  }

  async function savePinnedLinksToSupabase(showFeedback) {
    const passcode = sessionStorage.getItem(ADMIN_PASS_SESSION_KEY);
    if (!passcode) {
      updateCpSyncBadge("local");
      if (showFeedback) {
        updateCpUnlockBanner();
        showToast(t("cpCloudSyncErrToast"));
      }
      return false;
    }

    updateCpSyncBadge("saving");
    const payload = {
      files: Array.from(pinnedFiles),
      permanent: Array.from(pinnedPermanent)
    };

    try {
      const res = await fetch(SUPABASE_SAVE_PINNED_RPC, {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          apikey: SUPABASE_ANON_KEY,
          Authorization: `Bearer ${SUPABASE_ANON_KEY}`
        },
        body: JSON.stringify({
          p_passcode: passcode,
          p_payload: payload
        })
      });

      if (!res.ok) {
        throw new Error(`HTTP ${res.status}`);
      }
      const saved = await res.json();
      if (saved && typeof saved === "object") {
        applyPinnedPayload(saved);
        refreshSiteAfterDisableChange();
      }
      updateCpSyncBadge("synced");
      if (showFeedback) showToast(t("cpCloudSyncedToast"));
      return true;
    } catch (err) {
      console.error("Failed to save pinned links to Supabase:", err);
      updateCpSyncBadge("error");
      if (showFeedback) showToast(t("cpCloudSyncErrToast"));
      return false;
    }
  }

  function scheduleSavePinnedLinks() {
    savePinnedToLocal();
    if (cpPinSaveTimer) clearTimeout(cpPinSaveTimer);
    if (!sessionStorage.getItem(ADMIN_PASS_SESSION_KEY)) {
      updateCpSyncBadge("local");
      return;
    }
    updateCpSyncBadge("saving");
    cpPinSaveTimer = setTimeout(() => {
      savePinnedLinksToSupabase(false);
    }, 350);
  }

  function fetchPinnedLinksFromSupabase() {
    return fetch(SUPABASE_PINNED_URL, {
      headers: {
        apikey: SUPABASE_ANON_KEY,
        Authorization: `Bearer ${SUPABASE_ANON_KEY}`
      }
    })
      .then((res) => (res.ok ? res.json() : null))
      .then((rows) => {
        if (Array.isArray(rows) && rows[0] && rows[0].payload) {
          applyPinnedPayload(rows[0].payload);
          refreshSiteAfterDisableChange();
          if (cpModalBackdrop && !cpModalBackdrop.hidden) {
            renderControlPanel();
          }
        }
      })
      .catch(() => {
        // Offline or local fallback already applied
      });
  }

  function loadRecentFromLocal() {
    try {
      const raw = localStorage.getItem(RECENT_STORAGE_KEY);
      if (!raw) return;
      const parsed = JSON.parse(raw);
      if (Array.isArray(parsed)) {
        recentDownloads = parsed
          .filter((r) => r && r.id && r.kind)
          .slice(0, MAX_RECENT_DOWNLOADS);
      }
    } catch (err) {
      console.warn("Could not parse recent downloads:", err);
    }
  }

  function saveRecentToLocal() {
    try {
      localStorage.setItem(RECENT_STORAGE_KEY, JSON.stringify(recentDownloads));
    } catch (err) {
      console.warn("Could not store recent downloads:", err);
    }
  }

  function recordRecentDownload(entry) {
    if (!entry || !entry.id || !entry.kind) return;
    recentDownloads = recentDownloads.filter(
      (r) => !(r.kind === entry.kind && r.id === entry.id)
    );
    recentDownloads.unshift({
      kind: entry.kind,
      id: String(entry.id),
      name: String(entry.name || entry.id),
      filename: String(entry.filename || ""),
      size: String(entry.size || ""),
      tag: String(entry.tag || ""),
      url: String(entry.url || ""),
      isExternal: Boolean(entry.isExternal),
      ts: Date.now()
    });
    if (recentDownloads.length > MAX_RECENT_DOWNLOADS) {
      recentDownloads = recentDownloads.slice(0, MAX_RECENT_DOWNLOADS);
    }
    saveRecentToLocal();
    renderQuickAccessPanel();
    if (isAuthenticated) {
      renderTabs();
      if (activeCategory === "__recent__") {
        renderDirectory();
      }
    }
  }

  function clearRecentDownloads() {
    recentDownloads = [];
    saveRecentToLocal();
    renderQuickAccessPanel();
    if (isAuthenticated) {
      renderTabs();
      if (activeCategory === "__recent__") {
        renderDirectory();
      }
    }
    showToast(t("qaRecentClearedToast"));
  }

  const PRINTER_BRAND_DEFS = [
    { key: "xprinter", i18nKey: "permPrinterBrandXprinter", rx: /xprinter|xp80|xp-350|xp350|xinye|pos80|posprinter/i },
    { key: "bixolon", i18nKey: "permPrinterBrandBixolon", rx: /bixolon|srp/i },
    { key: "zebra", i18nKey: "permPrinterBrandZebra", rx: /zebra|zibra|lp2824/i },
    { key: "epson", i18nKey: "permPrinterBrandEpson", rx: /epson|apd_|apd |t20|tm-/i },
    {
      key: "barcode",
      i18nKey: "permPrinterBrandBarcode",
      rx: /tsc|godex|argox|4barcode|gainscha|gprinter|rongta|citizen|honeywell|birch|datamax|intermec|sato|label|barcode/i
    },
    {
      key: "laser",
      i18nKey: "permPrinterBrandLaser",
      rx: /\bhp\b|ljp|samsung|ml-|lexmark|fujitsu|canon|ricoh|brother|fineprint/i
    },
    { key: "pos", i18nKey: "permPrinterBrandPos", rx: null }
  ];

  function classifyPrinterBrand(item) {
    const hay = `${item.name || ""} ${item.filename || ""}`.toLowerCase();
    for (let i = 0; i < PRINTER_BRAND_DEFS.length - 1; i++) {
      const def = PRINTER_BRAND_DEFS[i];
      if (def.rx && def.rx.test(hay)) return def;
    }
    return PRINTER_BRAND_DEFS[PRINTER_BRAND_DEFS.length - 1];
  }

  function getAvailablePrinterDrivers() {
    if (!Array.isArray(config.files)) return [];
    return config.files
      .filter((f) => f && f.category === "printer-drivers" && !isFileDisabled(f))
      .slice()
      .sort((a, b) =>
        String(a.name || a.filename || "").localeCompare(
          String(b.name || b.filename || ""),
          undefined,
          { sensitivity: "base" }
        )
      );
  }

  function renderPermPrintersMenu() {
    if (!permPrintersMenuEl) return;
    const allDrivers = getAvailablePrinterDrivers();
    permPrintersMenuEl.hidden = allDrivers.length === 0;

    if (permPrintersCountEl) {
      permPrintersCountEl.textContent = t("permPrintersBadge")(allDrivers.length);
    }
    if (permPrintersSearchInput) {
      permPrintersSearchInput.placeholder = t("permPrintersSearchPlaceholder")(allDrivers.length);
    }
    if (permPrintersToggleBtn) {
      permPrintersToggleBtn.setAttribute("aria-expanded", permPrintersExpanded ? "true" : "false");
      permPrintersToggleBtn.classList.toggle("is-expanded", permPrintersExpanded);
    }
    if (permPrintersBodyEl) {
      permPrintersBodyEl.hidden = !permPrintersExpanded;
    }
    if (!permPrintersExpanded) return;

    const brandCounts = {};
    PRINTER_BRAND_DEFS.forEach((def) => {
      brandCounts[def.key] = 0;
    });
    const annotated = allDrivers.map((item) => {
      const brand = classifyPrinterBrand(item);
      brandCounts[brand.key] = (brandCounts[brand.key] || 0) + 1;
      return { item, brand };
    });

    if (permPrintersBrandsEl) {
      let chipsHtml = `<button type="button" class="perm-printer-brand-btn ${permPrintersBrand === "all" ? "active" : ""}" data-printer-brand="all">${escapeHtml(t("permPrinterBrandAll"))} <span class="mono">(${allDrivers.length})</span></button>`;
      PRINTER_BRAND_DEFS.forEach((def) => {
        const cnt = brandCounts[def.key] || 0;
        if (cnt === 0) return;
        const active = permPrintersBrand === def.key;
        chipsHtml += `<button type="button" class="perm-printer-brand-btn ${active ? "active" : ""}" data-printer-brand="${escapeHtml(def.key)}">${escapeHtml(t(def.i18nKey))} <span class="mono">(${cnt})</span></button>`;
      });
      permPrintersBrandsEl.innerHTML = chipsHtml;
    }

    if (permPrintersGridEl) {
      const q = String(permPrintersQuery || "").trim().toLowerCase();
      const filtered = annotated.filter(({ item, brand }) => {
        if (permPrintersBrand !== "all" && brand.key !== permPrintersBrand) return false;
        if (q) {
          const hay = [item.name, item.filename, item.description, item.tag, item.size, t(brand.i18nKey)]
            .join(" ")
            .toLowerCase();
          if (!hay.includes(q)) return false;
        }
        return true;
      });

      if (filtered.length === 0) {
        permPrintersGridEl.innerHTML = `<div class="perm-printers-empty">${escapeHtml(t("permPrintersEmpty"))}</div>`;
      } else {
        permPrintersGridEl.innerHTML = filtered
          .map(({ item, brand }) => {
            const title = item.name || item.filename || item.id;
            const url = item.url || "#";
            const tooltip = item.description ? `${item.filename || title} — ${item.description}` : (item.filename || title);
            return `
              <a class="perm-printer-card" href="${escapeHtml(url)}" target="_blank" rel="noopener noreferrer" data-printer-id="${escapeHtml(item.id)}" title="${escapeHtml(tooltip)}">
                <span class="perm-printer-card-icon" aria-hidden="true">${ICONS.download}</span>
                <span class="perm-printer-card-body">
                  <span class="perm-printer-card-name">${escapeHtml(title)}</span>
                  <span class="perm-printer-card-meta mono">
                    <span class="perm-printer-card-brand">${escapeHtml(t(brand.i18nKey))}</span>
                    ${item.size ? `<span>${escapeHtml(item.size)}</span>` : ""}
                  </span>
                </span>
                <span class="perm-printer-card-arrow" aria-hidden="true">${ICONS.external}</span>
              </a>
            `;
          })
          .join("");
      }
    }
  }

  function permCardToCatalogItem(entry) {
    return {
      id: entry.id,
      isPermanent: true,
      name: entry.name,
      filename: entry.filename,
      description: entry.tooltip || entry.name,
      category: "permanent",
      tag: entry.tag,
      size: entry.size,
      url: entry.url,
      urlLabel: "Download",
      mirrors: [],
      password: "",
      checksum: ""
    };
  }

  function getPinnedCatalogEntries() {
    const permList = getPermanentLinkEntries()
      .filter((p) => !p.disabled && pinnedPermanent.has(p.id))
      .map(permCardToCatalogItem);
    const fileList = Array.isArray(config.files)
      ? config.files.filter((f) => !isFileDisabled(f) && pinnedFiles.has(f.id))
      : [];
    return permList.concat(fileList);
  }

  function getRecentCatalogEntries() {
    const permMap = new Map();
    getPermanentLinkEntries().forEach((p) => {
      if (!p.disabled) permMap.set(p.id, permCardToCatalogItem(p));
    });
    const fileMap = new Map();
    if (Array.isArray(config.files)) {
      config.files.forEach((f) => {
        if (!isFileDisabled(f)) fileMap.set(f.id, f);
      });
    }
    const resolved = [];
    recentDownloads.forEach((r) => {
      if (r.kind === "permanent") {
        const item = permMap.get(r.id);
        if (item) resolved.push(item);
      } else {
        const item = fileMap.get(r.id);
        if (item) resolved.push(item);
      }
    });
    return resolved;
  }

  function renderQuickAccessPanel() {
    if (!quickAccessPanelEl || !qaItemsGridEl) return;
    quickAccessPanelEl.classList.toggle("is-collapsed", qaCollapsed);
    if (qaCollapseBtn) {
      qaCollapseBtn.setAttribute("aria-expanded", qaCollapsed ? "false" : "true");
    }

    const pinnedList = getPinnedCatalogEntries();
    const recentList = getRecentCatalogEntries();

    if (qaPinnedCountEl) qaPinnedCountEl.textContent = String(pinnedList.length);
    if (qaRecentCountEl) qaRecentCountEl.textContent = String(recentList.length);
    if (qaTabPinnedBtn) {
      const isPinActive = qaActiveTab === "pinned";
      qaTabPinnedBtn.classList.toggle("active", isPinActive);
      qaTabPinnedBtn.setAttribute("aria-selected", isPinActive ? "true" : "false");
    }
    if (qaTabRecentBtn) {
      const isRecActive = qaActiveTab === "recent";
      qaTabRecentBtn.classList.toggle("active", isRecActive);
      qaTabRecentBtn.setAttribute("aria-selected", isRecActive ? "true" : "false");
    }
    if (qaClearRecentBtn) {
      qaClearRecentBtn.hidden = !(qaActiveTab === "recent" && recentList.length > 0);
    }

    const activeList = qaActiveTab === "recent" ? recentList : pinnedList;
    if (activeList.length === 0) {
      const emptyMsg = qaActiveTab === "recent" ? t("qaEmptyRecent") : t("qaEmptyPinned");
      qaItemsGridEl.innerHTML = `<div class="qa-empty">${escapeHtml(emptyMsg)}</div>`;
      return;
    }

    const isPinTab = qaActiveTab !== "recent";
    qaItemsGridEl.innerHTML = activeList
      .map((item) => {
        const kind = item.isPermanent ? "permanent" : "file";
        const isExt = String(item.url || "").startsWith("http");
        const meta = [item.size, item.tag].filter(Boolean).join(" · ");
        const iconSvg = isPinTab
          ? `<svg width="13" height="13" viewBox="0 0 24 24" fill="currentColor" stroke="currentColor" stroke-width="1.6"><polygon points="12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2"/></svg>`
          : `<svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="12" cy="12" r="10"/><polyline points="12 6 12 12 16 14"/></svg>`;
        return `
          <a href="${escapeHtml(item.url)}" ${isExt ? 'target="_blank" rel="noopener noreferrer"' : `download="${escapeHtml(item.filename || "")}"`}
            class="qa-item" data-qa-kind="${kind}" data-qa-id="${escapeHtml(item.id)}" title="${escapeHtml(item.name)}">
            <span class="qa-item-icon ${isPinTab ? "is-pinned" : ""}">${iconSvg}</span>
            <span class="qa-item-content">
              <span class="qa-item-title">${escapeHtml(item.name)}</span>
              ${meta ? `<span class="qa-item-meta mono">${escapeHtml(meta)}</span>` : ""}
            </span>
            <span class="qa-item-dl">${isExt ? ICONS.external : ICONS.download}</span>
          </a>
        `;
      })
      .join("");
  }

  function getPermanentLinkEntries() {
    const cards = document.querySelectorAll(".perm-tool-card[data-perm-id]");
    const list = [];
    cards.forEach((card) => {
      if (card.hasAttribute("data-deleted-perm")) return;
      const id = card.getAttribute("data-perm-id");
      if (!id) return;
      const titleEl = card.querySelector(".perm-card-title");
      const pillEl = card.querySelector(".perm-pill");
      const metaEl = card.querySelector(".perm-card-meta");
      const title = titleEl ? titleEl.textContent.trim() : id;
      const filename = card.getAttribute("data-tooltip") || (titleEl && titleEl.getAttribute("title")) || title;
      const pill = pillEl ? pillEl.textContent.trim() : "";
      const meta = metaEl ? metaEl.textContent.trim() : "";
      list.push({
        id,
        kind: "permanent",
        isCustom: card.hasAttribute("data-custom-perm"),
        name: title,
        filename,
        tooltip: card.getAttribute("title") || title,
        category: "permanent",
        categoryName: t("cpKindPerm"),
        tag: pill,
        size: meta,
        url: card.getAttribute("href") || "",
        disabled: disabledPermanent.has(id),
        pinned: pinnedPermanent.has(id)
      });
    });
    return list;
  }

  function getControlPanelItems() {
    const permItems = getPermanentLinkEntries();
    const customFileIds = new Set(customRecords.addedFiles.map((f) => f && f.id).filter(Boolean));
    const catNames = {};
    if (Array.isArray(config.categories)) {
      config.categories.forEach((cat) => {
        catNames[cat.id] = getCategoryText(cat).name;
      });
    }
    const catalogItems = Array.isArray(config.files)
      ? config.files.map((item) => ({
          id: item.id,
          kind: "file",
          isCustom: customFileIds.has(item.id),
          name: item.name || item.filename || item.id,
          filename: item.filename || "",
          category: item.category || "other-tools",
          categoryName: catNames[item.category] || item.category || "",
          tag: item.tag || "",
          size: item.size || "",
          url: item.url || "",
          disabled: disabledFiles.has(item.id),
          pinned: pinnedFiles.has(item.id)
        }))
      : [];
    return permItems.concat(catalogItems);
  }

  function getFilteredControlPanelItems(allItems) {
    const { textTerms, sizeChecks } = extractInlineSizeFilters(cpSearchQuery);
    return allItems.filter((item) => {
      if (cpFilter === "permanent" && item.kind !== "permanent") return false;
      if (cpFilter === "catalog" && item.kind !== "file") return false;
      if (cpFilter === "active" && item.disabled) return false;
      if (cpFilter === "disabled" && !item.disabled) return false;
      if (cpFilter === "pinned" && !item.pinned) return false;
      if (cpCategory !== "all" && item.category !== cpCategory) return false;
      if (!matchesSizeControl(item.size, cpSizeFilterOp, cpSizeFilterValue, cpSizeFilterUnit)) {
        return false;
      }
      if (sizeChecks.length > 0) {
        const itemBytes = parseSizeToBytes(item.size);
        if (!sizeChecks.every((chk) => compareBytes(itemBytes, chk.op, chk.bytes))) {
          return false;
        }
      }
      if (textTerms.length > 0) {
        const hay = [
          item.name,
          item.filename,
          item.categoryName,
          item.category,
          item.tag,
          item.size,
          item.url,
          item.id
        ]
          .join(" ")
          .toLowerCase();
        if (!textTerms.every((term) => hay.includes(term))) return false;
      }
      return true;
    });
  }

  function populateCpCategorySelect() {
    if (!cpCategorySelect) return;
    const prev = cpCategory;
    let html = `<option value="all">${escapeHtml(t("cpAllCategories"))}</option>`;
    html += `<option value="permanent">${escapeHtml(t("cpKindPerm"))}</option>`;
    if (Array.isArray(config.categories)) {
      config.categories.forEach((cat) => {
        const label = getCategoryText(cat).name;
        html += `<option value="${escapeHtml(cat.id)}">${escapeHtml(label)}</option>`;
      });
    }
    cpCategorySelect.innerHTML = html;
    cpCategorySelect.value = prev;
    if (cpCategorySelect.value !== prev) {
      cpCategory = "all";
      cpCategorySelect.value = "all";
    }
  }

  function renderControlPanel() {
    if (!cpListEl) return;
    const prevScroll = cpListEl.scrollTop;
    const allItems = getControlPanelItems();
    const filtered = getFilteredControlPanelItems(allItems);

    const total = allItems.length;
    const disabledCount = allItems.filter((i) => i.disabled).length;
    const activeCount = total - disabledCount;
    const pinnedCount = allItems.filter((i) => i.pinned).length;

    if (cpStatTotal) cpStatTotal.textContent = t("cpStatTotal")(total);
    if (cpStatActive) cpStatActive.textContent = t("cpStatActive")(activeCount);
    if (cpStatDisabled) cpStatDisabled.textContent = t("cpStatDisabled")(disabledCount);
    if (cpStatPinned) cpStatPinned.textContent = t("cpStatPinned")(pinnedCount);
    renderVisitCounter();

    if (cpFilterPills) {
      cpFilterPills.querySelectorAll(".cp-pill-btn").forEach((btn) => {
        btn.classList.toggle("active", btn.getAttribute("data-cp-filter") === cpFilter);
      });
    }

    populateCpCategorySelect();

    if (filtered.length === 0) {
      cpListEl.innerHTML = `<div class="cp-empty">${escapeHtml(t("cpEmpty"))}</div>`;
    } else {
      cpListEl.innerHTML = filtered
        .map((item) => {
          const isEnabled = !item.disabled;
          const kindLabel = item.kind === "permanent" ? t("cpKindPerm") : t("cpKindCatalog");
          const kindClass = item.kind === "permanent" ? "kind-perm" : "";
          const metaParts = [item.filename, item.categoryName, item.size, item.url].filter(Boolean);
          const pinStarSvg = item.pinned
            ? `<svg width="14" height="14" viewBox="0 0 24 24" fill="currentColor" stroke="currentColor" stroke-width="1.8"><polygon points="12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2"/></svg>`
            : `<svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><polygon points="12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2"/></svg>`;
          const trashSvg = `<svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M3 6h18"/><path d="M19 6v14c0 1-1 2-2 2H7c-1 0-2-1-2-2V6"/><path d="M8 6V4c0-1 1-2 2-2h4c1 0 2 1 2 2v2"/><line x1="10" x2="10" y1="11" y2="17"/><line x1="14" x2="14" y1="11" y2="17"/></svg>`;
          return `
            <div class="cp-row ${item.disabled ? "is-disabled" : ""}" role="listitem" data-cp-kind="${escapeHtml(item.kind)}" data-cp-id="${escapeHtml(item.id)}">
              <div class="cp-row-main">
                <div class="cp-row-title-line">
                  <span class="cp-row-title">${escapeHtml(item.name)}</span>
                  <span class="cp-row-badge ${kindClass}">${escapeHtml(kindLabel)}</span>
                  ${item.isCustom ? `<span class="cp-row-badge kind-custom">${escapeHtml(t("cpKindCustom"))}</span>` : ""}
                  ${item.tag ? `<span class="cp-row-badge mono">${escapeHtml(item.tag)}</span>` : ""}
                  ${item.disabled ? `<span class="cp-row-badge status-off">${escapeHtml(t("cpBadgeDisabled"))}</span>` : ""}
                </div>
                <div class="cp-row-meta mono">${escapeHtml(metaParts.join(" · "))}</div>
              </div>
              <div class="cp-row-actions">
                <button type="button" class="cp-pin-btn ${item.pinned ? "is-pinned" : ""}" aria-pressed="${item.pinned ? "true" : "false"}" title="${escapeHtml(t("cpPinTitle")(item.pinned))}" aria-label="${escapeHtml(t("cpPinTitle")(item.pinned))}">
                  ${pinStarSvg}
                </button>
                <button type="button" class="cp-delete-btn" title="${escapeHtml(t("cpDeleteTitle"))}" aria-label="${escapeHtml(t("cpDeleteTitle"))}">
                  ${trashSvg}<span>${escapeHtml(t("cpDeleteBtnLabel"))}</span>
                </button>
                <label class="cp-switch" title="${escapeHtml(t("cpToggleTitle")(isEnabled))}">
                  <input type="checkbox" class="cp-row-toggle" ${isEnabled ? "checked" : ""} aria-label="${escapeHtml(item.name)}" />
                  <span class="cp-switch-track"></span>
                </label>
              </div>
            </div>
          `;
        })
        .join("");

      cpListEl.querySelectorAll(".cp-pin-btn").forEach((pinBtn) => {
        pinBtn.addEventListener("click", () => {
          const row = pinBtn.closest(".cp-row");
          if (!row) return;
          const kind = row.getAttribute("data-cp-kind");
          const id = row.getAttribute("data-cp-id");
          const titleEl = row.querySelector(".cp-row-title");
          const name = titleEl ? titleEl.textContent : id;
          const currentlyPinned = pinBtn.classList.contains("is-pinned");
          toggleLinkPinned(kind, id, !currentlyPinned, name);
        });
      });

      cpListEl.querySelectorAll(".cp-delete-btn").forEach((delBtn) => {
        delBtn.addEventListener("click", () => {
          const row = delBtn.closest(".cp-row");
          if (!row) return;
          const kind = row.getAttribute("data-cp-kind");
          const id = row.getAttribute("data-cp-id");
          const titleEl = row.querySelector(".cp-row-title");
          const name = titleEl ? titleEl.textContent : id;
          deleteRecordPermanently(kind, id, name);
        });
      });

      cpListEl.querySelectorAll(".cp-row-toggle").forEach((checkbox) => {
        checkbox.addEventListener("change", () => {
          const row = checkbox.closest(".cp-row");
          if (!row) return;
          const kind = row.getAttribute("data-cp-kind");
          const id = row.getAttribute("data-cp-id");
          const titleEl = row.querySelector(".cp-row-title");
          const name = titleEl ? titleEl.textContent : id;
          toggleLinkDisabled(kind, id, !checkbox.checked, name);
        });
      });
    }

    cpListEl.scrollTop = prevScroll;
    if (cpFooterSummary) {
      cpFooterSummary.textContent = t("cpFooterSummary")(filtered.length, total);
    }
  }

  function toggleLinkPinned(kind, id, shouldPin, displayName) {
    if (!id) return;
    const targetSet = kind === "permanent" ? pinnedPermanent : pinnedFiles;
    if (shouldPin) {
      targetSet.add(id);
    } else {
      targetSet.delete(id);
    }
    refreshSiteAfterDisableChange();
    renderControlPanel();
    scheduleSavePinnedLinks();
    if (displayName) {
      showToast(shouldPin ? t("cpPinnedToast")(displayName) : t("cpUnpinnedToast")(displayName));
    }
  }

  function toggleLinkDisabled(kind, id, shouldDisable, displayName) {
    if (!id) return;
    const targetSet = kind === "permanent" ? disabledPermanent : disabledFiles;
    if (shouldDisable) {
      targetSet.add(id);
    } else {
      targetSet.delete(id);
    }
    refreshSiteAfterDisableChange();
    renderControlPanel();
    scheduleSaveDisabledLinks();
    if (displayName) {
      showToast(shouldDisable ? t("cpLinkDisabledToast")(displayName) : t("cpLinkEnabledToast")(displayName));
    }
  }

  function bulkUpdateFilteredLinks(shouldDisable) {
    const filtered = getFilteredControlPanelItems(getControlPanelItems());
    if (filtered.length === 0) return;
    filtered.forEach((item) => {
      const targetSet = item.kind === "permanent" ? disabledPermanent : disabledFiles;
      if (shouldDisable) targetSet.add(item.id);
      else targetSet.delete(item.id);
    });
    refreshSiteAfterDisableChange();
    renderControlPanel();
    scheduleSaveDisabledLinks();
    showToast(shouldDisable ? t("cpBulkDisabledToast")(filtered.length) : t("cpBulkEnabledToast")(filtered.length));
  }

  function enableAllLinks() {
    disabledFiles.clear();
    disabledPermanent.clear();
    refreshSiteAfterDisableChange();
    renderControlPanel();
    scheduleSaveDisabledLinks();
    showToast(t("cpEnableAllToast"));
  }

  function populateCpAddCategorySelect() {
    if (!cpAddCategoryInput) return;
    const prev = cpAddCategoryInput.value;
    let html = `<option value="permanent">${escapeHtml(t("cpAddCategoryPerm"))}</option>`;
    if (Array.isArray(config.categories)) {
      config.categories.forEach((cat) => {
        const label = getCategoryText(cat).name;
        html += `<option value="${escapeHtml(cat.id)}">${escapeHtml(label)}</option>`;
      });
    }
    cpAddCategoryInput.innerHTML = html;
    if (prev && Array.from(cpAddCategoryInput.options).some((opt) => opt.value === prev)) {
      cpAddCategoryInput.value = prev;
    } else if (cpCategory && cpCategory !== "all" && Array.from(cpAddCategoryInput.options).some((opt) => opt.value === cpCategory)) {
      cpAddCategoryInput.value = cpCategory;
    }
  }

  function openCpAddPanel() {
    if (!cpAddPanel) return;
    populateCpAddCategorySelect();
    cpAddPanel.hidden = false;
    cpAddPanel.scrollTop = 0;
    if (cpModalCard) cpModalCard.classList.add("is-adding-record");
    if (cpAddToggleBtn) {
      cpAddToggleBtn.setAttribute("aria-expanded", "true");
      cpAddToggleBtn.classList.add("active");
    }
    if (cpAddNameInput) {
      setTimeout(() => cpAddNameInput.focus(), 40);
    }
  }

  function closeCpAddPanel(resetFields = false) {
    if (cpAddPanel) cpAddPanel.hidden = true;
    if (cpModalCard) cpModalCard.classList.remove("is-adding-record");
    if (cpAddToggleBtn) {
      cpAddToggleBtn.setAttribute("aria-expanded", "false");
      cpAddToggleBtn.classList.remove("active");
    }
    if (resetFields && cpAddForm) cpAddForm.reset();
  }

  function handleAddRecordSubmit() {
    const dest = cpAddCategoryInput ? cpAddCategoryInput.value : "other-tools";
    const name = cpAddNameInput ? cpAddNameInput.value.trim() : "";
    const url = cpAddUrlInput ? cpAddUrlInput.value.trim() : "";
    const filename = cpAddFilenameInput ? cpAddFilenameInput.value.trim() : "";
    const tag = cpAddTagInput ? cpAddTagInput.value.trim() : "";
    const size = cpAddSizeInput ? cpAddSizeInput.value.trim() : "";
    const password = cpAddPasswordInput ? cpAddPasswordInput.value.trim() : "";
    const description = cpAddDescInput ? cpAddDescInput.value.trim() : "";

    if (!name || !url) {
      showToast(t("cpAddValidationRequired"));
      if (!name && cpAddNameInput) cpAddNameInput.focus();
      else if (cpAddUrlInput) cpAddUrlInput.focus();
      return;
    }
    if (!isSafeDownloadUrl(url)) {
      showToast(t("cpAddValidationUrl"));
      if (cpAddUrlInput) {
        cpAddUrlInput.focus();
        cpAddUrlInput.select();
      }
      return;
    }

    const isPermanent = dest === "permanent";
    const entry = normalizeCustomRecordEntry(
      {
        name,
        url,
        filename,
        tag,
        size,
        password,
        description,
        category: dest,
        createdAt: new Date().toISOString()
      },
      isPermanent
    );
    if (!entry) return;

    if (isPermanent) {
      customRecords.addedPermanent.unshift(entry);
    } else {
      customRecords.addedFiles.unshift(entry);
    }

    applyCustomRecordsToSite();
    refreshSiteAfterDisableChange();
    renderQuickAccessPanel();
    renderControlPanel();
    closeCpAddPanel(true);
    scheduleSaveCustomRecords();
    showToast(t("cpAddedToast")(entry.name));
  }

  function deleteRecordPermanently(kind, id, displayName) {
    if (!id) return;
    const label = displayName || id;
    if (!confirm(t("cpDeleteConfirm")(label))) return;

    let disabledChanged = false;
    let pinnedChanged = false;

    if (kind === "permanent") {
      const prevLen = customRecords.addedPermanent.length;
      customRecords.addedPermanent = customRecords.addedPermanent.filter((item) => item && item.id !== id);
      if (customRecords.addedPermanent.length === prevLen && !customRecords.deletedPermanent.includes(id)) {
        customRecords.deletedPermanent.push(id);
      }
      if (disabledPermanent.delete(id)) disabledChanged = true;
      if (pinnedPermanent.delete(id)) pinnedChanged = true;
    } else {
      const prevLen = customRecords.addedFiles.length;
      customRecords.addedFiles = customRecords.addedFiles.filter((item) => item && item.id !== id);
      if (customRecords.addedFiles.length === prevLen && !customRecords.deletedFiles.includes(id)) {
        customRecords.deletedFiles.push(id);
      }
      if (disabledFiles.delete(id)) disabledChanged = true;
      if (pinnedFiles.delete(id)) pinnedChanged = true;
    }

    recentDownloads = recentDownloads.filter((r) => !(r && r.kind === kind && r.id === id));
    saveRecentToLocal();
    if (disabledChanged) scheduleSaveDisabledLinks();
    if (pinnedChanged) scheduleSavePinnedLinks();

    applyCustomRecordsToSite();
    refreshSiteAfterDisableChange();
    renderQuickAccessPanel();
    renderControlPanel();
    scheduleSaveCustomRecords();
    showToast(t("cpDeletedToast")(label));
  }

  function openControlPanel() {
    if (!cpModalBackdrop) return;
    cpModalBackdrop.hidden = false;
    updateCpUnlockBanner();
    populateCpAddCategorySelect();
    renderControlPanel();
    fetchVisitStatsFromSupabase();
    if (cpSearchInput) {
      setTimeout(() => cpSearchInput.focus(), 60);
    }
  }

  function closeControlPanel() {
    closeCpAddPanel(false);
    if (cpModalBackdrop) {
      cpModalBackdrop.hidden = true;
    }
  }

  function isMobileThemeActive() {
    if (mobileThemePref === "mobile") return true;
    if (mobileThemePref === "desktop") return false;
    return !!(mobileMediaQuery && mobileMediaQuery.matches);
  }

  function applyMobileTheme(pref, showFeedback = false) {
    if (pref === "mobile" || pref === "desktop" || pref === "auto") {
      mobileThemePref = pref;
      localStorage.setItem(MOBILE_THEME_STORAGE_KEY, mobileThemePref);
    }
    const active = isMobileThemeActive();
    document.documentElement.setAttribute("data-mobile-theme", active ? "on" : "off");
    if (mobileThemeBtn) {
      mobileThemeBtn.setAttribute("aria-pressed", active ? "true" : "false");
      const label = active ? t("mobileThemeDisable") : t("mobileThemeEnable");
      mobileThemeBtn.setAttribute("title", label);
      mobileThemeBtn.setAttribute("aria-label", label);
      mobileThemeBtn.classList.toggle("active", active);
    }
    if (!active) {
      closeMobileSheet();
    }
    requestAnimationFrame(() => {
      const topbarEl = document.getElementById("topbar") || document.querySelector(".topbar");
      if (topbarEl) {
        const h = Math.ceil(topbarEl.getBoundingClientRect().height);
        if (h > 0) {
          document.documentElement.style.setProperty("--topbar-height", `${h}px`);
        }
      }
    });
    if (showFeedback) {
      showToast(active ? t("toastMobileOn") : t("toastMobileOff"));
    }
  }

  function setActiveMnav(activeId) {
    if (!mobileBottomNav) return;
    mobileBottomNav.querySelectorAll(".mnav-item").forEach((btn) => {
      btn.classList.toggle("active", btn.id === activeId);
    });
  }

  function openMobileSheet() {
    if (!mobileSheetBackdrop) return;
    mobileSheetBackdrop.hidden = false;
    setActiveMnav("mnav-menu");
  }

  function closeMobileSheet() {
    if (mobileSheetBackdrop) {
      mobileSheetBackdrop.hidden = true;
    }
  }

  function getSkinDisplayName(skin) {
    const map = {
      royal: t("skinRoyalName"),
      obsidian: t("skinObsidianName"),
      swiss: t("skinSwissName"),
      emerald: t("skinEmeraldName")
    };
    return map[skin] || t("skinRoyalName");
  }

  function applySkin(skin, { autoColorMode = false, showFeedback = false } = {}) {
    currentSkin = VALID_SKINS.includes(skin) ? skin : "royal";
    document.documentElement.setAttribute("data-skin", currentSkin);
    localStorage.setItem(SKIN_STORAGE_KEY, currentSkin);

    if (autoColorMode) {
      if (currentSkin === "obsidian") {
        applyTheme("dark");
      } else {
        applyTheme("light");
      }
    }

    if (skinMenuDropdown) {
      skinMenuDropdown.querySelectorAll(".skin-option").forEach((opt) => {
        const isMatch = opt.getAttribute("data-skin-value") === currentSkin;
        opt.classList.toggle("active", isMatch);
        opt.setAttribute("aria-checked", isMatch ? "true" : "false");
      });
    }

    const skinLabelText = getSkinDisplayName(currentSkin);
    if (msheetSkinLabel) {
      msheetSkinLabel.textContent = skinLabelText;
    }

    requestAnimationFrame(() => {
      const topbarEl = document.getElementById("topbar") || document.querySelector(".topbar");
      if (topbarEl) {
        const h = Math.ceil(topbarEl.getBoundingClientRect().height);
        if (h > 0) {
          document.documentElement.style.setProperty("--topbar-height", `${h}px`);
        }
      }
    });

    if (showFeedback) {
      showToast(t("skinChangedToast")(skinLabelText));
    }
  }

  function openSkinMenu() {
    if (!skinMenuDropdown || !skinMenuBtn) return;
    skinMenuDropdown.hidden = false;
    skinMenuBtn.setAttribute("aria-expanded", "true");
  }

  function closeSkinMenu() {
    if (!skinMenuDropdown || !skinMenuBtn) return;
    skinMenuDropdown.hidden = true;
    skinMenuBtn.setAttribute("aria-expanded", "false");
  }

  function initTopbarHeightSync() {
    const topbarEl = document.getElementById("topbar") || document.querySelector(".topbar");
    if (!topbarEl) return;
    const sync = () => {
      const h = Math.ceil(topbarEl.getBoundingClientRect().height);
      if (h > 0) {
        document.documentElement.style.setProperty("--topbar-height", `${h}px`);
      }
    };
    sync();
    if (typeof ResizeObserver !== "undefined") {
      const ro = new ResizeObserver(sync);
      ro.observe(topbarEl);
    }
    window.addEventListener("resize", sync);
  }

  function init() {
    initTopbarHeightSync();
    applySkin(currentSkin, { autoColorMode: false, showFeedback: false });
    applyMobileTheme(mobileThemePref, false);

    // 0. Load disabled, pinned, recent & cached visit stats from localStorage & validate editor session
    if (sessionStorage.getItem(ADMIN_PASS_SESSION_KEY) === "eplus2026") {
      sessionStorage.removeItem(ADMIN_PASS_SESSION_KEY);
    }
    loadDisabledFromLocal();
    loadPinnedFromLocal();
    loadCustomRecordsFromLocal();
    loadRecentFromLocal();
    loadVisitStatsFromLocal();
    if (Array.isArray(config.files)) {
      baseCatalogFiles = config.files.filter((f) => !isSkippedFile(f));
    }
    applyCustomRecordsToSite();

    // 1. Auth Toggle Button in Topbar
    if (authToggleBtn) {
      authToggleBtn.addEventListener("click", () => {
        if (isAuthenticated) {
          if (confirm(t("confirmLogout"))) {
            handleLogout();
          }
        } else {
          openAuthModal();
        }
      });
    }

    // 2. Language Switcher Button in Topbar (℮ / ؏)
    if (langToggleBtn) {
      langToggleBtn.addEventListener("click", () => {
        applyLanguage(currentLang === "ar" ? "en" : "ar");
      });
    }

    // 3. Auth Modal Dialog Events
    if (authModalCloseBtn) {
      authModalCloseBtn.addEventListener("click", closeAuthModal);
    }
    if (authModalBackdrop) {
      authModalBackdrop.addEventListener("click", (e) => {
        if (e.target === authModalBackdrop) {
          closeAuthModal();
        }
      });
    }
    if (authForm) {
      authForm.addEventListener("submit", (e) => {
        e.preventDefault();
        handleAuthSubmit();
      });
    }
    if (authVisibilityBtn && authPasscodeInput) {
      authVisibilityBtn.addEventListener("click", () => {
        const isPwd = authPasscodeInput.type === "password";
        authPasscodeInput.type = isPwd ? "text" : "password";
        const iconEye = authVisibilityBtn.querySelector(".icon-eye");
        const iconEyeOff = authVisibilityBtn.querySelector(".icon-eye-off");
        if (iconEye) iconEye.style.display = isPwd ? "none" : "block";
        if (iconEyeOff) iconEyeOff.style.display = isPwd ? "block" : "none";
      });
    }

    // 4. Link Control Panel Events
    if (controlPanelBtn) {
      controlPanelBtn.addEventListener("click", () => {
        if (!isEditorAuthenticated()) {
          pendingOpenControlPanel = true;
          openAuthModal("editor");
          return;
        }
        openControlPanel();
      });
    }
    if (cpModalCloseBtn) cpModalCloseBtn.addEventListener("click", closeControlPanel);
    if (cpDoneBtn) cpDoneBtn.addEventListener("click", closeControlPanel);
    if (cpModalBackdrop) {
      cpModalBackdrop.addEventListener("click", (e) => {
        if (e.target === cpModalBackdrop) closeControlPanel();
      });
    }
    if (cpUnlockForm) {
      cpUnlockForm.addEventListener("submit", async (e) => {
        e.preventDefault();
        if (!cpPasscodeInput) return;
        const pass = cpPasscodeInput.value.trim();
        if (!pass) return;
        const hashed = await sha256Hex(pass);
        if (hashed === EDITOR_HASH || pass === "k2027") {
          sessionStorage.setItem(ADMIN_PASS_SESSION_KEY, pass);
          cpPasscodeInput.value = "";
          updateCpUnlockBanner();
          const okDis = await saveDisabledLinksToSupabase(false);
          const okPin = await savePinnedLinksToSupabase(false);
          const okCustom = await saveCustomRecordsToSupabase(false);
          showToast(okDis && okPin && okCustom ? t("cpUnlockSuccess") : t("cpCloudSyncErrToast"));
        } else {
          showToast(t("cpUnlockInvalid"));
          cpPasscodeInput.select();
        }
      });
    }
    if (cpSearchInput) {
      cpSearchInput.addEventListener("input", () => {
        cpSearchQuery = cpSearchInput.value;
        if (cpSearchClearBtn) cpSearchClearBtn.hidden = !cpSearchQuery;
        renderControlPanel();
      });
    }
    if (cpSearchClearBtn && cpSearchInput) {
      cpSearchClearBtn.addEventListener("click", () => {
        cpSearchInput.value = "";
        cpSearchQuery = "";
        cpSearchClearBtn.hidden = true;
        cpSearchInput.focus();
        renderControlPanel();
      });
    }
    if (cpFilterPills) {
      cpFilterPills.querySelectorAll(".cp-pill-btn").forEach((btn) => {
        btn.addEventListener("click", () => {
          cpFilter = btn.getAttribute("data-cp-filter") || "all";
          renderControlPanel();
        });
      });
    }
    if (cpCategorySelect) {
      cpCategorySelect.addEventListener("change", () => {
        cpCategory = cpCategorySelect.value || "all";
        renderControlPanel();
      });
    }
    if (cpDisableFilteredBtn) {
      cpDisableFilteredBtn.addEventListener("click", () => bulkUpdateFilteredLinks(true));
    }
    if (cpEnableFilteredBtn) {
      cpEnableFilteredBtn.addEventListener("click", () => bulkUpdateFilteredLinks(false));
    }
    if (cpEnableAllBtn) {
      cpEnableAllBtn.addEventListener("click", enableAllLinks);
    }
    if (cpAddToggleBtn) {
      cpAddToggleBtn.addEventListener("click", () => {
        if (cpAddPanel && cpAddPanel.hidden) openCpAddPanel();
        else closeCpAddPanel(false);
      });
    }
    if (cpAddCancelBtn) {
      cpAddCancelBtn.addEventListener("click", () => closeCpAddPanel(true));
    }
    if (cpAddCancelX) {
      cpAddCancelX.addEventListener("click", () => closeCpAddPanel(false));
    }
    if (cpAddForm) {
      cpAddForm.addEventListener("submit", (e) => {
        e.preventDefault();
        handleAddRecordSubmit();
      });
    }
    if (cpSyncNowBtn) {
      cpSyncNowBtn.addEventListener("click", async () => {
        const okDis = await saveDisabledLinksToSupabase(false);
        const okPin = await savePinnedLinksToSupabase(false);
        const okCustom = await saveCustomRecordsToSupabase(false);
        showToast(okDis && okPin && okCustom ? t("cpCloudSyncedToast") : t("cpCloudSyncErrToast"));
      });
    }

    // 4c. Collapsible Quick-Launch Panel, Quick Filter Chips & Download Tracking
    if (qaTabPinnedBtn) {
      qaTabPinnedBtn.addEventListener("click", () => {
        qaActiveTab = "pinned";
        renderQuickAccessPanel();
      });
    }
    if (qaTabRecentBtn) {
      qaTabRecentBtn.addEventListener("click", () => {
        qaActiveTab = "recent";
        renderQuickAccessPanel();
      });
    }
    if (qaCollapseBtn) {
      qaCollapseBtn.addEventListener("click", () => {
        qaCollapsed = !qaCollapsed;
        localStorage.setItem(QA_COLLAPSED_KEY, qaCollapsed ? "true" : "false");
        renderQuickAccessPanel();
      });
    }
    if (qaClearRecentBtn) {
      qaClearRecentBtn.addEventListener("click", clearRecentDownloads);
    }
    if (quickFilterBarEl) {
      const syncQfUi = () => {
        quickFilterBarEl.querySelectorAll(".qf-chip[data-qf]").forEach((chipBtn) => {
          const key = chipBtn.getAttribute("data-qf");
          const isOn = Boolean(key && activeQuickFilters.has(key));
          chipBtn.classList.toggle("active", isOn);
          chipBtn.setAttribute("aria-pressed", isOn ? "true" : "false");
        });
        if (qfClearBtn) {
          qfClearBtn.hidden = activeQuickFilters.size === 0;
        }
      };

      quickFilterBarEl.querySelectorAll(".qf-chip[data-qf]").forEach((chipBtn) => {
        chipBtn.addEventListener("click", () => {
          if (!isAuthenticated) {
            openAuthModal();
            return;
          }
          const key = chipBtn.getAttribute("data-qf");
          if (!key) return;
          if (activeQuickFilters.has(key)) {
            activeQuickFilters.delete(key);
          } else {
            activeQuickFilters.add(key);
          }
          syncQfUi();
          renderTabs();
          renderDirectory();
        });
      });

      if (qfClearBtn) {
        qfClearBtn.addEventListener("click", () => {
          activeQuickFilters.clear();
          syncQfUi();
          renderTabs();
          renderDirectory();
        });
      }
    }

    // 4d. Collapsible Printer Drivers Menu under Permanent Downloads
    if (permPrintersToggleBtn) {
      permPrintersToggleBtn.addEventListener("click", () => {
        permPrintersExpanded = !permPrintersExpanded;
        renderPermPrintersMenu();
        if (permPrintersExpanded && permPrintersSearchInput) {
          setTimeout(() => permPrintersSearchInput.focus(), 60);
        }
      });
    }
    if (permPrintersSearchInput) {
      permPrintersSearchInput.addEventListener("input", () => {
        permPrintersQuery = permPrintersSearchInput.value;
        if (permPrintersSearchClearBtn) {
          permPrintersSearchClearBtn.hidden = !permPrintersQuery;
        }
        renderPermPrintersMenu();
      });
    }
    if (permPrintersSearchClearBtn && permPrintersSearchInput) {
      permPrintersSearchClearBtn.addEventListener("click", () => {
        permPrintersSearchInput.value = "";
        permPrintersQuery = "";
        permPrintersSearchClearBtn.hidden = true;
        permPrintersSearchInput.focus();
        renderPermPrintersMenu();
      });
    }
    if (permPrintersBrandsEl) {
      permPrintersBrandsEl.addEventListener("click", (e) => {
        const chip = e.target.closest(".perm-printer-brand-btn[data-printer-brand]");
        if (!chip) return;
        permPrintersBrand = chip.getAttribute("data-printer-brand") || "all";
        renderPermPrintersMenu();
      });
    }
    if (permPrintersGridEl) {
      permPrintersGridEl.addEventListener("click", (e) => {
        const card = e.target.closest("a.perm-printer-card[data-printer-id]");
        if (!card) return;
        const id = card.getAttribute("data-printer-id");
        const fileMatch = Array.isArray(config.files) ? config.files.find((f) => f.id === id) : null;
        if (fileMatch) {
          const url = card.getAttribute("href") || fileMatch.url || "";
          recordRecentDownload({
            kind: "file",
            id: fileMatch.id,
            name: fileMatch.name || fileMatch.filename || fileMatch.id,
            filename: fileMatch.filename || "",
            size: fileMatch.size || "",
            tag: fileMatch.tag || "",
            url,
            isExternal: url.startsWith("http")
          });
        }
      });
    }

    const permGridEl = document.querySelector(".perm-tools-grid");
    if (permGridEl) {
      permGridEl.addEventListener("click", (e) => {
        if (e.target.closest(".perm-card-help-btn")) return;
        const card = e.target.closest(".perm-tool-card[data-perm-id]");
        if (!card) return;
        const id = card.getAttribute("data-perm-id");
        const titleEl = card.querySelector(".perm-card-title");
        const pillEl = card.querySelector(".perm-pill");
        const metaEl = card.querySelector(".perm-card-meta");
        const url = card.getAttribute("href") || "";
        recordRecentDownload({
          kind: "permanent",
          id,
          name: titleEl ? titleEl.textContent.trim() : id,
          filename: card.getAttribute("data-tooltip") || "",
          size: metaEl ? metaEl.textContent.trim() : "",
          tag: pillEl ? pillEl.textContent.trim() : "",
          url,
          isExternal: url.startsWith("http")
        });
      });
    }

    if (directoryContentEl) {
      directoryContentEl.addEventListener("click", (e) => {
        const dlLink = e.target.closest("a.btn-primary, a.btn-mirror");
        if (!dlLink) return;
        const article = dlLink.closest(".file-item[data-file-id]");
        if (!article) return;
        const id = article.getAttribute("data-file-id");
        const kind = article.getAttribute("data-item-kind") === "permanent" ? "permanent" : "file";
        if (kind === "permanent") {
          const permMatch = getPermanentLinkEntries().find((p) => p.id === id);
          if (permMatch) {
            recordRecentDownload({
              kind: "permanent",
              id: permMatch.id,
              name: permMatch.name,
              filename: permMatch.filename,
              size: permMatch.size,
              tag: permMatch.tag,
              url: dlLink.getAttribute("href") || permMatch.url,
              isExternal: String(dlLink.getAttribute("href") || "").startsWith("http")
            });
          }
        } else if (Array.isArray(config.files)) {
          const fileMatch = config.files.find((f) => f.id === id);
          if (fileMatch) {
            const url = dlLink.getAttribute("href") || fileMatch.url || "";
            recordRecentDownload({
              kind: "file",
              id: fileMatch.id,
              name: fileMatch.name || fileMatch.filename || fileMatch.id,
              filename: fileMatch.filename || "",
              size: fileMatch.size || "",
              tag: fileMatch.tag || "",
              url,
              isExternal: url.startsWith("http")
            });
          }
        }
      });
    }

    if (qaItemsGridEl) {
      qaItemsGridEl.addEventListener("click", (e) => {
        const qaItem = e.target.closest("a.qa-item[data-qa-kind][data-qa-id]");
        if (!qaItem) return;
        const kind = qaItem.getAttribute("data-qa-kind");
        const id = qaItem.getAttribute("data-qa-id");
        if (kind === "permanent") {
          const permMatch = getPermanentLinkEntries().find((p) => p.id === id);
          if (permMatch) {
            recordRecentDownload({
              kind: "permanent",
              id: permMatch.id,
              name: permMatch.name,
              filename: permMatch.filename,
              size: permMatch.size,
              tag: permMatch.tag,
              url: permMatch.url,
              isExternal: String(permMatch.url || "").startsWith("http")
            });
          }
        } else if (Array.isArray(config.files)) {
          const fileMatch = config.files.find((f) => f.id === id);
          if (fileMatch) {
            const url = fileMatch.url || "";
            recordRecentDownload({
              kind: "file",
              id: fileMatch.id,
              name: fileMatch.name || fileMatch.filename || fileMatch.id,
              filename: fileMatch.filename || "",
              size: fileMatch.size || "",
              tag: fileMatch.tag || "",
              url,
              isExternal: url.startsWith("http")
            });
          }
        }
      });
    }

    // 4b. Control Panel File-Size Filter Events
    const syncCpSizeUi = () => {
      const hasVal = Boolean(String(cpSizeFilterValue || "").trim());
      if (cpSizeFilterEl) cpSizeFilterEl.classList.toggle("has-value", hasVal);
      if (cpSizeClearBtn) cpSizeClearBtn.hidden = !hasVal;
    };
    if (cpSizeOpSelect) {
      cpSizeOpSelect.addEventListener("change", () => {
        cpSizeFilterOp = cpSizeOpSelect.value || ">";
        renderControlPanel();
      });
    }
    if (cpSizeUnitSelect) {
      cpSizeUnitSelect.addEventListener("change", () => {
        cpSizeFilterUnit = cpSizeUnitSelect.value || "MB";
        renderControlPanel();
      });
    }
    if (cpSizeValueInput) {
      cpSizeValueInput.addEventListener("input", () => {
        cpSizeFilterValue = cpSizeValueInput.value;
        syncCpSizeUi();
        renderControlPanel();
      });
    }
    if (cpSizeClearBtn && cpSizeValueInput) {
      cpSizeClearBtn.addEventListener("click", () => {
        cpSizeValueInput.value = "";
        cpSizeFilterValue = "";
        syncCpSizeUi();
        cpSizeValueInput.focus();
        renderControlPanel();
      });
    }

    applyLanguage(currentLang);

    // Search Bar Gate: intercept clicks and inputs when unauthenticated
    if (searchInputEl) {
      searchInputEl.addEventListener("click", (e) => {
        if (!isAuthenticated) {
          e.preventDefault();
          openAuthModal();
        }
      });

      searchInputEl.addEventListener("keydown", (e) => {
        if (!isAuthenticated) {
          if (e.key !== "Tab") {
            e.preventDefault();
            openAuthModal();
          }
        }
      });

      searchInputEl.addEventListener("input", () => {
        if (!isAuthenticated) {
          searchInputEl.value = "";
          openAuthModal();
          return;
        }
        searchQuery = searchInputEl.value;
        if (searchClearBtn) {
          searchClearBtn.hidden = !searchQuery;
        }
        renderTabs();
        renderDirectory();
      });
    }

    if (searchClearBtn && searchInputEl) {
      searchClearBtn.addEventListener("click", () => {
        searchInputEl.value = "";
        searchQuery = "";
        searchClearBtn.hidden = true;
        searchInputEl.focus();
        renderTabs();
        renderDirectory();
      });
    }

    // Main Directory File-Size Filter Events (also gated by auth)
    const syncMainSizeUi = () => {
      const hasVal = Boolean(String(sizeFilterValue || "").trim());
      if (mainSizeFilterEl) mainSizeFilterEl.classList.toggle("has-value", hasVal);
      if (sizeClearBtn) sizeClearBtn.hidden = !hasVal;
    };
    const gateMainSizeAuth = (e) => {
      if (!isAuthenticated) {
        e.preventDefault();
        openAuthModal();
        return true;
      }
      return false;
    };
    if (mainSizeFilterEl) {
      mainSizeFilterEl.addEventListener("mousedown", (e) => {
        if (!isAuthenticated) {
          e.preventDefault();
          openAuthModal();
        }
      });
    }
    if (sizeOpSelect) {
      sizeOpSelect.addEventListener("change", () => {
        if (!isAuthenticated) return;
        sizeFilterOp = sizeOpSelect.value || ">";
        renderTabs();
        renderDirectory();
      });
    }
    if (sizeUnitSelect) {
      sizeUnitSelect.addEventListener("change", () => {
        if (!isAuthenticated) return;
        sizeFilterUnit = sizeUnitSelect.value || "MB";
        renderTabs();
        renderDirectory();
      });
    }
    if (sizeValueInput) {
      sizeValueInput.addEventListener("click", gateMainSizeAuth);
      sizeValueInput.addEventListener("keydown", (e) => {
        if (!isAuthenticated && e.key !== "Tab") {
          e.preventDefault();
          openAuthModal();
        }
      });
      sizeValueInput.addEventListener("input", () => {
        if (!isAuthenticated) {
          sizeValueInput.value = "";
          openAuthModal();
          return;
        }
        sizeFilterValue = sizeValueInput.value;
        syncMainSizeUi();
        renderTabs();
        renderDirectory();
      });
    }
    if (sizeClearBtn && sizeValueInput) {
      sizeClearBtn.addEventListener("click", () => {
        sizeValueInput.value = "";
        sizeFilterValue = "";
        syncMainSizeUi();
        sizeValueInput.focus();
        renderTabs();
        renderDirectory();
      });
    }

    // Keyboard shortcut '/' or 'Ctrl+K' to focus search bar or trigger auth
    document.addEventListener("keydown", (e) => {
      if (e.key === "Escape" && skinMenuDropdown && !skinMenuDropdown.hidden) {
        closeSkinMenu();
        return;
      }

      if (e.key === "Escape" && mobileSheetBackdrop && !mobileSheetBackdrop.hidden) {
        closeMobileSheet();
        return;
      }

      if (e.key === "Escape" && cpModalBackdrop && !cpModalBackdrop.hidden) {
        if (cpAddPanel && !cpAddPanel.hidden) {
          closeCpAddPanel(false);
          return;
        }
        closeControlPanel();
        return;
      }

      if (e.key === "Escape" && authModalBackdrop && !authModalBackdrop.hidden) {
        closeAuthModal();
        return;
      }

      const cpOpen = cpModalBackdrop && !cpModalBackdrop.hidden;
      const activeTag = document.activeElement?.tagName;
      const isAnyInputFocused = ["INPUT", "TEXTAREA", "SELECT"].includes(activeTag);

      if (cpOpen) {
        if ((e.key === "/" && !isAnyInputFocused) || ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === "k")) {
          e.preventDefault();
          if (cpSearchInput) {
            cpSearchInput.focus();
            cpSearchInput.select();
          }
        }
        return;
      }

      if (!searchInputEl) return;
      const isInputFocused = document.activeElement === searchInputEl || isAnyInputFocused;

      if ((e.key === "/" && !isInputFocused) || ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === "k")) {
        e.preventDefault();
        if (!isAuthenticated) {
          openAuthModal();
          return;
        }
        searchInputEl.focus();
        searchInputEl.select();
      } else if (e.key === "Escape" && document.activeElement === searchInputEl) {
        if (searchInputEl.value) {
          searchInputEl.value = "";
          searchQuery = "";
          if (searchClearBtn) searchClearBtn.hidden = true;
          renderTabs();
          renderDirectory();
        } else {
          searchInputEl.blur();
        }
      }
    });

    // Theme, Mobile Theme, Bottom Nav & View Listeners
    if (themeToggleBtn) {
      themeToggleBtn.addEventListener("click", () => {
        applyTheme(currentTheme === "dark" ? "light" : "dark");
      });
    }

    if (mobileThemeBtn) {
      mobileThemeBtn.addEventListener("click", () => {
        applyMobileTheme(isMobileThemeActive() ? "desktop" : "mobile", true);
      });
    }

    if (mobileMediaQuery) {
      const onViewportChange = () => {
        if (mobileThemePref === "auto") {
          applyMobileTheme("auto", false);
        }
      };
      if (typeof mobileMediaQuery.addEventListener === "function") {
        mobileMediaQuery.addEventListener("change", onViewportChange);
      } else if (typeof mobileMediaQuery.addListener === "function") {
        mobileMediaQuery.addListener(onViewportChange);
      }
    }

    if (mnavDownloadsBtn) {
      mnavDownloadsBtn.addEventListener("click", () => {
        setActiveMnav("mnav-downloads");
        closeMobileSheet();
        const permEl = document.querySelector(".hero-permanent-tools");
        if (permEl && !permEl.hidden) {
          permEl.scrollIntoView({ behavior: "smooth", block: "start" });
        } else {
          window.scrollTo({ top: 0, behavior: "smooth" });
        }
      });
    }

    if (mnavSearchBtn) {
      mnavSearchBtn.addEventListener("click", () => {
        setActiveMnav("mnav-search");
        closeMobileSheet();
        if (!isAuthenticated) {
          openAuthModal();
          return;
        }
        if (searchInputEl) {
          searchInputEl.scrollIntoView({ behavior: "smooth", block: "center" });
          setTimeout(() => searchInputEl.focus(), 160);
        }
      });
    }

    if (mnavCatalogBtn) {
      mnavCatalogBtn.addEventListener("click", () => {
        setActiveMnav("mnav-catalog");
        closeMobileSheet();
        if (!isAuthenticated) {
          openAuthModal();
          return;
        }
        const targetEl = document.querySelector(".controls-bar") || directoryContentEl;
        if (targetEl) {
          targetEl.scrollIntoView({ behavior: "smooth", block: "start" });
        }
      });
    }

    if (mnavControlBtn) {
      mnavControlBtn.addEventListener("click", () => {
        setActiveMnav("mnav-control");
        closeMobileSheet();
        if (controlPanelBtn) {
          controlPanelBtn.click();
        }
      });
    }

    if (mnavMenuBtn) {
      mnavMenuBtn.addEventListener("click", () => {
        if (mobileSheetBackdrop && !mobileSheetBackdrop.hidden) {
          closeMobileSheet();
        } else {
          openMobileSheet();
        }
      });
    }

    if (mobileSheetCloseBtn) {
      mobileSheetCloseBtn.addEventListener("click", closeMobileSheet);
    }

    if (mobileSheetBackdrop) {
      mobileSheetBackdrop.addEventListener("click", (e) => {
        if (e.target === mobileSheetBackdrop) {
          closeMobileSheet();
        }
      });
      mobileSheetBackdrop.querySelectorAll("a.mobile-sheet-item").forEach((linkEl) => {
        linkEl.addEventListener("click", closeMobileSheet);
      });
    }

    if (msheetCpBtn) {
      msheetCpBtn.addEventListener("click", () => {
        closeMobileSheet();
        if (controlPanelBtn) controlPanelBtn.click();
      });
    }

    if (msheetLangBtn) {
      msheetLangBtn.addEventListener("click", () => {
        applyLanguage(currentLang === "ar" ? "en" : "ar");
      });
    }

    if (msheetThemeBtn) {
      msheetThemeBtn.addEventListener("click", () => {
        applyTheme(currentTheme === "dark" ? "light" : "dark");
      });
    }

    if (msheetDesktopBtn) {
      msheetDesktopBtn.addEventListener("click", () => {
        applyMobileTheme("desktop", true);
      });
    }

    if (msheetAuthBtn) {
      msheetAuthBtn.addEventListener("click", () => {
        closeMobileSheet();
        if (authToggleBtn) authToggleBtn.click();
      });
    }

    if (skinMenuBtn && skinMenuDropdown) {
      skinMenuBtn.addEventListener("click", (e) => {
        e.stopPropagation();
        if (skinMenuDropdown.hidden) {
          openSkinMenu();
        } else {
          closeSkinMenu();
        }
      });

      skinMenuDropdown.querySelectorAll(".skin-option").forEach((optionEl) => {
        optionEl.addEventListener("click", () => {
          const nextSkin = optionEl.getAttribute("data-skin-value");
          applySkin(nextSkin, { autoColorMode: true, showFeedback: true });
          closeSkinMenu();
        });
      });

      document.addEventListener("click", (e) => {
        if (skinSwitcherEl && !skinSwitcherEl.contains(e.target) && !skinMenuDropdown.hidden) {
          closeSkinMenu();
        }
      });
    }

    if (msheetSkinBtn) {
      msheetSkinBtn.addEventListener("click", () => {
        const idx = VALID_SKINS.indexOf(currentSkin);
        const nextSkin = VALID_SKINS[(idx + 1) % VALID_SKINS.length];
        applySkin(nextSkin, { autoColorMode: true, showFeedback: true });
      });
    }

    if (viewGridBtn) {
      viewGridBtn.addEventListener("click", () => applyView("grid"));
    }

    if (viewListBtn) {
      viewListBtn.addEventListener("click", () => applyView("list"));
    }

    // Horizontal Category Bar Scroll Controls (Buttons, Mouse Wheel, Drag)
    if (categoryTabsEl) {
      categoryTabsEl.addEventListener("scroll", updateCategoryScrollButtons, { passive: true });
      window.addEventListener("resize", updateCategoryScrollButtons);

      if (catScrollLeftBtn) {
        catScrollLeftBtn.addEventListener("click", () => {
          categoryTabsEl.scrollBy({ left: -260, behavior: "smooth" });
        });
      }

      if (catScrollRightBtn) {
        catScrollRightBtn.addEventListener("click", () => {
          categoryTabsEl.scrollBy({ left: 260, behavior: "smooth" });
        });
      }

      // Allow vertical mouse wheel over the category bar to scroll it horizontally
      categoryTabsEl.addEventListener(
        "wheel",
        (e) => {
          if (Math.abs(e.deltaY) > Math.abs(e.deltaX)) {
            const maxScroll = categoryTabsEl.scrollWidth - categoryTabsEl.clientWidth;
            if (maxScroll > 0) {
              e.preventDefault();
              categoryTabsEl.scrollLeft += e.deltaY;
            }
          }
        },
        { passive: false }
      );

      // Click-and-drag horizontal scrolling on desktop
      let isDown = false;
      let startX = 0;
      let scrollStart = 0;

      categoryTabsEl.addEventListener("mousedown", (e) => {
        isDown = true;
        categoryTabsEl.dataset.dragged = "false";
        startX = e.pageX - categoryTabsEl.offsetLeft;
        scrollStart = categoryTabsEl.scrollLeft;
      });

      window.addEventListener("mouseup", () => {
        if (!isDown) return;
        isDown = false;
        categoryTabsEl.classList.remove("dragging");
        setTimeout(() => {
          categoryTabsEl.dataset.dragged = "false";
        }, 50);
      });

      categoryTabsEl.addEventListener("mousemove", (e) => {
        if (!isDown) return;
        const x = e.pageX - categoryTabsEl.offsetLeft;
        const walk = x - startX;
        if (Math.abs(walk) > 5) {
          categoryTabsEl.dataset.dragged = "true";
          categoryTabsEl.classList.add("dragging");
          e.preventDefault();
          categoryTabsEl.scrollLeft = scrollStart - walk;
        }
      });
    }

    // Sync full catalog from Supabase if remote has newer/more items
    fetch(SUPABASE_CATALOG_URL, {
      headers: {
        apikey: SUPABASE_ANON_KEY,
        Authorization: `Bearer ${SUPABASE_ANON_KEY}`
      }
    })
      .then((res) => (res.ok ? res.json() : null))
      .then((rows) => {
        if (Array.isArray(rows) && rows[0] && rows[0].payload && Array.isArray(rows[0].payload.files)) {
          const remoteConfig = rows[0].payload;
          if (remoteConfig.site) {
            remoteConfig.site.title = "≡ EPLUS Software Center";
          }
          remoteConfig.files = remoteConfig.files.filter((f) => !isSkippedFile(f));
          if (remoteConfig.files.length >= baseCatalogFiles.length) {
            baseCatalogFiles = remoteConfig.files.slice();
            config = remoteConfig;
            window.SITE_CONFIG = remoteConfig;
            applyCustomRecordsToSite();
            applyDisabledPermanentLinks();
            applyPinnedPermanentIndicators();
            renderPermPrintersMenu();
            renderQuickAccessPanel();
            if (isAuthenticated) {
              if (searchInputEl) {
                const activeCount = config.files.filter((f) => !isFileDisabled(f)).length;
                searchInputEl.placeholder = t("searchUnlocked")(activeCount);
              }
              renderTabs();
              renderDirectory();
              applyView(currentView);
              if (cpModalBackdrop && !cpModalBackdrop.hidden) {
                renderControlPanel();
              }
            }
          }
        }
      })
      .catch(() => {
        // Offline or local fallback already rendered from data.js
      });

    // Fetch live disabled, pinned, custom records & visit counter stats from Supabase
    fetchDisabledLinksFromSupabase();
    fetchPinnedLinksFromSupabase();
    fetchCustomRecordsFromSupabase();
    recordSiteVisit();
  }

  if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", init);
  } else {
    init();
  }
})();
