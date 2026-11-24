using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Primitives;
using QC_Spot.Pages;
using QC_Spot.Services;

namespace QC_Spot.Tests.Pages;

[TestClass]
public sealed class IndexRatingTests
{
    [TestMethod]
    public async Task UnknownReservationProducesRatingError()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var marketplace = new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance);
        var model = IndexCancellationTests.CreatePageModel(marketplace, new Dictionary<string, StringValues>
        {
            ["Rating.ReservationId"] = Guid.NewGuid().ToString(),
            ["Rating.Stars"] = "5"
        });

        await model.OnPostRateAsync();

        Assert.IsFalse(model.ModelState.IsValid);
        StringAssert.Contains(string.Join(" ", model.ModelState.Values.SelectMany(value => value.Errors).Select(error => error.ErrorMessage)), "reservation");
    }
}
