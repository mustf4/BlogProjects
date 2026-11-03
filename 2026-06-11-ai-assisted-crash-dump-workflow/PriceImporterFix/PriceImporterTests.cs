using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public class PriceImporterTests
{
    // Reproduces E3: a header line in a supplier file.
    [Fact]
    public async Task Header_line_is_rejected_instead_of_failing_the_batch()
    {
        PriceImporter importer = new PriceImporter(NullLogger<PriceImporter>.Instance);
        int rejected = await importer.ImportAsync(["sku;price", "SKU-1003;12.00"]);
        Assert.Equal(1, rejected);
        Assert.Equal(1, importer.Count);
    }

    [Fact]
    public async Task Decimal_comma_is_rejected_instead_of_misread()
    {
        PriceImporter importer = new PriceImporter(NullLogger<PriceImporter>.Instance);
        Assert.Equal(1, await importer.ImportAsync(["SKU-1004;7,25"]));
    }
}
