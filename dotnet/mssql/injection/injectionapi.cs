using System.Diagnostics.CodeAnalysis;
using Microsoft.Data.SqlClient;
using Dapper;

namespace MinimalApi;

public class Program
{
    public static void Main(string[] args)
    {
        var connectionString = "Server=sqlserver;Database=master;User Id='sa';Password='AStrongValidPassword10!';TrustServerCertificate=True;";

        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddScoped(_ => new SqlConnection(connectionString));
        var app = builder.Build();

        Console.WriteLine("\n** LOOK, YOUR INSECURE PRODUCT API IS UP AND RUNNING.... **\n");

        app.MapGet("/", () => "YOUR INSECURE PRODUCT API IS UP AND RUNNING! This is a minimal API with SQL Server and Dapper.");

    
        /*  String replacement SQL Injection vulnerability

            problem1: id er deklarert som string, og kan dermed inneholde SQL kode
            problem2: SQL spørringen bygges opp med strenginterpolasjon, og id settes rett inn i spørringen
            problem3: ingen begrensing på antall rader som kan returneres
            problem4: ingen begrensing på hvilke kolonner som kan returneres
            problem5: Id som streng, vil gi full table scan, og dermed dårlig ytelse
            problem6: Ikke parametrisert spørring, som kan føre til dårligere ytelse pga manglende query plan gjenbruk
        */

        app.MapGet("/product/{id}", (string id, SqlConnection conn) =>
        {
            var sql = @$"SELECT p.id, p.product_name, p.price  
                        FROM product p                         
                        WHERE p.id = {id}";
            Console.WriteLine($"Executing SQL: {sql.Trim()}");
            var data = conn.Query(sql).ToList();

            if (data != null)
            {
                return Results.Ok(data);
            }
            return Results.NotFound();
        });

        // Parameterized query to prevent SQL Injection
        app.MapGet("/product/getbyid/{id}", (long id, SqlConnection conn) =>
        {           
            var sql = @"SELECT TOP 1 p.id, p.product_name, p.price  
                       FROM product p                         
                       WHERE p.id = @Id";
            var data = conn.QueryFirstOrDefault<Product>(sql, new { Id = id });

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

