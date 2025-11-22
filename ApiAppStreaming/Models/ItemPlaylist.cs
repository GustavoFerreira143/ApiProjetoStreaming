using System.ComponentModel.DataAnnotations.Schema;

namespace ApiAppStreaming.Models
{
    public class ItemPlaylist
    {
        public int PlaylistId { get; set; }

        [ForeignKey(nameof(PlaylistId))]
        public Playlist Playlist { get; set; }

        public int ConteudoId { get; set; }

        [ForeignKey(nameof(ConteudoId))]
        public Conteudo Conteudo { get; set; }

    }
}
