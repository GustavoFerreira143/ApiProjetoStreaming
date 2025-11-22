using Microsoft.AspNetCore.Mvc;
using ApiAppStreaming.Models; 
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;

namespace ApiAppStreaming.Controllers
{
    [ApiController]
    [Route("usuario")]
    [Produces("application/json")] 
    public class UsuarioController : ControllerBase
    {
        private readonly Conn _context;
        private readonly IConfiguration _configuration;
        public UsuarioController(Conn context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        /// <summary>
        /// Verifica se o Token JWT atual ainda é válido.
        /// </summary>
        /// <remarks>
        /// Endpoint leve para "ping" de autenticação. Retorna 200 OK se o token for válido, 
        /// caso contrário, o próprio middleware retornará 401 Unauthorized.
        /// </remarks>
        /// <returns>Status de validação e dados básicos do usuário extraídos do token.</returns>
        /// <response code="200">Token é válido.</response>
        /// <response code="401">Token inválido, expirado ou ausente.</response>
        [HttpGet("validaToken")]
        [Authorize] // O [Authorize] faz todo o trabalho pesado de validação criptográfica e de expiração.
        public IActionResult ValidaToken()
        {
            var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var role = User.FindFirstValue(ClaimTypes.Role);
            var email = User.FindFirstValue(ClaimTypes.Email);
            // Nota: Adicione 'ClaimTypes.Email' se você o incluiu na geração do token.

            // Retornamos um objeto simples confirmando a validade e quem é o usuário.
            return Ok(new
            {
                Valido = true,
                Mensagem = "Token válido.",
                Usuario = new
                {
                    Id = id,
                    Role = role,
                    Email = email
                }
            });
        }

        /// <summary>
        /// Busca todos os usuários (consumidores) cadastrados.
        /// </summary>
        /// <remarks>
        /// Este endpoint retorna uma lista de todos os usuários e também inclui o ID e a Role do usuário autenticado (logado).
        /// **Requer autenticação JWT.**
        /// </remarks>
        /// <returns>Lista de usuários e dados do usuário logado.</returns>
        /// <response code="200">Retorna a lista de usuários.</response>
        /// <response code="401">Não autorizado (token inválido ou ausente).</response>
        [HttpGet("retornaUsers")]
        [Authorize]
        [ProducesResponseType(typeof(RetornaDados), 200)]
        [ProducesResponseType(401)]
        public IActionResult RecebeUsuarios()
        {
            var idUsuarioLogado = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var roleUsuarioLogado = User.FindFirstValue(ClaimTypes.Role);

            var usuarios = _context.Usuario.ToList();
            var valores = new RetornaDados();
            valores.Id = $"ID: {idUsuarioLogado}, Role: {roleUsuarioLogado}";
            valores.Usuarios = usuarios;
            return Ok(valores);
        }

        /// <summary>
        /// Registra um novo usuário (consumidor) na plataforma.
        /// </summary>
        /// <param name="request">Dados do usuário (Nome e Email).</param>
        /// <returns>O usuário recém-criado.</returns>
        /// <response code="201">Usuário criado com sucesso.</response>
        /// <response code="400">Dados inválidos (ex: e-mail em formato incorreto) ou e-mail já em uso.</response>
        [HttpPost("cadastraUser")]
        [ProducesResponseType(typeof(Ok), 201)] 
        [ProducesResponseType(typeof(string), 400)]
        [ProducesResponseType(typeof(ValidationProblemDetails), 400)] 
        public async Task<IActionResult> EnviaUsuario([FromBody] CadastraUser request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            if (await _context.Usuario.AnyAsync(u => u.Email == request.Email))
            {
                return BadRequest("Este e-mail já está em uso.");
            }

            var novoUsuario = new Usuario
            {
                Nome = request.Nome,
                Email = request.Email
            };

            _context.Usuario.Add(novoUsuario);
            await _context.SaveChangesAsync();

            var resposta = new
            {
                Id = novoUsuario.Id_Usuario,
                Nome = novoUsuario.Nome,
                Email = novoUsuario.Email
            };

            return Ok();
        }

        /// <summary>
        /// Registra um novo Criador de conteúdo na plataforma.
        /// </summary>
        /// <param name="request">Dados do criador (Nome e Email).</param>
        /// <returns>O criador recém-criado.</returns>
        /// <response code="201">Criador criado com sucesso.</response>
        /// <response code="400">Dados inválidos ou e-mail já em uso.</response>
        [HttpPost("cadastraCriador")]
        [ProducesResponseType(typeof(Ok), 201)]
        [ProducesResponseType(typeof(string), 400)]
        [ProducesResponseType(typeof(ValidationProblemDetails), 400)] 
        public IActionResult EnviaCriador([FromBody] CadastraCriador request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            if (_context.Criador.Any(c => c.Email == request.Email))
            {
                return BadRequest("Este e-mail já está em uso.");
            }

            var novoCriador = new Criador
            {
                Nome = request.Nome,
                Email = request.Email
            };

            _context.Criador.Add(novoCriador);
            _context.SaveChanges();

            return Ok();
        }

        /// <summary>
        /// Autentica um usuário (consumidor) e retorna um token JWT.
        /// </summary>
        /// <remarks>
        /// **Atenção:** A autenticação atual está validando **apenas o e-mail**. 
        /// </remarks>
        /// <param name="usuarioLogin">Objeto contendo o Email do usuário.</param>
        /// <returns>Token JWT e dados do usuário.</returns>
        /// <response code="200">Login bem-sucedido. Retorna o token e os dados do usuário.</response>
        /// <response code="400">Dados de entrada inválidos (ex: e-mail mal formatado).</response>
        /// <response code="401">Não autorizado (Email não encontrado).</response>
        [HttpPost("loginUsuario")]
        [ProducesResponseType(typeof(object), 200)]
        [ProducesResponseType(typeof(string), 401)]
        [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
        public async Task<IActionResult> LoginUsuario([FromBody] LoginUser usuarioLogin)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var usuarioEncontrado = await _context.Usuario
                .FirstOrDefaultAsync(u => u.Email == usuarioLogin.Email);

            if (usuarioEncontrado == null)
            {
                return Unauthorized("Email não encontrado.");
            }

            var tokenString = GerarTokenJwt(usuarioEncontrado.Id_Usuario, usuarioEncontrado.Email, "Usuario");

            return Ok(new
            {
                message = "Login de Usuário bem-sucedido!",
                token = tokenString,
                usuario = new { usuarioEncontrado.Id_Usuario, usuarioEncontrado.Nome, usuarioEncontrado.Email }
            });
        }

        /// <summary>
        /// Autentica um Criador de conteúdo e retorna um token JWT.
        /// </summary>
        /// <remarks>
        /// **Atenção:** A autenticação atual está validando **apenas o e-mail**. 
        /// </remarks>
        /// <param name="criadorLogin">Objeto contendo o Email do criador.</param>
        /// <returns>Token JWT e dados do criador.</returns>
        /// <response code="200">Login bem-sucedido. Retorna o token e os dados do criador.</response>
        /// <response code="400">Dados de entrada inválidos (ex: e-mail mal formatado).</response>
        /// <response code="401">Não autorizado (Email não encontrado).</response>
        [HttpPost("loginCriador")]
        [ProducesResponseType(typeof(object), 200)] // Retorna um objeto anônimo
        [ProducesResponseType(typeof(string), 401)]
        [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
        public async Task<IActionResult> LoginCriador([FromBody] LoginUser criadorLogin)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var usuarioEncontrado = await _context.Criador
                .FirstOrDefaultAsync(c => c.Email == criadorLogin.Email);

            if (usuarioEncontrado == null)
            {
                return Unauthorized("Email não encontrado.");
            }


            var tokenString = GerarTokenJwt(usuarioEncontrado.Id_Criador, usuarioEncontrado.Email, "Criador");

            return Ok(new
            {
                message = "Login de Criador bem-sucedido!",
                token = tokenString,
                usuario = new { usuarioEncontrado.Id_Criador, usuarioEncontrado.Nome, usuarioEncontrado.Email }
            });
        }

        private string GerarTokenJwt(int usuarioId, string email, string role)
        {
            var secretKey = _configuration["JwtSettings:SecretKey"];
            var issuer = _configuration["JwtSettings:Issuer"];
            var audience = _configuration["JwtSettings:Audience"];

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, usuarioId.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, email),
                new Claim(ClaimTypes.Role, role),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.AddHours(8),
                Issuer = issuer,
                Audience = audience,
                SigningCredentials = credentials
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            var token = tokenHandler.CreateToken(tokenDescriptor);

            return tokenHandler.WriteToken(token);
        }
    }


    public class LoginUser
    {
        /// <summary>
        /// O e-mail usado para o login.
        /// </summary>
        /// <example>usuario@exemplo.com</example>
        [Required(ErrorMessage = "O e-mail é obrigatório.")]
        [EmailAddress(ErrorMessage = "Formato de e-mail inválido.")]
        public string Email { get; set; }
    }

    public class RetornaDados
    {
        /// <summary>
        /// Informações (ID e Role) do usuário autenticado que fez a requisição.
        /// </summary>
        /// <example>ID: 1, Role: Usuario</example>
        public string Id { get; set; }
        /// <summary>
        /// Lista de todos os usuários (consumidores) cadastrados no sistema.
        /// </summary>
        public List<Usuario> Usuarios { get; set; }
    }
    public class CadastraUser
    {
        /// <summary>
        /// Nome completo do usuário.
        /// </summary>
        /// <example>João da Silva</example>
        [Required(ErrorMessage = "O nome é obrigatório.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "O nome deve ter entre 3 e 100 caracteres.")]
        public string Nome { get; set; }

        /// <summary>
        /// E-mail do usuário (deve ser único).
        /// </summary>
        /// <example>joao.silva@exemplo.com</example>
        [Required(ErrorMessage = "O e-mail é obrigatório.")]
        [EmailAddress(ErrorMessage = "Formato de e-mail inválido.")]
        public string Email { get; set; }

    }
    public class CadastraCriador
    {
        /// <summary>
        /// Nome completo do Criador de conteúdo.
        /// </summary>
        /// <example>Criador Famoso</example>
        [Required(ErrorMessage = "O nome é obrigatório.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "O nome deve ter entre 3 e 100 caracteres.")]
        public string Nome { get; set; }

        /// <summary>
        /// E-mail do Criador (deve ser único).
        /// </summary>
        /// <example>criador@exemplo.com</example>
        [Required(ErrorMessage = "O e-mail é obrigatório.")]
        [EmailAddress(ErrorMessage = "Formato de e-mail inválido.")]
        public string Email { get; set; }

    }
}
