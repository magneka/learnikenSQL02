#:package Dapper@2.1.66
#:package Npgsql@9.0.3

using Npgsql;
using Dapper;

// Host is name of docker container "postgres" (i.e.: dockers internal network)
var connStr = "Host=postgres;Port=5432;Database=postgres;Username=LearnikenUser;Password=LearnikenUserPassword25!;SSL Mode=Prefer;Trust Server Certificate=true;Maximum Pool Size=50;";

try
{
    await using var conn = new NpgsqlConnection(connStr);
    await conn.OpenAsync();

    Console.WriteLine("PostgreSQL connection is open.");

    // Ensure table exists (server-generated UUID default)
    // Text => unlimited length
    await conn.ExecuteAsync("""
            CREATE EXTENSION IF NOT EXISTS "pgcrypto";
            DROP TABLE IF EXISTS Customers;
            CREATE TABLE IF NOT EXISTS Customers(
                id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                firstname text NOT NULL,
                lastname text NOT NULL,
                postcode text NULL,
                city text NULL,
                street text NULL,
                email text NULL
            );
        """);

    // ------- Option A: Server-generated UUID (RETURNING id)
    Console.WriteLine("Inserting a new customer...");
    var sql1 = "INSERT INTO Customers(firstname, lastname, email) VALUES (@Firstname, @Lastname, @Email) RETURNING id;";
    var param1 = new Dictionary<string, object>{
        { "@Firstname", "Per" },
        { "@Lastname", "Ulv" },
        { "@Email", "peru@acme.com" }};
    Guid newId = await conn.ExecuteScalarAsync<Guid>(sql1, param1);
    Console.WriteLine($"Inserted (server gen) #{newId}");

    // ------- Option B: Client-generated UUID
    // .NET 8+: time-ordered v7 (better index locality)
    var idV7 = Guid.CreateVersion7(); // requires .NET 8+
    var sql2 = "INSERT INTO Customers(firstname, lastname, email) VALUES (@Firstname, @Lastname, @Email) RETURNING id;";
    var param2 = new Dictionary<string, object>{
        { "@Id", idV7 },
        { "@Firstname", "Bippe" },
        { "@Lastname", "Stankelberg" },
        { "@Email", "bippes@acme.com" }};
    Guid newId2 = await conn.ExecuteScalarAsync<Guid>(sql2, param2);
    Console.WriteLine($"Inserted (client gen v7) #{newId2}");

    // Query to json
    var json = await conn.QueryFirstAsync<string>(
        "SELECT json_agg(t) FROM (SELECT id, firstname, lastname, email FROM Customers ORDER BY id DESC LIMIT 5) t;");
    Console.WriteLine("\n\nJson from database:\n " + json);

    await conn.CloseAsync();
    Console.WriteLine("PostgreSQL connection is closed.");

}
catch (System.Exception ex)
{
    Console.WriteLine(ex.Message);
}

//public record CustomerDto(Guid Id, string Name, string Email);
