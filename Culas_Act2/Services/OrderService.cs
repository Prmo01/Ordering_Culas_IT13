using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Culas_Act2.Models;


using Culas_Act2.Models;

namespace Culas_Act2.Services;

public class OrderService
{
    public List<FoodItem> CartItems { get; } = new();
    public decimal TotalAmount => CartItems.Sum(item => item.Quantity * item.Price);

    public event Action? OnChange;

    public void AddToCart(FoodItem item)
    {
        var existingItem = CartItems.FirstOrDefault(x => x.ItemId == item.ItemId);
        if (existingItem != null)
        {
            existingItem.Quantity++;
        }
        else
        {
            CartItems.Add(new FoodItem
            {
                ItemId = item.ItemId,
                ItemName = item.ItemName,
                Description = item.Description,
                Price = item.Price,
                CategoryId = item.CategoryId,
                CategoryName = item.CategoryName,
                IsAvailable = item.IsAvailable,
                Quantity = 1
            });
        }
        NotifyStateChanged();
    }

    public void RemoveFromCart(FoodItem item)
    {
        var existingItem = CartItems.FirstOrDefault(x => x.ItemId == item.ItemId);
        if (existingItem != null)
        {
            if (existingItem.Quantity > 1)
            {
                existingItem.Quantity--;
            }
            else
            {
                CartItems.Remove(existingItem);
            }
            NotifyStateChanged();
        }
    }

    public void ClearCart()
    {
        CartItems.Clear();
        NotifyStateChanged();
    }

    private void NotifyStateChanged() => OnChange?.Invoke();
}