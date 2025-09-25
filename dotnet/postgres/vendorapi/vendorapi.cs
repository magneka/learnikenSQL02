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

        Console.WriteLine("\n** LOOK, YOUR VENDOR API IS UP AND RUNNING.... **\n");

        app.MapGet("/", () => "YOUR VENDOR API IS UP AND RUNNING.... ");
        
        app.MapGet("/vendor/random", (NpgsqlConnection conn) =>
        {           
            return Results.NotFound();
        });

        app.MapGet("/vendor/{id}", (long id, NpgsqlConnection conn) =>
        {            
            return Results.NotFound();
        });

        app.MapGet("/vendor/search/{name}", (string name, NpgsqlConnection conn) =>
        {            
            return Results.NotFound();
        });
        
        app.MapPost("/vendor", async (Vendor vendor, NpgsqlConnection conn) =>
        {
            try
            {
                return Results.NotFound();                
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error inserting vendor: {ex.Message}");
                return Results.BadRequest(new { error = "Failed to insert vendor." });
            }
        });

        app.MapPut("/vendor/{id}", async (long id, Vendor vendor, NpgsqlConnection conn) =>
        {
            try
            {
                var sql = @"";

                Console.WriteLine($"SQL: {sql}");

                /*
                var parameter = new
                {
                    Id = id,
                    Name = vendor.Name,
                    Address = vendor.Address,
                    Postal_Code = vendor.Postal_Code,
                    Postal_Address = vendor.Postal_Address
                };
                */
                
                // Alternative using DynamicParameters
                var dynamicParams = new DynamicParameters();
                dynamicParams.Add("@Id", id);
                dynamicParams.Add("@VendorName", vendor.Name);
                dynamicParams.Add("@Address", vendor.Address);
                dynamicParams.Add("@Postal_Code", vendor.Postal_Code);
                dynamicParams.Add("@Postal_Address", vendor.Postal_Address);

                return Results.NotFound();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating vendor: {ex.Message}");
                return Results.BadRequest(new { error = "Failed to update vendor" });
            }
        });

        app.MapDelete("/vendor/{id}", async(long id, NpgsqlConnection conn) =>
        {
            try
            {
                return Results.NotFound();
            }            
            catch (Exception ex)
            {
                Console.WriteLine($"Error deleting vendor: {ex.Message}");
                return Results.BadRequest(new { error = "Failed to delete vendor." });
            }
        });

        app.Run();
    }
}

public class Vendor
{
    public long Id { get; set; }
    public string Name { get; set; }
    public string Address { get; set; }
    public string Postal_Code { get; set; }
    public string Postal_Address { get; set; }
}

public class Product
{
    public long Id { get; set; }
    public string Product_name { get; set; }
    public decimal Price { get; set; }
    public long Vendor_id { get; set; }  // Foreign key to Vendor
}

