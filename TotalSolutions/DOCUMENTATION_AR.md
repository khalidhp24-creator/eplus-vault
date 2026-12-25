<div dir="rtl" lang="ar">

# حزمة الحلول الشاملة (Total Solutions Suite v1.7.0) — التوثيق الكامل

> **الإصدار:** `v1.7.0` (`AssemblyVersion` / `AssemblyFileVersion`: `1.7.0.0`)  
> **تاريخ الإصدار:** 2026-12-24  
> **النظام:** Windows 10 / 11 (`.NET Framework 4.x` — معمارية `AnyCPU` تعمل في وضع 64-bit أو 32-bit)  
> **المستودع:** `MediaFireSite` (`TotalSolutions/`)  
> **النسخة الإنجليزية:** [DOCUMENTATION_EN.md](./DOCUMENTATION_EN.md)

---

## 1. نظرة عامة

تطبيق **Total Solutions Suite v1.7.0** هو أداة مكتبية محمولة شاملة لإدارة وصيانة أنظمة Windows، مبنية بلغة **C# WinForms** (تُجمّع عبر `csc.exe` بدون أي حزم خارجية). يجمع البرنامج ثلاث وحدات تشغيل رئيسية في واجهة موحّدة تدعم السمات اللونية وسجل أوامر فوري مع تصدير تلقائي لملفات `.log`:

1. **مجموعة أدوات النظام وقائمة الانتظار (`System Toolkit & Queue`)** — 21 أداة لإدارة Windows والحماية والطاقة وجدار الحماية والإصلاح واللغة وإنشاء المستخدمين وإعادة تعيين معرّف Radmin VPN، مع **قائمة مهام بالسحب والإفلات**.
2. **إدارة برامج التحكم عن بُعد (`Remote Viewers Pro`)** — اكتشاف، وإلغاء تثبيت شامل (عبر `winget` ومسح السجل الصامت وتنظيف البقايا)، وتثبيت احتياطي مباشر، وضبط كلمة مرور VNC مسبقاً لـ **8 برامج تحكم عن بُعد**.
3. **الطابعات المشتركة والشبكة (`Shared Printers & Network`)** — اكتشاف الطابعات المشتركة (`net view` مع بديل WMI/CIM)، وحفظ بيانات الدخول، وإصلاح أخطاء مشاركة الطابعات وSMB/SMB2 (`0x0000011b` / `0x00000709` / `0x00000bcb` وخدمة `upnphost`)، وإعادة تشغيل Spooler، و**إعادة ضبط الشبكة بالكامل** (Winsock، TCP/IP، DNS، وإعادة تشغيل تلقائي اختياري مع عدّاد).

---

## 2. المتطلبات وملفات التوزيع

| البند | التفاصيل |
| :--- | :--- |
| **نظام التشغيل** | Windows 10 أو Windows 11 (يُفضّل 64-bit؛ ملف `AnyCPU`) |
| **بيئة التشغيل** | `.NET Framework 4.x` (مدمجة في Windows 10/11) |
| **الصلاحيات** | **يتطلب صلاحيات المسؤول (Administrator)** — يفرض `app.manifest` تشغيل `requireAdministrator`، ويعيد البرنامج التشغيل عبر UAC `runas` تلقائياً |
| **الإنترنت** | مطلوب فقط لتحميل برامج التحكم عن بُعد، أو إعادة تثبيت متجر Microsoft (`wsreset.exe -i`)، أو `DISM` عند غياب الملفات المحلية |
| **الملف التنفيذي** | `TotalSolutions/TotalSolutions_v1.7.0.exe` (~186.5 KB)، ومنسوخ إلى `TotalSolutions/TotalSolutions.exe` و`TotalSolutions.exe` |
| **أرشيف التوزيع** | `downloads/TotalSolutions_v1.7.0.7z` (~59.5 KB، ملف مضغوط محمي بكلمة مرور) |
| **مسار السجلات** | `<مجلد_البرنامج>\Logs\TotalSolutions_{اسم_العملية}_{yyyy-MM-dd_HH-mm-ss}.log` (بترميز UTF-8) |

> **ملاحظة أمان واستقرار:** يتضمن البرنامج معالجات عامة للأخطاء (`ThreadException` و`UnhandledException`)، ويعطّل عناصر التحكم في جميع التبويبات أثناء تنفيذ أي عملية (`IsBusy`)، ويمنع إغلاق النافذة قبل انتهاء المهمة الجارية.

---

## 3. واجهة البرنامج الموحّدة (`MainForm.cs`)

### الشريط العلوي
- **العنوان ومؤشر الوضع:** يعرض `Total Solutions Suite v1.7.0 (64/32-bit Mode)` مع توضيح ما إذا كان يعمل بوضع **Administrator Mode** أم **Standard User**.
- **مقاسات النافذة الثابتة (`Size:`):**
  - `1024 (Compact)` ← حجم `1024 × 700` (ارتفاع لوحة السجل `160 px`)
  - `1366 (Standard)` ← حجم `1340 × 728` (ارتفاع لوحة السجل `200 px`)
  - `1900 (Large)` ← حجم `1860 × 960` (ارتفاع لوحة السجل `250 px`)
  - يختار المقاس الأنسب تلقائياً حسب مساحة الشاشة، مع إطار ثابت (`FixedSingle`) للحفاظ على محاذاة الأزرار دون تشوّه.
- **3 سمات ألوان (`Theme:`):**
  - `Warm Paper & Sage` (فاتح — الافتراضي)
  - `Nord Frost Dark` (داكن)
  - `Soft Slate Mist` (فاتح بارد)

### التبويبات الرئيسية
1. `1. System Toolkit & Queue`
2. `2. Remote Viewers Pro`
3. `3. Shared Printers & Network`

### لوحة السجل السفلية (Console & Log)
- **شريط الحالة** + **شريط التقدم** (رقمي أو متواصل)
- **`Auto-export .log`** (مفعّل افتراضياً) — يحفظ ملف `.log` بطابع زمني تلقائياً بعد كل عملية
- **`Export Log`** — تصدير يدوي للسجل الحالي تحت وسم `ManualExport`
- **`Abort Restart`** — ينفّذ `shutdown.exe /a` لإلغاء أي إعادة تشغيل مجدولة
- **`Clear Log`** — مسح السجل المعروض ومخزن التشغيل الحالي
- **عارض السجل (`Consolas 9.25pt`)** — عرض ملوّن وفوري لمخرجات `stdout` و`stderr`

---

## 4. الوحدة الأولى — أدوات النظام وقائمة الانتظار (`ModuleSystemToolkit.cs`)

### أدوات التحكم والتشغيل المتتابع
- **6 تصنيفات:** `All`, `System & Users`, `Power & Sleep`, `Network & Firewall`, `Maintenance & Repair`, `Region & Language`
- **مربع التصفية (`Filter:`):** بحث فوري في عناوين وأوصاف الأدوات
- **التحديد:** `Select Visible`، و`Clear`، و`▶ Start Selected (N)`
- **قائمة التنفيذ بالسحب والإفلات (`Execution Queue`):**
  - اسحب البطاقات لترتيب أولوية التنفيذ أو استخدم `▲ Up`، `▼ Down`، `✕ Remove`، `Clear`
  - زر `▶ Start Queue (N)` ينفّذ نسخة ثابتة (snapshot) من المهام المحددة بالترتيب ويحفظ سجل `SystemQueue`
  - الأدوات التفاعلية والمعلوماتية (`[1]`، `[20]`، `[21]`) تعمل مباشرة عبر زر **`Run`** في بطاقتها

### جدول جميع الأدوات (21 أداة)

#### النظام والمستخدمون (`System & Users`)
| الرقم | الأداة | قابلة للجدولة | التفاصيل التقنية |
| :---: | :--- | :---: | :--- |
| `[1]` | **معلومات النظام (`System Info`)** | لا | يعرض اسم الجهاز، المستخدم، إصدار Windows (64/32-bit)، وعناوين IPv4 النشطة |
| `[2]` | **إضافة استثناءات الحماية (`Windows Security & Symantec SEP`)** | نعم | يبحث في `Downloads` ومجلدات البرامج والأقراص الثابتة عن `B.Connect` / `Bconnect` / `B-connect` ويضيفها عبر `Add-MpPreference` ومفاتيح سجل Symantec SEP (مع تنبيه إذا منع Tamper Protection التعديل) |
| `[3]` | **إنشاء مجلدات `backup` على الأقراص (`D:`–`H:`)** | نعم | ينشئ `D:\backup\` حتى `H:\backup\` للأقراص المتوفرة إن لم تكن موجودة |
| `[4]` | **تعطيل UAC** | نعم | يضبط `EnableLUA = 0` *(يتطلب إعادة تشغيل)* |
| `[5]` | **تعطيل خدمة Windows Update** | نعم | يوقف خدمة `wuauserv` ويضبط بدء التشغيل إلى `disabled` |
| `[6]` | **تفعيل خدمة Windows Update** | نعم | يضبط `wuauserv` على `auto` ويشغّلها |
| `[20]` | **إنشاء مستخدم Windows محلي** *(v1.6.0)* | لا | نافذة إدخال لاسم المستخدم والاسم الكامل (اختياري) وكلمة المرور (مع إظهار/إخفاء)، وخيارات إضافته لمجموعة `Administrators` وعدم انتهاء صلاحية كلمة المرور |

#### الطاقة والسكون (`Power & Sleep`)
| الرقم | الأداة | قابلة للجدولة | التفاصيل التقنية |
| :---: | :--- | :---: | :--- |
| `[7]` | **تعطيل الإسبات ومنع السكون على الكهرباء** | نعم | ينفّذ `powercfg /h off` و`powercfg /change standby-timeout-ac 0` |
| `[8]` | **خطة الأداء العالي + تعطيل إيقاف USB** | نعم | يفعّل خطة `High Performance` ويعطّل `USB selective suspend` على وضعي الكهرباء والبطارية (**AC & DC**) |
| `[9]` | **تعطيل الإقلاع السريع (`Fast Startup`)** | نعم | يضبط `HiberbootEnabled = 0` لضمان إيقاف تشغيل نظيف وتقليل مشاكل مشاركة الشبكة والطابعات |

#### الشبكة وجدار الحماية (`Network & Firewall`)
| الرقم | الأداة | قابلة للجدولة | التفاصيل التقنية |
| :---: | :--- | :---: | :--- |
| `[10]` | **تفعيل جدار الحماية + فتح منافذ SQL (`1433-1434` TCP/UDP)** | نعم | يفعّل الجدار الناري ويضيف قواعد دخول لمنافذ SQL TCP وUDP `1433-1434` |
| `[11]` | **تعطيل جدار الحماية (جميع الملفات)** | نعم | ينفّذ `netsh advfirewall set allprofiles state off` |
| `[21]` | **إعادة تعيين معرّف Radmin VPN** *(v1.6.0)* | لا | يطلب التأكيد، يوقف `RvRvpnGui.exe` و`RvControlSvc`، ينسخ احتياطياً قيم `Alias` و`RID` و`IPv4` و`IPv6` في السجل، يحذف `RID/IPv4/IPv6`، ويعيد تشغيل الخدمة والواجهة لتوليد معرّف جديد |

#### الصيانة والإصلاح (`Maintenance & Repair`)
| الرقم | الأداة | قابلة للجدولة | التفاصيل التقنية |
| :---: | :--- | :---: | :--- |
| `[12]` | **تنظيف Temp وRecent وPrefetch** | نعم | يحذف الملفات والمجلدات الفرعية في `%TEMP%` و`Windows\Temp` و`Recent` و`Windows\Prefetch` مع تجاوز الملفات المقفلة بأمان |
| `[13]` | **إنشاء نقطة استعادة نظام الآن** | نعم | يفعّل الحماية على `C:` وينشئ نقطة استعادة باسم `TotalSolutions_RestorePoint` |
| `[14]` | **فحص ملفات النظام (`sfc /scannow`)** | نعم | يفحص ملفات Windows المحمية ويصلح التالف منها |
| `[15]` | **إصلاح صورة النظام (`DISM /RestoreHealth`)** | نعم | ينفّذ `dism /Online /Cleanup-Image /RestoreHealth` |
| `[18]` | **تفعيل / استعادة متجر Microsoft (Win 10 & 11)** | نعم | يزيل قيود `RemoveWindowsStore` و`DisableStoreApps`، يشغّل خدمات المتجر (`InstallService`, `ClipSVC`, `AppXSvc`, `LicenseManager`, `BITS`, `wuauserv`)، يعيد تسجيل حزم المتجر، وينفّذ `wsreset.exe -i` إذا كان المتجر مفقوداً |
| `[19]` | **تفعيل / استعادة Microsoft Defender وواجهة الأمان** | نعم | يزيل سياسات التعطيل، يتحقق من وجود `MsMpEng.exe` (ويحاول استعادة ميزة `Windows-Defender` عبر DISM عند غيابها)، يفعّل خدمات الأمان الخمس، يعيد تشغيل الحماية الفورية، يصلح `Microsoft.SecHealthUI`، ويعرض حالة `Get-MpComputerStatus` |

#### المنطقة واللغة (`Region & Language`)
| الرقم | الأداة | قابلة للجدولة | التفاصيل التقنية |
| :---: | :--- | :---: | :--- |
| `[16]` | **ضبط الإعدادات الإقليمية (`dd/MM/yyyy`, `en-US`)** | نعم | يضبط تنسيق التاريخ والوقت و`LocaleName` في `HKCU\Control Panel\International` |
| `[17]` | **ضبط تخطيط لوحة المفاتيح (`EN-US` و`AR-EG`)** | نعم | يعيد ضبط `HKCU\Keyboard Layout\Preload` إلى `1=00000409` و`2=00000c01` |

---

## 5. الوحدة الثانية — إدارة برامج التحكم عن بُعد (`ModuleRemoteViewers.cs`)

### البرامج المدعومة (8 برامج)
| البرنامج | محدد افتراضياً | معرّف `winget` | مثبّت مباشر احتياطي | كلمة مرور VNC مسبقة |
| :--- | :---: | :--- | :--- | :---: |
| **AnyDesk** | نعم | `AnyDesk.AnyDesk` | نعم (`AnyDesk.exe`) | — |
| **RustDesk** | نعم | `RustDesk.RustDesk` | نعم (أحدث إصدار GitHub `x86_64.exe`) | — |
| **TeamViewer** | لا | `TeamViewer.TeamViewer` | نعم (`TeamViewer_Setup_x64.exe`) | — |
| **UltraViewer** | لا | `UltraViewer.UltraViewer` | نعم (أحدث نسخة EN) | — |
| **TightVNC** | لا | `GlavSoft.TightVNC` | نعم (MSI `2.8.84`) | نعم (خصائص MSI) |
| **UltraVNC** | لا | `uvncbvba.UltraVNC` | نعم (`1.4.3.6` `X64`/`X86`) | نعم (`setpasswd.exe` أو تشفير DES-ECB في `ultravnc.ini`) |
| **RealVNC Viewer** | لا | `RealVNC.VNCViewer` | `winget` فقط | — |
| **Chrome Remote Desktop** | لا | `Google.ChromeRemoteDesktopHost` | `winget` فقط | — |

### أزرار التشغيل والخيارات
- **`▶ Start Uninstall & Install (N)`** — يوقف الخدمات والعمليات ← ينفّذ `winget uninstall` ← يجري **مسح إلغاء التثبيت الصامت من السجل** (MSI `/X` وAnyDesk وInno وNSIS) ← ينظّف المجلدات والخدمات المتبقية (عند تفعيل `Deep clean`) ← يثبّت البرامج المختارة (مع بديل PowerShell تلقائياً إذا فشل `winget`).
- **`Uninstall All Only`** — إزالة وتنظيف جميع البرامج الثمانية دون تثبيت جديد.
- **`▶ Start Install Chosen (N)`** — تثبيت البرامج المحددة فقط.
- **`Clear AnyDesk Config`** — يمسح إعدادات وملفات AnyDesk الشخصية (لتصفير المعرّف) دون إلغاء التثبيت، ثم يعيد تشغيل الخدمة.
- **`Refresh`** — إعادة فحص البرامج المثبتة وتحديث شارات `INSTALLED` / `Not Installed`.
- **أزرار اختيار سريعة:** `Recommended` (AnyDesk + RustDesk)، `Select All`، `Clear`.
- **كلمة مرور VNC المسبقة:** نافذة إدخال مخفية (بحد أقصى 8 أحرف مع تأكيد وخيار إظهار).

---

## 6. الوحدة الثالثة — الطابعات المشتركة والشبكة (`ModuleNetworkPrinters.cs`)

### البطاقة 1: الاتصال بطابعة شبكة مشتركة
- الحقول: **Host PC / IP** (افتراضي `192.168.1.`)، **User/Pass** اختياريين، خيار حفظ بيانات الدخول في **Windows Credential Manager**، ومسار **UNC**.
- **`Discover`:** يحفظ بيانات الدخول بوسيطات محمية عبر `cmdkey`، ويتصل بـ `IPC$`، ويقرأ `net view \\host /all` للبحث عن الطابعات (`Print`)، مع بديل تلقائي عبر `Win32_Share (Type=1)` في CIM/WMI.
- **`Connect Selected Printer`** / **`Connect & Set as Default`:** يتصل عبر `rundll32 printui.dll,PrintUIEntry /in /n` (و`/y /n` للتعيين كافتراضية).
- **`Open Devices & Printers`:** يفتح لوحة الطابعات الكلاسيكية.

### البطاقة 2: إصلاحات SMB / SMB2 والطابعات المشتركة بضغطة واحدة
- **`Fix Client PC + SMB/SMB2 Sharing`:** يعدّل 9 مفاتيح سجل لمعالجة أخطاء `0x0000011b` و`0x00000709` و`0x00000bcb` و`PointAndPrint` و`RpcUseNamedPipeProtocol` و`AllowInsecureGuestAuth` و`SMB2 = 1`، ويضبط `Set-SmbClientConfiguration` / `Set-SmbServerConfiguration`، ويفعّل قواعد جدار الحماية لمشاركة الملفات والطابعات واكتشاف الشبكة، ويشغّل الخدمات الست (`FDResPub`, `fdPHost`, `SSDPSRV`, `upnphost`, `LanmanWorkstation`, `LanmanServer`)، ويعيد تشغيل `spooler`.
- **`Fix Host / Server PC + SMB2`:** يطبق إعدادات السيرفر (`RpcAuthnLevelPrivacyEnabled = 0`, `SMB2 = 1`, `RequireSecuritySignature = 0`) وقواعد الجدار الناري والخدمات الست ويعيد تشغيل `spooler`.
- **`Restart Spooler & Clear Queue`:** يوقف `spooler` ويحذف ملفات الطباعة العالقة في `System32\spool\PRINTERS` ثم يعيد تشغيله.

### البطاقة 3: إعادة ضبط الشبكة (`Network Reset` — مكتملة في v1.7.0)
- مربعات تحديد وأزرار تشغيل فردية **`Run Step 1` / `Run Step 2` / `Run Step 3`**:
  1. إعادة ضبط Winsock (`netsh.exe winsock reset`)
  2. إعادة ضبط مكدس TCP/IP (`netsh.exe int ip reset`)
  3. مسح ذاكرة DNS المؤقتة (`ipconfig.exe /flushdns`)
  4. خيار **إعادة تشغيل الكمبيوتر تلقائياً** بعد الانتهاء مع مهلة (`5–3600` ثانية، الافتراضي `15`)
- **`▶ Start Selected Reset Steps (N)`** — ينفّذ الخطوات المحددة مع طلب تأكيد قبل جدولة إعادة التشغيل (`shutdown.exe /r /t`).
- **`Abort Pending Restart (shutdown /a)`** — يوقف العدّاد ويلغي إعادة التشغيل المجدولة.

---

## 7. البناء من الشيفرة المصدرية

```powershell
Set-Location ".\TotalSolutions"
.\build.ps1
```

يقوم `build.ps1` بإنشاء أيقونة `app.ico` بأربعة مقاسات، وقراءة رقم الإصدار من `Program.cs`، وتجميع جميع ملفات `*.cs` باستخدام `csc.exe`، وإخراج `TotalSolutions_v1.7.0.exe` ونسخه إلى `TotalSolutions\TotalSolutions.exe` و`..\TotalSolutions.exe`.

> **ملاحظة للمطور:** ما زال ملف `app.manifest` يذكر `version="1.0.0.0"` بينما يضبط `Program.cs` الإصدار على `1.7.0.0`. كما يعكس ملف `FEATURES_TECH.md` تدقيق الإصدار الأقدم `v1.2` ويحلّ هذا التوثيق محله للإصدار `v1.7.0`.

---

## 8. سجل التحديثات الأخيرة

- **`v1.7.0` (2026-12-24):** تكافؤ كامل لأداة **Network Reset** (أزرار `Run Step 1/2/3`، مهلة إعادة التشغيل التلقائي، عدّاد تنازلي، وزر الإلغاء)، إصلاح تخطيط أزرار الاتصال بالطابعة، إضافة **مقاسات نافذة ثابتة** (`1024 Compact` / `1366 Standard` / `1900 Large`)، وإنشاء الحزمة المحمية `downloads/TotalSolutions_v1.7.0.7z`.
- **`v1.6.0` (2026-12-23):** إضافة الأداتين `[20] Create Windows Local User` و`[21] Reset Radmin VPN ID`، وتحسين محاذاة زر الاتصال بالطابعة.
- **`v1.5.0` (2026-12-14):** إضافة الأداتين `[18] Enable / Restore Microsoft Store` و`[19] Enable / Restore Microsoft Defender & Security UI`.
- **تحسينات الاستقرار منذ `v1.2`:** معالجات أخطاء عامة، تعطيل التبويبات أثناء التنفيذ، إصلاح الجمود المحتمل في `RunProcessCaptureAsync`، إنهاء العمليات المتأخرة عند انتهاء المهلة، مسح إلغاء التثبيت عبر السجل، استخدام `EncodedCommand` ووسيطات محمية، إصلاح مسار UltraVNC وترميز `ultravnc.ini` بـ ASCII، تنظيف `Recent` والمجلدات الفرعية في `[12]`، تعطيل تعليق USB على البطارية في `[8]`، تحديث ألوان شرائط السمات، وتجنّب تسريب موارد الخطوط `GDI`.

</div>
