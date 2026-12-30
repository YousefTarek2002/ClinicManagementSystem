using ClinicManagementSystem.Helpers;
using ClinicManagementSystem.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ClinicManagementSystem.Services
{
    // Renders an Invoice (with its Items/Payments/Patient already loaded)
    // into a printable A4 PDF using QuestPDF.
    public class InvoicePdfService
    {
        public byte[] GeneratePdf(Invoice invoice)
        {
            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(30);
                    page.DefaultTextStyle(x => x.FontSize(11));

                    page.Header().Column(col =>
                    {
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Column(c =>
                            {
                                c.Item().Text("نظام إدارة العيادات").FontSize(18).Bold();
                                c.Item().Text("فاتورة طبية").FontSize(12).FontColor(Colors.Grey.Darken1);
                            });
                            row.ConstantItem(150).AlignRight().Column(c =>
                            {
                                c.Item().Text($"رقم الفاتورة: {invoice.InvoiceNumber}").Bold();
                                c.Item().Text($"التاريخ: {invoice.InvoiceDate:yyyy/MM/dd}");
                                c.Item().Text($"الحالة: {invoice.Status.GetDisplayName()}");
                            });
                        });
                        col.Item().PaddingTop(10).LineHorizontal(1).LineColor(Colors.Grey.Lighten1);
                    });

                    page.Content().PaddingVertical(15).Column(col =>
                    {
                        col.Item().Text("بيانات المريض").Bold().FontSize(13);
                        col.Item().PaddingBottom(10).Row(row =>
                        {
                            row.RelativeItem().Text($"الاسم: {invoice.Patient?.FullName}");
                            row.RelativeItem().Text($"رقم الملف: {invoice.Patient?.MedicalRecordNumber}");
                        });

                        if (invoice.Appointment != null)
                        {
                            col.Item().PaddingBottom(10).Text(
                                $"الموعد المرتبط: {invoice.Appointment.AppointmentDateTime:yyyy/MM/dd hh:mm tt} - {invoice.Appointment.Doctor?.FullName}");
                        }

                        col.Item().PaddingTop(5).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(4);
                                columns.RelativeColumn(1);
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(2);
                            });

                            table.Header(header =>
                            {
                                header.Cell().Element(HeaderCell).Text("الوصف");
                                header.Cell().Element(HeaderCell).Text("الكمية");
                                header.Cell().Element(HeaderCell).Text("سعر الوحدة");
                                header.Cell().Element(HeaderCell).Text("الإجمالي");

                                static IContainer HeaderCell(IContainer c) =>
                                    c.DefaultTextStyle(x => x.Bold()).PaddingVertical(5)
                                        .BorderBottom(1).BorderColor(Colors.Black);
                            });

                            foreach (var item in invoice.Items)
                            {
                                table.Cell().Element(BodyCell).Text(item.Description);
                                table.Cell().Element(BodyCell).Text(item.Quantity.ToString());
                                table.Cell().Element(BodyCell).Text(item.UnitPrice.ToString("N2"));
                                table.Cell().Element(BodyCell).Text((item.Quantity * item.UnitPrice).ToString("N2"));
                            }

                            static IContainer BodyCell(IContainer c) =>
                                c.PaddingVertical(4).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2);
                        });

                        col.Item().PaddingTop(10).AlignLeft().Width(250).Column(totals =>
                        {
                            totals.Item().Row(r =>
                            {
                                r.RelativeItem().Text("الإجمالي");
                                r.RelativeItem().AlignRight().Text(invoice.TotalAmount.ToString("N2"));
                            });
                            totals.Item().Row(r =>
                            {
                                r.RelativeItem().Text("المدفوع");
                                r.RelativeItem().AlignRight().Text(invoice.TotalPaid.ToString("N2"));
                            });
                            totals.Item().PaddingTop(3).BorderTop(1).BorderColor(Colors.Black).Row(r =>
                            {
                                r.RelativeItem().Text("المتبقي").Bold();
                                r.RelativeItem().AlignRight().Text(invoice.Balance.ToString("N2")).Bold();
                            });
                        });

                        if (invoice.Payments.Any())
                        {
                            col.Item().PaddingTop(20).Text("سجل الدفعات").Bold().FontSize(13);
                            col.Item().Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn(2);
                                    columns.RelativeColumn(2);
                                    columns.RelativeColumn(2);
                                    columns.RelativeColumn(3);
                                });

                                table.Header(header =>
                                {
                                    header.Cell().Text("التاريخ").Bold();
                                    header.Cell().Text("المبلغ").Bold();
                                    header.Cell().Text("الطريقة").Bold();
                                    header.Cell().Text("رقم المرجع").Bold();
                                });

                                foreach (var p in invoice.Payments.OrderBy(p => p.PaymentDate))
                                {
                                    table.Cell().Text(p.PaymentDate.ToString("yyyy/MM/dd"));
                                    table.Cell().Text(p.Amount.ToString("N2"));
                                    table.Cell().Text(p.Method.GetDisplayName());
                                    table.Cell().Text(p.ReferenceNumber ?? "-");
                                }
                            });
                        }

                        if (!string.IsNullOrWhiteSpace(invoice.Notes))
                        {
                            col.Item().PaddingTop(15).Text($"ملاحظات: {invoice.Notes}").Italic();
                        }
                    });

                    page.Footer().AlignCenter().Text(text =>
                    {
                        text.Span("تم إنشاء هذه الفاتورة إلكترونياً من نظام إدارة العيادات").FontSize(9).FontColor(Colors.Grey.Darken1);
                    });
                });
            });

            return document.GeneratePdf();
        }
    }
}
