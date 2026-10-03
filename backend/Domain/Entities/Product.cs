using backend.Domain.Entities;
using System.ComponentModel.DataAnnotations;
namespace backend.Domain.Entities {
public class Product
{
    public int Id { get; set; }
    public string Name { get; set; }
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }

    public List<OrderItem> OrderItems { get; set; }
    
}
}