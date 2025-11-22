using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ApiAppStreaming.Models
{
    public class Conteudo
    {
        [Key]
        public int Id_Conteudo { get; set; }
        public string Titulo { get; set; }
        public string Tipo { get; set; }
        public string Video { get; set; } 
        public string Thumbnail { get; set; }
        public int Criador_Id { get; set; }

        [ForeignKey(nameof(Criador_Id))]
        public Criador Criador { get; set; }
        public virtual ICollection<ItemPlaylist> ItensPlaylist { get; set; } = new List<ItemPlaylist>();
    }
}