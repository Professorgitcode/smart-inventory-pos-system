using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using backend.Services;
using backend.DTOs;

[ApiController]
[Route("api/orders")]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly OrderService _orderService;

    public OrdersController(OrderService orderService)
    {
        _orderService = orderService;
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateOrderDto dto)
    {
        try
        {
            var userIdClaim = User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier
            );

            if (userIdClaim == null ||
                !int.TryParse(userIdClaim.Value, out var cashierUserId))
            {
                return Unauthorized("Authenticated user ID is missing or invalid.");
            }

            var order = await _orderService.CreateOrder(
                dto,
                cashierUserId
            );

            if (order == null)
                return BadRequest("Invalid product");

            return Ok(new
            {
                message = "Order placed successfully",
                orderId = order.Id,
                createdAt = order.CreatedAt
            });
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }
}