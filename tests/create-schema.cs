// Creates an empty forum database for tests. Usage: dotnet run tests/create-schema.cs
// Reads the connection string from ConnectionStrings__DefaultConnection.
#:project ../Data/Data.csproj
#:property PublishAot=false
using Forum.Data.Contexts;
using Microsoft.EntityFrameworkCore;

var connection = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
	?? throw new InvalidOperationException("ConnectionStrings__DefaultConnection is not set.");

using var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connection).Options);
Console.WriteLine($"Created: {context.Database.EnsureCreated()}");
