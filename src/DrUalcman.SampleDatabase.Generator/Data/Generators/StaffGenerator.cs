using DrUalcman.SampleDatabase.Generator.Data.Reference;
using DrUalcman.SampleDatabase.Generator.Schema;

namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>
/// The departments, the shops and the employees. The chain of managers has four levels: the managing director, the head of each
/// department, the manager of each shop and the rest of its staff.
/// </summary>
public static class StaffGenerator
{
    private const string STAFF_EMAIL_DOMAIN = "drualcman-enterprises.example";
    private const int SHOPS_DEPARTMENT_POSITION = 1;
    private const int CUSTOMER_SERVICE_DEPARTMENT_POSITION = 4;

    private static readonly string[] DepartmentNames =
        ["Management", "Shops", "Online sales", "Warehouse", "Customer service", "Purchasing", "Marketing", "Tournaments"];

    private static readonly int[] DepartmentPositionsOfTheStaff = [1, 1, 1, 1, 1, 2, 3, 3, 4, 4, 5, 6, 7];

    public static void Generate(SampleGenerationContext context)
    {
        GeneratedTable departmentsTable = context.DataSet.AddTable("Departments", SchemaPart.Store, "Id", "Name");
        foreach (string departmentName in DepartmentNames)
        {
            departmentsTable.AddRow(SqlLiteral.Integer(departmentsTable.NextId), SqlLiteral.Text(departmentName));
        }
        GenerateShops(context);
        GenerateEmployees(context);
    }

    private static void GenerateShops(SampleGenerationContext context)
    {
        GeneratedTable shopsTable = context.DataSet.AddTable("Shops", SchemaPart.Store,
            "Id", "Name", "City", "Address", "Location", "OpensAt", "ClosesAt", "OpeningDays");
        foreach (ReferenceShop shop in context.Reference.Shops)
        {
            int shopId = shopsTable.NextId;
            PlacedCity placedCity = context.CityNamed(shop.CityName);
            GeneratedAddress address = context.Addresses.Add(placedCity);
            string shopName = "DrUalcman " + shop.CityName + (shop.District is null ? "" : " " + shop.District);
            shopsTable.AddRow(
                SqlLiteral.Integer(shopId),
                SqlLiteral.Text(shopName),
                SqlLiteral.Integer(placedCity.Id),
                SqlLiteral.Integer(address.Id),
                SqlLiteral.Point(address.Longitude, address.Latitude),
                SqlLiteral.Time(shop.OpensAt),
                SqlLiteral.Time(shop.ClosesAt),
                SqlLiteral.TextArray(shop.OpeningDays));
            context.Shops.Add(new GeneratedShop(shopId, shopName, placedCity));
        }
    }

    private static void GenerateEmployees(SampleGenerationContext context)
    {
        SampleRandom random = context.Random;
        GeneratedTable employeesTable = context.DataSet.AddTable("Employees", SchemaPart.Store,
            "Id", "FirstName", "LastName", "Email", "Department", "Shop", "Manager", "HiredOn");
        int managingDirectorId = AddEmployee(context, employeesTable, departmentPosition: 0, shopId: null, managerId: null, SampleCalendar.CompanyFoundedOn);
        int[] departmentHeadIds = new int[DepartmentNames.Length];
        departmentHeadIds[0] = managingDirectorId;
        for (int departmentPosition = 1; departmentPosition < DepartmentNames.Length; departmentPosition++)
        {
            departmentHeadIds[departmentPosition] = AddEmployee(context, employeesTable, departmentPosition, shopId: null, managingDirectorId,
                random.DateBetween(SampleCalendar.CompanyFoundedOn, new DateOnly(2020, 12, 31)));
        }
        Dictionary<int, int> shopManagerIdsByShopId = new Dictionary<int, int>();
        int shopEmployeeCount = 0;
        while (employeesTable.Rows.Count < context.Volumes.Employees)
        {
            int departmentPosition = random.Pick(DepartmentPositionsOfTheStaff);
            DateOnly hiredOn = random.GrowingDateBetween(new DateOnly(2019, 6, 1), SampleCalendar.LastDay.AddMonths(-1));
            if (departmentPosition == SHOPS_DEPARTMENT_POSITION)
            {
                GeneratedShop shop = context.Shops[shopEmployeeCount % context.Shops.Count];
                shopEmployeeCount++;
                if (shopManagerIdsByShopId.TryGetValue(shop.Id, out int shopManagerId))
                {
                    AddEmployee(context, employeesTable, departmentPosition, shop.Id, shopManagerId, hiredOn);
                }
                else
                {
                    shopManagerIdsByShopId[shop.Id] = AddEmployee(context, employeesTable, departmentPosition, shop.Id,
                        departmentHeadIds[SHOPS_DEPARTMENT_POSITION], hiredOn);
                }
            }
            else
            {
                AddEmployee(context, employeesTable, departmentPosition, shopId: null, departmentHeadIds[departmentPosition], hiredOn);
            }
        }
    }

    private static int AddEmployee(SampleGenerationContext context, GeneratedTable employeesTable, int departmentPosition, int? shopId, int? managerId,
        DateOnly hiredOn)
    {
        SampleRandom random = context.Random;
        int employeeId = employeesTable.NextId;
        string firstName = random.Pick(random.Chance(0.5) ? context.Reference.FemaleFirstNames : context.Reference.MaleFirstNames);
        string lastName = random.Pick(context.Reference.LastNames);
        string email = EmailAddresses.Make(firstName, lastName, STAFF_EMAIL_DOMAIN, context.UsedEmails);
        employeesTable.AddRow(
            SqlLiteral.Integer(employeeId),
            SqlLiteral.Text(firstName),
            SqlLiteral.Text(lastName),
            SqlLiteral.Text(email),
            SqlLiteral.Integer(departmentPosition + 1),
            SqlLiteral.OptionalInteger(shopId),
            SqlLiteral.OptionalInteger(managerId),
            SqlLiteral.Date(hiredOn));
        context.Employees.Add(new GeneratedPerson(employeeId, email, null));
        context.StaffMembers.Add(new GeneratedStaffMember(employeeId, firstName + " " + lastName, hiredOn));
        if (departmentPosition == CUSTOMER_SERVICE_DEPARTMENT_POSITION)
        {
            context.CustomerServiceEmployeeIds.Add(employeeId);
        }
        return employeeId;
    }
}
