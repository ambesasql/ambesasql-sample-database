using DrUalcman.SampleDatabase.Generator.Data.Reference;
using DrUalcman.SampleDatabase.Generator.Options;

namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>All the data of a scale, from the fixed seed: the same scale gives the same rows every time.</summary>
public static class SampleDataGenerator
{
    public static GeneratedDataSet Generate(SampleScale scale)
    {
        SampleGenerationContext context = new SampleGenerationContext(new SampleRandom(), ReferenceDataCatalog.Load(), ScaleVolumes.For(scale));
        PlacesGenerator.Generate(context);
        ClubsGenerator.Generate(context);
        CustomersGenerator.Generate(context);
        StaffGenerator.Generate(context);
        AccountsGenerator.Generate(context);
        CatalogueGenerator.Generate(context);
        PromotionsGenerator.Generate(context);
        DeliveryZonesGenerator.Generate(context);
        OrdersGenerator.Generate(context);
        AfterSalesGenerator.Generate(context);
        TournamentsGenerator.Generate(context);
        CustomerServiceGenerator.Generate(context);
        WebSystemGenerator.Generate(context);
        WarehousesGenerator.Generate(context);
        WarehouseOperationsGenerator.Generate(context);
        PleamarDataGenerator.Generate(context);
        return context.DataSet;
    }
}