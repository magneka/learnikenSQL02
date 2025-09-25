using Npgsql;
using Bogus;
using System.Diagnostics;
using System.Numerics;

namespace PgBulkInsert;

public class Program
{
    public static void Main(string[] args)
    {                       
        try
        {
            // Connect to PostgreSQL note port, username, password, database...
            var connectionString = "Host=postgres;Port=5432;Database=postgres;Username=LearnikenUser;Password=LearnikenUserPassword25!;SSL Mode=Prefer;Trust Server Certificate=true;Maximum Pool Size=50;";    
            using var connection = new NpgsqlConnection(connectionString);
            connection.Open();
            Console.WriteLine("Connected to PostgreSQL!");

            using var vendorCommand = new NpgsqlCommand(@"
                CREATE TABLE IF NOT EXISTS vendor (
                    id BIGSERIAL PRIMARY KEY,
                    name TEXT NOT NULL,
                    address TEXT NOT NULL,
                    postal_code TEXT NOT NULL,
                    postal_address TEXT NOT NULL
                );
                
                CREATE INDEX IF NOT EXISTS ix_vendor_name ON vendor(UPPER(name));
                CREATE INDEX IF NOT EXISTS ix_vendor_address ON vendor(UPPER(address));
                ", connection);
            vendorCommand.ExecuteNonQuery();
            Console.WriteLine("Vendor table and indexes created successfully!");

            using var productCommand = new NpgsqlCommand(@"
                CREATE TABLE IF NOT EXISTS product (
                    id BIGSERIAL PRIMARY KEY,
                    product_name TEXT NOT NULL,
                    price DECIMAL NOT NULL,
                    vendor_id BIGINT NOT NULL,
                    CONSTRAINT fk_vendor
                        FOREIGN KEY(vendor_id) 
                        REFERENCES vendor(id)
                );

                CREATE INDEX IF NOT EXISTS ix_product_name ON product(UPPER(product_name));", connection);
            productCommand.ExecuteNonQuery();
            Console.WriteLine("Product table and index created successfully!");

            // Generate fake data using Bogus
            var fake_vendors = new Faker<Vendor>()                
                // Legg inn rules for alle Vendor felter
                // .RuleFor(v => v...felnavn, f => f..faker.felttype..())                
            ;

            var vendors_to_generate = 5_000;
            Console.WriteLine($"Generating {vendors_to_generate:N0} vendor records...");
            var vendorsToInsert = fake_vendors.Generate(vendors_to_generate);

            var fake_products = new Faker<Product>()
                // Legg inn rules for alle Product felter
                // .RuleFor(v => v...feltnavn, f => f..faker.felttype..())  
                // Merk du kan ta ut en random fra en til antall vendors på formen
                // f.Random.Long(1, vendors_to_generate);
            ;

            var products_to_generate = 500;
            Console.WriteLine($"Generating {products_to_generate:N0} product records...");
            var productsToInsert = fake_products.Generate(products_to_generate);

            Console.WriteLine("Starting bulk insert...");
            var stopwatch = new Stopwatch();
            stopwatch.Start();

            // Oppgi sql på formen COPY table (col1, col2, col3) FROM STDIN (FORMAT BINARY)
            const string COPY_VENDOR_DATA = @"";
            using (var vendorImporter = connection.BeginBinaryImport(COPY_VENDOR_DATA))
            {
                foreach (var vendor in vendorsToInsert)
                {
                    vendorImporter.StartRow();
                    // Lag vendorImporter.Write for alle felter i Vendor
                    // Eksempel:    vendorImporter.Write(vendor.Name, NpgsqlTypes.NpgsqlDbType.Text);                   
                }
                vendorImporter.Complete();
            }

            // Oppgi sql på formen COPY table (col1, col2, col3) FROM STDIN (FORMAT BINARY)
            const string COPY_PRODUCT_DATA = @"";
            using (var productImporter = connection.BeginBinaryImport(COPY_PRODUCT_DATA))
            {
                foreach (var product in productsToInsert)
                {
                    productImporter.StartRow();
                    // Lag productImporter.Write for alle felter i Vendor
                    // Eksempel:    productImporter.Write(vendor.Name, NpgsqlTypes.NpgsqlDbType.Text);                   
                }
                productImporter.Complete();
            }

            stopwatch.Stop();
            var elapsed = stopwatch.Elapsed;

            var records_inserted = productsToInsert.Count + vendorsToInsert.Count;
            Console.WriteLine($"Successfully inserted {records_inserted:N0} records in {elapsed.TotalSeconds:N2} seconds");
            Console.WriteLine($"Average insert rate: {records_inserted / elapsed.TotalSeconds:N0} records/second");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error connecting to database: {ex.Message}");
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