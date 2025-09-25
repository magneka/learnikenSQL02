#:sdk Microsoft.NET.Sdk.Web
#:package Microsoft.Data.SqlClient@6.1.1
#:package Dapper@2.1.66

using Microsoft.Data.SqlClient;
using Dapper;

var builder = WebApplication.CreateBuilder(args);

var connectionString = $"Server=sqlserver; Database=master; User Id='sa'; Password='AStrongValidPassword10!';Encrypt=True;TrustServerCertificate=True;";
var connection = new SqlConnection(connectionString);
connection.Open();

builder.Services.AddScoped<SqlConnection, SqlConnection>();
var app = builder.Build();

string insertQuery = @"INSERT INTO cars (Name) VALUES(@Name)";
var param = new Dictionary<string, object>{{ "@Name", "Volvert" }};
var result = connection.Execute(insertQuery, param);

Console.WriteLine("\n** Knall i padden **\n");

app.MapGet("/", () => "Hello World!");

app.MapGet("/cars", (SqlConnection conn) =>
{
    var sql = @"SELECT * FROM Cars";
    var data = connection.Query<Cars>(sql).ToList();
    Console.WriteLine(data.ToString());
    if (data != null)
        {
            return Results.Ok(data); // ASP.NET Core handles JSON serialization
        }
        return Results.NotFound();
});

app.Run(); 

public class Cars {
    public int Id { get; set; }
    public int Name { get; set; }
};
