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
    [Route("upload")]
    [Produces("application/json")]
    public class VideoController : Controller
    {
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly Conn _context;

        public VideoController(IWebHostEnvironment webHostEnvironment, Conn context)
        {
            _webHostEnvironment = webHostEnvironment;
            _context = context;
        }

        /// <summary>
        /// Realiza o upload de um novo vídeo e sua thumbnail (apenas Criadores).
        /// </summary>
        /// <remarks>
        /// Este endpoint é **exclusivo para usuários com a role 'Criador'**.
        /// Ele aceita dados de formulário (`multipart/form-data`) contendo o arquivo de vídeo, 
        /// a thumbnail e os metadados (título, tipo).
        /// O limite de tamanho do request é desabilitado para permitir arquivos grandes.
        /// </remarks>
        /// <param name="model">Dados do formulário (Título, Tipo, VideoFile, ThumbnailFile).</param>
        /// <returns>Um objeto JSON com success(bool), message(string) e data(Conteudo).</returns>
        /// <response code="200">Upload bem-sucedido. Retorna objeto padronizado com success=true.</response>
        /// <response code="400">Requisição inválida (ex: arquivo de vídeo ou thumbnail ausente).</response>
        /// <response code="401">Não autorizado (usuário não é 'Criador' ou não está logado).</response>
        [HttpPost("enviaNovoVideo")]
        [Authorize]
        [DisableRequestSizeLimit]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(200)] // Removido typeof(Conteudo) pois agora retorna um objeto wrapper anônimo
        [ProducesResponseType(typeof(string), 400)]
        [ProducesResponseType(typeof(string), 401)]
        public async Task<IActionResult> EnviarPost([FromForm] ConteudoUpload model)
        {
            var idUsuarioLogado = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var roleUsuarioLogado = User.FindFirstValue(ClaimTypes.Role);
            Console.WriteLine($"[API DEBUG] Usuário ID: {idUsuarioLogado}, Role: {roleUsuarioLogado}");

            if (roleUsuarioLogado != "Criador")
            {
                return Unauthorized("Usuário não autorizado");
            }

            if (model.VideoFile == null || model.VideoFile.Length == 0)
            {
                return BadRequest("Nenhum arquivo de vídeo enviado.");
            }

            if (model.ThumbnailFile == null || model.ThumbnailFile.Length == 0)
            {
                return BadRequest("Nenhum arquivo de thumbnail enviado.");
            }

            string videoLink = await SalvarArquivo(model.VideoFile, "videos");
            string thumbnailLink = await SalvarArquivo(model.ThumbnailFile, "thumbnails");
            var conteudo = new Conteudo
            {
                Titulo = model.Titulo,
                Tipo = model.Tipo,
                Video = videoLink,
                Thumbnail = thumbnailLink,
                Criador_Id = int.Parse(idUsuarioLogado)
            };

            _context.Conteudo.Add(conteudo);
            await _context.SaveChangesAsync();

            // Retorno padronizado
            return Ok(new
            {
                success = true,
                message = "Vídeo enviado com sucesso.",
                data = conteudo
            });
        }

        /// <summary>
        /// Busca todos os vídeos (conteúdos) cadastrados na plataforma.
        /// </summary>
        /// <remarks>
        /// Endpoint público que retorna uma lista de todos os vídeos disponíveis para qualquer usuário.
        /// </remarks>
        /// <returns>Uma lista de objetos 'Conteudo'.</returns>
        /// <response code="200">Retorna a lista de todos os vídeos.</response>
        [HttpGet("recebeVideosUser")]
        [ProducesResponseType(typeof(IEnumerable<Conteudo>), 200)]
        public async Task<IActionResult> RecebePosts()
        {
            var videos = await _context.Conteudo.ToArrayAsync();
            return Ok(videos);
        }


        // --- ROTA ALTERADA DE POST PARA GET ---

        /// <summary>
        /// Busca os dados de um vídeo específico pelo ID (visão do usuário).
        /// </summary>
        /// <remarks>
        /// Endpoint público. Retorna dados selecionados do vídeo, incluindo o nome do criador.
        /// </remarks>
        /// <param name="id_video">O ID do vídeo a ser buscado (via URL).</param>
        /// <returns>Dados do vídeo (ID, Título, Link do Vídeo, Nome do Criador).</returns>
        /// <response code="200">Retorna os dados do vídeo.</response>
        /// <response code="400">ID do vídeo inválido (menor ou equal a zero).</response>
        /// <response code="404">Vídeo não encontrado com o ID fornecido.</response>
        [HttpGet("recebeVideoUser/{id_video:int}")] 
        [ProducesResponseType(typeof(object), 200)]
        [ProducesResponseType(typeof(string), 400)]
        [ProducesResponseType(typeof(string), 404)]
        public async Task<IActionResult> RecebeVideo([FromRoute] int id_video) 
        {
            if (id_video <= 0) // ALTERADO
            {
                return BadRequest("ID do vídeo inválido.");
            }

            var videoData = await _context.Conteudo
                                .Where(c => c.Id_Conteudo == id_video) 
                                .Select(c => new
                                {
                                    Id_Conteudo = c.Id_Conteudo,
                                    Titulo = c.Titulo,
                                    Video = c.Video,
                                    NomeCriador = c.Criador.Nome
                                })
                                .FirstOrDefaultAsync();

            if (videoData == null)
            {
                return NotFound("Vídeo não encontrado.");
            }

            return Ok(videoData);
        }

        /// <summary>
        /// Busca todos os vídeos enviados pelo Criador autenticado.
        /// </summary>
        /// <remarks>
        /// Este endpoint é **exclusivo para usuários com a role 'Criador'**.
        /// Ele retorna apenas os vídeos que pertencem ao usuário que está fazendo a requisição.
        /// </remarks>
        /// <returns>Uma lista de objetos 'Conteudo' do criador logado.</returns>
        /// <response code="200">Retorna a lista de vídeos do criador.</response>
        /// <response code="401">Não autorizado (usuário não é 'Criador' ou token é inválido).</response>
        [HttpGet("recebeVideosCriador")]
        [Authorize]
        [ProducesResponseType(typeof(IEnumerable<Conteudo>), 200)]
        [ProducesResponseType(typeof(string), 401)]
        public async Task<IActionResult> RecebeVideosCriador()
        {
            var idUsuarioLogado = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var roleUsuarioLogado = User.FindFirstValue(ClaimTypes.Role);

            if (roleUsuarioLogado != "Criador")
            {
                return Unauthorized("Usuário não autorizado");
            }

            if (string.IsNullOrEmpty(idUsuarioLogado))
            {
                return Unauthorized("Token de usuário inválido.");
            }

            if (!int.TryParse(idUsuarioLogado, out int idCriadorLogado))
            {
                return Unauthorized("Formato de ID de usuário inválido no token.");
            }

            var videosDoCriador = await _context.Conteudo
                                    .Where(c => c.Criador_Id == idCriadorLogado)
                                    .ToListAsync();

            return Ok(videosDoCriador);
        }

        // --- ROTA ALTERADA DE POST PARA GET ---

        /// <summary>
        /// Busca um vídeo específico (pelo ID) que pertence ao Criador autenticado.
        /// </summary>
        /// <remarks>
        /// Este endpoint é **exclusivo para usuários com a role 'Criador'**.
        /// Ele verifica se o vídeo solicitado realmente pertence ao criador logado antes de retorná-lo.
        /// </remarks>
        /// <param name="id_video">O ID do vídeo a ser buscado (via URL).</param>
        /// <returns>Dados do vídeo (ID, Título, Link do Vídeo).</returns>
        /// <response code="200">Retorna os dados do vídeo.</response>
        /// <response code="400">ID do vídeo inválido.</response>
        /// <response code="401">Não autorizado (não é 'Criador' ou token inválido).</response>
        /// <response code="404">Vídeo não encontrado ou não pertence a este criador.</response>
        [HttpGet("recebeVideoCriador/{id_video:int}")] 
        [Authorize]
        [ProducesResponseType(typeof(object), 200)]
        [ProducesResponseType(typeof(string), 400)]
        [ProducesResponseType(typeof(string), 401)]
        [ProducesResponseType(typeof(string), 404)]
        public async Task<IActionResult> RecebeVideoCriador([FromRoute] int id_video)
        {
            var idUsuarioLogado = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var roleUsuarioLogado = User.FindFirstValue(ClaimTypes.Role);

            if (roleUsuarioLogado != "Criador")
            {
                return Unauthorized("Usuário não autorizado");
            }

            if (string.IsNullOrEmpty(idUsuarioLogado))
            {
                return Unauthorized("Token de usuário inválido.");
            }

            if (!int.TryParse(idUsuarioLogado, out int idCriadorLogado))
            {
                return Unauthorized("Formato de ID de usuário inválido no token.");
            }

            if (id_video <= 0) // ALTERADO
            {
                return BadRequest("ID do vídeo inválido.");
            }

            var videoData = await _context.Conteudo
                                .Where(c => c.Id_Conteudo == id_video && c.Criador_Id == idCriadorLogado) 
                                .Select(c => new
                                {
                                    Id_Conteudo = c.Id_Conteudo,
                                    Titulo = c.Titulo,
                                    Video = c.Video
                                })
                                .FirstOrDefaultAsync();

            if (videoData == null)
            {
                return NotFound("Vídeo não encontrado.");
            }

            return Ok(videoData);
        }

        private async Task<string> SalvarArquivo(IFormFile file, string subdiretorio)
        {
            string uploadDir = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", subdiretorio);

            if (!Directory.Exists(uploadDir))
            {
                Directory.CreateDirectory(uploadDir);
            }

            string extensao = Path.GetExtension(file.FileName);
            string nomeArquivoUnico = $"{Guid.NewGuid()}{extensao}";
            string caminhoCompleto = Path.Combine(uploadDir, nomeArquivoUnico);

            using (var fileStream = new FileStream(caminhoCompleto, FileMode.Create))
            {
                await file.CopyToAsync(fileStream);
            }

            string linkRelativo = $"/uploads/{subdiretorio}/{nomeArquivoUnico}";
            return linkRelativo;
        }
    }

    /// <summary>
    /// Modelo de dados para o upload de um novo conteúdo (multipart/form-data).
    /// </summary>
    public class ConteudoUpload
    {
        /// <summary>
        /// Título do vídeo.
        /// </summary>
        /// <example>Meu Primeiro Vídeo</example>
        [Required(ErrorMessage = "O Título é obrigatório.")]
        [StringLength(200)]
        public string Titulo { get; set; }

        /// <summary>
        /// Tipo/Categoria do vídeo (ex: "Gameplay", "Tutorial", "Vlog").
        /// </summary>
        /// <example>Tutorial</example>
        [Required(ErrorMessage = "O Tipo é obrigatório.")]
        [StringLength(50)]
        public string Tipo { get; set; }

        /// <summary>
        /// O arquivo de vídeo (ex: .mp4, .mov, .avi).
        /// </summary>
        [Required(ErrorMessage = "O arquivo de vídeo (VideoFile) é obrigatório.")]
        public IFormFile VideoFile { get; set; }

        /// <summary>
        /// O arquivo de imagem da thumbnail (ex: .jpg, .png).
        /// </summary>
        [Required(ErrorMessage = "O arquivo de thumbnail (ThumbnailFile) é obrigatório.")]
        public IFormFile ThumbnailFile { get; set; }
    }
}