using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Pos.Core;
using Pos.Core.Models;

namespace Pos.Toolkit
{
    /// <summary>
    /// Receipt and report printing over the native WPF FlowDocument pipeline (no third-party
    /// reporting engine). Documents render right-to-left with Arabic labels.
    /// </summary>
    public static class ReceiptPrinter
    {
        public static string StoreName
        {
            get { return ServiceLocator.Get<ISettingsStore>().GetString("StoreName", "أرونيوم"); }
        }

        private static FontFamily Font { get { return new FontFamily("Segoe UI"); } }

        public static void Print(Order order)
        {
            var doc = new FlowDocument();
            doc.FlowDirection = FlowDirection.RightToLeft;
            doc.FontFamily = Font;
            doc.PagePadding = new Thickness(40);
            doc.ColumnWidth = double.PositiveInfinity;

            AddHeader(doc, "فاتورة مبيعات");
            AddParagraph(doc, "رقم الفاتورة: " + order.Number);
            AddParagraph(doc, string.Format("يوم العمل: {0:yyyy-MM-dd}   |   الوقت: {1:yyyy-MM-dd HH:mm}",
                order.BusinessDate, order.DateCreated));
            if (!string.IsNullOrWhiteSpace(order.CustomerName))
                AddParagraph(doc, "العميل: " + order.CustomerName);

            var table = new Table { CellSpacing = 0 };
            table.Columns.Add(new TableColumn { Width = new GridLength(2, GridUnitType.Star) });
            table.Columns.Add(new TableColumn { Width = new GridLength(60) });
            table.Columns.Add(new TableColumn { Width = new GridLength(90) });
            table.Columns.Add(new TableColumn { Width = new GridLength(100) });
            var headerRow = AddRow(table, new[] { "الصنف", "كمية", "السعر", "الإجمالي" }, true);
            table.RowGroups[0].Rows.Add(headerRow);
            foreach (OrderItem item in order.Items)
            {
                table.RowGroups[0].Rows.Add(AddRow(table, new[]
                {
                    item.ProductName,
                    item.Qty.ToString("0.###"),
                    item.UnitPrice.ToString("N2"),
                    item.LineTotal.ToString("N2")
                }, false));
            }
            doc.Blocks.Add(table);

            AddSeparator(doc);
            AddParagraph(doc, "الإجمالي الفرعي: " + order.SubTotal.ToString("N2"));
            if (order.Discount > 0m)
                AddParagraph(doc, "الخصم: " + order.Discount.ToString("N2"));
            AddParagraph(doc, "الضريبة (متضمنة): " + order.TaxTotal.ToString("N2"));
            AddBigLine(doc, "الإجمالي المستحق: " + order.Total.ToString("N2") + " ج.م");

            if (order.Payment != null)
            {
                AddParagraph(doc, "طريقة الدفع: " + order.Payment.MethodName);
                if (order.Payment.Method == PaymentMethod.Cash)
                {
                    AddParagraph(doc, "المدفوع نقداً: " + order.Payment.Given.ToString("N2"));
                    AddParagraph(doc, "الباقي: " + order.Payment.Change.ToString("N2"));
                }
            }

            AddParagraph(doc, "شكراً لزيارتكم");
            ShowPrintDialog(doc);
        }

        public static void PrintDayReport(DayReport report, string title)
        {
            var doc = new FlowDocument();
            doc.FlowDirection = FlowDirection.RightToLeft;
            doc.FontFamily = Font;
            doc.PagePadding = new Thickness(40);
            doc.ColumnWidth = double.PositiveInfinity;

            AddHeader(doc, title);
            AddParagraph(doc, "يوم العمل: " + report.BusinessDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            AddParagraph(doc, "عدد الفواتير: " + report.OrderCount.ToString("N0"));
            AddSeparator(doc);
            AddParagraph(doc, "الإجمالي قبل الخصم: " + report.Gross.ToString("N2"));
            AddParagraph(doc, "الخصومات: " + report.Discounts.ToString("N2"));
            AddParagraph(doc, "الضريبة: " + report.Tax.ToString("N2"));
            AddBigLine(doc, "صافي المبيعات: " + report.Net.ToString("N2") + " ج.م");
            AddSeparator(doc);
            AddParagraph(doc, "نقدي: " + report.Cash.ToString("N2"));
            AddParagraph(doc, "بطاقة: " + report.Card.ToString("N2"));
            AddParagraph(doc, StoreName);
            ShowPrintDialog(doc);
        }

        // ---- document builders --------------------------------------------------

        private static void AddHeader(FlowDocument doc, string title)
        {
            var p = new Paragraph(new Run(title))
            {
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 8)
            };
            var store = new Paragraph(new Run(StoreName))
            {
                FontSize = 14,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 4)
            };
            doc.Blocks.Add(store);
            doc.Blocks.Add(p);
        }

        private static void AddParagraph(FlowDocument doc, string text)
        {
            doc.Blocks.Add(new Paragraph(new Run(text)) { Margin = new Thickness(0, 2, 0, 2) });
        }

        private static void AddBigLine(FlowDocument doc, string text)
        {
            doc.Blocks.Add(new Paragraph(new Run(text))
            {
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 6, 0, 6)
            });
        }

        private static void AddSeparator(FlowDocument doc)
        {
            var p = new Paragraph(new Run(new string('-', 46))) { Foreground = Brushes.Gray };
            doc.Blocks.Add(p);
        }

        private static TableRow AddRow(Table table, string[] cells, bool isHeader)
        {
            var row = new TableRow();
            foreach (string cell in cells)
            {
                var paragraph = new Paragraph(new Run(cell))
                {
                    Margin = new Thickness(2),
                    FontWeight = isHeader ? FontWeights.Bold : FontWeights.Normal
                };
                var cellBlock = new TableCell(paragraph);
                if (isHeader)
                    cellBlock.Background = Brushes.Gainsboro;
                row.Cells.Add(cellBlock);
            }
            return row;
        }

        private static void ShowPrintDialog(FlowDocument doc)
        {
            var dialog = new PrintDialog();
            if (dialog.ShowDialog() == true)
                dialog.PrintDocument(((IDocumentPaginatorSource)doc).DocumentPaginator, "POS");
        }
    }
}
