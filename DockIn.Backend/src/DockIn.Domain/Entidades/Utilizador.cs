using DockIn.Domain.Enums;

namespace DockIn.Domain.Entidades
{
    public class Utilizador
    {
        public long Id { get; private set; }
        public string Nome { get; private set; } = string.Empty;
        public string EmailNormalizado { get; private set; } = string.Empty;
        public string PasswordHash { get; private set; } = string.Empty;
        public Perfil Perfil { get; private set; }
        public bool Ativo { get; private set; }

        private Utilizador()
        {
        }

        public static Utilizador Criar(string nome, string email, Perfil perfil)
        {
            if (string.IsNullOrWhiteSpace(nome))
                throw new ArgumentException("O nome não pode estar vazio.", nameof(nome));

            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("O e-mail não pode estar vazio.", nameof(email));

            if (!Enum.IsDefined(typeof(Perfil), perfil))
                throw new ArgumentOutOfRangeException(nameof(perfil), "Perfil inválido.");

            return new Utilizador
            {
                Nome = nome.Trim(),
                EmailNormalizado = email.Trim().ToLowerInvariant(),
                PasswordHash = string.Empty,
                Perfil = perfil,
                Ativo = true
            };
        }

        public static Utilizador Criar(string nome, string email, string passwordHash, Perfil perfil)
        {
            if (string.IsNullOrWhiteSpace(nome))
                throw new ArgumentException("O nome não pode estar vazio.", nameof(nome));

            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("O e-mail não pode estar vazio.", nameof(email));

            if (string.IsNullOrWhiteSpace(passwordHash))
                throw new ArgumentException("A hash da password não pode estar vazia.", nameof(passwordHash));

            if (!Enum.IsDefined(typeof(Perfil), perfil))
                throw new ArgumentOutOfRangeException(nameof(perfil), "Perfil inválido.");

            return new Utilizador
            {
                Nome = nome.Trim(),
                EmailNormalizado = email.Trim().ToLowerInvariant(),
                PasswordHash = passwordHash,
                Perfil = perfil,
                Ativo = true
            };
        }

        public void AlterarDados(string nome, string email)
        {
            if (string.IsNullOrWhiteSpace(nome))
                throw new ArgumentException("O nome não pode estar vazio", nameof(nome));
            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("O e-mail não pode estar vazio.", nameof(email));

            Nome = nome.Trim();
            EmailNormalizado = email.Trim().ToLowerInvariant();
        }

        public void AtribuirPerfil(Perfil perfil)
        {
            if (!Enum.IsDefined(typeof(Perfil), perfil))
                throw new ArgumentOutOfRangeException(nameof(perfil), "Perfil inválido.");

            Perfil = perfil;
        }

        public void Ativar()
        {
            Ativo = true;
        }

        public void Desativar()
        {
            Ativo = false;
        }

        public void SetPasswordHash(string hash)
        {
            if (string.IsNullOrWhiteSpace(hash))
                throw new ArgumentException("O hash não pode estar vazio.");

            PasswordHash = hash;
        }
    }
}