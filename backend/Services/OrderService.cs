using backend.Application.Orders.Abstractions;
using backend.Domain.Entities;
using backend.Domain.Enums;
using backend.DTOs;

public class OrderService
{
    private readonly IOrderRepository _orderRepository;

    public OrderService(IOrderRepository orderRepository)
    {
        _orderRepository = orderRepository;
    }

    public async Task<Order?> CreateOrder(CreateOrderDto dto, int cashierUserId)
    {
        // ====================================
        // REQUEST VALIDATION
        // ====================================

        if (dto == null || dto.Items == null || dto.Items.Count == 0)
            throw new ArgumentException(
                "An order must contain at least one item."
            );

        if (dto.Items.Any(item => item.ProductId <= 0))
            throw new ArgumentException(
                "Each order item must reference a valid product."
            );

        if (dto.Items.Any(item => item.Quantity <= 0))
            throw new ArgumentException(
                "Each order item quantity must be greater than zero."
            );

        // ====================================
        // CASHIER VALIDATION
        // ====================================

        var cashier =
            await _orderRepository.GetUserByIdAsync(cashierUserId);

        if (cashier == null)
            throw new InvalidOperationException(
                "Authenticated cashier could not be found."
            );

        // ====================================
        // CREATE ORDER
        // ====================================

        var order = new Order
{
    // Orders are currently recorded in the server's
    // local business timezone (Africa/Harare).
    CreatedAt = DateTime.Now,

    CashierUserId = cashierUserId,

    // New orders begin unpaid until a payment
    // is explicitly confirmed.
    Status = OrderStatus.Pending,

    // ====================================
    // CUSTOMER SNAPSHOT
    // ====================================

    CustomerName =
        string.IsNullOrWhiteSpace(dto.CustomerName)
            ? "Walk-in Customer"
            : dto.CustomerName.Trim(),

    CustomerPhone =
        string.IsNullOrWhiteSpace(dto.CustomerPhone)
            ? null
            : dto.CustomerPhone.Trim(),

    Notes =
        string.IsNullOrWhiteSpace(dto.Notes)
            ? null
            : dto.Notes.Trim(),

    // ====================================
    // ORDER CURRENCY
    // ====================================

    CurrencyCode = "USD",

    Items = new List<OrderItem>()
};

        decimal total = 0;

        foreach (var item in dto.Items)
        {
            var product =
                await _orderRepository.GetProductByIdAsync(
                    item.ProductId
                );

            if (product == null)
                return null;

            // ====================================
            // STOCK VALIDATION
            // ====================================

            if (product.StockQuantity < item.Quantity)
            {
                throw new InvalidOperationException(
                    $"Not enough stock for {product.Name}"
                );
            }

            // ====================================
            // DEDUCT STOCK
            // ====================================

            product.StockQuantity -= item.Quantity;

            var orderItem = new OrderItem
            {
                ProductId = product.Id,
                Quantity = item.Quantity,
                Price = product.Price
            };

            total +=
                product.Price *
                item.Quantity;

            order.Items.Add(orderItem);
        }

        // ====================================
// AUTHORITATIVE FINANCIAL SNAPSHOT
// ====================================

// Financial values are calculated by the backend.
// The client does not control price or totals.

order.SubtotalAmount = total;

order.DiscountAmount = 0;

order.TaxAmount = 0;

order.TotalAmount =
    order.SubtotalAmount
    - order.DiscountAmount
    + order.TaxAmount;

        await _orderRepository.AddAsync(order);

        await _orderRepository.SaveChangesAsync();

        return order;
    }
}
