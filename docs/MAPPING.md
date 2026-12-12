# خريطة المطابقة مع التطبيق الأصلي

كل عنصر في الأصل ومكانه المقابل في إعادة البناء (سلوكًا وغرضًا، لا سطرًا بسطر —
الكود هنا أصلي كليًا بنمط clean-room).

| في الأصل (Aronium المغلق) | هنا | ملاحظة المطابقة |
| --- | --- | --- |
| `Aronium.Pos.exe` (قشرة + SDK host) | `Pos.App` → `AroniumPOS.exe` | نفس الدور: قشرة + تحميل موديولات من `Modules/` |
| `Aronium.Modularity.dll` | `Pos.Core.Modules.IModule` + `ModuleLoader` | نفس العقد تقريبًا بلا بوابة توقيع |
| `Aronium.Pos.Core.dll` | `Pos.Core` | الموديلات، الجلسة، `ApplicationData` → `ISettingsStore` |
| `DateTime.Today` مبعثرة في 47 موضعًا (بعد ترقيعنا) | `BusinessClock.Today` مركزيًا | الحل أصليًا بدل الترقيع |
| `Session.BusinessDay` (بعد الترقيع) | `Session.BusinessDay` | نفس السلوك مع تصحيح ذاتي عند تعطيل الجهاز |
| `Aronium.Pos.BusinessDay.dll` (المساعد المُنشأ) | `BusinessClock` داخل Core | صفر مكتبات مساعدة |
| `Aronium.Wpf.Toolkit.dll` | `Pos.Toolkit` | الثيم + الحوارات + الطباعة |
| `Aronium.Data.SQLite.dll` + Realm | `Pos.Data.SQLite` | مخزن SQLite موحّد |
| `Aronium.Storage.Local.dll` (موديول) | تنفيذ المستودعات | نفس الواجهات المنطقية |
| `Aronium.Pos.Management.dll` (+Documents/Products) | `Pos.Modules.Management` + `Pos.Modules.Products` | لوحة + مستندات + أصناف |
| `Aronium.Pos.Stock.dll` + `Aronium.Pos.Stock.Local.dll` | `Pos.Modules.Stock` | أرصدة + جرد + سجل |
| `Aronium.Pos.Reports.dll` | `Pos.Modules.Reports` | X/Z + يومية + أصناف + CSV |
| `Aronium.Workflow.dll` + موديول التخصيص المُحقن | `Pos.Modules.Workflow` | ضبط ساعة البداية من الواجهة |
| FastReport 2019.1 | `ReceiptPrinter` (FlowDocument) | انحراف معلن: محرك تجاري غير قابل لإعادة التوزيع |
| MetroChart | أعمدة WPF أصلية في لوحة الإدارة | الرسم المطلوب بسيط |
| بوابة توقيع `WinVerifyTrust` في Pos.Common | لا بوابة | الثنائيات من هذا المصدر مباشرة |
| `Lang/` (تعريب ملفات) | واجهة عربية أصلية RTL | الثقافة `ar-EG` بأرقام لاتينية |
| الإعدادات XML | جدول `Settings` | نفس المفاتيح المنطقية |

## سلوكيات مأخوذة حرفيًا من ترقيعنا السابق

1. فاتورة 06:59 مع بداية 07:00 → يوم عمل أمس (اختبار `BeforeStartHour_BelongsToYesterday`).
2. نافذة تقرير Z من `ToReal(from)` إلى `ToRealEnd(to)` (اختبار `RealWindow_CoversFullBusinessDay`).
3. حركات المخزون والتقارير تُجمع على `BusinessDate` لا الوقت الفعلي
   (اختبار `ReportsGroupByBusinessDate_NotByRealTime` — اختبار الانحدار للمشكلة الأصلية).
4. ترقيم الفواتير لكل يوم عمل من جديد (اختبار `DocumentNumbers_SequencePerBusinessDay`).
