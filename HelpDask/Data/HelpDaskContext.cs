using HelpDask.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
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
        public DbSet<PerifericoConta> PerifericosContas { get; set; }
        public DbSet<CategoriaChamado> CategoriasChamados { get; set; }
        public DbSet<HistoricoChamado> HistoricosChamados { get; set; }
        public DbSet<MensagemChamado> MensagensChamados { get; set; }
        public DbSet<AnexoMensagem> AnexosMensagens { get; set; }
        public DbSet<LeituraChamado> LeituraChamados { get; set; }
        public DbSet<AnexoChamado> Anexos { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<PerifericoConta>(periferico =>
            {
                periferico.HasOne(item => item.Conta)
                    .WithMany()
                    .HasForeignKey(item => item.ContaId)
                    .OnDelete(DeleteBehavior.Restrict);

                periferico.OwnsOne(item => item.Detalhes);
                periferico.Navigation(item => item.Detalhes).IsRequired();
            });

            builder.Entity<CategoriaChamado>(categoria =>
            {
                categoria.ToTable("CategoriasChamados");
                categoria.Property(item => item.Nome).IsRequired().HasMaxLength(100);
                categoria.HasIndex(item => item.Nome).IsUnique();
            });

            builder.Entity<Chamado>()
                .HasOne(chamado => chamado.Categoria)
                .WithMany()
                .HasForeignKey(chamado => chamado.CategoriaId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Usuario>()
                .Property(usuario => usuario.Ativa)
                .HasDefaultValue(true);

            builder.Entity<AnexoChamado>(anexo =>
            {
                anexo.ToTable("AnexoChamado");

                anexo.Property(item => item.Id).ValueGeneratedNever();
                anexo.Property(item => item.NomeOriginal).IsRequired().HasMaxLength(255);
                anexo.Property(item => item.TipoConteudo).IsRequired().HasMaxLength(127);
                anexo.Property(item => item.Sha256).IsRequired().HasMaxLength(64);

                anexo.HasOne(item => item.Chamado)
                    .WithMany(chamado => chamado.Anexos)
                    .HasForeignKey(item => item.ChamadoId)
                    .OnDelete(DeleteBehavior.Restrict);

                anexo.HasIndex(item => new { item.ChamadoId, item.Ordem })
                    .IsUnique();
            });

            builder.Entity<LeituraChamado>()
                .HasKey(leitura => new
                {
                    leitura.ChamadoId,
                    leitura.UsuarioId
                });

            builder.Entity<LeituraChamado>()
                .HasOne(leitura => leitura.Chamado)
                .WithMany()
                .HasForeignKey(leitura => leitura.ChamadoId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<LeituraChamado>()
                .HasOne(leitura => leitura.Usuario)
                .WithMany()
                .HasForeignKey(leitura => leitura.UsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<LeituraChamado>()
                .Property(leitura => leitura.UltimaMensagemPublicaId)
                .HasDefaultValue(0L);

            builder.Entity<LeituraChamado>()
                .Property(leitura => leitura.UltimaNotaInternaId)
                .HasDefaultValue(0L);

            builder.Entity<AnexoMensagem>()
                .Property(anexo => anexo.Id)
                .ValueGeneratedNever();

            builder.Entity<AnexoMensagem>()
                .HasOne(anexo => anexo.Mensagem)
                .WithMany(mensagem => mensagem.Anexos)
                .HasForeignKey(anexo => anexo.MensagemId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<AnexoMensagem>()
                .Property(anexo => anexo.NomeOriginal)
                .IsRequired()
                .HasMaxLength(255);

            builder.Entity<AnexoMensagem>()
                .Property(anexo => anexo.TipoConteudo)
                .IsRequired()
                .HasMaxLength(127);

            builder.Entity<AnexoMensagem>()
                .Property(anexo => anexo.Sha256)
                .IsRequired()
                .HasMaxLength(64);

            builder.Entity<AnexoMensagem>()
                .HasIndex(anexo => new { anexo.MensagemId, anexo.Ordem })
                .IsUnique();

            builder.Entity<MensagemChamado>()
                .HasOne(mensagem => mensagem.Chamado)
                .WithMany()
                .HasForeignKey(mensagem => mensagem.ChamadoId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<MensagemChamado>()
                .HasOne(mensagem => mensagem.Autor)
                .WithMany()
                .HasForeignKey(mensagem => mensagem.AutorId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<MensagemChamado>()
                .Property(mensagem => mensagem.AutorNome)
                .IsRequired();

            builder.Entity<MensagemChamado>()
                .Property(mensagem => mensagem.Conteudo)
                .IsRequired()
                .HasMaxLength(4000);

            builder.Entity<MensagemChamado>()
                .Property(mensagem => mensagem.NotaInterna)
                .HasDefaultValue(false);

            builder.Entity<MensagemChamado>()
                .HasIndex(mensagem => new
                {
                    mensagem.ChamadoId,
                    mensagem.Id
                });

            builder.Entity<MensagemChamado>()
                .HasIndex(mensagem => new
                {
                    mensagem.ChamadoId,
                    mensagem.AutorId,
                    mensagem.IdEnvio
                })
                .IsUnique();

            builder.Entity<HistoricoChamado>()
                .HasOne(evento => evento.Chamado)
                .WithMany()
                .HasForeignKey(evento => evento.ChamadoId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<HistoricoChamado>()
                .HasOne(evento => evento.Autor)
                .WithMany()
                .HasForeignKey(evento => evento.AutorId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<HistoricoChamado>()
                .Property(evento => evento.AutorNome)
                .IsRequired();

            builder.Entity<HistoricoChamado>()
                .HasIndex(evento => new
                {
                    evento.ChamadoId,
                    evento.DataRegistro,
                    evento.Id
                });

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