using DrUalcman.SampleDatabase.Generator.Schema;

namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>The three warehouses of the company, the same in both scales.</summary>
public static class WarehousesGenerator
{
    public static void Generate(SampleGenerationContext context)
    {
        GeneratedTable warehousesTable = context.DataSet.AddTable("Warehouses", SchemaPart.Warehouse, "Id", "Code", "Name", "City", "CountryCode", "Location");
        AddWarehouse(context, warehousesTable, "VLC", "Main warehouse", "Riba-roja de Túria", -0.5700, 39.5460);
        AddWarehouse(context, warehousesTable, "MAD", "Madrid warehouse", "Getafe", -3.7322, 40.3057);
        AddWarehouse(context, warehousesTable, "ZAZ", "Zaragoza logistics centre", "Zaragoza", -0.9800, 41.6200);
    }

    private static void AddWarehouse(SampleGenerationContext context, GeneratedTable warehousesTable, string code, string name, string city, double longitude, double latitude)
    {
        int warehouseId = warehousesTable.NextId;
        warehousesTable.AddRow(SqlLiteral.Integer(warehouseId), SqlLiteral.Text(code), SqlLiteral.Text(name), SqlLiteral.Text(city),
            SqlLiteral.Text("es"), SqlLiteral.Point(longitude, latitude));
        context.Warehouses.Add(new GeneratedWarehouse(warehouseId, code, longitude, latitude));
    }
}
