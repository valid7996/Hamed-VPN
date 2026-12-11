## HamedVPNs v3.3.3 — Windows x64

بیلد نسخه **3.3.3** برای ویندوز (x64، self-contained — نیازی به نصب .NET نیست). این نسخه در GitHub Actions ساخته می‌شود.

### نصب
1. فایل `HamedVPNs.zip` را دانلود کنید.
2. پوشه `HamedVPNs` را از حالت فشرده خارج کنید.
3. `HamedVPNs.exe` را اجرا کنید (برنامه برای TUN/VPN به دسترسی Administrator نیاز دارد).

### امضا
- `HamedVPNs.exe` و `HamedVPNs.dll` با Authenticode (SHA-256) امضا و timestamp می‌شوند.
- گواهی: `CN=HAJMETI, O=HamedVPNs, C=IR`
- توجه: گواهی self-signed است؛ تا زمانی که گواهی Code Signing از یک CA تجاری استفاده نشود، ویندوز نام ناشر را «Unknown publisher» نشان می‌دهد.

### بررسی فایل
فایل `HamedVPNs.zip.sha256` همراه ریلیز است:
```
sha256sum -c HamedVPNs.zip.sha256
```

### نسخه
نسخه برنامه، `version.json` و شماره بیلد همگی **3.3.3** هستند و لینک‌های به‌روزرسانی به همین مخزن اشاره می‌کنند.
