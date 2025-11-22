using Microsoft.AspNetCore.Mvc;
using ApiAppStreaming.Models; 
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace ApiAppStreaming.Controllers
{
    [ApiController]
    [Route("playlists")] 
    [Produces("application/json")]
    [Authorize] 
    public class PlaylistController : Controller
    {
        private readonly Conn _context;

        public PlaylistController(Conn context)
        {
            _context = context;
        }

        /// <summary>
        /// Cria uma nova playlist para o usuário autenticado.
        /// </summary>
        /// <param name="model">Objeto contendo o nome da nova playlist.</param>
        /// <returns>A playlist recém-criada.</returns>
        /// <response code="201">Playlist criada com sucesso. Retorna a nova playlist.</response>
        /// <response code="400">Dados inválidos (ex: nome da playlist ausente).</response>
        /// <response code="401">Não autorizado (token inválido).</response>
        /// <response code="500">Erro interno do servidor.</response>
        [HttpPost]
        [ProducesResponseType(typeof(Playlist), 201)]
        [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
        [ProducesResponseType(typeof(string), 401)]
        [ProducesResponseType(typeof(string), 500)]
        public async Task<IActionResult> CriarPlaylist([FromBody] PlaylistsRequest model)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var idUsuarioLogado = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(idUsuarioLogado) || !int.TryParse(idUsuarioLogado, out int idUsuarioParsed))
            {
                return Unauthorized("Token de usuário inválido.");
            }

            var novaPlaylist = new Playlist
            {
                Nome = model.Nome,
                Usuario_Id = idUsuarioParsed
            };

            try
            {
                _context.Playlist.Add(novaPlaylist);
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Erro interno ao salvar a playlist: {ex.Message}");
            }

            return CreatedAtAction(nameof(AcessaPlaylist), new { playlistId = novaPlaylist.Id_Playlist }, novaPlaylist);
        }

        /// <summary>
        /// Lista todas as playlists criadas pelo usuário autenticado.
        /// </summary>
        /// <returns>Uma lista de playlists.</returns>
        /// <response code="200">Retorna a lista de playlists do usuário.</response>
        /// <response code="401">Não autorizado (token inválido).</response>
        /// <response code="500">Erro interno do servidor.</response>
        [HttpGet] 
        [ProducesResponseType(typeof(IEnumerable<Playlist>), 200)]
        [ProducesResponseType(typeof(string), 401)]
        [ProducesResponseType(typeof(string), 500)]
        public async Task<IActionResult> ListaPlaylist()
        {
            var idUsuarioLogado = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(idUsuarioLogado) || !int.TryParse(idUsuarioLogado, out int idUsuarioParsed))
            {
                return Unauthorized("Token de usuário inválido.");
            }

            try
            {
                var playlists = await _context.Playlist
                    .Where(p => p.Usuario_Id == idUsuarioParsed)
                    .ToListAsync();

                return Ok(playlists);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Erro interno ao recuperar Playlists: {ex.Message}");
            }
        }

        /// <summary>
        /// Acessa uma playlist específica e lista todos os vídeos contidos nela.
        /// </summary>
        /// <param name="playlistId">O ID da playlist a ser acessada.</param>
        /// <returns>Uma lista de objetos 'Conteudo' (vídeos) da playlist.</returns>
        /// <response code="200">Retorna os vídeos da playlist.</response>
        /// <response code="401">Não autorizado (token inválido).</response>
        /// <response code="403">Acesso negado (a playlist não pertence ao usuário).</response>
        /// <response code="404">Playlist não encontrada.</response>
        /// <response code="500">Erro interno do servidor.</response>
        [HttpGet("{playlistId:int}")] 
        [ProducesResponseType(typeof(IEnumerable<Conteudo>), 200)]
        [ProducesResponseType(typeof(string), 401)]
        [ProducesResponseType(typeof(string), 403)]
        [ProducesResponseType(typeof(string), 404)]
        [ProducesResponseType(typeof(string), 500)]
        public async Task<IActionResult> AcessaPlaylist([FromRoute] int playlistId)
        {
            var idUsuarioLogado = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(idUsuarioLogado) || !int.TryParse(idUsuarioLogado, out int idUsuarioParsed))
            {
                return Unauthorized("Token de usuário inválido.");
            }

            try
            {
                var playlist = await _context.Playlist
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.Id_Playlist == playlistId);

                if (playlist == null)
                {
                    return NotFound("Playlist não encontrada.");
                }

                if (playlist.Usuario_Id != idUsuarioParsed)
                {
                    return Forbid("Esta playlist não pertence ao usuário logado.");
                }

                var conteudosDaPlaylist = await _context.ItemPlaylist
                    .Where(ip => ip.PlaylistId == playlistId)
                    .Select(ip => ip.Conteudo) 
                    .ToListAsync();

                return Ok(conteudosDaPlaylist);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Erro interno ao recuperar os vídeos da playlist: {ex.Message}");
            }
        }

        /// <summary>
        /// Adiciona um vídeo (Conteudo) a uma playlist.
        /// </summary>
        /// <param name="playlistId">O ID da playlist onde o vídeo será adicionado.</param>
        /// <param name="conteudoId">O ID do vídeo (Conteudo) a ser adicionado.</param>
        /// <returns>Mensagem de sucesso.</returns>
        /// <response code="200">Vídeo adicionado com sucesso.</response>
        /// <response code="400">Vídeo já existe na playlist.</response>
        /// <response code="401">Não autorizado (token inválido).</response>
        /// <response code="403">Acesso negado (a playlist não pertence ao usuário).</response>
        /// <response code="404">Playlist ou Conteúdo não encontrado.</response>
        [HttpPost("{playlistId:int}/videos/{conteudoId:int}")] 
        [ProducesResponseType(typeof(string), 200)]
        [ProducesResponseType(typeof(string), 400)]
        [ProducesResponseType(typeof(string), 401)]
        [ProducesResponseType(typeof(string), 403)]
        [ProducesResponseType(typeof(string), 404)]
        public async Task<IActionResult> AdicionarVideoNaPlaylist([FromRoute] int playlistId, [FromRoute] int conteudoId)
        {
            var idUsuarioLogado = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(idUsuarioLogado) || !int.TryParse(idUsuarioLogado, out int idUsuarioParsed))
            {
                return Unauthorized("Token de usuário inválido.");
            }

            var playlist = await _context.Playlist.FindAsync(playlistId);
            if (playlist == null) return NotFound("Playlist não encontrada.");

            if (playlist.Usuario_Id != idUsuarioParsed)
            {
                return Forbid("Esta playlist não pertence ao usuário logado.");
            }

            var conteudo = await _context.Conteudo.FindAsync(conteudoId);
            if (conteudo == null) return NotFound("Conteúdo não encontrado.");

            bool jaExiste = await _context.ItemPlaylist
                .AnyAsync(ip => ip.PlaylistId == playlistId && ip.ConteudoId == conteudoId);

            if (jaExiste)
            {
                return BadRequest("Este vídeo já está na playlist.");
            }

            var novoItem = new ItemPlaylist
            {
                PlaylistId = playlistId,
                ConteudoId = conteudoId
            };
            _context.ItemPlaylist.Add(novoItem);

            await _context.SaveChangesAsync();

            return Ok("Vídeo adicionado à playlist.");
        }

        /// <summary>
        /// Altera o nome de uma playlist existente.
        /// </summary>
        /// <param name="playlistId">O ID da playlist a ser renomeada.</param>
        /// <param name="model">Objeto contendo o novo nome para a playlist.</param>
        /// <returns>A playlist com o nome atualizado.</returns>
        /// <response code="200">Playlist renomeada com sucesso.</response>
        /// <response code="400">Dados inválidos (ex: novo nome ausente).</response>
        /// <response code="401">Não autorizado (token inválido).</response>
        /// <response code="403">Acesso negado (a playlist não pertence ao usuário).</response>
        /// <response code="404">Playlist não encontrada.</response>
        [HttpPatch("{playlistId:int}")] // Rota: PATCH /playlists/1
        [ProducesResponseType(typeof(Playlist), 200)]
        [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
        [ProducesResponseType(typeof(string), 401)]
        [ProducesResponseType(typeof(string), 403)]
        [ProducesResponseType(typeof(string), 404)]
        public async Task<IActionResult> RenomearPlaylist([FromRoute] int playlistId, [FromBody] PlaylistsRequest model)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var idUsuarioLogado = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(idUsuarioLogado) || !int.TryParse(idUsuarioLogado, out int idUsuarioParsed))
            {
                return Unauthorized("Token de usuário inválido.");
            }

            var playlist = await _context.Playlist.FindAsync(playlistId);
            if (playlist == null)
            {
                return NotFound("Playlist não encontrada.");
            }

            if (playlist.Usuario_Id != idUsuarioParsed)
            {
                return Forbid("Esta playlist não pertence ao usuário logado.");
            }

            playlist.Nome = model.Nome; 
            _context.Entry(playlist).State = EntityState.Modified;
            await _context.SaveChangesAsync();

            return Ok(playlist);
        }

        /// <summary>
        /// Remove um vídeo (Conteudo) de uma playlist.
        /// </summary>
        /// <param name="playlistId">O ID da playlist.</param>
        /// <param name="conteudoId">O ID do vídeo (Conteudo) a ser removido.</param>
        /// <returns>Sem conteúdo.</returns>
        /// <response code="204">Vídeo removido da playlist com sucesso.</response>
        /// <response code="401">Não autorizado (token inválido).</response>
        /// <response code="403">Acesso negado (a playlist não pertence ao usuário).</response>
        /// <response code="404">Playlist, Conteúdo ou a associação entre eles não encontrada.</response>
        [HttpDelete("{playlistId:int}/videos/{conteudoId:int}")] 
        [ProducesResponseType(204)]
        [ProducesResponseType(typeof(string), 401)]
        [ProducesResponseType(typeof(string), 403)]
        [ProducesResponseType(typeof(string), 404)]
        public async Task<IActionResult> RemoverVideoDaPlaylist([FromRoute] int playlistId, [FromRoute] int conteudoId)
        {
            var idUsuarioLogado = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(idUsuarioLogado) || !int.TryParse(idUsuarioLogado, out int idUsuarioParsed))
            {
                return Unauthorized("Token de usuário inválido.");
            }

            var playlist = await _context.Playlist
                .AsNoTracking() 
                .FirstOrDefaultAsync(p => p.Id_Playlist == playlistId);

            if (playlist == null)
            {
                return NotFound("Playlist não encontrada.");
            }

            if (playlist.Usuario_Id != idUsuarioParsed)
            {
                return Forbid("Esta playlist não pertence ao usuário logado.");
            }

            // Encontra o item específico (a associação)
            var itemPlaylist = await _context.ItemPlaylist
                .FirstOrDefaultAsync(ip => ip.PlaylistId == playlistId && ip.ConteudoId == conteudoId);

            if (itemPlaylist == null)
            {
                return NotFound("Vídeo não encontrado nesta playlist.");
            }

            _context.ItemPlaylist.Remove(itemPlaylist);
            await _context.SaveChangesAsync();

            return NoContent(); 
        }

        /// <summary>
        /// Deleta permanentemente uma playlist e todos os vídeos associados a ela.
        /// </summary>
        /// <param name="playlistId">O ID da playlist a ser deletada.</param>
        /// <returns>Sem conteúdo.</returns>
        /// <response code="204">Playlist deletada com sucesso.</response>
        /// <response code="401">Não autorizado (token inválido).</response>
        /// <response code="403">Acesso negado (a playlist não pertence ao usuário).</response>
        /// <response code="404">Playlist não encontrada.</response>
        [HttpDelete("{playlistId:int}")] 
        [ProducesResponseType(204)]
        [ProducesResponseType(typeof(string), 401)]
        [ProducesResponseType(typeof(string), 403)]
        [ProducesResponseType(typeof(string), 404)]
        public async Task<IActionResult> DeletarPlaylist([FromRoute] int playlistId)
        {
            var idUsuarioLogado = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(idUsuarioLogado) || !int.TryParse(idUsuarioLogado, out int idUsuarioParsed))
            {
                return Unauthorized("Token de usuário inválido.");
            }

            var playlist = await _context.Playlist.FindAsync(playlistId);
            if (playlist == null)
            {
                return NotFound("Playlist não encontrada.");
            }

            if (playlist.Usuario_Id != idUsuarioParsed)
            {
                return Forbid("Esta playlist não pertence ao usuário logado.");
            }
            var items = _context.ItemPlaylist.Where(ip => ip.PlaylistId == playlistId);
            _context.ItemPlaylist.RemoveRange(items);

            _context.Playlist.Remove(playlist); // Deleta a playlist

            await _context.SaveChangesAsync();

            return NoContent();
        }
    }

    /// <summary>
    /// Modelo de dados para criar ou renomear uma playlist.
    /// </summary>
    public class PlaylistsRequest
    {
        /// <summary>
        /// O nome da playlist.
        /// </summary>
        /// <example>Minha Playlist de Favoritos</example>
        [Required(ErrorMessage = "O nome da playlist é obrigatório.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "O nome deve ter entre 3 e 100 caracteres.")]
        public string Nome { get; set; }
    }

}