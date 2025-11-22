using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;

namespace ApiAppStreaming.Models
{
    public class Conn : DbContext
    {
        public Conn(DbContextOptions<Conn> options) : base(options) { }
        public DbSet<Usuario> Usuario { get; set; }
        public DbSet<Criador> Criador { get; set; }
        public DbSet<Conteudo> Conteudo { get; set; }
        public DbSet<Playlist> Playlist { get; set; }
        public DbSet<ItemPlaylist> ItemPlaylist { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<ItemPlaylist>()
                .HasKey(ip => new { ip.PlaylistId, ip.ConteudoId });

            modelBuilder.Entity<ItemPlaylist>()
                .HasOne(ip => ip.Playlist)
                .WithMany(p => p.ItensPlaylist) 
                .HasForeignKey(ip => ip.PlaylistId);

            modelBuilder.Entity<ItemPlaylist>()
                .HasOne(ip => ip.Conteudo)
                .WithMany(c => c.ItensPlaylist) 
                .HasForeignKey(ip => ip.ConteudoId);
        }
    }
}
