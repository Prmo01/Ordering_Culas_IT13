using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Microsoft.Data.SqlClient;
using Culas_Act2.Models;

namespace Culas_Act2.Services;

public interface IDatabaseService
{
    Task<List<FoodItem>> GetMenuItemsAsync();  
    Task<List<Category>> GetCategoriesAsync();
    Task<List<Order>> GetOrdersAsync();
    Task<int> CreateOrderAsync(Order order);
    Task<bool> UpdateOrderStatusAsync(int orderId, string status);
    Task<bool> DeleteOrderAsync(int orderId);
    Task<int> CreateMenuItemAsync(FoodItem item);
    Task<bool> UpdateMenuItemAsync(FoodItem item);
    Task<bool> DeleteMenuItemAsync(int itemId);
}

public class DatabaseService : IDatabaseService
{
    private readonly string _connectionString;

    public DatabaseService()
    {
        _connectionString = "Data Source=(localdb)\\MSSQLLocalDB;Initial Catalog=DB_FoodOrdering_Culas_IT13;Integrated Security=True;Trust Server Certificate=True";
    }

    // READ - Get all food items  
    public async Task<List<FoodItem>> GetMenuItemsAsync()
    {
        var items = new List<FoodItem>();

        using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        var command = new SqlCommand(@"
        SELECT m.ItemId, m.ItemName, m.Description, m.Price, m.CategoryId, 
               c.CategoryName, m.IsAvailable
        FROM MenuItems m
        INNER JOIN Categories c ON m.CategoryId = c.CategoryId", connection); // Removed WHERE clause

        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            items.Add(new FoodItem
            {
                ItemId = reader.GetInt32(0),
                ItemName = reader.GetString(1),
                Description = reader.IsDBNull(2) ? "" : reader.GetString(2),
                Price = reader.GetDecimal(3),
                CategoryId = reader.GetInt32(4),
                CategoryName = reader.GetString(5),
                IsAvailable = reader.GetBoolean(6)
            });
        }

        return items;
    }

    // READ - Get all categories
    public async Task<List<Category>> GetCategoriesAsync()
    {
        var categories = new List<Category>();

        using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        var command = new SqlCommand("SELECT CategoryId, CategoryName, Description FROM Categories", connection);

        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            categories.Add(new Category
            {
                CategoryId = reader.GetInt32(0),
                CategoryName = reader.GetString(1),
                Description = reader.IsDBNull(2) ? "" : reader.GetString(2)
            });
        }

        return categories;
    }

    // CREATE - Place new order
    public async Task<int> CreateOrderAsync(Order order)
    {
        using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        var command = new SqlCommand(@"
            INSERT INTO Orders (CustomerName, TotalAmount, Status)
            VALUES (@CustomerName, @TotalAmount, @Status);
            SELECT SCOPE_IDENTITY();", connection);

        command.Parameters.AddWithValue("@CustomerName", order.CustomerName);
        command.Parameters.AddWithValue("@TotalAmount", order.TotalAmount);
        command.Parameters.AddWithValue("@Status", order.Status);

        var orderId = Convert.ToInt32(await command.ExecuteScalarAsync());

        foreach (var item in order.OrderItems)
        {
            var itemCommand = new SqlCommand(@"
                INSERT INTO OrderItems (OrderId, ItemId, Quantity, Price)
                VALUES (@OrderId, @ItemId, @Quantity, @Price)", connection);

            itemCommand.Parameters.AddWithValue("@OrderId", orderId);
            itemCommand.Parameters.AddWithValue("@ItemId", item.ItemId);
            itemCommand.Parameters.AddWithValue("@Quantity", item.Quantity);
            itemCommand.Parameters.AddWithValue("@Price", item.Price);

            await itemCommand.ExecuteNonQueryAsync();
        }

        return orderId;
    }

    public async Task<List<Order>> GetOrdersAsync()
    {
        var orders = new List<Order>();

        using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        var command = new SqlCommand(@"
            SELECT OrderId, CustomerName, OrderDate, TotalAmount, Status 
            FROM Orders 
            ORDER BY OrderDate DESC", connection);

        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            orders.Add(new Order
            {
                OrderId = reader.GetInt32(0),
                CustomerName = reader.GetString(1),
                OrderDate = reader.GetDateTime(2),
                TotalAmount = reader.GetDecimal(3),
                Status = reader.GetString(4)
            });
        }

        foreach (var order in orders)
        {
            order.OrderItems = await GetOrderItemsAsync(order.OrderId);
        }

        return orders;
    }

    // READ - Get all orders
    private async Task<List<OrderItem>> GetOrderItemsAsync(int orderId)
    {
        var items = new List<OrderItem>();

        using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        var command = new SqlCommand(@"
            SELECT oi.OrderItemId, oi.OrderId, oi.ItemId, m.ItemName, oi.Quantity, oi.Price
            FROM OrderItems oi
            INNER JOIN MenuItems m ON oi.ItemId = m.ItemId
            WHERE oi.OrderId = @OrderId", connection);

        command.Parameters.AddWithValue("@OrderId", orderId);

        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            items.Add(new OrderItem
            {
                OrderItemId = reader.GetInt32(0),
                OrderId = reader.GetInt32(1),
                ItemId = reader.GetInt32(2),
                ItemName = reader.GetString(3),
                Quantity = reader.GetInt32(4),
                Price = reader.GetDecimal(5)
            });
        }

        return items;
    }

    // UPDATE - Change order status
    public async Task<bool> UpdateOrderStatusAsync(int orderId, string status)
    {
        using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        var command = new SqlCommand("UPDATE Orders SET Status = @Status WHERE OrderId = @OrderId", connection);
        command.Parameters.AddWithValue("@Status", status);
        command.Parameters.AddWithValue("@OrderId", orderId);

        return await command.ExecuteNonQueryAsync() > 0;
    }

    // DELETE - Remove order
    public async Task<bool> DeleteOrderAsync(int orderId)
    {
        using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        var deleteItemsCommand = new SqlCommand("DELETE FROM OrderItems WHERE OrderId = @OrderId", connection);
        deleteItemsCommand.Parameters.AddWithValue("@OrderId", orderId);
        await deleteItemsCommand.ExecuteNonQueryAsync();

        var deleteOrderCommand = new SqlCommand("DELETE FROM Orders WHERE OrderId = @OrderId", connection);
        deleteOrderCommand.Parameters.AddWithValue("@OrderId", orderId);

        return await deleteOrderCommand.ExecuteNonQueryAsync() > 0;
    }

    // CREATE - Add new food item
    public async Task<int> CreateMenuItemAsync(FoodItem item)
    {
        using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        var command = new SqlCommand(@"
        INSERT INTO MenuItems (ItemName, Description, Price, CategoryId, IsAvailable)
        VALUES (@ItemName, @Description, @Price, @CategoryId, @IsAvailable);
        SELECT SCOPE_IDENTITY();", connection);

        command.Parameters.AddWithValue("@ItemName", item.ItemName);
        command.Parameters.AddWithValue("@Description", item.Description);
        command.Parameters.AddWithValue("@Price", item.Price);
        command.Parameters.AddWithValue("@CategoryId", item.CategoryId);
        command.Parameters.AddWithValue("@IsAvailable", item.IsAvailable);

        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }

    // UPDATE - Modify existing food item
    public async Task<bool> UpdateMenuItemAsync(FoodItem item)
    {
        using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        var command = new SqlCommand(@"
        UPDATE MenuItems 
        SET ItemName = @ItemName, Description = @Description, Price = @Price, 
            CategoryId = @CategoryId, IsAvailable = @IsAvailable
        WHERE ItemId = @ItemId", connection);

        command.Parameters.AddWithValue("@ItemId", item.ItemId);
        command.Parameters.AddWithValue("@ItemName", item.ItemName);
        command.Parameters.AddWithValue("@Description", item.Description);
        command.Parameters.AddWithValue("@Price", item.Price);
        command.Parameters.AddWithValue("@CategoryId", item.CategoryId);
        command.Parameters.AddWithValue("@IsAvailable", item.IsAvailable);

        return await command.ExecuteNonQueryAsync() > 0;
    }

    // DELETE - Remove food item
    public async Task<bool> DeleteMenuItemAsync(int itemId)
    {
        using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        var command = new SqlCommand("DELETE FROM MenuItems WHERE ItemId = @ItemId", connection);
        command.Parameters.AddWithValue("@ItemId", itemId);

        return await command.ExecuteNonQueryAsync() > 0;
    }

}