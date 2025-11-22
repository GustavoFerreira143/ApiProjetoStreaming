using System.ComponentModel.DataAnnotations;

namespace ApiAppStreaming.Models
{
    public class Usuario
    {
        [Key]
        public int Id_Usuario { get; private set; }
        public string Nome { get; set; }

        [EmailAddress]
        public string Email { get; set; }
        public List<Playlist> Playlists { get; set; } = new List<Playlist>();
    }
}