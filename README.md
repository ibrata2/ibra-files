<p align="center"><img src="build/icon.png" width="170" alt="IBRA FILES"></p>

# IBRA FILES

برنامج ويندوز مجاني لنسخ ونقل الملفات من قائمة كلك يمين، ولحذف الملفات والفولدرات المستعصية.

**برمجة وتطوير ابراهيم الخزرجي** — [موقع تطبيقاتي](https://ibraprogram.netlify.app/) • [تيليكرام](https://t.me/ibraprogram) • تيك توك: ibraprogram

![زر اللصق](docs/store/01-menu.jpg)
![الملف موجود](docs/store/03-conflict.jpg)

## الملفات
- `src/` البرنامج (C#، ‏.NET Framework 4.8، ‏WPF بالكود). `Engine.cs` محرك النسخ، `Agent.cs` الاختصار، `Shell.cs` الربط بالويندوز، `Delete.cs` حذف الملفات المستعصية
- `shell/` زر القائمة (IExplorerCommand) وحزمة MSIX غير موقّعة تتسجل بموافقة المسؤول
- `tests/` اختبارات المحرك، `scripts/explorer-test.ps1` تجربة الزر بمستكشف ويندوز الحقيقي

## نشر إصدار جديد
غيّر `Version` بملف `IbraFiles.csproj`، اكتب `releases/notes/<الإصدار>.md`، وارفع على `main`. البناء والتجربة والنشر تلقائي.
