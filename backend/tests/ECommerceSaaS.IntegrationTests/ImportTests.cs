using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ClosedXML.Excel;

namespace ECommerceSaaS.IntegrationTests;

[Collection("api")]
public sealed class ImportTests
{
    private readonly ApiFactory _factory;

    public ImportTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task The_item_sheet_makes_items_categories_units_and_opening_stock_and_names_its_bad_rows()
    {
        var owner = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);
        var tag = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();

        var template = await owner.GetAsync("/api/imports/items/template");
        Assert.Equal(HttpStatusCode.OK, template.StatusCode);
        Assert.Contains("spreadsheetml", template.Content.Headers.ContentType!.MediaType);

        var sheet = Workbook(
            ["Code", "Name", "NameBn", "Category", "Brand", "Unit", "Barcode", "SellingPrice", "Mrp", "PurchasePrice", "SellableOnline", "OpeningQty"],
            [null, $"Import Rice {tag}", "আমদানি চাল", $"Sheet Cat {tag}", $"Sheet Brand {tag}", "kg", $"890{tag}1", 90, 100, 80, "yes", 25],
            [null, $"Import Salt {tag}", null, $"Sheet Cat {tag}", null, "pkt", null, 35, null, 30, "no", null],
            [null, $"Pencil {tag}", null, $"Sheet Cat {tag}", null, "pc", null, 12, null, null, "yes", 3],
            [null, $"Broken {tag}", null, $"Sheet Cat {tag}", null, "pc", null, "abc", null, null, "yes", null],
            [null, $"No category {tag}", null, null, null, "pc", null, 10, null, null, "yes", null],
            [$"NOSUCH-{tag}", $"Unknown code {tag}", null, $"Sheet Cat {tag}", null, "pc", null, 10, null, null, "yes", null]);

        var result = await UploadAsync<ImportResultRow>(owner, "/api/imports/items", sheet);

        Assert.Equal(3, result.Created);
        Assert.Equal(0, result.Updated);
        Assert.Equal(3, result.Failed);
        Assert.Contains(result.Errors, e => e.Row == 5 && e.Message.Contains("SellingPrice"));
        Assert.Contains(result.Errors, e => e.Row == 6 && e.Message.Contains("Category"));
        Assert.Contains(result.Errors, e => e.Row == 7 && e.Message.Contains($"NOSUCH-{tag}"));
        Assert.Equal(2, result.StockLines);

        var page = await owner.GetFromJsonAsync<Envelope<PagePayload<ItemRow>>>($"/api/items?pageSize=100&search={tag}", ApiFactory.Json);
        var rice = page!.Data!.Items.Single(i => i.Name == $"Import Rice {tag}");
        Assert.StartsWith("ITM-", rice.Code);
        Assert.Equal($"Sheet Cat {tag}", rice.CategoryName);
        Assert.Equal("kg", rice.UnitShortName);
        Assert.Equal(90m, rice.Price);
        Assert.Equal(100m, rice.Mrp);
        Assert.Contains(page.Data.Items, i => i.Name == $"Pencil {tag}" && i.Code.StartsWith("ITM-"));
        var salt = page.Data.Items.Single(i => i.Name == $"Import Salt {tag}");
        Assert.StartsWith("ITM-", salt.Code);
        Assert.False(salt.IsSellableOnline);
        Assert.Equal(35m, salt.Mrp);

        var byBarcode = await owner.GetAsync($"/api/items/barcode/890{tag}1");
        Assert.Equal(HttpStatusCode.OK, byBarcode.StatusCode);

        var levels = (await owner.GetFromJsonAsync<Envelope<IReadOnlyList<StockRow>>>($"/api/stock/item/{rice.ItemId}", ApiFactory.Json))!.Data!;
        Assert.Equal(25m, levels.Sum(l => l.AvailableQuantity));

        var again = Workbook(["Code", "Name", "Category", "Unit", "SellingPrice"], [rice.Code, $"Import Rice {tag} (new)", $"Sheet Cat {tag}", "kg", 95]);
        var second = await UploadAsync<ImportResultRow>(owner, "/api/imports/items", again);
        Assert.Equal(1, second.Updated);
        var detail = (await owner.GetFromJsonAsync<Envelope<ItemDetailRowX>>($"/api/items/{rice.ItemId}", ApiFactory.Json))!.Data!;
        Assert.Equal($"890{tag}1", detail.Barcode);
        Assert.Equal(95m, detail.CatalogPrice);
        Assert.Equal(100m, detail.Item.Mrp);
    }

    [Fact]
    public async Task The_morning_price_sheet_comes_prefilled_and_every_change_is_kept_in_the_history()
    {
        var owner = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);
        var tag = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();

        await UploadAsync<ImportResultRow>(owner, "/api/imports/items", Workbook(
            ["Name", "Category", "Unit", "SellingPrice", "Barcode"],
            [$"Onion {tag}", "Vegetables", "kg", 70, $"777{tag}"]));
        var onion = (await owner.GetFromJsonAsync<Envelope<PagePayload<ItemRow>>>($"/api/items?pageSize=100&search=Onion {tag}", ApiFactory.Json))!.Data!.Items.Single();
        var itemId = onion.ItemId;

        var bytes = await owner.GetByteArrayAsync("/api/imports/prices/template");
        using (var workbook = new XLWorkbook(new MemoryStream(bytes)))
        {
            var rows = workbook.Worksheet("Prices").RowsUsed().Skip(1).ToList();
            var mine = rows.Single(r => r.Cell(1).GetString() == onion.Code);
            Assert.Equal(70, mine.Cell(5).GetDouble());
        }

        var day1 = await UploadAsync<ImportResultRow>(owner, "/api/imports/prices", Workbook(["Code", "SellingPrice"], [onion.Code, 75]));
        Assert.Equal(1, day1.Updated);
        var day2 = await UploadAsync<ImportResultRow>(owner, "/api/imports/prices", Workbook(["Barcode", "SellingPrice", "Mrp"], [$"777{tag}", 72, 80]));
        Assert.Equal(1, day2.Updated);
        var day3 = await UploadAsync<ImportResultRow>(owner, "/api/imports/prices", Workbook(["Code", "SellingPrice"], [onion.Code, 72], ["NOSUCH-CODE", 5]));
        Assert.Equal(1, day3.Unchanged);
        Assert.Equal(1, day3.Failed);

        var history = (await owner.GetFromJsonAsync<Envelope<IReadOnlyList<PriceHistoryRow>>>($"/api/items/{itemId}/price-history", ApiFactory.Json))!.Data!;
        Assert.Equal(3, history.Count);
        Assert.Equal(72m, history[0].NewSellingPrice);
        Assert.Equal(75m, history[0].OldSellingPrice);
        Assert.Equal("import", history[0].Source);
        Assert.Equal(70m, history[1].OldSellingPrice);
        Assert.Null(history[2].OldSellingPrice);
        Assert.Equal(70m, history[2].NewSellingPrice);

        var detail = (await owner.GetFromJsonAsync<Envelope<ItemDetailRowX>>($"/api/items/{itemId}", ApiFactory.Json))!.Data!;
        var edit = await owner.PutAsJsonAsync($"/api/items/{itemId}", new
        {
            name = detail.Item.Name, categoryId = detail.Item.CategoryId, brandId = detail.BrandId, unitId = detail.UnitId,
            sellingPrice = 74, mrp = 80, purchasePrice = 0, taxPercentage = 0, isSellableOnline = true, reorderLevel = 0, isActive = true,
        });
        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);
        history = (await owner.GetFromJsonAsync<Envelope<IReadOnlyList<PriceHistoryRow>>>($"/api/items/{itemId}/price-history", ApiFactory.Json))!.Data!;
        Assert.Equal(4, history.Count);
        Assert.Equal("manual", history[0].Source);
        Assert.Equal(74m, history[0].NewSellingPrice);

        var costOnly = await owner.PutAsJsonAsync($"/api/items/{itemId}", new
        {
            name = detail.Item.Name, categoryId = detail.Item.CategoryId, brandId = detail.BrandId, unitId = detail.UnitId,
            sellingPrice = 74, mrp = 80, purchasePrice = 60, taxPercentage = 0, isSellableOnline = true, reorderLevel = 0, isActive = true,
        });
        Assert.Equal(HttpStatusCode.OK, costOnly.StatusCode);
        history = (await owner.GetFromJsonAsync<Envelope<IReadOnlyList<PriceHistoryRow>>>($"/api/items/{itemId}/price-history", ApiFactory.Json))!.Data!;
        Assert.Equal(5, history.Count);
        Assert.Equal(60m, history[0].NewPurchasePrice);
        Assert.Equal(74m, history[0].NewSellingPrice);
    }

    [Fact]
    public async Task A_file_that_is_not_a_workbook_is_refused_kindly()
    {
        var owner = await _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);

        using var form = new MultipartFormDataContent();
        var content = new ByteArrayContent("code,name\nX,Y"u8.ToArray());
        content.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        form.Add(content, "file", "items.csv");

        var response = await owner.PostAsync("/api/imports/items", form);
        var body = await response.Content.ReadFromJsonAsync<Envelope<object>>(ApiFactory.Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(".xlsx", body!.Message + string.Join(" ", body.Errors?.Select(e => e.Message) ?? []));
    }

    private static byte[] Workbook(string[] headers, params object?[][] rows)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Items");

        for (var c = 0; c < headers.Length; c++)
        {
            sheet.Cell(1, c + 1).Value = headers[c];
        }

        for (var r = 0; r < rows.Length; r++)
        {
            for (var c = 0; c < rows[r].Length; c++)
            {
                var value = rows[r][c];
                var cell = sheet.Cell(r + 2, c + 1);

                switch (value)
                {
                    case null: break;
                    case int i: cell.Value = i; break;
                    case decimal d: cell.Value = d; break;
                    default: cell.Value = value.ToString(); break;
                }
            }
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        return stream.ToArray();
    }

    private static async Task<T> UploadAsync<T>(HttpClient client, string url, byte[] xlsx)
    {
        using var form = new MultipartFormDataContent();
        var content = new ByteArrayContent(xlsx);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        form.Add(content, "file", "upload.xlsx");

        var response = await client.PostAsync(url, form);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{url} -> {(int)response.StatusCode}: {text}");

        return System.Text.Json.JsonSerializer.Deserialize<Envelope<T>>(text, ApiFactory.Json)!.Data!;
    }
}

public sealed record ImportResultRow(int Created, int Updated, int Unchanged, int Failed, int StockLines, IReadOnlyList<ImportErrorRow> Errors);

public sealed record ImportErrorRow(int Row, string Message);

public sealed record PriceHistoryRow(int BranchId, decimal? OldSellingPrice, decimal NewSellingPrice, decimal? NewPurchasePrice, string Source);

public sealed record ItemDetailRowX(ItemRow Item, int BrandId, int UnitId, string? Barcode, decimal CatalogPrice);
