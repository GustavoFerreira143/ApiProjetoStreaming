using System.ComponentModel.DataAnnotations;

namespace ApiAppStreaming.Models
{
    public class Criador
    {
        [Key]
        public int Id_Criador { get; private set; }
        public string Nome { get; set; }
        public string Email { get; set; }
        public List<Conteudo> Conteudos { get; set; } = new List<Conteudo>();
    }
}
