using Npgsql;
using Dapper;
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
                .RuleFor(m => m.Name, f => f.Commerce.ProductName())
                .RuleFor(m => m.Value, f => decimal.Parse(f.Commerce.Price()));

            var records_to_generate = 100_000;
            Console.WriteLine($"Generating {records_to_generate:N0} records...");
            var dataToInsert = fake_records.Generate(records_to_generate);

            Console.WriteLine("Starting insert...");
            var stopwatch = new Stopwatch();
            stopwatch.Start();

            string sql = @"INSERT INTO bulkexample (Name, value) 
                           VALUES (@Name, @Value)";
                        
            using var transaction = connection.BeginTransaction();


            /*
            // Enkleste variant, insert en og en rad
            Console.WriteLine("Inserting records one by one...");
            foreach (var item in dataToInsert)
            {
                // Successfully inserted 100,000 records in 7.57 seconds
                connection.Execute(sql, item, transaction: transaction);
                //Console.WriteLine($"Inserted record with Name: {item.Name}, Value: {item.Value}");
            }
            */

            //Mer avansert variant, insert mange rader i en operasjon
            // Average insert rate: 12,833 records/second
            // Successfully inserted 100,000 records in 8.16 seconds
            Console.WriteLine("Inserting records sending array at once");
            connection.Execute(sql, dataToInsert, transaction: transaction);

            transaction.Commit();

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