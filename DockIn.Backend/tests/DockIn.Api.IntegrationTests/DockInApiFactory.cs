using System.Security.Claims;
using DockIn.Api.Authentication;
using DockIn.Application.Abstractions;
using DockIn.Application.Dtos.Existencias;
using DockIn.Application.Models.Consultas;
using DockIn.Infrastructure.Repositories;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DockIn.Api.IntegrationTests;

public sealed class DockInApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IConsultaExistenciasRepository>();
            services.AddSingleton<IConsultaExistenciasRepository>(new ConsultaExistenciasRepository(
                localizacoes:
                [
                    new IdentificacaoConsultaDto(101, 10, "A", "Zona", true),
                    new IdentificacaoConsultaDto(102, 10, "B", "Rack", false),
                    new IdentificacaoConsultaDto(103, 10, "C", "Piso", true),
                    new IdentificacaoConsultaDto(104, 10, "D", "Zona", true)
                ],
                existencias:
                [
                    new ExistenciaConsulta(9007199254740993, 101, 100, "Caixas", true,
                        200, "L1", null, 3m, "Unidade", 9007199254740993),
                    new ExistenciaConsulta(2, 101, 101, "Farinha", true,
                        201, "L2", null, 1.250m, "Quilograma", 0),
                    new ExistenciaConsulta(3, 102, 100, "Caixas", true,
                        200, "L1", null, 0m, "Unidade", 0)
                ],
                ligacoes: [(10L, 101L, 102L), (10L, 102L, 103L)]));
            services.RemoveAll<IValidadorSessaoConsulta>();
            services.AddSingleton<IValidadorSessaoConsulta>(new SessoesTeste());
        });
    }

    private sealed class SessoesTeste : IValidadorSessaoConsulta
    {
        public Task<ClaimsPrincipal?> ValidarAsync(string token, CancellationToken cancellationToken)
        {
            (string Perfil, string Plataforma)? dados = token switch
            {
                "gestor-web" => ("GestorStock", "Web"),
                "gestor-mobile" => ("GestorStock", "Mobile"),
                "operador-mobile" => ("Operador", "Mobile"),
                "administrador-web" => ("Administrador", "Web"),
                "licitador-web" => ("Licitador", "Web"),
                "gestor-outra-plataforma" => ("GestorStock", "Outra"),
                _ => null
            };
            if (dados is null)
            {
                return Task.FromResult<ClaimsPrincipal?>(null);
            }

            var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, "1"),
                new Claim(ClaimTypes.Role, dados.Value.Perfil),
                new Claim("plataforma", dados.Value.Plataforma)
            ], "SessaoTeste");
            return Task.FromResult<ClaimsPrincipal?>(new ClaimsPrincipal(identity));
        }
    }
}
