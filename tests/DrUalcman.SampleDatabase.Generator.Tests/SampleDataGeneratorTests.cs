using DrUalcman.SampleDatabase.Generator.Data;
using DrUalcman.SampleDatabase.Generator.Data.Generators;
using DrUalcman.SampleDatabase.Generator.Options;

namespace DrUalcman.SampleDatabase.Generator.Tests;

public sealed class SampleDataGeneratorTests
{
    [Fact]
    public void TheSameSeedGivesTheSameDataRowByRow()
    {
        GeneratedDataSet firstDataSet = SampleDataGenerator.Generate(SampleScale.Small);
        GeneratedDataSet secondDataSet = SampleDataGenerator.Generate(SampleScale.Small);

        Assert.Equal(firstDataSet.Tables.Select(table => table.TableName), secondDataSet.Tables.Select(table => table.TableName));
        foreach (GeneratedTable firstTable in firstDataSet.Tables)
        {
            GeneratedTable secondTable = secondDataSet.Table(firstTable.TableName);
            Assert.Equal(firstTable.Rows.Count, secondTable.Rows.Count);
            for (int rowIndex = 0; rowIndex < firstTable.Rows.Count; rowIndex++)
            {
                Assert.Equal(firstTable.Rows[rowIndex], secondTable.Rows[rowIndex]);
            }
        }
    }

    [Fact]
    public void SmallHasTheRowsOfItsVolumesAndTheSameReferenceTablesAsFull()
    {
        GeneratedDataSet dataSet = SampleDataGenerator.Generate(SampleScale.Small);
        ScaleVolumes volumes = ScaleVolumes.For(SampleScale.Small);

        Assert.Equal(30, dataSet.Table("Countries").Rows.Count);
        Assert.Equal(180, dataSet.Table("Cities").Rows.Count);
        Assert.Equal(24, dataSet.Table("Shops").Rows.Count);
        Assert.Equal(8, dataSet.Table("Departments").Rows.Count);
        Assert.Equal(volumes.Clubs, dataSet.Table("Clubs").Rows.Count);
        Assert.Equal(volumes.Customers, dataSet.Table("Customers").Rows.Count);
        Assert.Equal(volumes.Employees, dataSet.Table("Employees").Rows.Count);
        Assert.Equal(volumes.CustomerAccounts + volumes.StaffAccounts, dataSet.Table("Accounts").Rows.Count);
        Assert.Equal(volumes.Clubs + volumes.Customers + 24, dataSet.Table("Addresses").Rows.Count);
    }

    [Fact]
    public void EveryRelationPointsToARowGeneratedBeforeIt()
    {
        GeneratedDataSet dataSet = SampleDataGenerator.Generate(SampleScale.Small);

        AssertPointsTo(dataSet, "Addresses", "City", "Cities");
        AssertPointsTo(dataSet, "Clubs", "City", "Cities");
        AssertPointsTo(dataSet, "Clubs", "Address", "Addresses");
        AssertPointsTo(dataSet, "Customers", "Club", "Clubs");
        AssertPointsTo(dataSet, "Customers", "Address", "Addresses");
        AssertPointsTo(dataSet, "Shops", "City", "Cities");
        AssertPointsTo(dataSet, "Shops", "Address", "Addresses");
        AssertPointsTo(dataSet, "Employees", "Department", "Departments");
        AssertPointsTo(dataSet, "Employees", "Shop", "Shops");
        AssertPointsTo(dataSet, "Employees", "Manager", "Employees");
        AssertPointsTo(dataSet, "Accounts", "Customer", "Customers");
        AssertPointsTo(dataSet, "Accounts", "Employee", "Employees");
    }

    [Fact]
    public void EveryAddressHasExactlyOneOwner()
    {
        GeneratedDataSet dataSet = SampleDataGenerator.Generate(SampleScale.Small);
        List<string> ownedAddressIds = ValuesOf(dataSet, "Clubs", "Address")
            .Concat(ValuesOf(dataSet, "Customers", "Address"))
            .Concat(ValuesOf(dataSet, "Shops", "Address"))
            .ToList();

        Assert.Equal(dataSet.Table("Addresses").Rows.Count, ownedAddressIds.Count);
        Assert.Equal(ownedAddressIds.Count, ownedAddressIds.Distinct().Count());
    }

    [Fact]
    public void EveryAccountHasEitherACustomerOrAnEmployeeAndAUniqueEmail()
    {
        GeneratedTable accountsTable = SampleDataGenerator.Generate(SampleScale.Small).Table("Accounts");
        int customerPosition = ColumnPosition(accountsTable, "Customer");
        int employeePosition = ColumnPosition(accountsTable, "Employee");
        int emailPosition = ColumnPosition(accountsTable, "Email");

        foreach (IReadOnlyList<string> accountRow in accountsTable.Rows)
        {
            Assert.True((accountRow[customerPosition] == SqlLiteral.NULL) != (accountRow[employeePosition] == SqlLiteral.NULL));
        }
        Assert.Equal(accountsTable.Rows.Count, accountsTable.Rows.Select(accountRow => accountRow[emailPosition].ToLowerInvariant()).Distinct().Count());
    }

    private static void AssertPointsTo(GeneratedDataSet dataSet, string tableName, string columnName, string pointedTableName)
    {
        GeneratedTable table = dataSet.Table(tableName);
        int pointedRowCount = dataSet.Table(pointedTableName).Rows.Count;
        int tablePosition = dataSet.Tables.ToList().IndexOf(table);
        int pointedTablePosition = dataSet.Tables.ToList().IndexOf(dataSet.Table(pointedTableName));
        Assert.True(pointedTablePosition <= tablePosition, $"{tableName} is inserted before {pointedTableName}.");
        int rowNumber = 1;
        foreach (string pointedId in ValuesOf(dataSet, tableName, columnName))
        {
            if (pointedId != SqlLiteral.NULL)
            {
                int pointedRowNumber = int.Parse(pointedId);
                Assert.InRange(pointedRowNumber, 1, pointedRowCount);
                if (tableName == pointedTableName)
                {
                    Assert.True(pointedRowNumber < rowNumber, $"Row {rowNumber} of {tableName} points to row {pointedRowNumber}, which comes after it.");
                }
            }
            rowNumber++;
        }
    }

    private static IEnumerable<string> ValuesOf(GeneratedDataSet dataSet, string tableName, string columnName)
    {
        GeneratedTable table = dataSet.Table(tableName);
        int columnPosition = ColumnPosition(table, columnName);
        IEnumerable<string> values = table.Rows.Select(row => row[columnPosition]);
        return values;
    }

    private static int ColumnPosition(GeneratedTable table, string columnName) => table.ColumnNames.ToList().IndexOf(columnName);
}
