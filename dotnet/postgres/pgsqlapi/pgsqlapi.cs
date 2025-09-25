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

        Console.WriteLine("\n** LOOK, YOUR API IS UP AND RUNNING.... **\n");

        app.MapGet("/", () => "Hello World!");
        
        /*
        wrk -t10 -c20  http://localhost:8080/randomvendor
        Running 10s test @ http://localhost:8080/randomvendor
        10 threads and 20 connections
        Thread Stats   Avg      Stdev     Max   +/- Stdev
            Latency   105.42ms   59.73ms 447.64ms   74.57%
            Req/Sec    20.39     10.08    60.00     60.40%
        1962 requests in 10.07s, 516.42KB read
        Requests/sec:    194.85
        Transfer/sec:     51.29KB
        */
        app.MapGet("/randomvendor", (NpgsqlConnection conn) =>
        {
            var random = new Random();
            var randomId = random.NextInt64(1, 100_000); // Generate random number between 1 and 100,000

            var sql = @"SELECT id, name, address, postal_code, postal_address
                        FROM vendor WHERE id = @Id LIMIT 1";
            var data = conn.Query<Vendor>(sql, new
            {
                Id = randomId
            }).ToList();
            //Console.WriteLine($"Fetching record with ID: {randomId}");

            if (data != null && data.Any())
            {
                return Results.Ok(data.First());
            }
            return Results.NotFound();
        });

        /*
        wrk -t10 -c20  http://localhost:8080/randomprod
        Running 10s test @ http://localhost:8080/randomprod
        10 threads and 20 connections
        Thread Stats   Avg      Stdev     Max   +/- Stdev
            Latency   117.60ms   63.27ms 407.29ms   69.94%
            Req/Sec    17.92      9.17    70.00     79.44%
        1739 requests in 10.07s, 370.65KB read
        Requests/sec:    172.68
        Transfer/sec:     36.81KB
        */
        app.MapGet("/randomprod", (NpgsqlConnection conn) =>
        {
            var random = new Random();
            var randomId = random.NextInt64(1, 100_000); // Generate random number between 1 and 100,000

            var sql = @"SELECT * from product WHERE id = @Id LIMIT 1";
            var data = conn.Query<Product>(sql, new
            {
                Id = randomId
            }).ToList();

            if (data != null && data.Any())
            {
                return Results.Ok(data.First());
            }
            return Results.NotFound();
        });

        /*
        wrk -t10 -c20  http://localhost:8080/randomvendorprod
        Running 10s test @ http://localhost:8080/randomvendorprod
        10 threads and 20 connections
        Thread Stats   Avg      Stdev     Max   +/- Stdev
            Latency   478.93ms  180.22ms 925.60ms   60.29%
            Req/Sec     5.15      3.22    10.00     58.54%
        408 requests in 10.07s, 140.19KB read
        Requests/sec:     40.52
        Transfer/sec:     13.92KB
        */
        app.MapGet("/randomvendorprod", (NpgsqlConnection conn) =>
        {
            var random = new Random();
            var randomId = random.NextInt64(1, 100_000); // Generate random number between 1 and 100,000

            var sql = @"SELECT v.id as vendorid, v.name as vendorname, v.address, v.postal_code, v.postal_address, p.product_name, p.price  
                        FROM vendor v, product p                         
                        where p.vendor_id = v.id and v.id = @Id                        
                        ORDER BY p.product_name
                        LIMIT 100";
            var data = conn.Query(sql, new
            {
                Id = randomId
            }).ToList();
            Console.WriteLine($"Fetching record with ID: {randomId}");

            if (data != null && data.Any())
            {
                return Results.Ok(data);
            }
            return Results.NotFound();
        });

        app.MapGet("/product/{id}", (long id, NpgsqlConnection conn) =>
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

        app.MapGet("/searchprod/{prodname}", (string prodname, NpgsqlConnection conn) =>
        {           
            var sql = @"SELECT v.id as vendorid, v.name as vendorname, v.address, v.postal_code, v.postal_address, p.product_name, p.price  
                        FROM vendor v, product p                         
                        where p.vendor_id = v.id and p.product_name ILIKE @ProdName                        
                        ORDER BY p.product_name
                        LIMIT 100";
            var data = conn.Query(sql, new
            {
                ProdName = $"%{prodname.Replace("*", "%")}%" 
            }).ToList();
            
            if (data != null && data.Any())
            {
                return Results.Ok(data);
            }
            return Results.NotFound();
        });

        app.MapPost("/product", async (Product product, NpgsqlConnection conn) =>
        {
            try
            {
                var sql = @"
                    INSERT INTO product (product_name, price, vendor_id)
                    VALUES (@Product_name, @Price, @Vendor_id)
                    RETURNING id, product_name, price, vendor_id";

                var result = await conn.QuerySingleAsync<Product>(sql, new
                {
                    product.Product_name,
                    product.Price,
                    product.Vendor_id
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
                    UPDATE product 
                    SET product_name = @Product_name, 
                        price = @Price, 
                        vendor_id = @Vendor_id
                    WHERE id = @Id
                    ";

                var rowsAffected = await conn.ExecuteAsync(sql, new
                {
                    Id = id,
                    product.Product_name,
                    product.Price,
                    product.Vendor_id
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
                var sql = @"DELETE FROM product WHERE id = @Id";

                int rowsAffected = await conn.ExecuteAsync (sql, new { Id = id });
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

        app.MapPost("/vendor", async (Vendor vendor, NpgsqlConnection conn) =>
        {
            try
            {
                var sql = @"
                    INSERT INTO vendor (name, address, postal_code, postal_address)
                    VALUES (@Name, @Address, @Postal_Code, @Postal_Address)
                    RETURNING id, name, address, postal_code, postal_address";
              
                var result = await conn.QuerySingleAsync<Vendor>(sql, new
                {
                    vendor.Name,
                    vendor.Address,
                    vendor.Postal_Code,
                    vendor.Postal_Address
                });

                Console.WriteLine($"Inserted new vendor: {result.Name}");
                return Results.Created($"/vendor/{result.Id}", result);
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
                var sql = @"
                    UPDATE vendor 
                    SET ""name"" = @VendorName, 
                        address = @Address, 
                        postal_code = @Postal_Code, 
                        postal_address = @Postal_Address
                    WHERE id = @Id
                ";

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

                int rowsAffected = await conn.ExecuteAsync(sql, dynamicParams);

                if (rowsAffected == 0)
                {
                    Console.WriteLine($"Vendor not found: {id}");
                    return Results.NotFound(new { message = $"Vendor with id {id} not found" });
                }

                Console.WriteLine($"Updated rows affected: {rowsAffected}");
                return Results.Ok($"Updated rows affected: {rowsAffected}");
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
                var sql = @"DELETE FROM vendor WHERE id = @Id";

                int rowsAffected = await conn.ExecuteAsync (sql, new { Id = id });
                if (rowsAffected == 0)
                    return Results.NotFound(new { error = $"Vendor with id {id} not found" });

                return Results.Ok($"Deleted {rowsAffected} record(s).");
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

