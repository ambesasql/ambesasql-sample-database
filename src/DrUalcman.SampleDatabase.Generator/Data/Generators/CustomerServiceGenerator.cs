using DrUalcman.SampleDatabase.Generator.Schema;

namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>The support tickets of the customers, in English, most of them about an order, each with its messages inside.</summary>
public static class CustomerServiceGenerator
{
    private static readonly string[] OrderSubjects =
        ["Where is my order?", "Wrong size received", "Parcel arrived damaged", "Can I change the delivery address?", "Missing item in my order",
         "Invoice for my club", "Refund not received yet"];

    private static readonly string[] GeneralSubjects =
        ["Which size of judogi should I choose?", "Is this judogi approved for competition?", "Do you sell tatamis for a home dojo?",
         "Discount for a club order", "Embroidery of the club name on belts", "Opening hours of the shop"];

    private static readonly string[] CustomerMessages =
        ["Hello, could you help me with this, please?", "I am still waiting for an answer.", "Thank you, that solves it.",
         "I attach the photo of the label.", "My order number is in the subject."];

    private static readonly string[] StaffMessages =
        ["Thank you for writing to us. We are looking into it.", "We have sent you a new label for the return.",
         "The carrier confirms the parcel will arrive tomorrow.", "We have issued the refund; it takes three to five days.",
         "Our size guide is on the page of each judogi: measure your height and weight."];

    public static void Generate(SampleGenerationContext context)
    {
        SampleRandom random = context.Random;
        GeneratedTable messagesTable = context.DataSet.AddTable("TicketMessages", SchemaPart.Store, "Id", "FromCustomer", "Body", "SentAt");
        GeneratedTable ticketsTable = context.DataSet.AddTable("SupportTickets", SchemaPart.Store,
            "Id", "Customer", "SalesOrder", "Subject", "Body", "Status", "Priority", "AssignedTo", "Messages", "CreatedAt", "ClosedAt");
        List<GeneratedOrder> ordersWithTickets = random.SeveralOf(context.Orders, Math.Min(context.Orders.Count, context.Volumes.SupportTickets * 7 / 10));
        int ordersWithTicketsPosition = 0;
        for (int ticketNumber = 0; ticketNumber < context.Volumes.SupportTickets; ticketNumber++)
        {
            GeneratedOrder? order = random.Chance(0.7) && ordersWithTicketsPosition < ordersWithTickets.Count ? ordersWithTickets[ordersWithTicketsPosition++] : null;
            GeneratedCustomer customer = order?.Customer ?? random.Pick(context.CustomerProfiles);
            DateTimeOffset createdAt = order is null
                ? SampleCalendar.InstantIn("Europe/Madrid", random.DateBetween(SalesSeasons.FirstSalesDay, SampleCalendar.LastDay), random.TimeBetween(8, 22))
                : order.PlacedAt.AddHours(random.Between(20, 200));
            if (createdAt > AfterSalesGenerator.LastInstant)
            {
                createdAt = AfterSalesGenerator.LastInstant.AddHours(-random.Between(1, 20));
            }
            string subject = order is null ? random.Pick(GeneralSubjects) : random.Pick(OrderSubjects);
            List<int> messageIds = new List<int>();
            DateTimeOffset sentAt = createdAt;
            int messageCount = random.Pick([1, 1, 2, 2, 3, 3, 4, 5]);
            for (int messageNumber = 0; messageNumber < messageCount; messageNumber++)
            {
                sentAt = sentAt.AddMinutes(random.Between(20, 1800));
                bool fromCustomer = messageNumber % 2 == 1;
                int messageId = messagesTable.NextId;
                messagesTable.AddRow(SqlLiteral.Integer(messageId), SqlLiteral.Boolean(fromCustomer),
                    SqlLiteral.Text(random.Pick(fromCustomer ? CustomerMessages : StaffMessages)),
                    SqlLiteral.Timestamp(sentAt <= AfterSalesGenerator.LastInstant ? sentAt : AfterSalesGenerator.LastInstant));
                messageIds.Add(messageId);
            }
            DateTimeOffset closedAt = sentAt.AddHours(random.Between(1, 48));
            string status = closedAt <= AfterSalesGenerator.LastInstant && random.Chance(0.9) ? "closed" : random.Chance(0.5) ? "waiting" : "open";
            ticketsTable.AddRow(
                SqlLiteral.Integer(ticketsTable.NextId),
                SqlLiteral.Integer(customer.Id),
                SqlLiteral.OptionalInteger(order?.Id),
                SqlLiteral.Text(subject + (order is null ? "" : " (order " + order.OrderNumber + ")")),
                SqlLiteral.Text(subject + " " + random.Pick(CustomerMessages)),
                SqlLiteral.Text(status),
                SqlLiteral.Integer(random.Pick([1, 2, 2, 3, 3, 3, 4])),
                SqlLiteral.OptionalInteger(context.CustomerServiceEmployeeIds.Count == 0 ? null : random.Pick(context.CustomerServiceEmployeeIds)),
                SqlLiteral.KeyList(messageIds),
                SqlLiteral.Timestamp(createdAt),
                SqlLiteral.OptionalTimestamp(status == "closed" ? closedAt : null));
        }
    }
}
