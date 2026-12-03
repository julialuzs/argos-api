using ArgosApi.Data;
using ArgosApi.Domain.Entities;
using ArgosApi.Features.Usuarios;
using Microsoft.EntityFrameworkCore;

namespace ArgosApi.Features.Projetos
{
    /// <summary>
    /// Service responsável por gerenciar os projetos
    /// </summary>
    public class ProjetosService(AppDbContext context, CurrentUser currentUser)
    {
        /// <summary>
        /// Busca projeto pelo identificador público (Guid)
        /// </summary>
        public async Task<Projeto?> GetProjetoPorGuid(Guid guid, CancellationToken cancellationToken)
        {
            return await context.Projetos
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    p => p.Guid == guid && p.ExcluidoEm == null && p.Usuarios.Any(u => u.Id == currentUser.Id),
                    cancellationToken);
        }

        /// <summary>
        /// Busca todos os projeto pelo id do usuário
        /// </summary>
        public async Task<List<Projeto>> ListarProjetosPorUsuario(long idUsuario, CancellationToken cancellationToken)
        {
            return await context.Projetos.AsNoTracking().Where((projeto) =>
                projeto.ExcluidoEm == null &&
                projeto.Usuarios
                    .Select(u => u.Id)
                    .Contains(idUsuario)).ToListAsync(cancellationToken);
        }

        /// <summary>
        /// Busca todos os projeto pelo usuário logado
        /// </summary>
        public async Task<List<Projeto>> ListarProjetosPorUsuarioLogado(CancellationToken cancellationToken)
        {
            return await context.Projetos.AsNoTracking().Where((projeto) =>
                projeto.ExcluidoEm == null &&
                projeto.Usuarios
                    .Select(u => u.Id)
                    .Contains(currentUser.Id)).ToListAsync(cancellationToken);
        }

        /// <summary>
        /// Cria projeto na base de dados
        /// </summary>
        public async Task CriarProjeto(CriacaoProjetoRequest projeto, CancellationToken cancellationToken)
        {
            var usuario = await context.Usuarios.FindAsync([currentUser.Id], cancellationToken);

            var novoProjeto = new Projeto
            {
                Nome = projeto.Nome,
                Descricao = NormalizarDescricao(projeto.Descricao),
                UrlBase = projeto.UrlBase?.Trim() ?? "",
                Rotas = NormalizarRotas(projeto.Rotas),
                IncluirW3c = projeto.IncluirW3c,
                Guid = Guid.NewGuid(),
            };

            if (usuario is not null)
            {
                novoProjeto.Usuarios.Add(usuario);
            }

            await context.Projetos.AddAsync(novoProjeto, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
        }

        /// <summary>
        /// Busca projeto pelo Guid e o altera na base de dados
        /// </summary>
        public async Task<Projeto?> EditarProjeto(Guid guid, CriacaoProjetoRequest request, CancellationToken cancellationToken)
        {
            var entity = await context.Projetos
                .Include(p => p.Usuarios)
                .FirstOrDefaultAsync(
                    p => p.Guid == guid && p.ExcluidoEm == null && p.Usuarios.Any(u => u.Id == currentUser.Id),
                    cancellationToken);
            if (entity == null)
            {
                return null;
            }

            entity.Nome = request.Nome;
            entity.Descricao = NormalizarDescricao(request.Descricao);
            entity.UrlBase = request.UrlBase?.Trim() ?? "";
            entity.Rotas = NormalizarRotas(request.Rotas);
            entity.IncluirW3c = request.IncluirW3c;

            await context.SaveChangesAsync(cancellationToken);
            return entity;
        }

        /// <summary>
        /// Busca projeto pelo Guid e vincula o usuário informado
        /// </summary>
        /// TODO: implementar tratamento de erros
        public async Task<Projeto?> VincularUsuarioNoProjeto(Guid guidProjeto, long idUsuario, CancellationToken cancellationToken)
        {
            var entityProjeto = await context.Projetos.FirstOrDefaultAsync(p => p.Guid == guidProjeto, cancellationToken);
            if (entityProjeto == null)
            {
                return null;
            }

            var entityUsuario = await context.Usuarios.FindAsync([idUsuario], cancellationToken);
            if (entityUsuario == null)
            {
                return null;
            }

            entityProjeto.Usuarios.Add(entityUsuario);
            await context.SaveChangesAsync(cancellationToken);

            return entityProjeto;
        }

        /// <summary>
        /// Marca o projeto como excluído. A linha e os relatórios permanecem.
        /// </summary>
        public async Task<bool> ExcluirProjeto(Guid guid, CancellationToken cancellationToken)
        {
            var entity = await context.Projetos
                .FirstOrDefaultAsync(
                    p => p.Guid == guid && p.ExcluidoEm == null && p.Usuarios.Any(u => u.Id == currentUser.Id),
                    cancellationToken);
            if (entity == null)
            {
                return false;
            }

            entity.ExcluidoEm = DateTime.UtcNow;
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }

        private static string? NormalizarDescricao(string? descricao)
        {
            return string.IsNullOrWhiteSpace(descricao) ? null : descricao.Trim();
        }

        private static string[] NormalizarRotas(string[]? rotas)
        {
            var normalizadas = (rotas ?? [])
                .Select(r => r.Trim())
                .Where(r => r.Length > 0)
                .ToArray();

            return normalizadas.Length > 0 ? normalizadas : ["/"];
        }
    }
}
