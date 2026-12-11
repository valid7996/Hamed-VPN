# راهنمای انتشار HamedVPNs روی گیت‌هاب

این فایل برای شما (HAJMETI) نوشته شده و بعد از راه‌اندازی می‌توانید حذفش کنید.

## ۱. آپلود روی گیت‌هاب

```bash
git init
git add .
git commit -m "HamedVPNs - initial release"
git branch -M main
git remote add origin https://github.com/<YOUR-USERNAME>/HamedVPNs.git
git push -u origin main
```

> **نکته مهم:** لینک‌های به‌روزرسانی خودکار داخل برنامه به آدرس `github.com/hamedvpns/HamedVPNs` اشاره می‌کنند. اگر نام کاربری گیت‌هاب شما `hamedvpns` نیست، این دو مقدار را در `Services/UpdateService.cs` (خط‌های ۸۴ و ۱۰۳) به آدرس ریپوی خودتان تغییر دهید و همچنین لینک‌های `Pages/AboutPage.axaml.cs`، `MainWindow.axaml.cs` و README را ویرایش کنید.

## ۲. تقویت هسته (موتورهای جدید)

برنامه از سه موتور استفاده می‌کند که فایل‌هایشان کنار برنامه در پوشه‌ی `Data` قرار می‌گیرد:

| موتور | مسیر | کاربرد |
|---|---|---|
| Xray-core | `Data\Xray\xray.exe` | پروکسی و بارگذاری متعادل |
| sing-box | `Data\sing_box\sing-box.exe` | حالت VPN (TUN) |
| amnezia-box | `Data\awg\amnezia-box.exe` | کانفیگ‌های AmneziaWG |
| hamedvpnsipsec.exe | `Data\ipsec\` | کانفیگ‌های IKEv2 |

قبل از ساخت هر ریلیز، روی ویندوز این دستور را اجرا کنید تا **جدیدترین** نسخه‌ی پایدار Xray-core، sing-box و amnezia-box دانلود و سر جایشان نصب شوند:

```powershell
powershell -ExecutionPolicy Bypass -File tools\download-engines.ps1
```

موتور IKEv2 مخزن عمومی ندارد؛ طبق مرحله‌ی ۴ خروجی اسکریپت، `crimsonipsec.exe` را از فایل ریلیز CrimsonX v3.3.3 بردارید و به `Data\ipsec\hamedvpnsipsec.exe` تغییر نام دهید.

## ۳. ساخت فایل ریلیز

1. پروژه را با آخرین Visual Studio و .NET 10 SDK (یا دستور `dotnet build -c Release`) بیلد کنید — قبل از بیلد، طبق بخش «Building from source» در README فایل `Services/AppSecrets.cs` را از روی `Services/AppSecrets.cs.example` بسازید.
2. خروجی بیلد + پوشه‌ی کامل `Data` (شامل موتورهای به‌روز) را در یک فایل `HamedVPNs.zip` قرار دهید.
3. در صفحه‌ی Releases گیت‌هاب یک ریلیز جدید بسازید و `HamedVPNs.zip` را ضمیمه کنید تا آپدیت خودکار برنامه هم کار کند.

## ۴. نکات لایسنس

- کد پایه از CrimsonX v3.3.3 تحت **GNU GPL v3** فورک شده است؛ انتشار سورسِ تغییر‌یافته با همین مجوز کاملاً مجاز است.
- طبق الزام GPL، یادداشت کپی‌رایت سازنده‌ی اصلی (RichTiTAN) در سرآغاز فایل‌های سورس، ابتدای فایل LICENSE و بخش لایسنس README حفظ شده است — این خطوط را حذف نکنید.
- برندینگ کاربری (نام برنامه، صفحه‌ی درباره، سازنده، تلگرام و آیکون) کامل به HamedVPNs / HAJMETI تغییر کرده است.
