using System.Globalization;
using System.Reflection;
using ECommerceSaaS.Application.DTOs.Commerce;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Shared.Constants;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ECommerceSaaS.Infrastructure.Files;

public sealed class QuestPdfInvoiceRenderer : IInvoiceRenderer
{
    private const string Font = "Hind Siliguri";

    private static readonly string Forest = "#14382C";
    private static readonly string Muted = "#6B7A72";
    private static readonly string Line = "#E6EAE6";
    private static readonly string Ground = "#F6F7F4";
    private static readonly string Red = "#B42318";

    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    static QuestPdfInvoiceRenderer()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var assembly = Assembly.GetExecutingAssembly();

        foreach (var name in assembly.GetManifestResourceNames().Where(n => n.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase)))
        {
            using var stream = assembly.GetManifestResourceStream(name)!;
            FontManager.RegisterFontWithCustomName(Font, stream);
        }
    }

    public byte[] Render(InvoiceModel invoice) =>
        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(36);
                page.DefaultTextStyle(x => x.FontFamily(Font).FontSize(10).FontColor("#14211B"));

                page.Header().Element(c => Header(c, invoice));
                page.Content().PaddingTop(18).Element(c => Content(c, invoice));
                page.Footer().Element(Footer);
            });
        }).GeneratePdf();

    private static void Header(IContainer container, InvoiceModel invoice)
    {
        var shop = invoice.Shop;
        var branch = invoice.Branch;
        var address = Join(", ", branch?.AddressLine1 ?? shop.AddressLine1, branch?.AddressLine2 ?? shop.AddressLine2, branch?.City ?? shop.City);
        var phone = branch?.Phone ?? shop.Phone;

        container.Column(column =>
        {
            column.Item().Row(row =>
            {
                row.RelativeItem().Column(c =>
                {
                    c.Item().Text(shop.Name).FontSize(20).SemiBold().FontColor(Forest);

                    if (!string.IsNullOrWhiteSpace(shop.NameBn))
                    {
                        c.Item().Text(shop.NameBn).FontSize(13).FontColor(Forest);
                    }

                    if (branch is not null && !string.Equals(branch.Name, shop.Name, StringComparison.OrdinalIgnoreCase))
                    {
                        c.Item().PaddingTop(4).Text(Pair(branch.Name, branch.NameBn)).FontColor(Muted);
                    }

                    if (address.Length > 0)
                    {
                        c.Item().Text(address).FontColor(Muted);
                    }

                    if (!string.IsNullOrWhiteSpace(phone))
                    {
                        c.Item().Text(phone).FontColor(Muted);
                    }
                });

                row.ConstantItem(200).AlignRight().Column(c =>
                {
                    c.Item().AlignRight().Text("INVOICE").FontSize(22).Bold().FontColor(Forest).LetterSpacing(0.08f);
                    c.Item().AlignRight().Text("চালান").FontSize(13).FontColor(Forest);
                    c.Item().PaddingTop(6).AlignRight().Text(invoice.Order.OrderNo).FontSize(12).SemiBold();
                    c.Item().AlignRight().Text(invoice.OrderDateLocal.ToString("d MMM yyyy, h:mm tt", Culture)).FontColor(Muted);
                });
            });

            column.Item().PaddingTop(12).LineHorizontal(1.5f).LineColor(Forest);
        });
    }

    private static void Content(IContainer container, InvoiceModel invoice)
    {
        var order = invoice.Order;

        container.Column(column =>
        {
            column.Spacing(14);

            column.Item().Row(row =>
            {
                row.RelativeItem().Element(c => Party(c, "Bill to", "গ্রাহক", order));
                row.ConstantItem(24);
                row.RelativeItem().Element(c => Terms(c, order));
            });

            column.Item().Element(c => Lines(c, order));

            column.Item().AlignRight().Width(250).Element(c => Totals(c, order));

            if (!string.IsNullOrWhiteSpace(order.Notes))
            {
                column.Item().Background(Ground).Padding(10).Column(c =>
                {
                    c.Item().Text(Pair("Note", "নোট")).FontSize(8).FontColor(Muted).LetterSpacing(0.06f);
                    c.Item().Text(order.Notes);
                });
            }

            column.Item().PaddingTop(8).AlignCenter().Text(t =>
            {
                t.Span("Thank you for shopping with us · ").FontColor(Muted);
                t.Span("আমাদের সাথে কেনাকাটার জন্য ধন্যবাদ").FontColor(Muted);
            });
        });
    }

    private static void Party(IContainer container, string label, string labelBn, OrderResponse order)
    {
        var s = order.Shipping;

        container.Column(c =>
        {
            c.Item().Text(Pair(label, labelBn)).FontSize(8).FontColor(Muted).LetterSpacing(0.06f);
            c.Item().PaddingTop(3).Text(string.IsNullOrWhiteSpace(s.Name) ? order.CustomerName : s.Name).SemiBold();
            c.Item().Text(string.IsNullOrWhiteSpace(s.Phone) ? order.CustomerPhone ?? string.Empty : s.Phone);
            c.Item().Text(order.Channel == OrderChannel.Counter ? Pair("Bought at the shop", "দোকান থেকে কেনা") : Join(", ", s.AddressLine1, s.AddressLine2, s.Area, s.City, s.PostalCode)).FontColor(Muted);
        });
    }

    private static void Terms(IContainer container, OrderResponse order)
    {
        var paid = order.Payment?.PaidAmount ?? 0m;
        var due = Math.Max(0m, order.TotalAmount - paid);

        var method = order.PaymentMethod == PaymentMethod.Online ? ("Paid online", "অনলাইনে পরিশোধিত") : order.Channel == OrderChannel.Counter ? ("Cash", "নগদ") : ("Cash on delivery", "ক্যাশ অন ডেলিভারি");
        var standing = order.PaymentStatus switch
        {
            PaymentStatus.Paid => ("Paid", "পরিশোধিত"),
            PaymentStatus.PartiallyPaid => ($"Paid {Money(paid)} · due {Money(due)}", $"{Money(paid)} পরিশোধিত · {Money(due)} বাকি"),
            PaymentStatus.Refunded => ("Refunded", "ফেরত দেওয়া হয়েছে"),
            _ => ($"Due {Money(due)}", $"{Money(due)} বাকি"),
        };

        container.Column(c =>
        {
            c.Item().Text(Pair("Payment", "পেমেন্ট")).FontSize(8).FontColor(Muted).LetterSpacing(0.06f);
            c.Item().PaddingTop(3).Text(Pair(method.Item1, method.Item2)).SemiBold();
            c.Item().Text(Pair(standing.Item1, standing.Item2)).FontColor(order.PaymentStatus == PaymentStatus.Paid ? Forest : Red);
            c.Item().PaddingTop(6).Text(Pair("Status", "অবস্থা")).FontSize(8).FontColor(Muted).LetterSpacing(0.06f);
            c.Item().PaddingTop(3).Text(Pair(StatusEn(order.Status), StatusBn(order.Status)));
        });
    }

    private static void Lines(IContainer container, OrderResponse order)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.ConstantColumn(22);
                columns.RelativeColumn(5);
                columns.RelativeColumn(1.3f);
                columns.RelativeColumn(1.6f);
                columns.RelativeColumn(1.8f);
            });

            table.Header(header =>
            {
                header.Cell().Element(HeadCell).Text("#");
                header.Cell().Element(HeadCell).Text(Pair("Item", "পণ্য"));
                header.Cell().Element(HeadCell).AlignRight().Text(Pair("Qty", "পরিমাণ"));
                header.Cell().Element(HeadCell).AlignRight().Text(Pair("Rate", "দর"));
                header.Cell().Element(HeadCell).AlignRight().Text(Pair("Amount", "মোট"));
            });

            var n = 0;

            foreach (var row in order.Rows)
            {
                n++;
                var name = Join(" ", row.ItemName, row.VariantName);
                var nameBn = Join(" ", row.ItemNameBn, row.VariantNameBn);

                table.Cell().Element(BodyCell).Text(n.ToString(Culture)).FontColor(Muted);
                table.Cell().Element(BodyCell).Column(c =>
                {
                    c.Item().Text(name);

                    if (nameBn.Length > 0 && !string.Equals(nameBn, name, StringComparison.Ordinal))
                    {
                        c.Item().Text(nameBn).FontSize(9).FontColor(Muted);
                    }
                });
                table.Cell().Element(BodyCell).AlignRight().Text(Qty(row.Quantity));
                table.Cell().Element(BodyCell).AlignRight().Text(Money(row.Rate));
                table.Cell().Element(BodyCell).AlignRight().Text(Money(row.LineTotal)).SemiBold();
            }
        });
    }

    private static void Totals(IContainer container, OrderResponse order)
    {
        container.Column(c =>
        {
            c.Item().Element(x => TotalRow(x, Pair("Subtotal", "উপমোট"), Money(order.SubTotal)));

            if (order.DiscountAmount > 0)
            {
                var label = string.IsNullOrWhiteSpace(order.CouponCode) ? Pair("Discount", "ছাড়") : $"{Pair("Discount", "ছাড়")} ({order.CouponCode})";
                c.Item().Element(x => TotalRow(x, label, "-" + Money(order.DiscountAmount)));
            }

            if (order.TaxAmount > 0)
            {
                c.Item().Element(x => TotalRow(x, Pair("Tax", "কর"), Money(order.TaxAmount)));
            }

            if (order.Channel != OrderChannel.Counter)
            {
                c.Item().Element(x => TotalRow(x, Pair("Delivery", "ডেলিভারি"), order.DeliveryCharge > 0 ? Money(order.DeliveryCharge) : Pair("Free", "ফ্রি")));
            }

            c.Item().PaddingTop(4).LineHorizontal(1).LineColor(Forest);
            c.Item().PaddingTop(4).Row(row =>
            {
                row.RelativeItem().Text(Pair("Total", "সর্বমোট")).FontSize(12).Bold().FontColor(Forest);
                row.RelativeItem().AlignRight().Text(Money(order.TotalAmount)).FontSize(12).Bold().FontColor(Forest);
            });
        });
    }

    private static void TotalRow(IContainer container, string label, string value) =>
        container.PaddingVertical(2).Row(row =>
        {
            row.RelativeItem().Text(label).FontColor(Muted);
            row.RelativeItem().AlignRight().Text(value);
        });

    private static void Footer(IContainer container) =>
        container.AlignCenter().Text(text =>
        {
            text.DefaultTextStyle(x => x.FontSize(8).FontColor(Muted));
            text.Span("Page ");
            text.CurrentPageNumber();
            text.Span(" of ");
            text.TotalPages();
        });

    private static IContainer HeadCell(IContainer container) =>
        container.Background(Ground).BorderBottom(1).BorderColor(Line).PaddingVertical(6).PaddingHorizontal(6)
            .DefaultTextStyle(x => x.FontSize(8).SemiBold().FontColor(Muted).LetterSpacing(0.06f));

    private static IContainer BodyCell(IContainer container) =>
        container.BorderBottom(1).BorderColor(Line).PaddingVertical(6).PaddingHorizontal(6);

    private static string Pair(string en, string? bn) => string.IsNullOrWhiteSpace(bn) ? en : $"{en} · {bn}";

    private static string Money(decimal amount) => "৳" + amount.ToString(amount == Math.Truncate(amount) ? "#,##0" : "#,##0.00", Culture);

    private static string Qty(decimal quantity) => quantity.ToString(quantity == Math.Truncate(quantity) ? "0" : "0.##", Culture);

    private static string Join(string separator, params string?[] parts) =>
        string.Join(separator, parts.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p!.Trim()));

    private static string StatusEn(byte status) => status switch
    {
        OrderStatus.OutForDelivery => "Out for delivery",
        OrderStatus.Delivered or OrderStatus.Completed => "Delivered",
        OrderStatus.Cancelled => "Cancelled",
        OrderStatus.Returned => "Returned",
        OrderStatus.Shipped => "On its way",
        _ => "Being prepared",
    };

    private static string StatusBn(byte status) => status switch
    {
        OrderStatus.OutForDelivery => "ডেলিভারির পথে",
        OrderStatus.Delivered or OrderStatus.Completed => "ডেলিভারি হয়েছে",
        OrderStatus.Cancelled => "বাতিল",
        OrderStatus.Returned => "ফেরত",
        OrderStatus.Shipped => "পথে আছে",
        _ => "প্রস্তুত হচ্ছে",
    };
}
