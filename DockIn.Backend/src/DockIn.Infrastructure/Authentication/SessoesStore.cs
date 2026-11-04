using DockIn.Application.DTOs;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using Microsoft.Extensions.Caching.Memory;

namespace DockIn.Infrastructure.Authentication;

public class SessoesStore : ISessoesStore
{
    private readonly IMemoryCache _cache;

    public SessoesStore(IMemoryCache cache)
    {
        _cache = cache;
    }

    public void Criar(string tokenId, SessaoAutenticada sessao, DateTimeOffset expiraEm)
    {
        _cache.Set("sessao:" + tokenId, sessao, expiraEm);
    }

    public SessaoAutenticada? Obter(string tokenId)
    {
        return _cache.Get<SessaoAutenticada>("sessao:" + tokenId);
    }

    public void Remover(string tokenId)
    {
        _cache.Remove("sessao:" + tokenId);
    }
}