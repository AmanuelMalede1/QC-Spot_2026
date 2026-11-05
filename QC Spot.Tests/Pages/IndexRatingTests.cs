using Microsoft.Extensions.Logging.Abstractions;
using QC_Spot.Pages;
using QC_Spot.Services;

namespace QC_Spot.Tests.Pages;

[TestClass]
public sealed class IndexRatingTests
{
    [TestMethod]
    public void UnknownReservationProducesRatingError()
    {
        var catalog = new SeededHomeGameCatalog();
        var store = new InMemoryQcSpotStore(catalog);
        var model = new IndexModel(new QcSpotMarketplace(store, catalog, NullLogger<QcSpotMarketplace>.Instance));
        model.Rating.ReservationId = Guid.NewGuid();
        model.Rating.Stars = 5;

        model.OnPostRate();

        Assert.IsFalse(model.ModelState.IsValid);
        StringAssert.Contains(string.Join(" ", model.ModelState.Values.SelectMany(value => value.Errors).Select(error => error.ErrorMessage)), "reservation");
    }
}
