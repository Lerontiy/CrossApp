namespace Core.Domain;

public enum OrderStatus
{
    Draft,
    Confirmed,
    Cancelled
}

public sealed class Order
{
    public string Id { get; }
    public OrderStatus Status { get; private set; }

    private Order(string id) => Id = id;

    public static Order Create(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Ідентифікатор замовлення обов'язковий", nameof(id));

        return new Order(id.Trim());
    }

    public void Confirm() => Status = TransitionTo(OrderStatus.Confirmed);

    public void Cancel() => Status = TransitionTo(OrderStatus.Cancelled);

    private OrderStatus TransitionTo(OrderStatus next) => (Status, next) switch
    {
        (OrderStatus.Draft, OrderStatus.Confirmed) => OrderStatus.Confirmed,
        (OrderStatus.Draft, OrderStatus.Cancelled) => OrderStatus.Cancelled,
        (OrderStatus.Confirmed, OrderStatus.Cancelled) => OrderStatus.Cancelled,
        _ => throw new InvalidOperationException(
            $"Перехід замовлення {Id} зі стану {Status} у {next} неможливий")
    };
}
