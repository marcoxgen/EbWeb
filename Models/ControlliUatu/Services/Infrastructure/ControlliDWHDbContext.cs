using Microsoft.EntityFrameworkCore;
using EbWeb.Models.ControlliUatu.Entities;

namespace EbWeb.Models.ControlliUatu.Services.Infrastructure;

public class ControlliDWHDbContext : DbContext
{
    public ControlliDWHDbContext(DbContextOptions<ControlliDWHDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Source> Sources { get; set; }
    public virtual DbSet<Azione> Azioni { get; set; }
    public virtual DbSet<ColonnaEccezione> ColonneEccezioni  { get; set; }
    public virtual DbSet<LogMfs> LogMfs { get; set; }
    public virtual DbSet<LogMfsJob> LogMfsJobs { get; set; }
    public virtual DbSet<PacchettoMfs> PacchettiMfs { get; set; }
    public virtual DbSet<FoglioPacchettoMfs> FogliPacchettiMfs { get; set; }
    public virtual DbSet<ColonnaPacchettoMfs> ColonnePacchettiMfs { get; set; }


    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Source>(entity =>
        {
            entity.ToTable("Source", schema: "Thanos");
            entity.HasKey(e => e.IdSource);
        });

        modelBuilder.Entity<Azione>(entity =>
        {
            entity.ToTable("Azioni", schema: "Thanos");
            entity.HasKey(e => e.IdAzione);
            entity.Property(e => e.IdAzione).ValueGeneratedOnAdd();
        });

        modelBuilder.Entity<ColonnaEccezione>(entity =>
        {
            entity.ToTable("ColonneEccezioni", schema: "Thanos");
            entity.HasNoKey();
        });

        modelBuilder.Entity<LogMfs>(entity =>
        {
            entity.ToTable("Log_MFS", schema: "Controlli");
            entity.HasKey(e => e.IdLog);
            entity.HasOne(e => e.Pacchetto)
                .WithMany(p => p.LogMfs)
                .HasForeignKey(e => e.IdPacchetto);
        });

        modelBuilder.Entity<LogMfsJob>(entity =>
        {
            entity.ToTable("Log_MFS_Job", schema: "Controlli");
            entity.HasKey(e => e.IdLog);
        });

        modelBuilder.Entity<PacchettoMfs>(entity =>
        {
            entity.ToTable("Pacchetti_MFS", schema: "Controlli");
            entity.HasKey(e => e.IdPacchetto);
        });

        modelBuilder.Entity<FoglioPacchettoMfs>(entity =>
        {
            entity.ToTable("Fogli_Pacchetti_MFS", schema: "Controlli");
            entity.HasKey(e => e.IdFoglio);
            entity.HasOne(e => e.Pacchetto)
                .WithMany(p => p.Fogli)
                .HasForeignKey(e => e.IdPacchetto);
        });

        modelBuilder.Entity<ColonnaPacchettoMfs>(entity =>
        {
            entity.ToTable("Colonne_Pacchetti_MFS", schema: "Controlli");
            entity.HasKey(e => e.IdColonna);
            entity.HasOne(e => e.Foglio)
                .WithMany(f => f.Colonne)
                .HasForeignKey(e => e.IdFoglio);
        });
    }
}