using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ApiAppStreaming.Models
{
    public class Playlist
    {
        [Key]
        public int Id_Playlist { get; set; }
        public string Nome { get; set; }
        public int Usuario_Id { get; set; }

        [ForeignKey(nameof(Usuario_Id))]
        public Usuario Usuario { get; set; }

        public virtual ICollection<ItemPlaylist> ItensPlaylist { get; set; } = new List<ItemPlaylist>();
    }
}