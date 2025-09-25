using Npgsql;
using Bogus;
using System.Diagnostics;

namespace PgBulkInsert;

public class BulkExample
{
    public long Id { get; set; }
    public string Name { get; set; }
    public decimal Value { get; set; }
}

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

            // Create table if it doesn't exist, dump existing 
            using var command = new NpgsqlCommand(@"
                -- DROP TABLE IF EXISTS bulkexample;
                CREATE TABLE IF NOT EXISTS bulkexample (
                    id BIGSERIAL PRIMARY KEY,
                    name TEXT NOT NULL,
                    value DECIMAL NOT NULL
                )", connection);
            command.ExecuteNonQuery();
            Console.WriteLine("Table created successfully!");

            // Generate fake data using Bogus
            var fake_records = new Faker<BulkExample>()
                //.RuleFor(m => m.Id, f => f.IndexFaker)
                .RuleFor(m => m.Name, f => f.Commerce.ProductName())
                .RuleFor(m => m.Value, f => decimal.Parse(f.Commerce.Price()));

            var records_to_generate = 5_000_000;
            Console.WriteLine($"Generating {records_to_generate:N0} records...");
            var dataToInsert = fake_records.Generate(records_to_generate);

            Console.WriteLine("Starting bulk insert...");
            var stopwatch = new Stopwatch();
            stopwatch.Start();

            using (var importer = connection.BeginBinaryImport(
                @"COPY bulkexample (name, value) FROM STDIN (FORMAT BINARY)"))
            {
                foreach (var item in dataToInsert)
                {
                    importer.StartRow();
                    //importer.Write(item.Id, NpgsqlTypes.NpgsqlDbType.Bigint);
                    importer.Write(item.Name, NpgsqlTypes.NpgsqlDbType.Text);
                    importer.Write(item.Value, NpgsqlTypes.NpgsqlDbType.Numeric);
                }
                importer.Complete();
            }

            stopwatch.Stop();
            var elapsed = stopwatch.Elapsed;

            Console.WriteLine($"Successfully inserted {dataToInsert.Count:N0} records in {elapsed.TotalSeconds:N2} seconds");
            Console.WriteLine($"Average insert rate: {dataToInsert.Count / elapsed.TotalSeconds:N0} records/second");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error connecting to database: {ex.Message}");
        }
    }
}