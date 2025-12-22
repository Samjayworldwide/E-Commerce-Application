using E_CommerceApplication.Domain.Enumerations;

namespace E_CommerceApplication.Domain.Entities;

public class Product : BaseEntity
{
    public Guid Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    public decimal Price { get; private set; } = decimal.Zero;

    public int Quantity { get; private set; } = int.MinValue;

    public Category Category { get; private set; }
    
    public string ImageUrl { get; private set; } = string.Empty;

    public ICollection<CartItem> CartItems { get; private set; } = [];

    public static Product CreateNewProduct(string name, string description, decimal price, int quantity,
        Category category, string imageUrl)
    {
        return new Product
        {
            Id = Guid.NewGuid(),
            Name = name,
            Description = description,
            Price = price,
            Quantity = quantity,
            Category = category,
            ImageUrl = imageUrl,
            CreatedOn = DateTime.UtcNow.AddHours(1)
        };
    }

    public void UpdateProductDetails(string name, string description, decimal price, int quantity,
        Category category)
    {
        Name = name;
        
        Description = description;
        
        Price = price;
        
        Quantity = quantity;
        
        Category = category;
        
        ModifiedOn = DateTime.UtcNow.AddHours(1);
    }
    
    public void SetQuantity(int quantity)
    {
        Quantity = quantity <= 0 ? 0 : quantity;
    }
}