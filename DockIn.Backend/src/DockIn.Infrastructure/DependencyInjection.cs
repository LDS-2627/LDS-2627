using DockIn.Application.Abstractions;
using DockIn.Application.Service;
using DockIn.Infrastructure.Persistence;
using DockIn.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DockIn.Infrastructure
{
    public static class DependecyInjection
    {
        public static IServiceCollection AdicionarInfrastutura(this IServiceCollection services,
            IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection");

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseNpgsql(connectionString));

            //Repositórios
            services.AddScoped<IArtigoRepository, ArtigoRepository>();
            services.AddScoped<IArmazemRepository, ArmazemRepository>();

            //Serviços
            services.AddScoped<IArtigoService, ArtigoService>();
            services.AddScoped<IArmazemService, ArmazemService>();
            return services;
        }
    }
}
