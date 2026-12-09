using System.Globalization;
using System.Text.Json;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

QuestPDF.Settings.License = LicenseType.Evaluation;

CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");

var invoice = JsonSerializer.Deserialize<Invoice>(
    File.ReadAllText("invoice.json"),
    new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

Document
    .Create(container => container.Page(page =>
    {
        page.Margin(2, Unit.Centimetre);

        page.Header().Element(ComposeHeader);

        page.Content().PaddingVertical(30).Element(ComposeContent);

        page.Footer().AlignCenter().Text(text =>
        {
            text.CurrentPageNumber();
            text.Span(" / ");
            text.TotalPages();
        });
    }))
    .GeneratePdfAndShow();
    //.GeneratePdf("invoice.pdf");
    //.ShowInCompanion(); // see more: https://www.questpdf.com/companion.html


void ComposeHeader(IContainer container)
{
    container.Row(row =>
    {
        row.RelativeItem().Column(column =>
        {
            column.Item()
                .Text($"Invoice #{invoice.InvoiceNumber}")
                .FontSize(20)
                .Bold()
                .FontColor(Colors.Blue.Darken1);

            column.Item()
                .ShowOnce()
                .PaddingTop(10)
                .Text(text =>
                {
                    text.Span("Issue date: ").Bold();
                    text.Span(invoice.IssueDate.ToString("MMMM d, yyyy"));
                });

            column.Item()
                .ShowOnce()
                .Text(text =>
                {
                    text.Span("Due date: ").Bold();
                    text.Span(invoice.DueDate.ToString("MMMM d, yyyy"));
                });
        });

        row.AutoItem().ShowOnce().Height(50).Image("logo.webp");
    });
}

void ComposeContent(IContainer container)
{
    container
        .Column(column =>
        {
            column.Item().Row(row =>
            {
                row.Spacing(50);

                row.RelativeItem().Element(c =>
                    ComposeAddress(c, "Invoice from", invoice.Seller));

                row.RelativeItem().Element(c =>
                    ComposeAddress(c, "Invoice to", invoice.Customer));
            });

            column.Item().Height(30);

            column.Item().Element(ComposeTable);

            column.Item().PaddingTop(15).Element(ComposeGrandTotal);

            column.Item()
                .ShowIf(!string.IsNullOrWhiteSpace(invoice.Comments))
                .PaddingTop(60)
                .PreventPageBreak()
                .Element(ComposeComments);

            column.Item()
                .ExtendVertical()
                .AlignBottom()
                .PaddingTop(30)
                .PreventPageBreak()
                .Element(ComposePayment);
        });
}

static void ComposeAddress(IContainer container, string title, Company company)
{
    container.Column(column =>
    {
        column.Item()
            .PaddingBottom(3)
            .BorderBottom(1)
            .PaddingBottom(5)
            .Text(title)
            .Bold();

        column.Item().Text(
            $"""
            {company.Name}
            {company.Street}
            {company.CityStateZip}
            Tax ID: {company.TaxId}
            """);
    });
}

void ComposeTable(IContainer container)
{
    container.Table(table =>
    {
        table.ColumnsDefinition(columns =>
        {
            columns.ConstantColumn(30);
            columns.RelativeColumn(3);
            columns.RelativeColumn();
            columns.RelativeColumn();
            columns.RelativeColumn();
        });

        table.Header(header =>
        {
            header.Cell().Element(HeaderCellStyle).Text("#");
            header.Cell().Element(HeaderCellStyle).Text("Product");
            header.Cell().Element(HeaderCellStyle).AlignRight().Text("Unit price");
            header.Cell().Element(HeaderCellStyle).AlignRight().Text("Quantity");
            header.Cell().Element(HeaderCellStyle).AlignRight().Text("Total");
        });

        foreach (var (index, product) in invoice.Products.Index())
        {
            table.Cell().Element(CellStyle).Text($"{index + 1}");
            table.Cell().Element(CellStyle).Text(product.Name);
            table.Cell().Element(CellStyle).AlignRight().Text($"{product.UnitPrice:C}");
            table.Cell().Element(CellStyle).AlignRight().Text($"{product.Quantity}");
            table.Cell().Element(CellStyle).AlignRight().Text($"{product.UnitPrice * product.Quantity:C}");
        }
    });

    static IContainer HeaderCellStyle(IContainer container) => container
        .DefaultTextStyle(x => x.Bold())
        .BorderBottom(1)
        .PaddingVertical(5);

    static IContainer CellStyle(IContainer container) => container
        .BorderBottom(1)
        .BorderColor(Colors.Grey.Lighten2)
        .PaddingVertical(5);
}

void ComposeGrandTotal(IContainer container)
{
    var grandTotal = invoice.Products.Sum(p => p.UnitPrice * p.Quantity);

    container
        .AlignRight()
        .Text($"Grand Total: {grandTotal:C}")
        .FontSize(14)
        .SemiBold();
}

void ComposeComments(IContainer container)
{
    container
        .Border(0.5f)
        .Background(Colors.Grey.Lighten3)
        .CornerRadius(10)
        .Padding(15)
        .Column(column =>
        {
            column.Spacing(5);
            column.Item().Text("Comments").Bold();
            column.Item().Text(invoice.Comments);
        });
}

void ComposePayment(IContainer container)
{
    container
        .Background(Colors.Blue.Lighten5)
        .CornerRadius(10)
        .Padding(15)
        .Row(row =>
        {
            row.RelativeItem()
                .DefaultTextStyle(x => x.FontColor(Colors.Blue.Darken4))
                .Column(column =>
                {
                    column.Item().PaddingBottom(10).Text("PAY VIA WIRE TRANSFER").Bold();

                    column.Item()
                        .Text(
                            $"""
                            Beneficiary: {invoice.Payment.Beneficiary}
                            Bank: {invoice.Payment.Bank}
                            Account: {invoice.Payment.Account}
                            Routing (US): {invoice.Payment.Routing}
                            SWIFT (International): {invoice.Payment.Swift}
                            Reference: Invoice #{invoice.InvoiceNumber}
                            """
                        )
                        .LineHeight(1.5f);
                });

            row.ConstantItem(140)
                .AlignBottom()
                .Hyperlink(invoice.Payment.Link)
                .Background(Colors.Blue.Darken1)
                .CornerRadius(6)
                .PaddingVertical(10)
                .AlignCenter()
                .Text("PAY NOW")
                .FontColor(Colors.White)
                .Bold();
        });
}

record Invoice(
    string InvoiceNumber,
    DateOnly IssueDate,
    DateOnly DueDate,
    Company Seller,
    Company Customer,
    string? Comments,
    List<Product> Products,
    Payment Payment);

record Company(string Name, string Street, string CityStateZip, string TaxId);

record Product(string Name, decimal UnitPrice, int Quantity);

record Payment(string Beneficiary, string Bank, string Account, string Routing, string Swift, string Link);
