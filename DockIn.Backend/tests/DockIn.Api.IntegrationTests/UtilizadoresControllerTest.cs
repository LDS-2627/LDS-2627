using DockIn.Api.Controllers;
using DockIn.Application.DTOs;
using DockIn.Application.Interfaces;
using DockIn.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace DockIn.Api.IntegrationTests;

[Trait("Categoria", "Unitario")]
public class UtilizadoresControllerTests
{
    [Fact]
    public async Task Criar_Devolve201ComDtoERotaParaConsultarUtilizador()
    {
        var dto = new CriarUtilizadorDTO
            { Nome = "Ana", Email = "ana@dockin.local", PalavraPasse = "segredo", Perfil = Perfil.Operador };
        
        var resposta = new UtilizadorRespostaDTO
            { Id = "7", Nome = "Ana", Email = dto.Email, Perfil = Perfil.Operador, Ativo = true };
        
        var service = new Mock<IUtilizadorServico>(MockBehavior.Strict);
        
        service.Setup(x => x.CriarUtilizador(dto)).ReturnsAsync(resposta);
        
        var controller = new UtilizadoresController(service.Object);

        var resultado = await controller.Criar(dto);

        var created = Assert.IsType<CreatedAtActionResult>(resultado.Result);
        
        Assert.Equal(201, created.StatusCode);
        Assert.Equal(nameof(UtilizadoresController.Obter), created.ActionName);
        Assert.Equal("7", created.RouteValues!["id"]);
        Assert.Same(resposta, created.Value);
        service.Verify(x => x.CriarUtilizador(dto), Times.Once);
        service.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Listar_EncaminhaPaginacaoEFiltrosEDevolve200()
    {
        var pagina = new PaginaUtilizadorDTO
            { NumeroPagina = 2, TamanhoPagina = 5, Total = "6", Itens = [new() { Id = "8", Nome = "Ana" }] };
        
        var service = new Mock<IUtilizadorServico>(MockBehavior.Strict);
        
        service.Setup(x => x.ListarUtilizadores(2, 5, "Ana", false)).ReturnsAsync(pagina);
        
        var controller = new UtilizadoresController(service.Object);

        var resultado = await controller.Listar(2, 5, "Ana", false);
        
        var ok = Assert.IsType<OkObjectResult>(resultado.Result);
        
        Assert.Equal(200, ok.StatusCode);
        Assert.Same(pagina, ok.Value);
        service.Verify(x => x.ListarUtilizadores(2, 5, "Ana", false), Times.Once);
        service.VerifyNoOtherCalls();
    }
}