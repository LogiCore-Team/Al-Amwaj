using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using AlAmwaj.Models;
namespace AlAmwaj.Infrastructure.Persistence;

public class NeondbContextFactory : IDesignTimeDbContextFactory<NeondbContext>
{
    public NeondbContext CreateDbContext(string[] args)
    {
        var configuration = BuildConfiguration();
        var optionsBuilder = new DbContextOptionsBuilder<NeondbContext>();
        optionsBuilder.UseNpgsql(configuration.GetConnectionString("MYDB"));
        return new NeondbContext(optionsBuilder.Options);
    }

    private static IConfiguration BuildConfiguration()
    {
        DesignTimeDbContextHelper.LoadDotEnv();
        return new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();
    }
}

public class UsersDbContextFactory : IDesignTimeDbContextFactory<UsersDbContext>
{
    public UsersDbContext CreateDbContext(string[] args)
    {
        var configuration = BuildConfiguration();
        var optionsBuilder = new DbContextOptionsBuilder<UsersDbContext>();
        optionsBuilder.UseNpgsql(configuration.GetConnectionString("User"));
        return new UsersDbContext(optionsBuilder.Options);
    }

    private static IConfiguration BuildConfiguration()
    {
        DesignTimeDbContextHelper.LoadDotEnv();
        return new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();
    }
}

internal static class DesignTimeDbContextHelper
{
    public static void LoadDotEnv()
    {
        var current = Directory.GetCurrentDirectory();
        string? envPath = null;
        if (File.Exists(Path.Combine(current, ".env")))
        {
            envPath = Path.Combine(current, ".env");
        }
        else
        {
            var parent = Directory.GetParent(current)?.FullName;
            if (parent != null && File.Exists(Path.Combine(parent, ".env")))
            {
                envPath = Path.Combine(parent, ".env");
            }
        }

        if (envPath != null)
        {
            foreach (var rawLine in File.ReadAllLines(envPath))
            {
                var line = rawLine.Trim();
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#')) continue;
                var idx = line.IndexOf('=');
                if (idx > 0)
                {
                    var key = line[..idx].Trim();
                    var value = line[(idx + 1)..].Trim();
                    if (Environment.GetEnvironmentVariable(key) == null)
                    {
                        Environment.SetEnvironmentVariable(key, value);
                    }
                }
            }
        }
    }
}

