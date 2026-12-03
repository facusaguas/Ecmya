using EMCYA.Modulos.Proyecciones.Dominio;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EMCYA.Modulos.Proyecciones.Persistencia;

/// <summary>
/// Contexto propio del módulo, en la misma base que EMCYA (design.md D3). Sus migraciones solo crean tablas proy_*
/// y llevan su propio historial (__proy_migrations): no tocan AppDbContext ni sus migraciones.
/// </summary>
public sealed class ProyeccionesDbContext(DbContextOptions<ProyeccionesDbContext> options) : DbContext(options)
{
    public const string TablaHistorial = "__proy_migrations";

    public DbSet<ClienteEmcya> Clientes => Set<ClienteEmcya>();
    public DbSet<ClienteConfig> ClientesConfig => Set<ClienteConfig>();
    public DbSet<Ejercicio> Ejercicios => Set<Ejercicio>();
    public DbSet<Celda> Celdas => Set<Celda>();
    public DbSet<Documento> Documentos => Set<Documento>();
    public DbSet<TextoDocumento> TextosDocumento => Set<TextoDocumento>();
    public DbSet<Carga> Cargas => Set<Carga>();
    public DbSet<VersionProyeccion> Versiones => Set<VersionProyeccion>();
    public DbSet<CuentaBancaria> CuentasBancarias => Set<CuentaBancaria>();
    public DbSet<BancoMes> BancoMeses => Set<BancoMes>();
    public DbSet<BancoMovimiento> BancoMovimientos => Set<BancoMovimiento>();

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        c.Properties<decimal>().HavePrecision(18, 2);
        c.Properties<string>().AreUnicode();
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        // clients: tabla existente de EMCYA, solo lectura y fuera de las migraciones del módulo
        b.Entity<ClienteEmcya>(e =>
        {
            e.ToTable("clients", t => t.ExcludeFromMigrations());
            e.HasKey(x => x.Id);
            e.Ignore(x => x.RazonSocial);
        });

        b.Entity<ClienteConfig>(e =>
        {
            e.ToTable("proy_clientes_config", t => t.HasCheckConstraint("ck_proy_clientes_config_mes", "mes_cierre IS NULL OR mes_cierre BETWEEN 1 AND 12"));
            e.HasKey(x => x.ClientId);
            e.Property(x => x.ClientId).HasColumnName("client_id").ValueGeneratedNever();
            e.Property(x => x.MesCierre).HasColumnName("mes_cierre");
            e.Property(x => x.AliasCarpeta).HasColumnName("alias_carpeta").HasMaxLength(60);
            e.Property(x => x.CreadoEn).HasColumnName("creado_en");
            e.Property(x => x.ActualizadoEn).HasColumnName("actualizado_en");
            e.HasOne<ClienteEmcya>().WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Restrict)
             .HasConstraintName("fk_proy_clientes_config_clients");
        });

        b.Entity<Ejercicio>(e =>
        {
            e.ToTable("proy_ejercicios", t => t.HasCheckConstraint("ck_proy_ejercicios_mes", "mes_cierre BETWEEN 1 AND 12"));
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ClientId).HasColumnName("client_id");
            e.Property(x => x.AnioCierre).HasColumnName("anio_cierre");
            e.Property(x => x.MesCierre).HasColumnName("mes_cierre");
            e.Property(x => x.Nombre).HasColumnName("nombre").HasMaxLength(250).IsRequired();
            e.Property(x => x.Estado).HasColumnName("estado").HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.CreadoEn).HasColumnName("creado_en");
            e.Property(x => x.CreadoPor).HasColumnName("creado_por").HasMaxLength(200);
            e.Property(x => x.CerradoEn).HasColumnName("cerrado_en");
            e.Property(x => x.CerradoPor).HasColumnName("cerrado_por").HasMaxLength(200);
            e.HasIndex(x => new { x.ClientId, x.AnioCierre }).IsUnique().HasDatabaseName("ux_proy_ejercicios_cliente_anio");
            e.HasOne<ClienteEmcya>().WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Restrict)
             .HasConstraintName("fk_proy_ejercicios_clients");
        });

        b.Entity<Celda>(e =>
        {
            e.ToTable("proy_celdas");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.EjercicioId).HasColumnName("ejercicio_id");
            e.Property(x => x.Periodo).HasColumnName("periodo");
            e.Property(x => x.Columna).HasColumnName("columna").HasMaxLength(40).IsRequired();
            e.Property(x => x.Importe).HasColumnName("importe");
            e.Property(x => x.Origen).HasColumnName("origen").HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.DocumentoId).HasColumnName("documento_id");
            e.Property(x => x.Cuenta).HasColumnName("cuenta").HasMaxLength(300);
            e.Property(x => x.Detalle).HasColumnName("detalle");
            e.Property(x => x.ActualizadoEn).HasColumnName("actualizado_en");
            e.Property(x => x.ActualizadoPor).HasColumnName("actualizado_por").HasMaxLength(200);
            e.HasIndex(x => new { x.EjercicioId, x.Periodo, x.Columna }).IsUnique().HasDatabaseName("ux_proy_celdas_ejercicio_periodo_columna");
            e.HasOne<Ejercicio>().WithMany().HasForeignKey(x => x.EjercicioId).OnDelete(DeleteBehavior.Cascade)
             .HasConstraintName("fk_proy_celdas_ejercicios");
            e.HasOne<Documento>().WithMany().HasForeignKey(x => x.DocumentoId).OnDelete(DeleteBehavior.SetNull)
             .HasConstraintName("fk_proy_celdas_documentos");
        });

        b.Entity<Documento>(e =>
        {
            e.ToTable("proy_documentos");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ClientId).HasColumnName("client_id");
            e.Property(x => x.EjercicioId).HasColumnName("ejercicio_id");
            e.Property(x => x.Tipo).HasColumnName("tipo").HasMaxLength(40);
            e.Property(x => x.Periodo).HasColumnName("periodo");
            e.Property(x => x.Sha256).HasColumnName("sha256").HasMaxLength(64).IsFixedLength().IsRequired();
            e.Property(x => x.NombreOriginal).HasColumnName("nombre_original").HasMaxLength(255).IsRequired();
            e.Property(x => x.NombreEstandar).HasColumnName("nombre_estandar").HasMaxLength(255);
            e.Property(x => x.Ruta).HasColumnName("ruta").HasMaxLength(500).IsRequired();
            e.Property(x => x.Bytes).HasColumnName("bytes");
            e.Property(x => x.Secuencia).HasColumnName("secuencia");
            e.Property(x => x.Estado).HasColumnName("estado").HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Motivo).HasColumnName("motivo").HasMaxLength(1000);
            e.Property(x => x.UsuarioEmail).HasColumnName("usuario_email").HasMaxLength(200);
            e.Property(x => x.SubidoEn).HasColumnName("subido_en");
            e.Property(x => x.ProcesadoEn).HasColumnName("procesado_en");
            e.Property(x => x.BorradoEn).HasColumnName("borrado_en");
            e.Ignore(x => x.NombreParaMostrar);
            // el mismo archivo no se guarda dos veces para el mismo cliente (salvo que el anterior esté borrado)
            e.HasIndex(x => new { x.ClientId, x.Sha256 }).IsUnique()
             .HasFilter("client_id IS NOT NULL AND estado <> 'Borrado'")
             .HasDatabaseName("ux_proy_documentos_cliente_sha");
            e.HasIndex(x => new { x.EjercicioId, x.Periodo }).HasDatabaseName("ix_proy_documentos_ejercicio_periodo");
            e.HasOne<ClienteEmcya>().WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Restrict)
             .HasConstraintName("fk_proy_documentos_clients");
            e.HasOne<Ejercicio>().WithMany().HasForeignKey(x => x.EjercicioId).OnDelete(DeleteBehavior.Restrict)
             .HasConstraintName("fk_proy_documentos_ejercicios");
        });

        b.Entity<TextoDocumento>(e =>
        {
            e.ToTable("proy_textos_documento");
            e.HasKey(x => new { x.Sha256, x.VersionExtractor });
            e.Property(x => x.Sha256).HasColumnName("sha256").HasMaxLength(64).IsFixedLength();
            e.Property(x => x.VersionExtractor).HasColumnName("version_extractor").HasMaxLength(60);
            e.Property(x => x.Texto).HasColumnName("texto").IsRequired();
            e.Property(x => x.Paginas).HasColumnName("paginas");
            e.Property(x => x.UsaOcr).HasColumnName("usa_ocr");
            e.Property(x => x.CreadoEn).HasColumnName("creado_en");
        });

        b.Entity<Carga>(e =>
        {
            e.ToTable("proy_cargas");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ClientId).HasColumnName("client_id");
            e.Property(x => x.EjercicioId).HasColumnName("ejercicio_id");
            e.Property(x => x.Periodo).HasColumnName("periodo");
            e.Property(x => x.Resultado).HasColumnName("resultado").HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.CeldasEscritas).HasColumnName("celdas_escritas");
            e.Property(x => x.Avisos).HasColumnName("avisos").HasColumnType("jsonb");
            e.Property(x => x.Control).HasColumnName("control").HasMaxLength(500);
            e.Property(x => x.Informe).HasColumnName("informe");
            e.Property(x => x.Documentos).HasColumnName("documentos").HasColumnType("jsonb");
            e.Property(x => x.VersionId).HasColumnName("version_id");
            e.Property(x => x.UsuarioEmail).HasColumnName("usuario_email").HasMaxLength(200);
            e.Property(x => x.Fecha).HasColumnName("fecha");
            e.HasIndex(x => new { x.ClientId, x.Fecha }).HasDatabaseName("ix_proy_cargas_cliente_fecha");
            e.HasOne<ClienteEmcya>().WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Restrict)
             .HasConstraintName("fk_proy_cargas_clients");
            e.HasOne<Ejercicio>().WithMany().HasForeignKey(x => x.EjercicioId).OnDelete(DeleteBehavior.Restrict)
             .HasConstraintName("fk_proy_cargas_ejercicios");
        });

        b.Entity<VersionProyeccion>(e =>
        {
            e.ToTable("proy_versiones");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ClientId).HasColumnName("client_id");
            e.Property(x => x.EjercicioId).HasColumnName("ejercicio_id");
            e.Property(x => x.Tipo).HasColumnName("tipo").HasMaxLength(40);
            e.Property(x => x.Descripcion).HasColumnName("descripcion").HasMaxLength(500);
            e.Property(x => x.Contenido).HasColumnName("contenido");
            e.Property(x => x.UsuarioEmail).HasColumnName("usuario_email").HasMaxLength(200);
            e.Property(x => x.CreadoEn).HasColumnName("creado_en");
            e.HasIndex(x => new { x.ClientId, x.CreadoEn }).HasDatabaseName("ix_proy_versiones_cliente_fecha");
            e.HasOne<ClienteEmcya>().WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Restrict)
             .HasConstraintName("fk_proy_versiones_clients");
            e.HasOne<Ejercicio>().WithMany().HasForeignKey(x => x.EjercicioId).OnDelete(DeleteBehavior.SetNull)
             .HasConstraintName("fk_proy_versiones_ejercicios");
        });

        // Configuración de CuentaBancaria
        b.Entity<CuentaBancaria>(e =>
        {
            e.ToTable("proy_cuentas_bancarias");
            e.HasKey(x => x.Id).HasName("pk_proy_cuentas_bancarias");
            
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
            e.Property(x => x.ClientId).HasColumnName("client_id").IsRequired();
            e.Property(x => x.Banco).HasColumnName("banco").HasMaxLength(50).IsRequired();
            e.Property(x => x.Cbu).HasColumnName("cbu").HasMaxLength(22).IsRequired();
            e.Property(x => x.Moneda).HasColumnName("moneda").HasMaxLength(3).IsRequired();
            e.Property(x => x.TituloBloque).HasColumnName("titulo_bloque").HasMaxLength(200);
            
            e.HasIndex(x => new { x.ClientId, x.Cbu }).IsUnique().HasDatabaseName("ux_proy_cuentas_bancarias_client_cbu");
        });

        // Configuración de BancoMes
        b.Entity<BancoMes>(e =>
        {
            e.ToTable("proy_banco_meses");
            e.HasKey(x => x.Id).HasName("pk_proy_banco_meses");
            
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
            e.Property(x => x.CuentaId).HasColumnName("cuenta_id").IsRequired();
            e.Property(x => x.Periodo).HasColumnName("periodo").IsRequired();
            e.Property(x => x.Debitos25413).HasColumnName("debitos_25413");
            e.Property(x => x.Creditos25413).HasColumnName("creditos_25413");
            e.Property(x => x.Comisiones).HasColumnName("comisiones");
            e.Property(x => x.Intereses).HasColumnName("intereses");
            e.Property(x => x.InteresesGanados).HasColumnName("intereses_ganados");
            e.Property(x => x.SaldoFinal).HasColumnName("saldo_final");
            e.Property(x => x.DocumentoId).HasColumnName("documento_id");
            
            e.HasIndex(x => new { x.CuentaId, x.Periodo }).IsUnique().HasDatabaseName("ux_proy_banco_meses_cuenta_periodo");
            
            e.HasOne<CuentaBancaria>().WithMany().HasForeignKey(x => x.CuentaId).OnDelete(DeleteBehavior.Cascade)
             .HasConstraintName("fk_proy_banco_meses_cuentas");
        });

        // Configuración de BancoMovimiento
        b.Entity<BancoMovimiento>(e =>
        {
            e.ToTable("proy_banco_movimientos");
            e.HasKey(x => x.Id).HasName("pk_proy_banco_movimientos");
            
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
            e.Property(x => x.CuentaId).HasColumnName("cuenta_id").IsRequired();
            e.Property(x => x.Fecha).HasColumnName("fecha").IsRequired();
            e.Property(x => x.Concepto).HasColumnName("concepto").HasMaxLength(500).IsRequired();
            e.Property(x => x.Importe).HasColumnName("importe").IsRequired();
            e.Property(x => x.Categoria).HasColumnName("categoria").HasConversion<string>().HasMaxLength(20).IsRequired();
            e.Property(x => x.Huella).HasColumnName("huella").HasMaxLength(64).IsRequired();
            
            e.HasIndex(x => new { x.CuentaId, x.Huella }).HasDatabaseName("ix_proy_banco_movimientos_cuenta_huella");
            
            e.HasOne<CuentaBancaria>().WithMany().HasForeignKey(x => x.CuentaId).OnDelete(DeleteBehavior.Cascade)
             .HasConstraintName("fk_proy_banco_movimientos_cuentas");
        });
    }

    /// <summary>Configuración común (la web y las pruebas usan la misma).</summary>
    public static void Configurar(DbContextOptionsBuilder opciones, string cadenaConexion) =>
        opciones.UseNpgsql(cadenaConexion, npg => npg.MigrationsHistoryTable(TablaHistorial));
}

/// <summary>Solo para "dotnet ef migrations add/script": no se conecta a ninguna base.</summary>
public sealed class ProyeccionesDbContextFactory : IDesignTimeDbContextFactory<ProyeccionesDbContext>
{
    public ProyeccionesDbContext CreateDbContext(string[] args)
    {
        var opciones = new DbContextOptionsBuilder<ProyeccionesDbContext>();
        ProyeccionesDbContext.Configurar(opciones,
            Environment.GetEnvironmentVariable("EMCYA_PROY_DESIGN_CS") ?? "Host=localhost;Database=emcya_db");
        return new ProyeccionesDbContext(opciones.Options);
    }
}
