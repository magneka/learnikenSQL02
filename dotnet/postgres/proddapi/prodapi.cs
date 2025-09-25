using System.Diagnostics.CodeAnalysis;
using Npgsql;
using Dapper;

namespace MinimalApi;

public class Program
{
    public static void Main(string[] args)
    {
        var connectionString = "Host=postgres;Port=5432;Database=postgres;Username=LearnikenUser;Password=LearnikenUserPassword25!;SSL Mode=Prefer;Trust Server Certificate=true;Maximum Pool Size=50;";

        var builder = WebApplication.CreateBuilder(args);

        var connection = new NpgsqlConnection(connectionString);
        builder.Services.AddScoped(_ => new NpgsqlConnection(connectionString));
        var app = builder.Build();

        Console.WriteLine("\n** LOOK, YOUR PRODUCT API IS UP AND RUNNING.... **\n");

        app.MapGet("/", () => "YOUR PRODUCT API IS UP AND RUNNING! This is a minimal API with PostgreSQL and Dapper.");

        app.MapGet("/product/{id}", (long id, NpgsqlConnection conn) =>
        {           
            var sql = @"LIMIT 1";
            var data = conn.QueryFirstOrDefault<Product>(sql, new {Id = id});

            if (data != null)
            {
                return Results.Ok(data);
            }
            return Results.NotFound();
        });

        app.MapGet("/product/search/{prodname}", (string prodname, NpgsqlConnection conn) =>
        {                       
            return Results.NotFound();
        });

        app.MapPost("/product", async (Product product, NpgsqlConnection conn) =>
        {
            try
            {
                var sql = @"";

                var result = await conn.QuerySingleAsync<Product>(sql, new
                {
                    
                });

                Console.WriteLine($"Inserted new product: {result.Product_name}");
                return Results.Created($"/product/{result.Id}", result);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error inserting product: {ex.Message}");
                return Results.BadRequest(new { error = "Failed to insert product. Ensure vendor_id exists." });
            }
        });

        app.MapPut("/product/{id}", async (long id, Product product, NpgsqlConnection conn) =>
        {
            try
            {
                var sql = @"
                    UPDATE
                    ";

                var rowsAffected = await conn.ExecuteAsync(sql, new
                {
                    
                });

                if (rowsAffected == 0)
                    return Results.NotFound(new { error = $"Product with id {id} not found" });
            
                return Results.Ok($"Updated {rowsAffected} record(s).");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating product: {ex.Message}");
                return Results.BadRequest(new { error = "Failed to update product. Ensure vendor_id exists." });
            }
        });

        app.MapDelete("/product/{id}", async(long id, NpgsqlConnection conn) =>
        {
            try
            {
                var sql = @"DELETE";

                int rowsAffected = await conn.ExecuteAsync (sql, new { });
                if (rowsAffected == 0)
                    return Results.NotFound(new { error = $"Product with id {id} not found" });
                    
                return Results.Ok($"Deleted {rowsAffected} record(s).");
            }            
            catch (Exception ex)
            {
                Console.WriteLine($"Error deleting product: {ex.Message}");
                return Results.BadRequest(new { error = "Failed to delete product." });
            }
        });
        
        app.Run();
    }
}


public class Product
{
    public long Id { get; set; }
    public string Product_name { get; set; }
    public decimal Price { get; set; }
    public long Vendor_id { get; set; }  // Foreign key to Vendor
}

