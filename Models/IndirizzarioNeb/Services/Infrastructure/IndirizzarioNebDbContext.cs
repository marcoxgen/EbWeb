using EbWeb.Models.IndirizzarioNeb.Entities;
using Microsoft.EntityFrameworkCore;

namespace EbWeb.Models.IndirizzarioNeb.Services.Infrastructure;

public class IndirizzarioNebDbContext : DbContext
{
    public IndirizzarioNebDbContext(DbContextOptions<IndirizzarioNebDbContext> options) : base(options)
    {
    }

    public virtual DbSet<SocioSpedizione> SociSpedizioni { get; set; }
    public virtual DbSet<SocioDestinatario> SociDestinatari { get; set; }
    public virtual DbSet<SocioEffettivo> SociEffettivi { get; set; }
    public virtual DbSet<SocioForzatura> SociForzature { get; set; }
    public virtual DbSet<TipoForzatura> TipiForzatura { get; set; }
    public virtual DbSet<RegolaNormalizzazione> RegoleNormalizzazione { get; set; }
    public virtual DbSet<IndirizzoNormalizzato> IndirizziNormalizzati { get; set; }
    public virtual DbSet<SocioDaCollegare> SociDaCollegare { get; set; }
    public virtual DbSet<LegameAnagrafico> LegamiAnagrafici { get; set; }
    public virtual DbSet<LegameCollegamentoCod> LegamiCollegamentoCod { get; set; }
    public virtual DbSet<SocioNonAssegnato> SociNonAssegnati { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SocioSpedizione>(entity =>
        {
            entity.ToTable("Soci_Spedizioni", "dbo");
            entity.HasKey(e => e.Id_Spedizione);
            entity.HasMany(e => e.Destinatari)
                .WithOne(e => e.Spedizione)
                .HasForeignKey(e => e.Id_Spedizione);
        });

        modelBuilder.Entity<SocioDestinatario>(entity =>
        {
            entity.ToTable("Soci_Destinatari", "dbo");
            entity.HasKey(e => e.Id_Destinatario);
            entity.HasIndex(e => new
            {
                e.Id_Spedizione,
                e.NAG_Destinatario
            }).IsUnique();
            entity.HasOne(e => e.Spedizione)
                .WithMany(s => s.Destinatari)
                .HasForeignKey(e => e.Id_Spedizione);
            entity.HasOne(e => e.Socio)
                .WithMany()
                .HasForeignKey(e => e.NAG_Destinatario)
                .HasPrincipalKey(e => e.NAG);
        });

        modelBuilder.Entity<SocioEffettivo>(entity =>
        {
            entity.ToView("NEB_Soci_Effettivi", "dbo");
            entity.HasKey(e => e.NAG);
        });

        modelBuilder.Entity<SocioForzatura>(entity =>
        {
            entity.ToTable("Soci_Forzature", "dbo");
            entity.HasKey(e => e.Id_Forzatura);
        });

        modelBuilder.Entity<TipoForzatura>(entity =>
        {
            entity.ToTable("Tipi_Forzatura", "dbo");
            entity.HasKey(e => e.Id_Tipo_Forzatura);
        });

        modelBuilder.Entity<RegolaNormalizzazione>(entity =>
        {
            entity.ToView("Regole_Normalizzazione", "dbo");
            entity.HasNoKey();
        });

        modelBuilder.Entity<IndirizzoNormalizzato>(entity =>
        {
            entity.ToTable("Indirizzi_Normalizzati", "dbo");
            entity.HasKey(e => e.NAG);
            entity.HasMany(e => e.Forzature)
                .WithOne(e => e.IndirizzoNormalizzato)
                .HasForeignKey(e => e.NAG)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SocioDaCollegare>(entity =>
        {
            entity.ToView("Soci_Da_Collegare", "dbo");
            entity.HasKey(e => e.NAG);
        });

        modelBuilder.Entity<LegameAnagrafico>(entity =>
        {
            entity.ToView("Legami_Anagrafici", "dbo");
            entity.HasKey(e => new { e.Nag_Principale, e.Nag_Collegato });
            entity.HasOne(e => e.Legame)
                .WithMany()
                .HasForeignKey(e => e.Collegamento_Cod)
                .HasPrincipalKey(c => c.Collegamento_Cod);
        });

        modelBuilder.Entity<LegameCollegamentoCod>(entity =>
        {
            entity.ToTable("Legami_Collegamento_Cod", "dbo");
            entity.HasKey(e => e.Collegamento_Cod);
        });

        modelBuilder.Entity<SocioNonAssegnato>(entity =>
        {
            entity.ToView("Soci_Non_Assegnati", "dbo");
            entity.HasKey(e => e.NAG);
        });
    }
}