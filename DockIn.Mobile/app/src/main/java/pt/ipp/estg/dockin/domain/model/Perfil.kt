package pt.ipp.estg.dockin.domain.model

// Perfis com acesso ao Mobile. Os nomes são os que a API envia no JSON, por isso não se traduzem.
// Administrador e Licitador só usam a Web; a API recusa-os aqui com 403.
enum class Perfil {
    Operador,
    GestorStock,
}
