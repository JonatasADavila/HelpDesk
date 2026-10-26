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

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Chamado>()
                .HasOne(chamado => chamado.Solicitante)
                .WithMany()
                .HasForeignKey(chamado => chamado.SolicitanteId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}