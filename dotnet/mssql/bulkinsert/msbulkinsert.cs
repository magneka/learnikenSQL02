using Microsoft.Data.SqlClient;
using Bogus;
using System.Diagnostics;
using System.Data;

namespace MsBulkInsert;

public class Program
{
    public static void Main(string[] args)
    {                       
        try
        {
            var connectionString = $"Server=sqlserver; Database=master; User Id='sa'; Password='AStrongValidPassword10!';Encrypt=True;TrustServerCertificate=True;";
            using var connection = new SqlConnection(connectionString);
            connection.Open();
            Console.WriteLine("Connected to SQL Server!");

            using var vendorCommand = new SqlCommand(@"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'vendor')
                CREATE TABLE vendor (
                    id BIGINT IDENTITY(1,1) PRIMARY KEY,
                    name NVARCHAR(255) NOT NULL,
                    address NVARCHAR(255) NOT NULL,
                    postal_code NVARCHAR(50) NOT NULL,
                    postal_address NVARCHAR(255) NOT NULL
                );
                
                IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_vendor_name' AND object_id = OBJECT_ID('vendor'))
                CREATE INDEX IX_vendor_name ON vendor(name);
                
                IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_vendor_address' AND object_id = OBJECT_ID('vendor'))
                CREATE INDEX IX_vendor_address ON vendor(address);", connection);
            vendorCommand.ExecuteNonQuery();
            Console.WriteLine("Vendor table and indexes created successfully!");

            using var productCommand = new SqlCommand(@"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'product')
                CREATE TABLE product (
                    id BIGINT IDENTITY(1,1) PRIMARY KEY,
                    product_name NVARCHAR(255) NOT NULL,
                    price DECIMAL(18,2) NOT NULL,
                    vendor_id BIGINT NOT NULL,
                    CONSTRAINT fk_vendor FOREIGN KEY(vendor_id) REFERENCES vendor(id)
                );
                
                IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_product_name' AND object_id = OBJECT_ID('product'))
                CREATE INDEX IX_product_name ON product(product_name);", connection);
            productCommand.ExecuteNonQuery();
            Console.WriteLine("Product table and index created successfully!");

            // Generate fake data using Bogus
            var fake_vendors = new Faker<Vendor>()
                .RuleFor(v => v.Name, f => f.Company.CompanyName())
                .RuleFor(v => v.Address, f => f.Address.StreetAddress())
                .RuleFor(v => v.PostalCode, f => f.Address.ZipCode())
                .RuleFor(v => v.PostalAddress, f => f.Address.City());

            var vendors_to_generate = 500_000;
            Console.WriteLine($"Generating {vendors_to_generate:N0} vendor records...");
            var vendorsToInsert = fake_vendors.Generate(vendors_to_generate);

            var fake_products = new Faker<Product>()
                .RuleFor(p => p.ProductName, f => f.Commerce.ProductName())
                .RuleFor(p => p.Price, f => decimal.Parse(f.Commerce.Price()))
                .RuleFor(p => p.VendorId, f => f.Random.Long(1, vendors_to_generate));

            var products_to_generate = 1_000_000;
            Console.WriteLine($"Generating {products_to_generate:N0} product records...");
            var productsToInsert = fake_products.Generate(products_to_generate);

            Console.WriteLine("Starting bulk insert...");
            var stopwatch = new Stopwatch();
            stopwatch.Start();

            // Create DataTable for vendors
            var vendorTable = new DataTable();
            vendorTable.Columns.Add("name", typeof(string));
            vendorTable.Columns.Add("address", typeof(string));
            vendorTable.Columns.Add("postal_code", typeof(string));
            vendorTable.Columns.Add("postal_address", typeof(string));

            foreach (var vendor in vendorsToInsert)
            {
                vendorTable.Rows.Add(vendor.Name, vendor.Address, vendor.PostalCode, vendor.PostalAddress);
            }

            using (var bulkVendor = new SqlBulkCopy(connection))
            {
                bulkVendor.DestinationTableName = "vendor";
                bulkVendor.BatchSize = 10000;
                bulkVendor.ColumnMappings.Add("name", "name");
                bulkVendor.ColumnMappings.Add("address", "address");
                bulkVendor.ColumnMappings.Add("postal_code", "postal_code");
                bulkVendor.ColumnMappings.Add("postal_address", "postal_address");
                bulkVendor.WriteToServer(vendorTable);
            }

            // Create DataTable for products
            var productTable = new DataTable();
            productTable.Columns.Add("product_name", typeof(string));
            productTable.Columns.Add("price", typeof(decimal));
            productTable.Columns.Add("vendor_id", typeof(long));

            foreach (var product in productsToInsert)
            {
                productTable.Rows.Add(product.ProductName, product.Price, product.VendorId);
            }

            using (var bulkProduct = new SqlBulkCopy(connection))
            {
                bulkProduct.DestinationTableName = "product";
                bulkProduct.BatchSize = 10000;
                bulkProduct.ColumnMappings.Add("product_name", "product_name");
                bulkProduct.ColumnMappings.Add("price", "price");
                bulkProduct.ColumnMappings.Add("vendor_id", "vendor_id");
                bulkProduct.WriteToServer(productTable);
            }

            stopwatch.Stop();
            var elapsed = stopwatch.Elapsed;

            var records_inserted = productsToInsert.Count + vendorsToInsert.Count;
            Console.WriteLine($"Successfully inserted {records_inserted:N0} records in {elapsed.TotalSeconds:N2} seconds");
            Console.WriteLine($"Average insert rate: {records_inserted / elapsed.TotalSeconds:N0} records/second");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
        }
    }
}

public class Vendor
{
    public long Id { get; set; }
    public string Name { get; set; }
    public string Address { get; set; }
    public string PostalCode { get; set; }
    public string PostalAddress { get; set; }
}

public class Product
{
    public long Id { get; set; }
    public string ProductName { get; set; }
    public decimal Price { get; set; }
    public long VendorId { get; set; }  // Foreign key to Vendor
}