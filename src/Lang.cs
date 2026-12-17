// IBRA FILES — النصوص
using System.Collections.Generic;
using System.ComponentModel;

namespace IbraFiles
{
    static class T
    {
        public static bool Ar = true;
        static readonly Dictionary<string, string[]> D = new Dictionary<string, string[]>
        {
            { "tag", new[] { "نسخ ونقل الملفات بسرعة", "Fast file copy and move" } },
            { "home", new[] { "الرئيسية", "Home" } }, { "settings", new[] { "الإعدادات", "Settings" } }, { "about", new[] { "حول", "About" } },
            { "copying", new[] { "جارِ النسخ", "Copying" } }, { "moving", new[] { "جارِ النقل", "Moving" } }, { "scan", new[] { "جارِ التحضير...", "Preparing..." } }, { "verifying", new[] { "جارِ التأكد من النسخة", "Verifying the copy" } }, { "paused", new[] { "متوقف مؤقتاً", "Paused" } },
            { "to", new[] { "إلى", "To" } }, { "speed", new[] { "السرعة", "Speed" } }, { "left", new[] { "الباقي", "Left" } }, { "files", new[] { "الملفات", "Files" } }, { "size", new[] { "الحجم", "Size" } },
            { "pause", new[] { "إيقاف مؤقت", "Pause" } }, { "resume", new[] { "إكمال", "Resume" } }, { "cancel", new[] { "إلغاء", "Cancel" } }, { "close", new[] { "إغلاق", "Close" } }, { "open", new[] { "فتح المكان", "Open folder" } },
            { "doneCopy", new[] { "اكتمل النسخ", "Copy complete" } }, { "doneMove", new[] { "اكتمل النقل", "Move complete" } }, { "cancelled", new[] { "تم الإلغاء", "Cancelled" } }, { "cancelNote", new[] { "الملفات اللي اكتملت قبل الإلغاء بقت بمكانها الجديد.", "Files finished before cancelling stay in the new place." } },
            { "partial", new[] { "خلص، بس {0} ما اكتملت", "Finished, but {0} did not complete" } }, { "retry", new[] { "حاول مرة ثانية", "Try again" } }, { "copyRep", new[] { "نسخ التقرير", "Copy report" } }, { "skippedN", new[] { "تم تخطي {0}", "{0} skipped" } }, { "nothingDone", new[] { "ماكو شي ينسخ", "Nothing to copy" } },
            { "sumDone", new[] { "{0} ملف، {1}، خلال {2}", "{0} files, {1}, in {2}" } },
            { "nospT", new[] { "المساحة ما تكفي", "Not enough space" } }, { "nospB", new[] { "الملفات تحتاج {0} والباقي بهذا المكان {1}. فرّغ مساحة وحاول مرة ثانية.", "The files need {0} and only {1} is free here. Free some space and try again." } },
            { "adminT", new[] { "هذا المكان محمي", "This place is protected" } }, { "adminB", new[] { "الويندوز يطلب صلاحية مسؤول حتى نكتب داخل هذا الفولدر.", "Windows needs administrator permission to write in this folder." } }, { "adminGo", new[] { "متابعة كمسؤول", "Continue as administrator" } },
            { "noclipT", new[] { "ماكو ملفات منسوخة", "No copied files" } }, { "noclipB", new[] { "سوّي كوبي (Ctrl+C) أو قص (Ctrl+X) لملف أو فولدر أول، وبعدها اضغط لصق.", "Copy (Ctrl+C) or cut (Ctrl+X) a file or folder first, then paste." } }, { "ok", new[] { "تمام", "OK" } },
            { "badDest", new[] { "ما كدرنا نفتح مكان اللصق", "The paste location could not be opened" } },
            // الملف الموجود
            { "cfT", new[] { "الملف موجود بهذا المكان", "This file already exists here" } }, { "cfTd", new[] { "الفولدر موجود بهذا المكان", "This folder already exists here" } }, { "new", new[] { "الجديد", "New" } }, { "old", new[] { "الموجود", "Existing" } }, { "newer", new[] { "الأحدث", "Newer" } }, { "larger", new[] { "الأكبر", "Larger" } }, { "identical", new[] { "نفس الحجم والتاريخ", "Same size and date" } },
            { "replace", new[] { "استبدال", "Replace" } }, { "merge", new[] { "دمج الفولدرين", "Merge folders" } }, { "skip", new[] { "تخطي", "Skip" } }, { "both", new[] { "الاحتفاظ بالاثنين", "Keep both" } }, { "rename", new[] { "تسمية", "Rename" } },
            { "replaceS", new[] { "الجديد يحل محل الموجود", "The new one takes its place" } }, { "mergeS", new[] { "يجمع محتوى الاثنين بفولدر واحد", "Combines both into one folder" } }, { "skipS", new[] { "يعوف هذا ويكمل الباقي", "Leaves this one and continues" } }, { "bothS", new[] { "يضيف رقم للجديد تلقائياً", "Adds a number to the new one" } }, { "renameS", new[] { "تكتب اسم للجديد", "Type a name for the new one" } },
            { "allF", new[] { "طبّق على كل الملفات المكررة", "Apply to all duplicate files" } }, { "allD", new[] { "طبّق على كل الفولدرات المكررة", "Apply to all duplicate folders" } },
            { "rnLabel", new[] { "الاسم الجديد", "New name" } }, { "rnAll", new[] { "كلمة تنضاف لكل الأسماء", "Word added to every name" } }, { "rnEx", new[] { "مثال: {0}", "Example: {0}" } }, { "rnDef", new[] { "نسخة جديدة", "new copy" } }, { "save", new[] { "حفظ بهذا الاسم", "Save with this name" } }, { "back", new[] { "رجوع", "Back" } },
            { "nmEmpty", new[] { "اكتب اسم", "Type a name" } }, { "nmChars", new[] { "الاسم ما يقبل هاي الرموز: \\ / : * ? \" < > |", "A name can't contain: \\ / : * ? \" < > |" } }, { "nmEnd", new[] { "الاسم ما يصير ينتهي بنقطة أو فراغ", "A name can't end with a dot or a space" } }, { "nmReserved", new[] { "هذا الاسم محجوز للويندوز", "Windows reserves this name" } }, { "nmLong", new[] { "الاسم طويل", "The name is too long" } }, { "nmTaken", new[] { "هذا الاسم هم موجود، اختار غيره", "This name is taken too, choose another" } },
            // الرئيسية
            { "h1", new[] { "انسخ عادي، والصق بسرعة", "Copy as usual, paste faster" } }, { "h2", new[] { "سوّي كوبي أو قص لأي ملف، وروح للمكان اللي تريده، واضغط كلك يمين ثم «لصق بواسطة IBRA FILES».", "Copy or cut any file, go where you want it, right-click and choose \"Paste with IBRA FILES\"." } },
            { "s1", new[] { "كوبي أو قص", "Copy or cut" } }, { "s1b", new[] { "Ctrl+C أو Ctrl+X مثل كل مرة", "Ctrl+C or Ctrl+X, as always" } }, { "s2", new[] { "افتح المكان", "Open the place" } }, { "s2b", new[] { "فولدر، هارد خارجي، أو فلاشة", "A folder, external drive or USB stick" } }, { "s3", new[] { "كلك يمين ولصق", "Right-click and paste" } }, { "s3b", new[] { "أو Ctrl+Shift+V من الكيبورد", "Or press Ctrl+Shift+V" } },
            { "mnOn", new[] { "الزر مفعّل بالقائمة الأولى للزر اليمين", "The button is in the main right-click menu" } }, { "mnOff", new[] { "خلي الزر يطلع بالقائمة الأولى", "Show the button in the main menu" } }, { "mnOffB", new[] { "هسه يطلع داخل «إظهار خيارات إضافية». التفعيل يحتاج تضغط «نعم» مرة وحدة.", "It is under \"Show more options\" now. Enabling needs one \"Yes\"." } }, { "mnGo", new[] { "تفعيل الزر", "Enable the button" } }, { "mnWait", new[] { "جارِ التفعيل...", "Enabling..." } },
            { "mn10", new[] { "الزر مفعّل بقائمة الزر اليمين", "The button is in the right-click menu" } }, { "mnDenied", new[] { "ما تم التفعيل لأن الصلاحية انرفضت. تكدر تعيدها بأي وقت.", "Not enabled because permission was declined. You can try again any time." } }, { "mnFail", new[] { "ما كدر الويندوز يفعّل الزر. الزر يبقى داخل «إظهار خيارات إضافية».", "Windows could not enable the button. It stays under \"Show more options\"." } },
            { "apps", new[] { "تطبيقات ثانية من IBRA", "More apps by IBRA" } }, { "view", new[] { "عرض التطبيق", "View app" } },
            // الإعدادات
            { "lang", new[] { "اللغة", "Language" } }, { "look", new[] { "المظهر", "Appearance" } }, { "dark", new[] { "داكن", "Dark" } }, { "light", new[] { "فاتح", "Light" } }, { "auto", new[] { "مثل الويندوز", "Match Windows" } },
            { "stMenu", new[] { "الزر بالقائمة الأولى", "Button in the main menu" } }, { "stMenuB", new[] { "ويندوز 11، ويحتاج موافقة المسؤول مرة وحدة", "Windows 11, needs administrator approval once" } },
            { "stHot", new[] { "اختصار Ctrl+Shift+V", "Ctrl+Shift+V shortcut" } }, { "stHotB", new[] { "يشتغل داخل مستكشف الملفات وسطح المكتب فقط. يحتاج برنامج صغير يشتغل ويا الويندوز.", "Works only in File Explorer and on the desktop. A small helper starts with Windows." } },
            { "stVer", new[] { "التأكد من النسخة بعد النسخ", "Verify after copying" } }, { "stVerB", new[] { "يقارن كل ملف بالأصل. أأمن للنسخ الاحتياطي، بس ياخذ وقت أطول.", "Compares every file with the original. Safer for backups, but slower." } },
            { "stClose", new[] { "إغلاق نافذة النسخ من تخلص", "Close the copy window when done" } }, { "stCloseB", new[] { "إذا صارت مشكلة تبقى مفتوحة", "It stays open if something went wrong" } },
            { "upd", new[] { "التحديث", "Updates" } }, { "updChk", new[] { "فحص التحديث", "Check for updates" } }, { "updWait", new[] { "جارِ الفحص...", "Checking..." } }, { "updNone", new[] { "عندك آخر إصدار", "You have the latest version" } }, { "updHas", new[] { "أكو إصدار جديد: {0}", "New version available: {0}" } }, { "updGet", new[] { "تحميل وتنصيب", "Download and install" } }, { "updPage", new[] { "فتح صفحة التحميل", "Open the download page" } }, { "updErr", new[] { "ما كدرنا نفحص. تأكد من الإنترنت.", "Could not check. Check your internet connection." } }, { "updBad", new[] { "ملف التحديث مو سليم، ما راح ننصبه.", "The update file is not valid, it will not be installed." } }, { "ver", new[] { "الإصدار {0}", "Version {0}" } },
            { "dev", new[] { "برمجة وتطوير ابراهيم الخزرجي", "Developed by Ibrahim Al-Khazraji" } }, { "site", new[] { "موقع تطبيقاتي", "My apps website" } }, { "tg", new[] { "تيليكرام", "Telegram" } }, { "tt", new[] { "تيك توك", "TikTok" } }, { "free", new[] { "مجاني بالكامل، وما يحتاج حساب.", "Free, with no account needed." } },
            // أخطاء
            { "e-1", new[] { "ما يصير ننسخ الفولدر داخل نفسه", "A folder can't be copied into itself" } }, { "e-2", new[] { "اختصار نظام لفولدر ثاني، تم تخطيه", "A link to another folder, skipped" } }, { "e-3", new[] { "النسخة ما طابقت الأصل، فما اعتمدناها", "The copy did not match the original and was discarded" } }, { "eDel", new[] { "انتسخ، بس ما كدرنا نمسح الأصل", "Copied, but the original could not be deleted" } },
            { "e2", new[] { "الملف الأصلي مو موجود", "The original file is missing" } }, { "e5", new[] { "الويندوز مانع الوصول لهذا الملف", "Windows denied access to this file" } }, { "e19", new[] { "القطعة محمية من الكتابة", "The drive is write-protected" } }, { "e21", new[] { "القطعة مو جاهزة أو انفصلت", "The drive is not ready or was disconnected" } }, { "e23", new[] { "خطأ بقراءة القطعة، ممكن بيها تلف", "Read error, the drive may be damaged" } }, { "e32", new[] { "الملف مفتوح ببرنامج ثاني", "The file is open in another program" } }, { "e112", new[] { "المساحة خلصت", "The drive is full" } }, { "e206", new[] { "اسم الملف أو مساره ما تقبله هاي القطعة", "The drive does not accept this name or path" } }, { "e223", new[] { "أكبر من 4 گيگا، والفلاشة بنظام FAT32 ما تقبله. حوّلها exFAT أو NTFS.", "Over 4 GB, which a FAT32 drive can't hold. Reformat it as exFAT or NTFS." } }, { "e64", new[] { "انقطع الاتصال بالشبكة", "The network connection was lost" } },
        };
        public static string S(string k) { string[] v; return D.TryGetValue(k, out v) ? v[Ar ? 0 : 1] : k; }
        public static string F(string k, params object[] a) { return string.Format(S(k), a); }
        public static string Error(Failure f)
        {
            if (f.CopiedNotDeleted) return S("eDel"); int c = f.Code;
            switch (c) { case 3: case 53: case 67: c = 2; break; case 15: case 1167: case 433: case 55: c = 21; break; case 1117: case 27: case 30: case 1392: c = 23; break; case 33: c = 32; break; case 39: c = 112; break; case 123: case 161: case 111: c = 206; break; case 59: case 121: case 1231: case 1236: c = 64; break; case 1920: c = 5; break; }
            return D.ContainsKey("e" + c) ? S("e" + c) : new Win32Exception(f.Code).Message + " (" + f.Code + ")";
        }
        static readonly string[] U = { "B", "KB", "MB", "GB", "TB" };
        // الأرقام تبقى من اليسار لليمين حتى داخل النص العربي
        public static string Bytes(double b) { int i = 0; while (b >= 1000 && i < 4) { b /= 1024; i++; } return "\u2066" + (i == 0 ? ((long)b).ToString() : b.ToString(b >= 100 ? "0" : b >= 10 ? "0.0" : "0.00", System.Globalization.CultureInfo.InvariantCulture)) + "\u00A0" + U[i] + "\u2069"; }
        public static string Time(double s) { if (s < 0 || double.IsNaN(s) || s > 359999) return "—"; int n = (int)System.Math.Ceiling(s); return "\u2066" + (n >= 3600 ? (n / 3600) + ":" + (n / 60 % 60).ToString("00") + ":" + (n % 60).ToString("00") : (n / 60) + ":" + (n % 60).ToString("00")) + "\u2069"; }
        public static string Ltr(string s) { return "\u2066" + s + "\u2069"; }
        // اسم بدون حروف عربية يبقى من اليسار لليمين كامل
        public static string Iso(string s) { foreach (char c in s) if (c >= 0x590 && c <= 0x8FF) return s; return Ltr(s); }
    }
}
