using HelpDask.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace HelpDask.Data
{
    public class HelpDaskContext : IdentityDbContext<Usuario>
    {
        public HelpDaskContext(DbContextOptions<HelpDaskContext> options)
            : base(options)
        {
        }

        public DbSet<Chamado> Chamados { get; set; }

        public DbSet<ContadorChamados> ContadoresChamados { get; set; }

        public DbSet<Setor> Setores { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Chamado>()
                .HasOne(chamado => chamado.Solicitante)
                .WithMany()
                .HasForeignKey(chamado => chamado.SolicitanteId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Chamado>()
                .HasOne(chamado => chamado.Responsavel)
                .WithMany()
                .HasForeignKey(chamado => chamado.ResponsavelId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ContadorChamados>()
                .HasKey(contador => contador.SolicitanteId);

            builder.Entity<ContadorChamados>()
                .HasOne<Usuario>()
                .WithMany()
                .HasForeignKey(contador => contador.SolicitanteId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ContadorChamados>()
                .Property(contador => contador.Versao)
                .IsConcurrencyToken();

            builder.Entity<Chamado>()
                .HasIndex(chamado => new
                {
                    chamado.SolicitanteId,
                    chamado.NumeroPessoal
                })
                .IsUnique();

            builder.Entity<Setor>()
                .Property(setor => setor.Nome)
                .IsRequired()
                .HasMaxLength(100);

            builder.Entity<Usuario>()
                .HasOne(usuario => usuario.Setor)
                .WithMany()
                .HasForeignKey(usuario => usuario.SetorId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Chamado>()
                .HasOne(chamado => chamado.Setor)
                .WithMany()
                .HasForeignKey(chamado => chamado.SetorId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}