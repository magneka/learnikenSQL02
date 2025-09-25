#:sdk Microsoft.NET.Sdk.Web
#:package Dapper@2.1.66
#:package Npgsql@9.0.3

using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Dapper;

namespace MinimalApi;

public class Program
{
    [RequiresDynamicCode()]
    public static void Main(string[] args)
    {        
        var connectionString = "Host=postgres;Port=5432;Database=postgres;Username=LearnikenUser;Password=LearnikenUserPassword25!;SSL Mode=Prefer;Trust Server Certificate=true;Maximum Pool Size=50;";

        var builder = WebApplication.CreateBuilder(args);

        var connection = new NpgsqlConnection(connectionString);
        connection.Open();

        builder.Services.AddScoped<NpgsqlConnection>(_ => new NpgsqlConnection(connectionString));
        var app = builder.Build();

        Console.WriteLine("\n** WOW, API IS RUNNING.... **\n");

        app.MapGet("/", () => "Hello World!!!");

        app.MapGet("/customers", [RequiresDynamicCode("SQL queries require dynamic code")] (NpgsqlConnection conn) =>
        {
            var sql = @"SELECT id, Firstname FROM Customers";
            var data = conn.Query<CustomerDto>(sql);
            Console.WriteLine(data.ToString());
            if (data != null)
            {
                return Results.Ok(data);
            }
            return Results.NotFound();
        });

        app.Run();
    }
}

public class CustomerDto
{
    public required string Id { get; set; }
    public required string Firstname { get; set; }
    public required string Lastname { get; set; }
    public required string Email { get; set; }
}
