# المعمارية

## تدفق يوم العمل (الميزة الأساسية)

```
            ┌──────────────────────────────────────────────┐
            │ الإعدادات: BusinessDayStartHour (0-23)       │
            └──────────────────────┬───────────────────────┘
                                   │ يقرأ عند كل استخدام
                                   ▼
   DateTime.Now ──► BusinessClock.Today ──► Session.BusinessDay
        │                  │                        │
        │                  │                        │
        ▼                  ▼                        ▼
  DateCreated        BusinessDate              كل الشاشات:
  (الوقت الفعلي)     (تُخزَّن على كل           فاتورة جديدة، لوحة
                     فاتورة/دفعة/حركة)         الإدارة، تقارير X/Z
                                   │
                                   ▼
        التقارير تفلتر بـ BusinessDate فقط:
        WHERE BusinessDate BETWEEN 'from' AND 'to'
        (لا DateTime.Today ولا دوال تاريخ SQL)
```

نافذة يوم العمل الحقيقي: `[businessDay 07:00 , businessDay+1 07:00)` عند بداية 07:00 —
تعاد من `BusinessClock.ToReal/ToRealEnd` وتُستخدم عند الحاجة لتصنيف الأوقات الفعلية.

## عقود الخدمات

| الواجهة | التنفيذ | المسؤولية |
| --- | --- | --- |
| `ISettingsStore` | `SettingsRepository` | مفاتيح القيم (بداية اليوم، اسم المتجر، عدادات الفواتير) |
| `IProductService` | `ProductRepository` | الأصناف والتصنيفات (CRUD + بحث بالباركود) |
| `IOrderService` | `OrderRepository` | إتمام/إلغاء الفواتير + حركات البيع + الترقيم اليومي |
| `IStockService` | `StockRepository` | الأرصدة، التوريد، الجرد، التسوية، السجل |
| `IReportService` | `ReportRepository` | X/Z، المبيعات اليومية، مبيعات الأصناف |

التسجيل في `App.OnStartup` عبر `ServiceLocator` (حاوية بسيطة بلا تبعيات خارجية).

## عقد الموديول

```csharp
public interface IModule
{
    string Title { get; }        // اسم زر التنقل
    string IconKey { get; }      // مفتاح أيقونة من الثيم
    int SortOrder { get; }       // ترتيب الظهور
    object CreateView();         // UserControl
    void OnStartup();            // تهيئة اختيارية
}
```

القشرة تمسح `Modules/*/*.dll` بـ `Assembly.LoadFrom`، تتجاهل أي مكتبة تالفة مع تسجيلها
في السجل (log4net → `Logs/pos.log`)، وتبني قائمة التنقل منها بعد شاشة البيع.

## مخطط قاعدة البيانات

| الجدول | أعمدة أساسية |
| --- | --- |
| `Settings` | Key, Value |
| `Category` | Id, Name, SortOrder |
| `Product` | Id, Name, Barcode, Price(شامل الضريبة), Cost, TaxPercent, CategoryId, Unit, IsActive |
| `SalesOrder` | Id, Number, **DateCreated**(فعلي), **BusinessDate**, Status, SubTotal, Discount, TaxTotal, Total |
| `OrderItem` | OrderId, ProductId, اسم/سعر لحظي, Qty, DiscountPercent, LineTotal, TaxAmount |
| `Payment` | OrderId, Method, Amount, Given, Change, **BusinessDate** |
| `StockMovement` | ProductId, Qty(مؤشرة), Type, **BusinessDate**, OrderId, Note |

المؤشرات: `SalesOrder(BusinessDate, Status)`، `Payment(BusinessDate)`، `StockMovement(ProductId, BusinessDate)`.

## نموذج المبالغ

الأسعار **شاملة الضريبة** (نموذج الأصل `UseTaxInclusiveSalesPrice=true`):
`TaxAmount = Gross - Gross/(1+VAT%)`، و`Total = SubTotal - Discount` ولا يقبل السالب.
