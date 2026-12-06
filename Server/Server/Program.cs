using Microsoft.EntityFrameworkCore;
using Server.Common;
using Server.Data;
using Server.Data.DbQueue;
using Server.Services;

namespace Server
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddHostedService<ServerDiscoveryService>();

            builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

            builder.Services.AddControllers();
            builder.Services.AddSingleton<DatabaseQueueService>();
            builder.Services.AddHostedService<DatabaseQueueWorker>();
            builder.Services.AddHostedService<DatabaseCleanupWorker>();
            builder.Services.AddSingleton<CommandQueueService>();


            var app = builder.Build();

            app.MapControllers();


            //рср
            app.Run("http://0.0.0.0:5000");
        }
    }
}
