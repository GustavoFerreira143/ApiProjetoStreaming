using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace ApiAppStreaming.Models
{
    public class ConteudoUpload
    {
        [Required]
        public string Titulo { get; set; }
        [Required]
        public string Tipo { get; set; }

        [Required]
        public IFormFile VideoFile { get; set; }

        [Required]
        public IFormFile ThumbnailFile { get; set; }
    }
}