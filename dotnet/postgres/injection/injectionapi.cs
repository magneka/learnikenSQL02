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

        Console.WriteLine("\n** LOOK, YOUR INSECURE PRODUCT API IS UP AND RUNNING.... **\n");

        app.MapGet("/", () => "YOUR INSECURE PRODUCT API IS UP AND RUNNING! This is a minimal API with PostgreSQL and Dapper.");

        // String replacement SQL Injection vulnerability
        app.MapGet("/product/{id}", (string id, NpgsqlConnection conn) =>
        {           
            var sql = @$"SELECT p.id, p.product_name, p.price  
                        FROM product p                         
                        where p.id = {id}";
            var data = conn.Query(sql);

            if (data != null)
            {
                return Results.Ok(data);
            }
            return Results.NotFound();
        });

        // Parameterized query to prevent SQL Injection
        app.MapGet("/product/getbyid/{id}", (long id, NpgsqlConnection conn) =>
        {           
            var sql = @"SELECT p.id,  p.product_name, p.price  
                        FROM product p                         
                        where p.id = @Id                        
                        LIMIT 1";
            var data = conn.QueryFirstOrDefault<Product>(sql, new {Id = id});

            if (data != null)
            {
                return Results.Ok(data);
            }
            return Results.NotFound();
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

